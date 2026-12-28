using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Bridges;
using Phobos.Framework.Environment;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;
using Seen = Phobos.VehicleSystems.Seen;

namespace Phobos.Framework.Insides;

// Framework 0.723.0 (docs/development/walk-in-machines.md, step 3: WR1, WR9, WR10, WR16): a building machine of ours with an inside people
// walk into for its large repairs. The inside is a pocket map, the game's own, laid out fresh from the Def each time someone goes in and
// removed once the last one is out; nothing of it is saved by the machine, whose state (its readings, its service, the work done) is its
// own, on the machine. While someone is inside, the game saves the inside's map as any pocket map; its way out names the machine, and tells
// it again of its inside after a load, so the machine saves no reference of its own.

/// <summary>
/// A machine's inside, on its Def: its plan, as a cabin's rows (<see cref="CabinLayoutRule"/>; <c>W</c> a work point, <c>E</c> the way out),
/// and what stands at each work point, in the order the layout lays them: column by column from the left, each from the bottom row up. A
/// machine of ours (<see cref="CompProperties_PhobosMachine"/>) whose services say <see cref="MachineServiceSpec.inside"/> has them done in here.
/// </summary>
public class CompProperties_PhobosWalkIn : CompProperties
{
    public List<string> rows = new();
    /// <summary>The fixture at each work point, in the layout's order; with fewer than the plan has work points, the list is taken again.</summary>
    public List<ThingDef> workPoints = new();

    [Unsaved] CabinPlan? plan;

    public CabinPlan Plan => plan ??= CabinLayoutRule.Parse(rows);

    public CompProperties_PhobosWalkIn() => compClass = typeof(CompPhobosWalkIn);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        foreach (string problem in Plan.Problems) yield return "walk-in inside " + problem;
        if (Plan.Valid && CabinLayoutRule.Count(Plan, CabinCell.WorkPoint) == 0) yield return "a walk-in inside with no work point (W)";
        if (Plan.Valid && workPoints.Count == 0) yield return "a walk-in inside names no workPoints";
        if (parentDef.GetCompProperties<CompProperties_PhobosMachine>() == null) yield return "a walk-in inside on a building with no machine";
    }
}

/// <summary>
/// The inside itself: a small pocket map made when the first person goes in and removed once nobody is inside. What it does is
/// <see cref="WalkIns"/>'s, and the machine's own comp keeps the machine's state. Since Framework 0.733.0 it is a room on the far side of
/// the machine's hatch and stores trunk (docs/development/rooms-that-close.md, RL12, RL13): what is stowed on its racks while it is shut is
/// the one thing of the inside it saves.
/// </summary>
public class CompPhobosWalkIn : ThingComp, IPhobosFarSide, IPhobosMachineInside
{
    /// <summary>Goods on the inside's racks while it is shut (Framework 0.733.0). Saved.</summary>
    PhobosStowage stowage = new();

    public ThingWithComps FarHost => parent;

    public Map? FarMap => Inside;

    public PhobosStowage? Stowage => stowage;

    /// <summary>The inside's stores racks, from its plan (<c>R</c>).</summary>
    public int RackCells => Props.Plan.Valid ? CabinLayoutRule.Count(Props.Plan, CabinCell.Stores) : 0;

    public IEnumerable<IntVec3> Racks(Map open)
    {
        IntVec3 door = WayIn(open);
        return open.listerThings.ThingsOfDef(WalkInDefOf.PhobosWalkInRack).Select(static rack => rack.Position).OrderBy(cell => cell.DistanceToSquared(door));
    }

    public IntVec3 WayIn(Map open) => WalkIns.WayOut(open)?.Position ?? open.Center;

    /// <summary>The inside's map while it is open (not saved: its way out tells it again after a load).</summary>
    Map? inside;
    /// <summary>The machine's own comp (a cache, not saved).</summary>
    CompPhobosMachine? machine;
    /// <summary>The machine's loudness, or null (a cache, not saved).</summary>
    CompPhobosLoud? loud;

    public CompProperties_PhobosWalkIn Props => (CompProperties_PhobosWalkIn)props;

    /// <summary>The inside's map while it is open, else null.</summary>
    public Map? Inside => inside is { Disposed: false } ? inside : null;

    internal void Attach(Map? map) => inside = map;

