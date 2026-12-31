using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Buildings;

/// <summary>
/// What a heavy part asks of the gang that rolls it (docs/development/machines-and-chemistry/heavy-lifts.md, HM240 and HM241). A part of yours takes the
/// parent PhobosHeavyPartBase, which has this. Its class is <see cref="PhobosHeavyPart"/>.
/// </summary>
public class CompProperties_PhobosHeavyPart : CompProperties
{
    /// <summary>The fewest who can shift it, the most who find room at it, and the ticks the fewest take over a cell.</summary>
    public int gang = HeavyPartRule.Gang, mostHands = HeavyPartRule.MostHands, ticksPerCell = HeavyPartRule.TicksPerCell;

    public CompProperties_PhobosHeavyPart() => compClass = typeof(CompPhobosHeavyPart);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (gang < 1 || mostHands < gang || ticksPerCell < 1) yield return "a heavy part needs a gang of 1 or more, mostHands no fewer than that, and ticksPerCell above 0";
        if (!HeavyParts.IsHeavy(parentDef)) yield return "a heavy part needs <thingClass>" + typeof(PhobosHeavyPart).FullName + "</thingClass>";
        if (parentDef.EverHaulable || parentDef.stackLimit != 1) yield return "a heavy part is hauled by nobody alone: neither alwaysHaulable nor designateHaulable, and a stackLimit of 1";
        if (!parentDef.thingCategories.NullOrEmpty()) yield return "a heavy part has no thingCategories, or it could be stored, and carried to a store by one person";
    }

    /// <summary>The game's card leaves out the weight of what nobody hauls, so this one says it, with the hands it takes.</summary>
    public override IEnumerable<StatDrawEntry> SpecialDisplayStats(StatRequest req)
    {
        foreach (StatDrawEntry entry in base.SpecialDisplayStats(req)) yield return entry;
        if (req.Def is not ThingDef def) yield break;
        yield return new StatDrawEntry(StatCategoryDefOf.Basics, "PhobosHeavy_CardLabel".Translate(),
            "PhobosHeavy_CardValue".Translate(HeavyParts.Kilograms(def).ToString("N0").Named("KILOGRAMS"), gang.Named("GANG")), "PhobosHeavy_CardDesc".Translate(gang.Named("GANG")), 2050);
    }
}

public class CompPhobosHeavyPart : ThingComp
{
}

/// <summary>Whether a Def is a heavy part, and what the rest of the mods ask about them.</summary>
public static class HeavyParts
{
    public static bool IsHeavy(ThingDef? def) => def?.thingClass != null && typeof(PhobosHeavyPart).IsAssignableFrom(def.thingClass);

    public static float Kilograms(ThingDef def) => def.GetStatValueAbstract(StatDefOf.Mass);
}

/// <summary>A crane that sets heavy parts (HM235, HM246): it joins <see cref="MapRegistry{T}"/> while it stands. A build it reaches needs no jacks.</summary>
public interface IPhobosHeavyCrane
{
    /// <summary>Whether it can work over this site now.</summary>
    bool Reaches(Thing site);
    /// <summary>Whether it could take this part from where it lies to there, once it works (Framework 0.1054.0): the order stands though no gang has a way.</summary>
    bool Spans(PhobosHeavyPart part, LocalTargetInfo goal) => false;
    /// <summary>Whether it takes this part where it is bound now, so that no gang is asked.</summary>
    bool Takes(PhobosHeavyPart part) => false;
    /// <summary>How many of these it has hanging for this build.</summary>
    int Bringing(ThingDef what, Thing site) => 0;
}

public static class HeavyCranes
{
    public static bool Reach(Thing site)
    {
        if (!site.Spawned) return false;
        IReadOnlyList<IPhobosHeavyCrane> cranes = MapRegistry<IPhobosHeavyCrane>.On(site.Map);
        for (int i = 0; i < cranes.Count; i++) if (cranes[i].Reaches(site)) return true;
        return false;
    }

