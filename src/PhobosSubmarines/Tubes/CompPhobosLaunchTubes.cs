using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Submarines;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A vehicle's launch tubes (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB13).</summary>
public class CompProperties_PhobosLaunchTubes : VehicleCompProperties
{
    /// <summary>How many tubes it has [authored: the strategic submarine's eight, SB47].</summary>
    public int tubes = 8;
    /// <summary>How a launch looks on a map; a cold look plays with no hatch, since a boat's tube cap is not drawn yet.</summary>
    public PhobosLaunchLookDef? look;
    [NoTranslate] public string bodyTexPath = "";
    /// <summary>The key of the compartment they stand in, in the plan of a hull with rooms (Framework 0.852.0): launch control warns when it is shut or
    /// flooded. A hull with no such compartment has no such warning.</summary>
    [NoTranslate] public string tubeSpace = "tubes";

    public CompProperties_PhobosLaunchTubes() => compClass = typeof(CompPhobosLaunchTubes);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (tubes < 1) yield return "a vehicle with launch tubes needs at least one";
        if (look == null) yield return "launch tubes need a look";
    }
}

/// <summary>
/// A vehicle's launch tubes, each a bay holding one load (Framework 0.747.0; TB1 and TB13), put in from the vehicle's own hold. A strike load is
/// fired at a place on the world map through the same orders as a land silo (<see cref="MissileOrders"/>). It launches on a map or from the world
/// map, surfaced or at a depth its ladder marks for launching, never deep or moving between depths (SF1's ladder). With several kinds aboard
/// (Framework 0.751.0), the player chooses which to fire; her standing order for a silent home is the other file of this class (Framework 0.755.0,
/// TB17). Every launch is a loud moment for finding her (TB14, SF16). An interceptor in a tube waits for its own slice.
/// <para>The other loads (Framework 0.766.0, TB19): a tube may hold several small loads of one kind (a canister of cruise missiles, by the load's
/// <c>perTube</c>); a decoy fires as a strike does; a small satellite goes up over where she is, with no target, through <see cref="OrbitLoads"/>;
/// and a lockout chamber stays in its tube and lets a party out while she is under (<see cref="LandParty"/>), the one way anyone leaves a hull that
/// is under (<see cref="VehicleAccess.Lockout"/>).</para>
/// <para>Since Submarines 0.41.0 a tube may be sealed, and opened again, by builders beside her (<see cref="BaySealWork"/>; WM19 in docs/development/strategic-submarine-world.md):
/// sealed, it takes no load and does not count under a treaty that limits launchers.</para>
/// <para>Saved: what each tube holds, by defName, how many, which are sealed, and the chamber's cycle. Cost: nothing between orders; gizmos read a short list.</para>
/// </summary>
public partial class CompPhobosLaunchTubes : VehicleComp, ISealedBays
{
    List<string> tubes = new();
    /// <summary>How many of its load each tube holds (Framework 0.766.0); a tube from an older save holds one.</summary>
    List<int> counts = new();
    /// <summary>When the chamber's present cycle began, and how many have gone out in it (Framework 0.766.0).</summary>
    int cycleStart = -1;
    int cycleUsed;
    /// <summary>When she last left a home of her owner's (Submarines 0.40.0): what others learned of her loads before then is out of date.</summary>
    int lastAtHome = -1;

    /// <summary>The key of a tube's hatch among its vehicle's sounds, and how long it opens before the launch is seen [authored].</summary>
    const string HatchSound = "MissileHatch";
    const int HatchTicks = 90;

    BaySealWork? seal;

    /// <summary>The sealing of her tubes, and the builders' work on them.</summary>
    public BaySealWork Seal => seal ??= new BaySealWork(parent, Props.tubes, TubeEmpty);

    bool TubeEmpty(int tube)
    {
        Fit();
        return tube < 0 || tube >= tubes.Count || tubes[tube].NullOrEmpty();
    }