    public CompPhobosMachine? Machine => machine ??= parent.GetComp<CompPhobosMachine>();

    internal CompPhobosLoud? Loud => loud ??= parent.GetComp<CompPhobosLoud>();

    /// <summary>The service the machine wants now, or null.</summary>
    public MachineService? Service => Machine?.Service;

    /// <summary>How many may work inside at once (WR10): one at each work point, no more than many hands gives a machine of its size.</summary>
    public int Hands => WalkInRule.Hands(Props.Plan, parent.def.size.x * parent.def.size.z);

    /// <summary>Everyone inside now.</summary>
    public int PeopleInside => Inside?.mapPawns.AllPawnsSpawned.Count ?? 0;

    /// <summary>
    /// The player's choice for this machine (Framework 0.724.0; card wi-inside-while-running): false, a large repair waits until the player
    /// switches it off; true, the builders switch it off themselves as they go in, and back on as the last one leaves. Saved.
    /// </summary>
    public bool BuildersLockOut;

    /// <summary>The builders switched it off for a repair, and the last one out switches it back on. Saved, as a team may be inside at a save.</summary>
    internal bool LockedOut;

    /// <summary>Whether the builders hold it off for a repair, and will switch it back on themselves: nobody else's order moves its switch meanwhile.</summary>
    public bool OffForRepair => LockedOut;

    /// <summary>Its switch (a cache, not saved).</summary>
    CompFlickable? flick;

    /// <summary>Whether its switch is on; a machine with no switch counts as always on.</summary>
    public bool SwitchedOn => (flick ??= parent.GetComp<CompFlickable>()) is not { } f || f.SwitchIsOn;

    /// <summary>Whether a team may work on its large repair now, by the player's choice (<see cref="WalkInRule.MayWork"/>).</summary>
    public bool MayWork => WalkInRule.MayWork(SwitchedOn, BuildersLockOut && flick != null);

    /// <summary>The game's power switch button shows, and the player's click changes, this wish rather than the switch itself.</summary>
    static readonly HarmonyLib.AccessTools.FieldRef<CompFlickable, bool> wantSwitchOn = HarmonyLib.AccessTools.FieldRefAccess<CompFlickable, bool>("wantSwitchOn");

    /// <summary>
    /// Sets its switch, as a builder at its panel does: at once, with nobody sent to flick it. The switch's wish is set with it (fault-read
    /// 16 Dec 2026, A5), so the game's button shows what the switch is, and no colonist is sent to flick it back.
    /// </summary>
    internal void SetSwitch(bool on)
    {
        if ((flick ??= parent.GetComp<CompFlickable>()) is not { } f) return;
        if (f.SwitchIsOn != on) f.SwitchIsOn = on;
        wantSwitchOn(f) = on;
        if (parent.Spawned) FlickUtility.UpdateFlickDesignation(parent);
    }

