using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Identity;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;
using Verse.AI;
using Verse.AI.Group;

namespace Phobos.VehicleSystems;

// Launch day (Framework 0.1052.0; slice dl-s4, DL23 to DL29 of docs/development/boats-and-submarines/dock-looks.md): a hull built in a dry dock floats for the first time, and the
// player may ask everybody to come and see it. The flood is the dock's own and goes on whatever becomes of the gathering. The gathering is the game's own kind, one that people
// come to by themselves, at the dock's side.
// It moves no raid, times nothing and asks for nothing of the storyteller: what comes of it is a memory, a little goodwill and a line in the paper.

/// <summary>The figures of a launch day, on its GatheringDef. The memories and the goodwill are the owner's (cards of 1 Jan 2027), the rest the agent's [A].</summary>
public class PhobosLaunchDayExtension : DefModExtension
{
    /// <summary>What those who were there remember, and what those who built her do in its place.</summary>
    public ThoughtDef? saw, built;
    /// <summary>What each friendly faction with somebody there thinks better of the colony by, and why.</summary>
    public int goodwill = 3;
    public HistoryEventDef? sawEvent;
    /// <summary>The tale it leaves: for the colony's art, and its paper.</summary>
    public TaleDef? tale;
    /// <summary>The fewest who must be able to come, and how long they stay once she floats, in ticks.</summary>
    public int fewest = 2, ticksAfloat = 1250;
    /// <summary>With the dock not full after so long, the pumps held perhaps, they go back to work.</summary>
    public int mostTicks = 25000;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (fewest < 1 || ticksAfloat < 0 || mostTicks <= 0) yield return "fewest and mostTicks need to be above 0, and ticksAfloat not below it";
    }
}

[DefOf]
public static class LaunchDayDefOf
{
    public static GatheringDef PhobosVehicleSystems_LaunchDay = null!;

    static LaunchDayDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(LaunchDayDefOf));
}

/// <summary>The button on the gate, whether the day can be held now, and what comes of it as she floats.</summary>
public static class LaunchDay
{
    static GatheringDef Def => LaunchDayDefOf.PhobosVehicleSystems_LaunchDay;
    internal static PhobosLaunchDayExtension Figures => Def.GetModExtension<PhobosLaunchDayExtension>() ?? Fallback;
    static readonly PhobosLaunchDayExtension Fallback = new();

    /// <summary>The gathering held at this dock now, or null.</summary>
    static LordJob_PhobosLaunchDay? On(CompPhobosDryDock dock) =>
        dock.parent.Map.lordManager.lords.Select(static lord => lord.LordJob).OfType<LordJob_PhobosLaunchDay>().FirstOrDefault(job => job.Gate == dock.parent);

    /// <summary>The button beside "Open the gate", in view while a hull built here that has never floated lies in the dock (DL23); else null.</summary>
    public static Gizmo? Button(CompPhobosDryDock dock)
    {
        if (dock.Unlaunched is not { } hull) return null;
        Map map = dock.parent.Map;
        NamedArgument ship = hull.LabelShort.Named("VEHICLE");
        PhobosLaunchDayExtension f = Figures;
        var words = new StringBuilder("PhobosLaunchDay_ButtonDesc".Translate(ship).Resolve());
        words.Append("\n\n").Append("PhobosLaunchDay_Colonists".Translate(Able(map).Count().Named("COUNT")).Resolve());
        List<Faction> guests = Guests(map).Select(static lord => lord.faction).Distinct().ToList();
        words.Append('\n').Append(guests.Count == 0 ? "PhobosLaunchDay_NoGuests".Translate().Resolve()
            : "PhobosLaunchDay_Guests".Translate(guests.Select(static faction => faction.Name).ToCommaList(useAnd: true).Named("FACTIONS"), f.goodwill.Named("GOODWILL")).Resolve());
        var button = new Command_Action
        {
            defaultLabel = "PhobosLaunchDay_Button".Translate(ship),
            defaultDesc = words.ToString(),
            icon = DockIcons.Launch,
            action = () => Begin(dock, hull),
        };
        if (WhyNot(dock) is { } reason) button.Disable(reason);
        return button;
    }