    public static bool Span(PhobosHeavyPart part, LocalTargetInfo goal)
    {
        IReadOnlyList<IPhobosHeavyCrane> cranes = MapRegistry<IPhobosHeavyCrane>.On(part.Map);
        for (int i = 0; i < cranes.Count; i++) if (cranes[i].Spans(part, goal)) return true;
        return false;
    }

    public static bool Take(PhobosHeavyPart part)
    {
        IReadOnlyList<IPhobosHeavyCrane> cranes = MapRegistry<IPhobosHeavyCrane>.On(part.Map);
        for (int i = 0; i < cranes.Count; i++) if (cranes[i].Takes(part)) return true;
        return false;
    }

    public static int Bring(ThingDef what, Thing site)
    {
        IReadOnlyList<IPhobosHeavyCrane> cranes = MapRegistry<IPhobosHeavyCrane>.On(site.Map);
        int bringing = 0;
        for (int i = 0; i < cranes.Count; i++) bringing += cranes[i].Bringing(what, site);
        return bringing;
    }

    /// <summary>Whether this game has any crane to build, with the mods that are on: a build asks nothing heavy of a colony that could never have one (Framework 0.1054.0).</summary>
    public static bool InGame => inGame ??= DefDatabase<ThingDef>.AllDefsListForReading.Exists(static def =>
        def.BuildableByPlayer && def.comps.Exists(static comp => comp.compClass != null && typeof(IPhobosHeavyCrane).IsAssignableFrom(comp.compClass)));
    static bool? inGame;
}

/// <summary>What carries heavy parts away (HM242): the vehicle tie-in fills it, so the core names no vehicle.</summary>
public interface IPhobosHeavyCarriers
{
    /// <summary>Whether this is such a carrier at all.</summary>
    bool IsCarrier(Thing thing);
    /// <summary>Whether it takes the part now; when not, why.</summary>
    AcceptanceReport Takes(Thing carrier, Thing part);
    /// <summary>Puts it aboard. False where it could not.</summary>
    bool Load(Thing carrier, Thing part);
    /// <summary>The heavy parts it has aboard, while it stands still to be unloaded (Framework 0.1054.0).</summary>
    IEnumerable<PhobosHeavyPart> Aboard(Thing carrier) => Enumerable.Empty<PhobosHeavyPart>();
    /// <summary>One has just been lifted out of it, so what it weighs has changed (Framework 0.1054.0).</summary>
    void Unloaded(Thing carrier) { }
}

/// <summary>
/// How many people one pawn counts for at a heavy part. An ordinary one counts for one. Another mod's lifter (HM243) that is made for such loads counts
/// for a whole gang.
/// </summary>
public static class HeavyLifters
{
    public static IPhobosHeavyCarriers? Carriers;

    const string ExosuitFramework = "Aoba.Exosuit.Framework", ExosuitCore = "Exosuit.Exosuit_Core";

    /// <summary>Whether this one is a whole gang alone: somebody in a walker of the Exosuit Framework, whose frame is worn as clothing and carries what its
    /// own modules say it can. Read by name, and asked only while that mod is on.</summary>
    static bool AlwaysEnough(Pawn pawn)
    {
        if (!OptionalMods.IsActive(ExosuitFramework) || pawn.apparel is not { } worn || OptionalMods.TypeNamed(ExosuitCore) is not { } frame) return false;
        foreach (Apparel apparel in worn.WornApparel) if (frame.IsInstanceOfType(apparel)) return true;
        return false;
    }

    public static int Strength(Pawn pawn, int gang) => AlwaysEnough(pawn) ? gang : 1;

    /// <summary>Everybody on the map who could be asked now, counted by strength: awake, on their feet, not drafted, and given hauling to do.</summary>
    public static int Free(Map map, int gang)
    {
        int free = 0;
        foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
            if (CouldCome(pawn)) free += Strength(pawn, gang);
        return free;
    }