    /// <summary>Whether the player has asked for the switch the other way since it was last set (the game's own flick wish).</summary>
    internal bool PlayerWantsFlick => (flick ??= parent.GetComp<CompFlickable>()) is { } f && f.WantsFlick();

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref BuildersLockOut, "PhobosWalkIn_BuildersLockOut");
        Scribe_Values.Look(ref LockedOut, "PhobosWalkIn_LockedOut");
        Scribe_Deep.Look(ref stowage, "PhobosWalkIn_Stowed");
        // Framework 0.804.5: as the room ledger's, made while loading, so it is never empty between loading and the after-load step.
        if (Scribe.mode is LoadSaveMode.LoadingVars or LoadSaveMode.PostLoadInit) stowage ??= new PhobosStowage();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || parent.GetComp<CompFlickable>() == null) yield break;
        NamedArgument name = parent.LabelShort.Named("MACHINE");
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosWalkIn_LockOutToggle".Translate(),
            defaultDesc = "PhobosWalkIn_LockOutToggleDesc".Translate(name),
            // The game's own power switch icon: this is a choice about the machine's switch.
            icon = TexCommand.DesirePower,
            isActive = () => BuildersLockOut,
            toggleAction = () => WalkIns.SetLockOutChoice(this, !BuildersLockOut),
        };
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapRegistry<CompPhobosWalkIn>.Add(parent.Map, this);
        // A save from before the fix of A5 has the builders' switch off with its wish left on: the wish is set to match, so it is not taken
        // for the player's touch on the switch.
        if (respawningAfterLoad && LockedOut && !SwitchedOn && PlayerWantsFlick && parent.Map.designationManager.DesignationOn(parent, DesignationDefOf.Flick) == null)
            wantSwitchOn(flick!) = false;
        // The game walks up the holders from a stowed thing: through the hatch where the machine has one.
        stowage.parent ??= parent.GetComp<CompPhobosHatch>();
    }

    /// <summary>
    /// The machine has left its map (taken down, destroyed): everyone inside comes out beside where it stood, and what was stowed inside is
    /// set down there too, so nothing is lost with the machine.
    /// </summary>
    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<CompPhobosWalkIn>.Remove(map, this);
        if (Inside != null) WalkIns.Evacuate(this, map, parent.Position);
        RoomBridges.Spill(stowage, map, parent.Position);
    }

    public override void CompTick()
    {
        base.CompTick();
        // Nothing at all while the inside is shut, which is most of its life (WR9); a look each 250 ticks while open, spread by its id.
        if (!parent.IsHashIntervalTick(GenTicks.TickRareInterval)) return;
        if (inside != null) WalkIns.Look(this);
        else if (LockedOut) WalkIns.EndStaleLockOut(this);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (inside != null) WalkIns.Look(this);
        else if (LockedOut) WalkIns.EndStaleLockOut(this);
    }

    public override string? CompInspectStringExtra()
    {
        if (Inside == null) return null;
        return "PhobosWalkIn_PeopleInside".Translate(PeopleInside.Named("COUNT"), Hands.Named("HANDS")).Resolve();
    }
}

/// <summary>
/// The way out of a machine's inside: leads out beside the machine. Saves only its machine, so a machine opened when the game was saved knows
/// its inside again after a load. Its button jumps the view to the machine.
/// </summary>
public class Building_PhobosWalkInWayOut : Building
{
    public ThingWithComps? Machine;

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        // After a load the machine learns its inside from here: it saves none of its own.
        if (respawningAfterLoad) Machine?.GetComp<CompPhobosWalkIn>()?.Attach(map);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (Machine is not { } machine) yield break;
        var view = new Command_Action
        {
            defaultLabel = "PhobosWalkIn_ViewMachine".Translate(machine.LabelShort.Named("MACHINE")),
            defaultDesc = "PhobosWalkIn_ViewMachineDesc".Translate(machine.LabelShort.Named("MACHINE")),
            // The machine's own icon, as the cabin's way out shows its vehicle's; the kit's own tile should it have none.
            icon = Kit.KitIcons.Or(machine.def.uiIcon),
            action = () => CameraJumper.TryJumpAndSelect(machine),
        };
        if (!machine.Spawned) view.Disable("PhobosWalkIn_MachineGone".Translate().Resolve());
        yield return view;
    }

    public override string GetInspectString()
    {
        string text = base.GetInspectString();
        string line = WalkIns.LeaveRefusal(this) ?? "PhobosWalkIn_WayOutReady".Translate(Machine!.LabelShort.Named("MACHINE")).Resolve();
        return text.NullOrEmpty() ? line : text + "\n" + line;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref Machine, "PhobosWalkIn_Machine");
    }
}

/// <summary>
/// What a walk-in machine does: opens its inside, lets people through, keeps it while anyone is in it, and removes it once nobody is
/// (Framework 0.723.0). Written from the vehicle cabins (<c>VehicleCabins</c>), which go the same way.
/// </summary>
public static class WalkIns
{
    /// <summary>How long going in or out takes, ticks, as through the game's own portals.</summary>
    public const int PassTicks = 90;

    public static CompPhobosWalkIn? Of(Thing? thing) => (thing as ThingWithComps)?.GetComp<CompPhobosWalkIn>();

    /// <summary>The machine whose inside this map is, or null for any other map. Cheap on every other map: one Def compared.</summary>
    public static CompPhobosWalkIn? InsideOf(Map? map)
    {
        if (map == null || map.generatorDef != WalkInDefOf.PhobosWalkInMap) return null;
        return Of(WayOut(map)?.Machine);
    }

    /// <summary>The way out on an inside's map, or null.</summary>
    public static Building_PhobosWalkInWayOut? WayOut(Map? map) =>
        map?.listerThings.ThingsOfDef(WalkInDefOf.PhobosWalkInWayOut).OfType<Building_PhobosWalkInWayOut>().FirstOrDefault();