    public CompProperties_PhobosLaunchTubes Props => (CompProperties_PhobosLaunchTubes)props;

    /// <summary>What each tube holds: a load, or null for an empty tube.</summary>
    public IReadOnlyList<ThingDef?> Tubes
    {
        get
        {
            Fit();
            return tubes.Select(static name => name.NullOrEmpty() ? null : DefDatabase<ThingDef>.GetNamedSilentFail(name)).ToList();
        }
    }

    /// <summary>Whether a load goes in a tube: a strike, a satellite or a chamber. An interceptor waits for its own slice.</summary>
    static bool TubeLoad(ThingDef? def) => PhobosLaunchLoadExtension.Of(def) is { kind: LaunchLoadKind.Strike or LaunchLoadKind.Orbit or LaunchLoadKind.Chamber };

    /// <summary>Whether a load is fired from a tube: a strike or a satellite.</summary>
    static bool Firable(ThingDef? def) => PhobosLaunchLoadExtension.Of(def) is { kind: LaunchLoadKind.Strike or LaunchLoadKind.Orbit };

    static bool Kind(ThingDef? def, LaunchLoadKind kind) => PhobosLaunchLoadExtension.Of(def) is { } figures && figures.kind == kind;

    /// <summary>How many tubes hold something she can fire.</summary>
    int Loaded => Tubes.Count(Firable);

    /// <summary>How many tubes are lockout chambers.</summary>
    public int Chambers => Tubes.Count(static def => Kind(def, LaunchLoadKind.Chamber));

    void Fit()
    {
        while (tubes.Count < Props.tubes) tubes.Add("");
        if (tubes.Count > Props.tubes) tubes.RemoveRange(Props.tubes, tubes.Count - Props.tubes);
        while (counts.Count < tubes.Count) counts.Add(1);
        if (counts.Count > tubes.Count) counts.RemoveRange(tubes.Count, counts.Count - tubes.Count);
        for (int i = 0; i < tubes.Count; i++)
            if (tubes[i].NullOrEmpty()) counts[i] = 0;
            else if (counts[i] < 1) counts[i] = 1;
    }

    /// <summary>The tile she launches from: her map's, or her caravan's on the world map.</summary>
    PlanetTile From => Vehicle.Spawned ? Vehicle.Map.Tile : Vehicle.GetVehicleCaravan()?.Tile ?? PlanetTile.Invalid;

    /// <summary>Loads in her hold that a tube could take.</summary>
    IEnumerable<Thing> InHold => Vehicle.inventory.innerContainer.Where(static thing => TubeLoad(thing.def));

    /// <summary>Why she cannot fire now, or null: nothing loaded, not at a depth to launch from, or (for a strike) fewer than two to turn the keys.
    /// With no load named, the keys are asked only when everything she could fire is a strike.</summary>
    public string? Refusal(ThingDef? which = null)
    {
        if (Loaded == 0) return "PhobosTubes_Empty".Translate().Resolve();
        if (WaterCases.HeldWhy(Vehicle) is { } held) return held;
        if ((DepthRefusal() ?? SteadyRefusal() ?? IceRefusal()) is { } deep) return deep;
        if (!From.Valid) return "PhobosLaunchBay_NotHere".Translate().Resolve();
        // Two keys (TB16): her crew is at the panel already, so two able and willing aboard suffice. A satellite needs no keys.
        bool strike = which != null ? Kind(which, LaunchLoadKind.Strike) : LoadedKinds.All(static def => Kind(def, LaunchLoadKind.Strike));
        // With a watch bill (Framework 0.817.0, PE8) her crew is everyone of hers aboard, in her rooms too, those on watch first and sleepers woken.
        if (strike && TwoKeys.AboardRefusal(HerWatch.KeyCandidates(Vehicle)) is { } keys) return keys;
        return null;
    }

    /// <summary>Why her tubes may not launch at the depth she is at, or null.</summary>
    string? DepthRefusal() => Submersibles.CompOf(Vehicle) is { LaunchRung: false } ? "PhobosTubes_NotAtDepth".Translate().Resolve() : null;