    static bool CouldCome(Pawn pawn) =>
        !pawn.Downed && !pawn.Drafted && !pawn.InMentalState && pawn.Awake() && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)
        && (pawn.RaceProps.IsMechanoid ? pawn.RaceProps.mechEnabledWorkTypes.Contains(WorkTypeDefOf.Hauling)
            : pawn.workSettings is { EverWork: true } work && work.WorkIsActive(WorkTypeDefOf.Hauling));
}

/// <summary>
/// A part too heavy for one pair of arms (HM240, HM241). It is an item, on no hauling list and in no store, so no hauler or hauling mod takes it. A gang
/// rolls it on timber: one job for all of them, at an order to a place or a carrier, or by themselves to a build in stages that waits for it. How far it is
/// between two cells is kept on it, so it stops where it is when they are called away.
/// <para>Cost: nothing while nobody moves it. The gang's work giver looks at the map's kept list, empty in most games. A route is found once for each order,
/// and again only where something was built across it.</para>
/// </summary>
public class PhobosHeavyPart : ThingWithComps
{
    /// <summary>How near the gang must stand, in cells, to count as being at it.</summary>
    const float AtItCells = 2.9f;
    /// <summary>How long one counts as being at it after their last push, and how often it looks for a build that wants it, ticks.</summary>
    const int StillHereTicks = 30, LookTicks = 250;

    IntVec3 to = IntVec3.Invalid;
    Thing? into;
    float share;
    bool stays;
    bool noGround; // no gang has a way there, only a crane

    [Unsaved] readonly Dictionary<Pawn, int> here = new();
    [Unsaved] readonly List<IntVec3> route = new();
    [Unsaved] int askAgainAt, lookAt, freeAt, free;

    [Unsaved] CompProperties_PhobosHeavyPart? figures;
    static readonly CompProperties_PhobosHeavyPart Fallback = new();
    public CompProperties_PhobosHeavyPart Figures => figures ??= def.GetCompProperties<CompProperties_PhobosHeavyPart>() ?? Fallback;

    /// <summary>The build or the carrier it is bound for, if it is bound for one.</summary>
    public Thing? Into => into;
    public bool Ordered => into != null || to.IsValid;
    /// <summary>What it is bound for: the build or carrier, or the cell.</summary>
    public LocalTargetInfo Goal => into != null ? into : to;
    /// <summary>Whether only a crane can take it where it is bound.</summary>
    public bool NoGround => noGround;