    /// <summary>Why nobody can go in now, or null. <paramref name="people"/>: how many would go in now.</summary>
    public static string? EnterRefusal(CompPhobosWalkIn comp, int people = 1)
    {
        ThingWithComps machine = comp.parent;
        NamedArgument name = machine.LabelShort.Named("MACHINE");
        if (!machine.Spawned) return "PhobosWalkIn_NotHere".Translate(name).Resolve();
        if (machine.Faction != Faction.OfPlayer) return "PhobosWalkIn_NotOurs".Translate(name).Resolve();
        if (machine.IsBurning()) return "PhobosWalkIn_Burning".Translate(name).Resolve();
        if (!comp.Props.Plan.Valid) return "PhobosWalkIn_NoPlan".Translate(name).Resolve();
        if (comp.PeopleInside + people > comp.Hands) return "PhobosWalkIn_Full".Translate(name, comp.Hands.Named("HANDS")).Resolve();
        return null;
    }

    /// <summary>Why nobody can leave by this way out now, or null: its machine must still stand on a map.</summary>
    public static string? LeaveRefusal(Building_PhobosWalkInWayOut wayOut) =>
        wayOut.Machine is { Spawned: true } ? null : "PhobosWalkIn_MachineGone".Translate().Resolve();

    /// <summary>The inside's map, laid out from its plan now if it is not open; null where it cannot be.</summary>
    public static Map? Open(CompPhobosWalkIn comp)
    {
        if (comp.Inside is { } open) return open;
        ThingWithComps machine = comp.parent;
        CabinPlan plan = comp.Props.Plan;
        if (!machine.Spawned || !plan.Valid) return null;
        List<ThingDef> points = comp.Props.workPoints;
        int next = 0;
        InsideGeneration.Plan = plan;
        InsideGeneration.Bare = false;
        // The layout asks for each cell's fitting in its own order, column by column: the work points' fixtures are given in that order.
        InsideGeneration.Fittings = cell => cell switch
        {
            CabinCell.WorkPoint => points.Count == 0 ? null : points[next++ % points.Count],
            CabinCell.WayOut => WalkInDefOf.PhobosWalkInWayOut,
            CabinCell.Stores => WalkInDefOf.PhobosWalkInRack,
            _ => null,
        };
        InsideGeneration.Fitted = (thing, _) =>
        {
            if (thing is Building_PhobosWalkInWayOut wayOut) wayOut.Machine = machine;
        };
        try
        {
            var size = new IntVec3(CabinLayoutRule.MapSide(plan.Width), 1, CabinLayoutRule.MapSide(plan.Length));
            Map map = PocketMapUtility.GeneratePocketMap(size, WalkInDefOf.PhobosWalkInMap, null, machine.Map);
            comp.Attach(map);
            HoldAir(comp, map);
            // What was stowed while it was shut is on its racks again (RL12, RL13).
            RoomBridges.Unstow(comp, map);
            if (Seen.Wants("walk-in.opened", machine)) Seen.Note("walk-in.opened", machine, $"{plan.Width} x {plan.Length}, {comp.Hands} hands");
            return map;
        }
        finally
        {
            InsideGeneration.Plan = null;
            InsideGeneration.Fittings = null;
            InsideGeneration.Fitted = null;
        }
    }