    /// <summary>Why they may not while she changes depth, or null.</summary>
    string? SteadyRefusal() => Submersibles.CompOf(Vehicle) is { MovingRungs: true } ? "PhobosTubes_NotSteady".Translate().Resolve() : null;

    /// <summary>Why they may not for the ice over her, or null (TB15).</summary>
    string? IceRefusal() => Submersibles.CompOf(Vehicle)?.LaunchIceRefusal;

    /// <summary>The kinds of load she can fire now, each once (Framework 0.751.0: she may carry several).</summary>
    public IEnumerable<ThingDef> LoadedKinds => Tubes.Where(Firable).Distinct()!;

    /// <summary>The kinds of strike load aboard, decoys first, so a standing order's salvo sends them ahead of the warheads (Framework 0.766.0).</summary>
    public IEnumerable<ThingDef> StrikeKinds => LoadedKinds.Where(static def => Kind(def, LaunchLoadKind.Strike))
        .OrderBy(static def => PhobosLaunchLoadExtension.Of(def)!.warhead == WarheadKind.Decoy ? 0 : 1);

    /// <summary>Puts loads from her hold into her tubes: into a tube of the same load with room first, else an empty one. How many went in.</summary>
    public int LoadFromHold()
    {
        Fit();
        int put = 0;
        foreach (Thing thing in InHold.ToList())
        {
            while (!thing.Destroyed && thing.stackCount > 0)
            {
                int at = TubeFor(thing.def);
                if (at < 0) return put;
                Thing one = thing.stackCount > 1 ? thing.SplitOff(1) : thing;
                tubes[at] = one.def.defName;
                counts[at]++;
                one.Destroy();
                put++;
            }
        }
        return put;
    }

    /// <summary>The tube this load would go in: one of the same load with room, else the first empty one that is not sealed; -1 when none has room.</summary>
    int TubeFor(ThingDef def)
    {
        int room = PhobosLaunchLoadExtension.Of(def)?.perTube ?? 1;
        for (int i = 0; i < tubes.Count; i++)
            if (tubes[i] == def.defName && counts[i] < room) return i;
        int empty = Enumerable.Range(0, tubes.Count).Where(i => tubes[i].NullOrEmpty() && Seal.IsOpen(i)).DefaultIfEmpty(-1).First();
        if (empty >= 0) counts[empty] = 0;
        return empty;
    }

    /// <summary>Takes every load out of her tubes into her hold, chambers too. How many came out.</summary>
    public int UnloadToHold()
    {
        Fit();
        int took = 0;
        for (int i = 0; i < tubes.Count; i++) took += UnloadTube(i);
        return took;
    }

    /// <summary>Takes everything in one tube out into her hold. How many came out.</summary>
    int UnloadTube(int tube)
    {
        Fit();
        if (tube >= tubes.Count || tubes[tube].NullOrEmpty() || DefDatabase<ThingDef>.GetNamedSilentFail(tubes[tube]) is not { } def) return 0;
        int took = 0;
        for (int n = 0; n < counts[tube]; n++)
            if (Vehicle.inventory.innerContainer.TryAdd(ThingMaker.MakeThing(def))) took++;
        tubes[tube] = "";
        counts[tube] = 0;
        return took;
    }

    /// <summary>Takes one of this load from the first tube holding it, or from the tube named, emptying the tube with its last; null when none holds it.</summary>
    ThingDef? TakeOne(ThingDef which, int from = -1)
    {
        Fit();
        int at = from < 0 ? tubes.IndexOf(which.defName) : from < tubes.Count && tubes[from] == which.defName ? from : -1;
        if (at < 0) return null;
        ThingDef load = DefDatabase<ThingDef>.GetNamed(tubes[at]);
        if (--counts[at] <= 0)
        {
            tubes[at] = "";
            counts[at] = 0;
        }
        return load;
    }