    /// <summary>Why the day cannot be held now, in the player's words, or null: the flood's own reasons first.</summary>
    static string? WhyNot(CompPhobosDryDock dock)
    {
        Map map = dock.parent.Map;
        if (On(dock) != null) return "PhobosLaunchDay_UnderWay".Translate().Resolve();
        if (dock.Pumping == DockPumping.Flooding) return "PhobosDryDock_AlreadyFlooding".Translate().Resolve();
        if (dock.CanFlood() is var refusal && refusal != DockRefusal.None) return dock.Reason(refusal);
        if (map.dangerWatcher.DangerRating != StoryDanger.None) return "PhobosLaunchDay_Danger".Translate().Resolve();
        if (map.fireWatcher.LargeFireDangerPresent) return "PhobosLaunchDay_Fire".Translate().Resolve();
        if (GatheringsUtility.AnyLordJobPreventsNewGatherings(map)) return "PhobosLaunchDay_Other".Translate().Resolve();
        if (BadWeather(dock, dock.parent.Position) is { } weather) return weather;
        int able = Able(map).Count(), fewest = Figures.fewest;
        return able < fewest ? "PhobosLaunchDay_TooFew".Translate(fewest.Named("COUNT")).Resolve() : null;
    }

    /// <summary>What keeps people from standing at an open dock now, or null; under a roof nothing does.</summary>
    internal static string? BadWeather(CompPhobosDryDock dock, IntVec3 at)
    {
        Map map = dock.parent.Map;
        var why = new StringBuilder();
        return at.Roofed(map) || JoyUtility.EnjoyableOutsideNow(map, why) ? null : "PhobosLaunchDay_Weather".Translate(why.ToString().Named("WEATHER")).Resolve();
    }

    /// <summary>The colonists who could come now.</summary>
    static IEnumerable<Pawn> Able(Map map) =>
        map.mapPawns.FreeColonistsSpawned.Where(static pawn => GatheringsUtility.PawnCanStartOrContinueGathering(pawn) && GatheringsUtility.ShouldGuestKeepAttendingGathering(pawn));

    /// <summary>
    /// The friendly visitors on a map who could come: those who only stand about at a place of the colony's, as the game's visitors do. Traders stay with their goods, and
    /// guests that another mod leads go their own way; if they are at the dockside all the same, they count.
    /// </summary>
    internal static IEnumerable<Lord> Guests(Map map) => map.lordManager.lords.Where(static lord => lord.faction is { IsPlayer: false } faction && !faction.HostileTo(Faction.OfPlayer)
        && lord.CurLordToil?.GetType() == typeof(LordToil_DefendPoint) && lord.ownedPawns.Exists(static pawn => pawn.RaceProps.Humanlike && !pawn.Downed));