    /// <summary>
    /// The inside's look, every 250 ticks while it is open: nobody inside, it is removed and what was left in it set down beside the machine;
    /// else its air follows the room the machine stands in, a running machine is heard by everyone in it (WR16), and anyone of ours idle
    /// inside walks out by themselves, so nobody is forgotten in there once the work is done.
    /// </summary>
    public static void Look(CompPhobosWalkIn comp)
    {
        if (comp.Inside is not { } map)
        {
            comp.Attach(null);
            return;
        }
        ThingWithComps machine = comp.parent;
        if (!machine.Spawned) return;
        List<Pawn> inside = map.mapPawns.AllPawnsSpawned.ToList();
        if (inside.Count == 0)
        {
            Close(comp, map);
            return;
        }
        HoldAir(comp, map);
        // The player has taken the switch since the builders locked it out (A5): it is theirs now, and nobody switches it back on.
        if (comp.LockedOut && !WalkInRule.LockOutStands(comp.LockedOut, comp.PlayerWantsFlick)) comp.LockedOut = false;
        if (Running(comp) && comp.Loud is { } loud)
        {
            foreach (Pawn pawn in inside) loud.HeardInside(pawn);
        }
        if (WayOut(map) is not { } wayOut) return;
        foreach (Pawn pawn in inside)
        {
            if (pawn.Faction != Faction.OfPlayer || pawn.Drafted || pawn.Downed || pawn.InBed() || pawn.InMentalState) continue;
            JobDef? doing = pawn.CurJobDef;
            if (doing != null && doing != JobDefOf.Wait_Wander && doing != JobDefOf.GotoWander && doing != JobDefOf.Wait) continue;
            pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(WalkInDefOf.PhobosFramework_LeaveWalkIn, wayOut), JobTag.Misc);
            if (Seen.Wants("walk-in.left-idle", machine)) Seen.Note("walk-in.left-idle", machine, pawn.LabelShort);
        }
    }

    /// <summary>Whether the machine is running now: a generator while it gives power, any other while it is switched on and not stopped.</summary>
    public static bool Running(CompPhobosWalkIn comp) =>
        comp.Machine is { } machine && (machine.IsGenerator ? machine.Generating : machine.Running && !machine.Stopped);

    /// <summary>The inside's air is the air of the room the machine stands in (its rooms inside its own wall would drift there slowly).</summary>
    static void HoldAir(CompPhobosWalkIn comp, Map map)
    {
        float air = comp.parent.Spawned ? comp.parent.AmbientTemperature : map.mapTemperature.OutdoorTemp;
        foreach (Room room in map.regionGrid.AllRooms)
        {
            if (!room.UsesOutdoorTemperature) room.Temperature = air;
        }
    }

    /// <summary>The player's choice of who switches a machine off for its large repairs (card wi-inside-while-running).</summary>
    public static void SetLockOutChoice(CompPhobosWalkIn comp, bool buildersLockOut)
    {
        comp.BuildersLockOut = buildersLockOut;
    }

    /// <summary>
    /// Someone has come inside: where the player lets the builders do it, and a repair is ready, the first one in switches the machine off at
    /// its panel, and says so (WalkInRule.ShouldLockOut).
    /// </summary>
    public static void LockOutIfWanted(CompPhobosWalkIn comp)
    {
        if (!WalkInRule.ShouldLockOut(comp.SwitchedOn, comp.BuildersLockOut, comp.Service is { Inside: true, AllBrought: true })) return;
        comp.SetSwitch(false);
        comp.LockedOut = true;
        ThingWithComps machine = comp.parent;
        Messages.Message("PhobosWalkIn_LockedOut".Translate(machine.LabelShort.Named("MACHINE")), machine, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("walk-in.locked-out", machine)) Seen.Note("walk-in.locked-out", machine);
    }

    /// <summary>The last one is out: what the builders switched off they switch back on; what the player switched off stays off.</summary>
    static void SwitchBackOnIfLockedOut(CompPhobosWalkIn comp)
    {
        bool back = WalkInRule.ShouldSwitchBackOn(WalkInRule.LockOutStands(comp.LockedOut, comp.PlayerWantsFlick), comp.SwitchedOn);
        comp.LockedOut = false;
        if (!back) return;
        comp.SetSwitch(true);
        ThingWithComps machine = comp.parent;
        // Taken off its map with its team inside (A8): switched back on, as the last one out would, with no message about a machine not there.
        if (!machine.Spawned) return;
        Messages.Message("PhobosWalkIn_SwitchedBackOn".Translate(machine.LabelShort.Named("MACHINE")), machine, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("walk-in.switched-back-on", machine)) Seen.Note("walk-in.switched-back-on", machine);
    }

    /// <summary>
    /// A lock-out with nobody inside (A8): a save made before the fix, where the team was evacuated or its inside swept and the machine stayed
    /// switched off and marked locked out. Switched back on as the last one out would have; after that this never runs again.
    /// </summary>
    internal static void EndStaleLockOut(CompPhobosWalkIn comp)
    {
        if (comp.Inside != null) return;
        SwitchBackOnIfLockedOut(comp);
    }

    /// <summary>
    /// The last one is out: what lies on the inside's racks is stowed in the machine (Framework 0.733.0, RL12 and RL13), the rest left inside
    /// is set down beside the machine, and the inside removed.
    /// </summary>
    static void Close(CompPhobosWalkIn comp, Map map)
    {
        ThingWithComps machine = comp.parent;
        RoomBridges.Stow(comp, map);
        // What had nowhere to go beside it is kept in its stores, behind its hatch (A12).
        InsidePassage.SetDownLeftovers(map, machine.Map, machine.Position, thing => comp.Stowage is { } stores && stores.Things.TryAdd(thing, canMergeWithExistingStacks: false));
        InsidePassage.CloseMap(map);
        comp.Attach(null);
        SwitchBackOnIfLockedOut(comp);
        if (Seen.Wants("walk-in.closed", machine)) Seen.Note("walk-in.closed", machine);
    }

    /// <summary>
    /// The machine is gone from its map: everyone inside, and what they left there, is set down where it stood (or on the player's home, where
    /// that map is going too), and the inside removed. Nobody is lost with an inside.
    /// </summary>
    public static void Evacuate(CompPhobosWalkIn comp, Map? to, IntVec3 at)
    {
        if (comp.Inside is not { } map) return;
        EvacuateMap(map, comp.parent.LabelShort, to, at);
        comp.Attach(null);
        // What the builders switched off is switched back on (fault-read 16 Dec 2026, A8), so a hall moved with its team inside is not left off
        // and marked locked out for ever.
        SwitchBackOnIfLockedOut(comp);
    }

    static void EvacuateMap(Map map, string label, Map? to, IntVec3 at)
    {
        if (to is not { Disposed: false }) to = (map.Parent as PocketMapParent)?.sourceMap;
        if (to is not { Disposed: false }) to = Find.AnyPlayerHomeMap;
        if (to != null)
        {
            IntVec3 near = at.IsValid && at.InBounds(to) ? at : to.Center;
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
            {
                IntVec3 cell = CellFinder.StandableCellNear(near, to, 8f);
                if (!cell.IsValid) cell = CellFinder.RandomCell(to);
                pawn.DeSpawnOrDeselect();
                GenSpawn.Spawn(pawn, cell, to);
            }
            InsidePassage.SetDownLeftovers(map, to, near);
            Messages.Message("PhobosWalkIn_Evacuated".Translate(label.Named("MACHINE")), new TargetInfo(near, to), MessageTypeDefOf.NegativeEvent);
        }
        InsidePassage.CloseMap(map);
    }

    /// <summary>
    /// Every in-game hour: an inside whose machine is gone without being taken off its map in the ordinary way (its map closed under it, a
    /// mod removed it) is emptied onto its last map or the player's home, and removed.
    /// </summary>
    internal static void SweepOrphans()
    {
        foreach (PocketMapParent pocket in Find.World.pocketMaps.ToList())
        {
            if (pocket.Map is not { } map || map.generatorDef != WalkInDefOf.PhobosWalkInMap) continue;
            ThingWithComps? machine = WayOut(map)?.Machine;
            if (machine is { Spawned: true, Destroyed: false }) continue;
            EvacuateMap(map, machine?.LabelShort ?? "PhobosWalkIn_LostMachine".Translate().Resolve(), pocket.sourceMap, IntVec3.Invalid);
            if (Of(machine) is { } comp)
            {
                comp.Attach(null);
                SwitchBackOnIfLockedOut(comp); // A8, as in Evacuate
            }
        }
    }
}

/// <summary>Runs the insides' orphan sweep once an in-game hour. Saves nothing.</summary>
public sealed class WorldComponent_PhobosWalkInSweep : WorldComponent
{
    public WorldComponent_PhobosWalkInSweep(World world) : base(world) { }

    public override void WorldComponentTick()
    {
        base.WorldComponentTick();
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour != 0 || Find.World.pocketMaps.Count == 0) return;
        WalkIns.SweepOrphans();
    }
}

[DefOf]
public static class WalkInDefOf
{
    public static MapGeneratorDef PhobosWalkInMap = null!;
    public static ThingDef PhobosWalkInWayOut = null!;
    public static ThingDef PhobosWalkInRack = null!;
    public static JobDef PhobosFramework_EnterWalkIn = null!;
    public static JobDef PhobosFramework_LeaveWalkIn = null!;
    public static JobDef PhobosFramework_WalkInRepair = null!;

    static WalkInDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(WalkInDefOf));
}