    /// <summary>The launch seen on the map, if she is on one, and heard by whoever listens (TB14).</summary>
    void PlayLaunch()
    {
        if (Vehicle.Spawned)
        {
            Material? body = Props.bodyTexPath.NullOrEmpty() ? null : LaunchKit.BodyMaterial(Props.bodyTexPath);
            // Submarines 0.51.0 (slice sfx-s2): the tube's hatch is heard opening first.
            VehicleWorkSounds.Play(Vehicle, HatchSound);
            int opened = Find.TickManager.TicksGame + HatchTicks;
            LaunchKit.PlayFrom(Vehicle, Props.look!, body, ready: () => Find.TickManager.TicksGame >= opened);
        }
        else LaunchHeard.From(From);
        CompPhobosAboardSound.TubeFires(Vehicle, VehicleWorkSounds.Find(Vehicle, HatchSound));
        Submersibles.CompOf(Vehicle)?.MakeLoud(LoudMoment.Launch);
    }

    /// <summary>Fires the first tube holding this strike load at a tile, or the tube named; false when nothing went.</summary>
    public bool Strike(ThingDef which, PlanetTile tile, int tube = -1)
    {
        if (!Tubes.Contains(which) || Refusal(which) != null || MissileOrders.Refusal(From, PhobosLaunchLoadExtension.Of(which), tile) != null) return false;
        if (TakeOne(which, tube) is not { } load) return false;
        PlayLaunch();
        WorldObject_PhobosMissile missile = WorldObject_PhobosMissile.Send(load, From, tile, Faction.OfPlayer, Vehicle.LabelCap, Vehicle);
        Messages.Message("PhobosLaunchBay_Launched".Translate(missile.ToName.Named("PLACE"), (missile.Arrives - missile.Launched).ToStringTicksToPeriod().Named("TIME")),
            MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("framework.missile-launch", Vehicle, "tube"))
            Seen.Note("framework.missile-launch", Vehicle, missile.ToName, "tube", new[] { new KeyValuePair<string, double>("km", missile.GroundKm) });
        if (missile.Cruising && Seen.Wants("framework.tube-cruise", Vehicle))
            Seen.Note("framework.tube-cruise", Vehicle, load.label + " to " + missile.ToName, null, new[]
            {
                new KeyValuePair<string, double>("km", missile.GroundKm),
                new KeyValuePair<string, double>("hours", (missile.Arrives - missile.Launched) / (double)GenDate.TicksPerHour),
                new KeyValuePair<string, double>("metres", missile.HeightMetres),
            });
        return true;
    }

    /// <summary>Why a satellite of hers cannot go up now, or null.</summary>
    public string? OrbitRefusal(ThingDef which) => Refusal(which) ?? OrbitLoads.Refusal(From);