    // ---- Being on the map ----

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        MapRegistry<PhobosHeavyPart>.Add(map, this);
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<PhobosHeavyPart>.Remove(Map, this);
        base.DeSpawn(mode);
        Forget();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref to, "PhobosHeavy_To", IntVec3.Invalid);
        Scribe_References.Look(ref into, "PhobosHeavy_Into");
        Scribe_Values.Look(ref share, "PhobosHeavy_Share");
        Scribe_Values.Look(ref stays, "PhobosHeavy_Stays");
        Scribe_Values.Look(ref noGround, "PhobosHeavy_NoGround");
    }

    /// <summary>Between two cells it is drawn between them.</summary>
    public override Vector3 DrawPos
    {
        get
        {
            Vector3 at = base.DrawPos;
            if (!Spawned || share <= 0f || route.Count == 0) return at;
            return at + (route[0] - Position).ToVector3() * Mathf.Clamp01(share);
        }
    }

    // ---- Orders ----

    void Forget()
    {
        to = IntVec3.Invalid;
        into = null;
        route.Clear();
        share = 0f;
        noGround = false;
    }

    /// <summary>Orders it moved to a cell, or to a build that wants it, or onto a carrier. Says why when it cannot be.</summary>
    public AcceptanceReport Order(LocalTargetInfo target)
    {
        Thing? goal = target.Thing is { } thing && (Wants(thing, Map) || HeavyLifters.Carriers?.IsCarrier(thing) == true) ? thing : null;
        if (goal != null && !Wants(goal, Map))
        {
            AcceptanceReport takes = HeavyLifters.Carriers!.Takes(goal, this);
            if (!takes.Accepted) return takes;
        }
        else if (goal == null && !FreeCell(target.Cell, Map)) return "PhobosHeavy_NoRoomThere".Translate().Resolve();
        bool ground = FindRoute(goal ?? (LocalTargetInfo)target.Cell, out List<IntVec3> found);
        if (!ground && !HeavyCranes.Span(this, goal ?? (LocalTargetInfo)target.Cell)) return "PhobosHeavy_NoWay".Translate(LabelShort.Named("PART")).Resolve();
        Forget();
        stays = false;
        noGround = !ground;
        askAgainAt = 0;
        if (goal != null) into = goal;
        else to = target.Cell;
        route.AddRange(found);
        this.SetForbidden(false, warnOnFail: false);
        return true;
    }

    /// <summary>It stays where it is until it is ordered moved again.</summary>
    public void Stop()
    {
        Forget();
        stays = true;
    }

    /// <summary>Whether it could stand on this cell: clear ground, with nothing else lying there.</summary>
    public bool FreeCell(IntVec3 cell, Map map) => cell.InBounds(map) && !cell.Fogged(map) && cell.Standable(map)
        && !cell.GetThingList(map).Exists(one => one != this && (one.def.category == ThingCategory.Item || one is Building && one.def.passability != Traversability.Standable || one is Building_Door));

    /// <summary>Whether a build waits for one of these beyond those already on their way to it. It may be asked of one that hangs from a crane over that map.</summary>
    public bool Wants(Thing site, Map map)
    {
        int wanted = 0;
        IReadOnlyList<IBuildingWork> works = MapRegistry<IBuildingWork>.On(map);
        for (int i = 0; i < works.Count; i++)
        {
            if (works[i].Building != site || site.Faction != Faction.OfPlayer) continue;
            foreach ((ThingDef what, int count) in works[i].Missing()) if (what == def) wanted += count;
        }
        if (wanted == 0) return false;
        foreach (PhobosHeavyPart other in MapRegistry<PhobosHeavyPart>.On(map)) if (other != this && other.def == def && other.into == site) wanted--;
        if (Spawned) wanted -= HeavyCranes.Bring(def, site);
        return wanted > 0;
    }

    /// <summary>Whether there is anywhere to take it. With no order it looks now and then for a build that waits for it, as builders fetch their other goods.</summary>
    public bool Wanted()
    {
        if (into != null && (!into.Spawned || into.Map != Map || !(Wants(into, Map) || HeavyLifters.Carriers?.IsCarrier(into) == true))) Forget();
        if (Ordered) return true;
        int now = Find.TickManager.TicksGame;
        if (stays || now < lookAt || this.IsForbidden(Faction.OfPlayer)) return false;
        lookAt = now + LookTicks;
        Thing? site = null;
        foreach (IBuildingWork work in MapRegistry<IBuildingWork>.On(Map))
            if (work.WantsMaterials && Wants(work.Building, Map) && (site == null || work.Building.Position.DistanceToSquared(Position) < site.Position.DistanceToSquared(Position)))
                site = work.Building;
        return site != null && Order(site).Accepted;
    }

    // ---- The gang ----

    /// <summary>How many people's worth stand at it now.</summary>
    public int Here
    {
        get
        {
            int now = Find.TickManager.TicksGame, strength = 0;
            foreach (KeyValuePair<Pawn, int> one in here) if (now - one.Value <= StillHereTicks && one.Key.Spawned) strength += HeavyLifters.Strength(one.Key, Figures.gang);
            return strength;
        }
    }

    /// <summary>How many are free to come, looked at now and then.</summary>
    public int FreeHands
    {
        get
        {
            int now = Find.TickManager.TicksGame;
            if (now >= freeAt || freeAt > now + LookTicks)
            {
                freeAt = now + LookTicks;
                free = HeavyLifters.Free(Map, Figures.gang);
            }
            return free;
        }
    }

    /// <summary>Whether the gang waits before it is asked again, since too few came the last time.</summary>
    public bool Resting => Find.TickManager.TicksGame < askAgainAt;

    /// <summary>Those who came waited, and too few did: nobody is asked for a while.</summary>
    public void TooFewCame() => askAgainAt = Find.TickManager.TicksGame + HeavyPartRule.WaitTicks;

    public bool IsAt(Pawn pawn) => pawn.Position.InHorDistOf(Position, AtItCells);

    /// <summary>One of the gang puts their back into it. False while too few are here.</summary>
    public bool Push(Pawn pawn, int delta)
    {
        here[pawn] = Find.TickManager.TicksGame;
        int strength = Here;
        if (strength < Figures.gang) return false;
        // Each brings their own share of what the gang does together, so it comes out the same however many ticks each step takes.
        share += HeavyPartRule.Rolled(strength, Figures.gang, Figures.mostHands, Figures.ticksPerCell, delta) * HeavyLifters.Strength(pawn, Figures.gang) / strength;
        // A loaded game has no route yet: found here, so how far it is and where it slides to are right from the first push.
        if (route.Count == 0 && !AtGoal) Reroute();
        while (Spawned && Ordered && (share >= 1f || AtGoal)) Step();
        return true;
    }

    bool AtGoal => into != null ? into.OccupiedRect().ExpandedBy(1).Contains(Position) : Position == to;

    /// <summary>On by one cell along its route, or handed over where it was bound for.</summary>
    void Step()
    {
        if (AtGoal)
        {
            Arrive();
            return;
        }
        if ((route.Count == 0 || !route[0].Walkable(Map)) && !Reroute()) return;
        (route[0].GetEdifice(Map) as Building_Door)?.StartManualOpenBy(null);
        Position = route[0];
        route.RemoveAt(0);
        share = Mathf.Max(0f, share - 1f);
        if (AtGoal) Arrive();
    }

    /// <summary>Finds the way again; with none it stays where it is, and says so.</summary>
    bool Reroute()
    {
        route.Clear();
        if (FindRoute(into ?? (LocalTargetInfo)to, out List<IntVec3> found) && found.Count > 0)
        {
            route.AddRange(found);
            return true;
        }
        Messages.Message("PhobosHeavy_NoWay".Translate(LabelShort.Named("PART")), this, MessageTypeDefOf.RejectInput, historical: false);
        Stop();
        return false;
    }

    /// <summary>Notes for the test list how it ended: placed, set into a build, or aboard a carrier.</summary>
    static void NoteArrival(string how, Thing on, string part)
    {
        if (Seen.Wants("framework.heavy-part", on, how)) Seen.Note("framework.heavy-part", on, part, how);
    }

    void Arrive()
    {
        Thing? goal = into;
        Forget();
        here.Clear();
        HandOver(goal, Map);
    }

    /// <summary>
    /// It is where it was bound for, rolled there or set down by a crane: built into the build that waits for it, put aboard its carrier, or left standing where
    /// it is. A crane's load that neither takes is still the crane's: false.
    /// </summary>
    public bool HandOver(Thing? goal, Map map)
    {
        if (goal == null)
        {
            stays = true;
            NoteArrival("placed", this, LabelShort);
            Messages.Message("PhobosHeavy_Stands".Translate(LabelShort.Named("PART")), this, MessageTypeDefOf.TaskCompletion, historical: false);
            return true;
        }
        if (Wants(goal, map))
        {
            IBuildingWork work = MapRegistry<IBuildingWork>.On(map).First(one => one.Building == goal && one.Missing().Exists(line => line.what == def));
            NoteArrival("set", goal, LabelShort);
            Messages.Message("PhobosHeavy_Set".Translate(LabelShort.Named("PART"), goal.LabelShort.Named("BUILD")), goal, MessageTypeDefOf.TaskCompletion, historical: false);
            Destroy();
            work.Brought(def, 1);
            return true;
        }
        AcceptanceReport takes = HeavyLifters.Carriers?.Takes(goal, this) ?? false;
        string part = LabelShort;
        if (takes.Accepted && HeavyLifters.Carriers!.Load(goal, this))
        {
            NoteArrival("aboard", goal, part);
            Messages.Message("PhobosHeavy_Aboard".Translate(part.Named("PART"), goal.LabelShort.Named("CARRIER")), goal, MessageTypeDefOf.TaskCompletion, historical: false);
            return true;
        }
        stays = true;
        Messages.Message(takes.Reason.NullOrEmpty() ? "PhobosHeavy_NotTaken".Translate(part.Named("PART"), goal.LabelShort.Named("CARRIER")).Resolve() : takes.Reason,
            Spawned ? this : goal, MessageTypeDefOf.RejectInput, historical: false);
        return false;
    }

    /// <summary>The cells still to roll over, the next one first: the way people walk, through doors too.</summary>
    bool FindRoute(LocalTargetInfo goal, out List<IntVec3> cells)
    {
        cells = new List<IntVec3>();
        PathEndMode end = goal.HasThing ? PathEndMode.Touch : PathEndMode.OnCell;
        TraverseParms by = TraverseParms.For(TraverseMode.PassDoors);
        if (!Map.reachability.CanReach(Position, goal, end, by)) return false;
        using PawnPath path = Map.pathFinder.FindPathNow(Position, goal, by, null, end);
        if (!path.Found) return false;
        for (int i = path.NodesReversed.Count - 1; i >= 0; i--) if (path.NodesReversed[i] != Position) cells.Add(path.NodesReversed[i]);
        return true;
    }

    // ---- What the player sees ----

    public override string GetInspectString()
    {
        var text = new StringBuilder(base.GetInspectString());
        void Line(string line)
        {
            if (text.Length > 0) text.Append('\n');
            text.Append(line);
        }
        if (!Spawned) return text.ToString();
        NamedArgument gang = Figures.gang.Named("GANG");
        Line("PhobosHeavy_InspectWeight".Translate(HeavyParts.Kilograms(def).ToString("N0").Named("KILOGRAMS"), gang).Resolve());
        if (!Ordered) return text.ToString();
        string goal = into?.LabelShort ?? "PhobosHeavy_ThePlace".Translate().Resolve();
        int at = Here;
        if (at < Figures.gang && (noGround || HeavyCranes.Take(this)))
            Line((HeavyCranes.Take(this) ? "PhobosHeavy_InspectByCrane" : "PhobosHeavy_InspectNoCrane").Translate(goal.Named("GOAL")).Resolve());
        else if (at >= Figures.gang)
            Line("PhobosHeavy_InspectRolling".Translate(goal.Named("GOAL"), at.Named("HERE"),
                HeavyPartRule.Hours(route.Count, at, Figures.gang, Figures.mostHands, Figures.ticksPerCell, GenDate.TicksPerHour).ToString("0.#").Named("HOURS")).Resolve());
        else if (FreeHands < Figures.gang) Line("PhobosHeavy_InspectTooFew".Translate(goal.Named("GOAL"), gang, FreeHands.Named("FREE")).Resolve());
        else Line("PhobosHeavy_InspectWaits".Translate(goal.Named("GOAL"), at.Named("HERE"), gang).Resolve());
        return text.ToString();
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (!Spawned) yield break;
        yield return new Command_Target
        {
            defaultLabel = "PhobosHeavy_Move".Translate(),
            defaultDesc = (HeavyLifters.Carriers == null ? "PhobosHeavy_MoveDesc" : "PhobosHeavy_MoveDescCarrier").Translate(Figures.gang.Named("GANG")),
            icon = MoveIcon,
            targetingParams = new TargetingParameters { canTargetLocations = true, canTargetBuildings = true, canTargetPawns = true, canTargetItems = false, mapObjectTargetsMustBeAutoAttackable = false },
            action = target =>
            {
                AcceptanceReport report = Order(target);
                if (report.Accepted) Messages.Message((noGround || HeavyCranes.Take(this) ? "PhobosHeavy_OrderedCrane" : "PhobosHeavy_Ordered").Translate(LabelShort.Named("PART"), Figures.gang.Named("GANG")), this, MessageTypeDefOf.TaskCompletion, historical: false);
                else Messages.Message(report.Reason, this, MessageTypeDefOf.RejectInput, historical: false);
            },
        };
        // The partner of an order, shown only while there is one (rules/designs.md: a state it is not in).
        if (Ordered)
            yield return new Command_Action
            {
                defaultLabel = "PhobosHeavy_Stop".Translate(), defaultDesc = "PhobosHeavy_StopDesc".Translate(), icon = StopIcon, action = Stop,
            };
    }

    static Texture2D MoveIcon => ContentFinder<Texture2D>.Get("UI/Designators/Haul");
    static Texture2D StopIcon => ContentFinder<Texture2D>.Get("UI/Designators/Cancel");
}