    static void Begin(CompPhobosDryDock dock, VehiclePawn hull)
    {
        if (WhyNot(dock) is { } reason)
        {
            Messages.Message(reason, dock.parent, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Map map = dock.parent.Map;
        IReadOnlyList<int> builders = HullYards.Of(hull)?.Builders ?? [];
        // One of her builders opens the day where one can, the best speaker of them; it changes nothing else.
        Pawn host = Able(map).OrderByDescending(pawn => builders.Contains(Persons.Of(pawn))).ThenByDescending(static pawn => pawn.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).First();
        if (SpotAt(dock.Basin, map, host) is not { } spot)
        {
            Messages.Message("PhobosLaunchDay_NoRoom".Translate(), dock.parent, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (dock.Pumping != DockPumping.Flooding) dock.Order(DockPumping.Flooding);
        if (dock.Pumping != DockPumping.Flooding) return;
        LordMaker.MakeNewLord(Faction.OfPlayer, new LordJob_PhobosLaunchDay(spot, host, Def, dock.parent, hull), map);
        Find.LetterStack.ReceiveLetter(Def.letterTitle.Formatted(hull.LabelShort.Named("VEHICLE")), Def.letterText.Formatted(host.Named("ORGANIZER"), hull.LabelShort.Named("VEHICLE")),
            LetterDefOf.PositiveEvent, new TargetInfo(spot, map));
        if (Seen.Wants("vehicles.launch-day.begun", hull)) Seen.Note("vehicles.launch-day.begun", hull);
    }

    /// <summary>Where they stand: beside the dock's walls, near the middle of its length, with the most room round it.</summary>
    static IntVec3? SpotAt(DockBasin basin, Map map, Pawn host)
    {
        const int nearest = 2, furthest = 5, room = 4;
        IntVec3? best = null;
        float most = 0f;
        for (int out_ = nearest; out_ <= furthest; out_++)
        {
            foreach (IntVec3 c in basin.basin.ExpandedBy(out_).EdgeCells)
            {
                int row = basin.Row(c);
                if (row < basin.length / 4 || row > basin.length * 3 / 4 || !Stands(c) || !host.CanReach(c, PathEndMode.OnCell, Danger.None)) continue;
                float open = 0f;
                foreach (IntVec3 near in CellRect.CenteredOn(c, room).ClipInsideMap(map)) if (Stands(near) && !basin.basin.Contains(near)) open++;
                open -= Mathf.Abs(row - basin.length / 2f) * 0.5f;
                if (open <= most) continue;
                most = open;
                best = c;
            }
        }
        return best;

        bool Stands(IntVec3 c) => c.InBounds(map) && c.Standable(map) && !c.GetTerrain(map).dangerous && !c.IsForbidden(host);
    }

    /// <summary>A dock is full: a hull in it that had never floated has now, with a launch day or without.</summary>
    internal static void Full(CompPhobosDryDock dock)
    {
        Map map = dock.parent.Map;
        CellRect basin = dock.Basin.basin;
        LordJob_PhobosLaunchDay? day = On(dock);
        foreach (VehiclePawn hull in map.mapPawns.AllPawnsSpawned.OfType<VehiclePawn>().Where(vehicle => basin.Contains(vehicle.Position)).ToList())
        {
            if (HullYards.Of(hull) is not { HasFloated: false } yard) continue;
            List<int> builders = yard.Builders.ToList();
            yard.Floats();
            if (day != null && day.Hull == hull) Floated(dock, hull, day, builders);
        }
    }

    /// <summary>She floats with everybody watching: the horn, what they remember of it, their guests' good opinion, and the tale.</summary>
    static void Floated(CompPhobosDryDock dock, VehiclePawn hull, LordJob_PhobosLaunchDay day, List<int> builders)
    {
        Map map = dock.parent.Map;
        PhobosLaunchDayExtension f = Figures;
        dock.SoundHorn();
        List<Pawn> there = map.mapPawns.AllPawnsSpawned.Where(pawn => pawn is not VehiclePawn && pawn.RaceProps.Humanlike && !pawn.Downed && !pawn.IsPrisoner
            && !pawn.HostileTo(Faction.OfPlayer) && GatheringsUtility.InGatheringArea(pawn.Position, day.Spot, map)).ToList();
        int saw = 0, built = 0;
        foreach (Pawn pawn in there.Where(static pawn => pawn.Faction == Faction.OfPlayer))
        {
            bool builder = builders.Contains(Persons.Of(pawn));
            if ((builder ? f.built ?? f.saw : f.saw) is not { } thought || pawn.needs?.mood?.thoughts?.memories is not { } memories) continue;
            memories.TryGainMemory(thought);
            if (builder) built++;
            else saw++;
        }
        List<Faction> guests = there.Select(static pawn => pawn.Faction).Where(static faction => faction is { IsPlayer: false }).Distinct().ToList();
        foreach (Faction faction in guests) faction.TryAffectGoodwillWith(Faction.OfPlayer, f.goodwill, canSendMessage: true, canSendHostilityLetter: false, f.sawEvent, hull);
        if (f.tale is { } tale && (there.Contains(day.Organizer) ? day.Organizer : there.FirstOrDefault(static pawn => pawn.IsColonist)) is { } teller) TaleRecorder.RecordTale(tale, teller);
        day.Afloat();
        NamedArgument ship = hull.LabelShort.Named("VEHICLE");
        Messages.Message((guests.Count == 0 ? "PhobosLaunchDay_Afloat".Translate(ship, (saw + built).Named("COUNT"))
            : "PhobosLaunchDay_AfloatGuests".Translate(ship, (saw + built).Named("COUNT"), guests.Select(static faction => faction.Name).ToCommaList(useAnd: true).Named("FACTIONS"))).Resolve(),
            hull, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("vehicles.launch-day.afloat", hull))
            Seen.Note("vehicles.launch-day.afloat", hull, null, guests.Count > 0 ? "guests" : "alone", new[]
            {
                new KeyValuePair<string, double>("saw", saw), new KeyValuePair<string, double>("built", built), new KeyValuePair<string, double>("factions", guests.Count),
            });
    }

    /// <summary>Before the mod is removed: any day being held ends, so no save holds a gathering of ours.</summary>
    internal static void EndAll()
    {
        foreach (Map map in Find.Maps)
            foreach (Lord lord in map.lordManager.lords.Where(static lord => lord.LordJob is LordJob_PhobosLaunchDay).ToList()) map.lordManager.RemoveLord(lord);
    }
}

/// <summary>
/// The gathering at the dock's side (DL24): colonists come to it as to a party, and it ends a while after she floats. A raid, a great fire, foul weather over an open dock, a
/// death there, or the flood stopped or held too long calls it off (DL28), and the water goes on without them.
/// </summary>
public sealed class LordJob_PhobosLaunchDay : LordJob_Joinable_Gathering
{
    Thing gate = null!;
    VehiclePawn hull = null!;
    int begun, afloatAt = -1;
    /// <summary>The visitors called over, and where each stood before.</summary>
    List<Lord> guests = new();
    List<IntVec3> guestsStood = new();

    public LordJob_PhobosLaunchDay()
    {
    }

    public LordJob_PhobosLaunchDay(IntVec3 spot, Pawn organizer, GatheringDef gatheringDef, Thing gate, VehiclePawn hull) : base(spot, organizer, gatheringDef)
    {
        this.gate = gate;
        this.hull = hull;
        begun = Find.TickManager.TicksGame;
        durationTicks = LaunchDay.Figures.mostTicks;
    }

    public Thing Gate => gate;
    public VehiclePawn Hull => hull;
    public override bool AllowStartNewGatherings => false;
    public override bool LostImportantReferenceDuringLoading => gate == null || hull == null;

    static int Now => Find.TickManager.TicksGame;
    CompPhobosDryDock? Dock => gate is { Spawned: true } ? gate.TryGetComp<CompPhobosDryDock>() : null;

    /// <summary>What is left of it, for whoever thinks of coming: nobody sets out for one that is nearly over.</summary>
    public override int TicksLeft
    {
        get
        {
            if (afloatAt >= 0) return Mathf.Max(0, afloatAt + LaunchDay.Figures.ticksAfloat - Now);
            if (Dock is not { } dock) return 0;
            DockFacts f = dock.Look();
            return Mathf.RoundToInt(DryDockRule.HoursLeft(f.BasinCells - f.FloodedCells, dock.FloodRate) * GenDate.TicksPerHour) + LaunchDay.Figures.ticksAfloat;
        }
    }

    /// <summary>She floats.</summary>
    internal void Afloat() => afloatAt = Now;

    public override string GetReport(Pawn pawn) => "PhobosLaunchDay_Report".Translate(hull.LabelShort.Named("VEHICLE")).Resolve();

    protected override LordToil CreateGatheringToil(IntVec3 spot, Pawn organizer, GatheringDef gatheringDef) => new LordToil_PhobosLaunchDay(spot, gatheringDef);

    protected override bool ShouldBeCalledOff() => afloatAt < 0 && (Dock is not { Pumping: DockPumping.Flooding } dock || !hull.Spawned || Now - begun > durationTicks
        || !GatheringsUtility.AcceptableGameConditionsToContinueGathering(Map) || Map.fireWatcher.LargeFireDangerPresent || LaunchDay.BadWeather(dock, spot) != null);

    public override StateGraph CreateGraph()
    {
        var graph = new StateGraph();
        LordToil day = CreateGatheringToil(spot, organizer, gatheringDef);
        graph.AddToil(day);
        var end = new LordToil_End();
        graph.AddToil(end);
        NamedArgument ship = (hull?.LabelShort ?? "").Named("VEHICLE");
        var off = new Transition(day, end);
        off.AddTrigger(new Trigger_TickCondition(ShouldBeCalledOff, 60));
        off.AddTrigger(new Trigger_PawnKilled());
        off.AddPreAction(new TransitionAction_Message(gatheringDef.calledOffMessage.Formatted(ship).Resolve(), MessageTypeDefOf.NegativeEvent, new TargetInfo(spot, Map)));
        graph.AddTransition(off);
        var over = new Transition(day, end);
        over.AddTrigger(new Trigger_TickCondition(() => afloatAt >= 0 && TicksLeft <= 0, 60));
        over.AddPreAction(new TransitionAction_Message(gatheringDef.finishedMessage.Formatted(ship).Resolve(), MessageTypeDefOf.SituationResolved, new TargetInfo(spot, Map)));
        graph.AddTransition(over);
        return graph;
    }

    /// <summary>Friendly visitors are called to the dockside too, those who come later as well (DL27).</summary>
    internal void CallGuests()
    {
        if (afloatAt >= 0) return;
        foreach (Lord lord in LaunchDay.Guests(Map))
        {
            if (guests.Contains(lord) || lord.CurLordToil is not LordToil_DefendPoint stand || lord.ownedPawns.Find(static pawn => pawn.Spawned && !pawn.Downed) is not { } one
                || !one.CanReach(spot, PathEndMode.OnCell, Danger.Some)) continue;
            guests.Add(lord);
            guestsStood.Add(stand.FlagLoc);
            Stand(lord, stand, spot);
        }
    }

    static void Stand(Lord lord, LordToil_DefendPoint stand, IntVec3 at)
    {
        stand.SetDefendPoint(at);
        lord.CurLordToil.UpdateAllDuties();
        foreach (Pawn pawn in lord.ownedPawns)
            if (pawn.CurJobDef == JobDefOf.Wait_Wander || pawn.CurJobDef == JobDefOf.GotoWander) pawn.jobs.EndCurrentJob(JobCondition.InterruptForced);
    }

    /// <summary>However it ends, the visitors go back to where they stood.</summary>
    public override void Cleanup()
    {
        base.Cleanup();
        for (int i = 0; i < guests.Count && i < guestsStood.Count; i++)
            if (guests[i] is { CurLordToil: LordToil_DefendPoint stand } lord && stand.FlagLoc == spot && lord.Map == Map) Stand(lord, stand, guestsStood[i]);
        guests.Clear();
        guestsStood.Clear();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref gate, "PhobosGate");
        Scribe_References.Look(ref hull, "PhobosHull");
        Scribe_Values.Look(ref begun, "PhobosBegun");
        Scribe_Values.Look(ref afloatAt, "PhobosAfloatAt", -1);
        Scribe_Collections.Look(ref guests, "PhobosGuests", LookMode.Reference);
        Scribe_Collections.Look(ref guestsStood, "PhobosGuestsStood", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        guests ??= new List<Lord>();
        guestsStood ??= new List<IntVec3>();
        gatheringDef ??= LaunchDayDefOf.PhobosVehicleSystems_LaunchDay;
    }
}

/// <summary>The gathering itself: the game's party at a place, which looks now and then for visitors to call over.</summary>
public sealed class LordToil_PhobosLaunchDay : LordToil_Party
{
    public LordToil_PhobosLaunchDay(IntVec3 spot, GatheringDef gatheringDef) : base(spot, gatheringDef)
    {
    }

    public override void LordToilTick()
    {
        base.LordToilTick();
        if (Find.TickManager.TicksGame % GenTicks.TickRareInterval == 0) (lord.LordJob as LordJob_PhobosLaunchDay)?.CallGuests();
    }
}