    /// <summary>Fires the first tube holding this satellite: it goes up over where she is, by the mod that makes it a satellite.</summary>
    public void FireOrbit(ThingDef which)
    {
        if (OrbitRefusal(which) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        PlanetTile from = From;
        if (TakeOne(which) is not { } load) return;
        if (OrbitLoads.PutUp?.Invoke(load, from, Vehicle.LabelCap) != true)
        {
            // Nothing went up: it goes back in her tubes, as it was.
            LoadBack(load);
            return;
        }
        PlayLaunch();
        if (Seen.Wants("framework.tube-orbit", Vehicle)) Seen.Note("framework.tube-orbit", Vehicle, load.label + " from " + Vehicle.LabelShort);
    }

    void LoadBack(ThingDef load)
    {
        int at = TubeFor(load);
        if (at < 0) Vehicle.inventory.innerContainer.TryAdd(ThingMaker.MakeThing(load));
        else
        {
            tubes[at] = load.defName;
            counts[at]++;
        }
    }

    /// <summary>A lockout chamber's figures, from the first tube that is one; null with none.</summary>
    PhobosLaunchLoadExtension? Chamber => Tubes.Where(static def => Kind(def, LaunchLoadKind.Chamber)).Select(PhobosLaunchLoadExtension.Of).FirstOrDefault();

    /// <summary>How many more may go out in the chamber's present cycle: each chamber's share, a fresh cycle once the last has run its time.</summary>
    int CycleRoom
    {
        get
        {
            if (Chamber is not { } chamber) return 0;
            int now = Find.TickManager.TicksGame;
            if (cycleStart < 0 || now >= cycleStart + chamber.cycleTicks) return chamber.perCycle * Chambers;
            return Mathf.Max(0, chamber.perCycle * Chambers - cycleUsed);
        }
    }

    /// <summary>Who may go out: her people aboard, able to swim, leaving whoever has her helm.</summary>
    List<Pawn> Leavers()
    {
        HashSet<Pawn> helm = Vehicle.PawnsByHandlingType.TryGetValue(HandlingType.Movement, out List<Pawn>? at) && at != null ? new HashSet<Pawn>(at) : new HashSet<Pawn>();
        return Vehicle.AllPawnsAboard.Where(pawn => pawn.IsColonist && !pawn.Downed && !pawn.Dead && !helm.Contains(pawn)).ToList();
    }

    /// <summary>The nearest cell within the chamber's swimming reach that a person can stand on, or invalid.</summary>
    IntVec3 Shore(PhobosLaunchLoadExtension chamber)
    {
        Map map = Vehicle.Map;
        float radius = Mathf.Min(chamber.swimCells, GenRadial.MaxRadialPatternRadius - 1f);
        CellRect hull = Vehicle.OccupiedRect();
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(Vehicle.Position, radius, useCenter: false))
            if (cell.InBounds(map) && !hull.Contains(cell) && cell.Standable(map) && !cell.Fogged(map)) return cell;
        return IntVec3.Invalid;
    }