/// <summary>Sends haulers to a heavy part that is to be moved, while enough are free to make a gang (HM241).</summary>
public class WorkGiver_PhobosHeavyPart : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);

    public override bool ShouldSkip(Pawn pawn, bool forced = false) => MapRegistry<PhobosHeavyPart>.On(pawn.Map).Count == 0;

    // A copy, since looking may find it something to do.
    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn) => MapRegistry<PhobosHeavyPart>.On(pawn.Map).Where(static part => part.Wanted()).ToList();

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false)
    {
        if (pawn.Faction != Faction.OfPlayer || thing is not PhobosHeavyPart part || part.IsForbidden(pawn) || !part.Wanted() || (part.Resting && !forced)) return null;
        int gang = part.Figures.gang;
        // What a crane takes no gang is asked for (Framework 0.1054.0), nor what only a crane could: it waits for the wind or the power.
        if (part.NoGround || (part.Here == 0 && HeavyCranes.Take(part)))
        {
            JobFailReason.Is("PhobosHeavy_ByCrane".Translate());
            return null;
        }
        if (part.FreeHands < gang)
        {
            JobFailReason.Is("PhobosHeavy_TooFew".Translate(gang.Named("GANG"), part.FreeHands.Named("FREE")));
            return null;
        }
        if (!pawn.CanReserveAndReach(part, PathEndMode.Touch, Danger.Some, part.Figures.mostHands, 0, null, forced)) return null;
        return JobMaker.MakeJob(HeavyPartsDefOf.PhobosFramework_RollHeavyPart, part);
    }
}