    /// <summary>Why her chamber cannot be worked now, either way, or null: none fitted, not on a map, surfaced, too deep, or still cycling.</summary>
    string? ChamberRefusal()
    {
        if (Chamber is not { } chamber) return "PhobosChamber_None".Translate().Resolve();
        if (!Vehicle.Spawned) return "PhobosChamber_NotOnMap".Translate().Resolve();
        if (Submersibles.CompOf(Vehicle) is not { Hidden: true } boat) return "PhobosChamber_Surfaced".Translate().Resolve();
        if (boat.MovingRungs || boat.DepthOf(boat.Rung) > chamber.lockoutDepthMetres)
            return "PhobosChamber_TooDeep".Translate(chamber.lockoutDepthMetres.ToString("0").Named("DEPTH")).Resolve();
        if (CycleRoom <= 0)
            return "PhobosChamber_Cycling".Translate((cycleStart + chamber.cycleTicks - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME")).Resolve();
        return null;
    }

    /// <summary>Why nobody can go out through her chamber now, or null. On the surface her people step out as from any boat.</summary>
    public string? LandRefusal()
    {
        if (ChamberRefusal() is { } why) return why;
        if (Leavers().Count == 0) return "PhobosChamber_Nobody".Translate().Resolve();
        if (!Shore(Chamber!).IsValid) return "PhobosChamber_NoShore".Translate(Chamber!.swimCells.Named("CELLS")).Resolve();
        return null;
    }

    /// <summary>Who may come back aboard through the chamber (the owner's card tb-chamber-return): her side's colonists on this map, able to
    /// swim out to her, standing within the chamber's swimming reach of her.</summary>
    List<Pawn> Returners()
    {
        if (Chamber is not { } chamber || !Vehicle.Spawned) return new List<Pawn>();
        float reach = chamber.swimCells * chamber.swimCells;
        return Vehicle.Map.mapPawns.FreeColonistsSpawned
            .Where(pawn => !pawn.Downed && !pawn.InMentalState && pawn.Faction == Vehicle.Faction && (pawn.Position - Vehicle.Position).LengthHorizontalSquared <= reach)
            .OrderBy(pawn => (pawn.Position - Vehicle.Position).LengthHorizontalSquared)
            .ToList();
    }

    /// <summary>Why nobody can come back aboard through her chamber now, or null. On the surface her people board as on any boat.</summary>
    public string? BoardRefusal()
    {
        if (ChamberRefusal() is { } why) return why;
        if (Returners().Count == 0) return "PhobosChamber_NobodyNear".Translate(Chamber!.swimCells.Named("CELLS")).Resolve();
        return null;
    }

    /// <summary>Starts a fresh cycle of the chamber when the last has run its time.</summary>
    void BeginCycle(PhobosLaunchLoadExtension chamber)
    {
        int now = Find.TickManager.TicksGame;
        if (cycleStart >= 0 && now < cycleStart + chamber.cycleTicks) return;
        cycleStart = now;
        cycleUsed = 0;
    }

    /// <summary>
    /// Takes these people back aboard through her lockout chamber while she stays under (the owner's card tb-chamber-return): as many as the cycle
    /// has room for, each swimming out and in by Vehicle Framework's own way aboard, into the first seat it finds, as boarding on the surface
    /// would. The cycle is the one the chamber shares with going out. Says how many came aboard.
    /// </summary>
    public void TakeAboard(IEnumerable<Pawn> party)
    {
        if (BoardRefusal() is { } why)
        {
            Messages.Message(why, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        PhobosLaunchLoadExtension chamber = Chamber!;
        BeginCycle(chamber);
        var came = new List<string>();
        int full = 0;
        foreach (Pawn pawn in party.Where(Returners().Contains).Take(CycleRoom).ToList())
        {
            pawn.jobs?.StopAll();
            if (!Vehicle.TryAddPawn(pawn))
            {
                full++;
                continue;
            }
            came.Add(pawn.LabelShort);
            cycleUsed++;
        }
        if (came.Count == 0)
        {
            Messages.Message("PhobosChamber_NoSeat".Translate(Vehicle.LabelShort.Named("BOAT")), Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Messages.Message("PhobosChamber_Aboard".Translate(came.Count.Named("COUNT"), Vehicle.LabelShort.Named("BOAT")) +
            (full > 0 ? " " + "PhobosChamber_SomeNoSeat".Translate(full.Named("COUNT")) : TaggedString.Empty), Vehicle,
            MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("framework.tube-chamber-aboard", Vehicle))
            Seen.Note("framework.tube-chamber-aboard", Vehicle, Vehicle.LabelShort, null, new[]
            {
                new KeyValuePair<string, double>("people", came.Count),
                new KeyValuePair<string, double>("depth", Submersibles.CompOf(Vehicle)?.DepthOf(Submersibles.CompOf(Vehicle)!.Rung) ?? 0),
            });
    }

    /// <summary>
    /// Lets these people out through her lockout chamber (TB19): as many as the cycle has room for, the rest staying aboard. Each leaves her by
    /// Vehicle Framework's own way out, let past the rule that nobody leaves a hull that is under, and swims to the nearest place to stand within
    /// reach. Says how many went, and where.
    /// </summary>
    public void LandParty(IEnumerable<Pawn> party)
    {
        if (LandRefusal() is { } why)
        {
            Messages.Message(why, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        PhobosLaunchLoadExtension chamber = Chamber!;
        Map map = Vehicle.Map;
        IntVec3 shore = Shore(chamber);
        BeginCycle(chamber);
        var gone = new List<Pawn>();
        foreach (Pawn pawn in party.Where(Leavers().Contains).Take(CycleRoom).ToList())
        {
            VehicleAccess.Lockout = Vehicle;
            try
            {
                Vehicle.DisembarkPawn(pawn);
            }
            finally
            {
                VehicleAccess.Lockout = null;
            }
            if (!pawn.Spawned) continue;
            if (!CellFinder.TryFindRandomCellNear(shore, map, 3, cell => cell.Standable(map) && !cell.Fogged(map), out IntVec3 landing)) landing = shore;
            pawn.Position = landing;
            pawn.Notify_Teleported();
            gone.Add(pawn);
            cycleUsed++;
        }
        if (gone.Count == 0) return;
        Messages.Message("PhobosChamber_Landed".Translate(gone.Count.Named("COUNT"), Vehicle.LabelShort.Named("BOAT")), new LookTargets(gone),
            MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("framework.tube-chamber", Vehicle))
            Seen.Note("framework.tube-chamber", Vehicle, Vehicle.LabelShort, null, new[]
            {
                new KeyValuePair<string, double>("people", gone.Count),
                new KeyValuePair<string, double>("depth", Submersibles.CompOf(Vehicle)?.DepthOf(Submersibles.CompOf(Vehicle)!.Rung) ?? 0),
            });
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        foreach (Gizmo gizmo in Buttons()) yield return gizmo;
    }

    public override IEnumerable<Gizmo> CompCaravanGizmos()
    {
        foreach (Gizmo gizmo in base.CompCaravanGizmos()) yield return gizmo;
        foreach (Gizmo gizmo in Buttons()) yield return gizmo;
    }

    IEnumerable<Gizmo> Buttons()
    {
        if (Vehicle.Faction != Faction.OfPlayer) yield break;
        int loaded = Loaded;
        var fire = new Command_Action
        {
            defaultLabel = "PhobosTubes_FireLabel".Translate(loaded.Named("COUNT"), Props.tubes.Named("TUBES")),
            defaultDesc = "PhobosTubes_FireDesc".Translate(),
            icon = StrikeIcons.Fire,
            action = ChooseAndPick,
        };
        if (Refusal() is { } why) fire.Disable(why);
        yield return fire;
        var load = new Command_Action
        {
            defaultLabel = "PhobosTubes_LoadLabel".Translate(),
            defaultDesc = "PhobosTubes_LoadDesc".Translate(),
            icon = LaunchIcons.ChooseLoad,
            action = () => Messages.Message("PhobosTubes_Loaded".Translate(LoadFromHold().Named("COUNT")), MessageTypeDefOf.TaskCompletion, historical: false),
        };
        if (!InHold.Any()) load.Disable("PhobosTubes_NoneInHold".Translate());
        else if (InHold.All(thing => { Fit(); return TubeFor(thing.def) < 0; })) load.Disable("PhobosTubes_Full".Translate());
        yield return load;
        var unload = new Command_Action
        {
            defaultLabel = "PhobosTubes_UnloadLabel".Translate(),
            defaultDesc = "PhobosTubes_UnloadDesc".Translate(),
            icon = LaunchIcons.Unload,
            action = () => Messages.Message("PhobosTubes_Unloaded".Translate(UnloadToHold().Named("COUNT")), MessageTypeDefOf.TaskCompletion, historical: false),
        };
        if (Tubes.All(static def => def == null)) unload.Disable("PhobosTubes_Empty".Translate());
        yield return unload;
        // A lockout chamber's button shows once one is fitted in a tube: gear the boat lacks stays hidden (the shared rule's "gear the thing lacks").
        if (Chambers > 0)
        {
            var land = new Command_Action
            {
                defaultLabel = "PhobosChamber_LandLabel".Translate(),
                defaultDesc = "PhobosChamber_LandDesc".Translate((Chamber!.perCycle * Chambers).Named("COUNT"), Chamber.lockoutDepthMetres.ToString("0").Named("DEPTH"),
                    Chamber.swimCells.Named("CELLS")),
                icon = StrikeIcons.LandParty,
                action = ChooseParty,
            };
            if (LandRefusal() is { } shut) land.Disable(shut);
            yield return land;
            var aboard = new Command_Action
            {
                defaultLabel = "PhobosChamber_AboardLabel".Translate(),
                defaultDesc = "PhobosChamber_AboardDesc".Translate((Chamber.perCycle * Chambers).Named("COUNT"), Chamber.lockoutDepthMetres.ToString("0").Named("DEPTH"),
                    Chamber.swimCells.Named("CELLS")),
                icon = StrikeIcons.TakeAboard,
                action = ChooseReturners,
            };
            if (BoardRefusal() is { } closed) aboard.Disable(closed);
            yield return aboard;
        }
        yield return OrderButton();
        // The screen her tubes are on (LC31a), where the mod that has one is there.
        if (LaunchPoints.ControlButton is { } control) yield return control();
    }

    /// <summary>With one kind of load aboard, straight on; with several, which first. A strike goes to the targeter, a satellite straight up.</summary>
    void ChooseAndPick()
    {
        List<ThingDef> kinds = LoadedKinds.ToList();
        if (kinds.Count == 1)
        {
            Pick(kinds[0]);
            return;
        }
        Find.WindowStack.Add(new FloatMenu(kinds.Select(def => StrikeIcons.Option(def, () => Pick(def))).ToList()));
    }

    void Pick(ThingDef which)
    {
        if (Kind(which, LaunchLoadKind.Orbit))
        {
            FireOrbit(which);
            return;
        }
        MissileOrders.Pick(() => From, () => PhobosLaunchLoadExtension.Of(which), tile => Strike(which, tile));
    }

    /// <summary>Who goes out: one by one, or as many as the cycle takes.</summary>
    void ChooseParty()
    {
        List<Pawn> leavers = Leavers();
        var options = new List<FloatMenuOption>
        {
            new("PhobosChamber_LandAll".Translate(Mathf.Min(leavers.Count, CycleRoom).Named("COUNT")), () => LandParty(leavers)),
        };
        foreach (Pawn pawn in leavers)
        {
            Pawn one = pawn;
            options.Add(new FloatMenuOption("PhobosChamber_LandOne".Translate(one.LabelShort.Named("PAWN")), () => LandParty(new[] { one })));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    /// <summary>Who comes back aboard: one by one, or as many as the cycle takes, nearest first.</summary>
    void ChooseReturners()
    {
        List<Pawn> returners = Returners();
        var options = new List<FloatMenuOption>
        {
            new("PhobosChamber_AboardAll".Translate(Mathf.Min(returners.Count, CycleRoom).Named("COUNT")), () => TakeAboard(returners)),
        };
        foreach (Pawn pawn in returners)
        {
            Pawn one = pawn;
            options.Add(new FloatMenuOption("PhobosChamber_AboardOne".Translate(one.LabelShort.Named("PAWN")), () => TakeAboard(new[] { one })));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    /// <summary>Sunk or broken up: what anyone knew of her goes with her (Submarines 0.37.0; WM1 in docs/development/strategic-submarine-world.md).</summary>
    public override void PostDestroy(DestroyMode mode, Map? previousMap)
    {
        base.PostDestroy(mode, previousMap);
        if (mode != DestroyMode.Vanish) Seal.Gone(previousMap);
        Framework.Knowledge.KnownArms.Gone(parent);
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        Seal.Join();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        Seal.Leave(map);
        if (KnownArms.HomeOf(Vehicle.Faction, map)) lastAtHome = Find.TickManager.TicksGame;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref tubes, "PhobosTubes", LookMode.Value);
        Scribe_Collections.Look(ref counts, "PhobosTubesCount", LookMode.Value);
        Scribe_Values.Look(ref cycleStart, "PhobosTubesChamberCycle", -1);
        Scribe_Values.Look(ref cycleUsed, "PhobosTubesChamberUsed");
        Scribe_Values.Look(ref lastAtHome, "PhobosTubesLastAtHome", -1);
        Seal.Expose("PhobosTubesSeal");
        ExposeOrder();
        ExposePage();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        tubes ??= new List<string>();
        // A save from before Framework 0.766.0 has no counts: each loaded tube holds one, as it did then.
        counts ??= new List<int>();
    }
}