/// <summary>One of a gang at a heavy part: goes to it, waits for the rest, then keeps beside it as it rolls. Reserved with a stack count of nothing, as every
/// shared work of ours is.</summary>
public class JobDriver_PhobosHeavyPart : JobDriver
{
    int waited;

    PhobosHeavyPart? Part => TargetA.Thing as PhobosHeavyPart;

    public override bool TryMakePreToilReservations(bool errorOnFailed) =>
        Part is { } part && pawn.Reserve(TargetA, job, part.Figures.mostHands, 0, null, errorOnFailed);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref waited, "PhobosHeavy_Waited");
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnDespawnedNullOrForbidden(TargetIndex.A);
        yield return Toils_Goto.GotoThing(TargetIndex.A, PathEndMode.Touch);
        Toil roll = ToilMaker.MakeToil("PhobosHeavyRoll");
        roll.tickIntervalAction = delta =>
        {
            if (Part is not { } part || !part.Ordered)
            {
                EndJobWith(JobCondition.Succeeded);
                return;
            }
            if (!part.IsAt(pawn))
            {
                if (!pawn.pather.Moving) pawn.pather.StartPath(part, PathEndMode.Touch);
                return;
            }
            pawn.rotationTracker.FaceCell(part.Position);
            if (part.Push(pawn, delta)) waited = 0;
            else if ((waited += delta) > HeavyPartRule.WaitTicks)
            {
                part.TooFewCame();
                EndJobWith(JobCondition.Incompletable);
            }
        };
        roll.defaultCompleteMode = ToilCompleteMode.Never;
        roll.handlingFacing = true;
        roll.activeSkill = null;
        yield return roll;
    }
}

[DefOf]
public static class HeavyPartsDefOf
{
    public static JobDef PhobosFramework_RollHeavyPart = null!;

    static HeavyPartsDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(HeavyPartsDefOf));
}
