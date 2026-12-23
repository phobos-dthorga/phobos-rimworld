using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// A kind of mission (Framework 0.846.0; LC9 and LC9a in docs/development/launch-control.md): the class that holds one, and the worker that knows what a
/// launch point must hold for it. Another mod adds a kind with a Def of this type and a <see cref="MissionWorker"/> of its own. Promised from Framework 0.847.0.
/// </summary>
public class PhobosMissionKindDef : Def
{
    public Type missionClass = typeof(PhobosMission);
    public Type workerClass = typeof(MissionWorker);
    /// <summary>How long before its time the letter comes, in hours, where a mission names no other [authored].</summary>
    public float letterHours = 2f;

    [Unsaved] MissionWorker? worker;

    public MissionWorker Worker => DefWorkers.Made(ref worker, workerClass, typeof(MissionWorker), this, static (w, d) => w.def = d);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (!typeof(PhobosMission).IsAssignableFrom(missionClass)) yield return "its missionClass is no PhobosMission";
        if (DefWorkers.Problem<MissionWorker>(workerClass) is { } problem) yield return problem;
    }
}

[DefOf]
public static class PhobosMissionKindDefOf
{
    public static PhobosMissionKindDef PhobosMission_Orbit = null!;
    /// <summary>Striking a place (Framework 0.850.0, LC23).</summary>
    public static PhobosMissionKindDef PhobosMission_Strike = null!;
    static PhobosMissionKindDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PhobosMissionKindDefOf));
}

/// <summary>
/// Something the player planned to launch (Framework 0.846.0; LC8 and LC8a in docs/development/launch-control.md): what goes, from which home or hull, and
/// when. It names no pad: at its time any ready one there that holds the package serves. The player may keep it to one (<see cref="pinned"/>).
/// </summary>
public class PhobosMission : IExposable
{
    public PhobosMissionKindDef? kind;
    /// <summary>The item to launch.</summary>
    public ThingDef? item;
    /// <summary>The Def names of the parts fitted to it, which must be exactly those. <b>Null and empty differ</b> (LC10a): null is unknown, and any
    /// package of the item will do; empty is nothing fitted. Saved apart, so never fill a null in on load.</summary>
    public List<string>? fitted;
    /// <summary>The home it goes from; null for one from a hull.</summary>
    public MapParent? home;
    /// <summary>The hull it goes from, wherever she is at the time; null for one from a home.</summary>
    public Thing? hull;
    /// <summary>The one pad it is kept to, or null for any there: the point's owner, and which of its points.</summary>
    public Thing? pinned;
    public int pinnedSlot;
    /// <summary>Its time, in absolute ticks. It comes back each day until it launches.</summary>
    public long tick;
    /// <summary>Whether it launches by itself at its time; off, only its letter comes.</summary>
    public bool order;
    /// <summary>How long it may be held past its time before it waits for the next day, in hours (LC12).</summary>
    public int holdLimitHours = MissionRule.DefaultHoldHours;
    /// <summary>When its present hold began, in absolute ticks; -1: it is not held.</summary>
    public long heldSince = -1;
    /// <summary>Whether the letter before this time has come.</summary>
    public bool lettered;
    /// <summary>How long before its time the letter comes, in hours; below 0: its kind's.</summary>
    public float letterHours = -1f;
    /// <summary>The pad it asked haulers to load (LC11a), or null.</summary>
    public Thing? asked;
    public int askedSlot;
    /// <summary>What the pad it was kept to held when an older plan was carried over and let go of it (LC14a), and that pad's name; null: it never was.</summary>
    public ThingDef? unpinnedHeld;
    public string? unpinnedPad;

    /// <summary>The launch points that may serve it, lowest number first: the one it is kept to, or every one of its home or hull that takes its item.</summary>
    public List<IPhobosLaunchPoint> Points()
    {
        if (item == null || kind == null) return new List<IPhobosLaunchPoint>();
        IEnumerable<IPhobosLaunchPoint> there = hull != null ? LaunchPoints.Of(hull) : LaunchPoints.On(pinned?.MapHeld ?? home?.Map);
        if (pinned != null) there = there.Where(IsPinned);
        return there.Where(point => kind.Worker.Serves(this, point)).OrderBy(static point => point.PadNumber).ToList();
    }

    public bool IsPinned(IPhobosLaunchPoint point) => point.Owner == pinned && point.Slot == pinnedSlot;

    /// <summary>Where it goes from, in words: its home's name, or its hull's.</summary>
    public string Place => hull?.LabelShortCap ?? home?.LabelCap ?? "?";

    public virtual void ExposeData()
    {
        Scribe_Defs.Look(ref kind, "PhobosMission_Kind");
        Scribe_Defs.Look(ref item, "PhobosMission_Item");
        Scribe_Collections.Look(ref fitted, "PhobosMission_Fitted", LookMode.Value);
        Scribe_References.Look(ref home, "PhobosMission_Home");
        Scribe_References.Look(ref hull, "PhobosMission_Hull");
        Scribe_References.Look(ref pinned, "PhobosMission_Pinned");
        Scribe_Values.Look(ref pinnedSlot, "PhobosMission_PinnedSlot");
        Scribe_Values.Look(ref tick, "PhobosMission_Tick");
        Scribe_Values.Look(ref order, "PhobosMission_Order");
        Scribe_Values.Look(ref holdLimitHours, "PhobosMission_HoldLimit", MissionRule.DefaultHoldHours);
        Scribe_Values.Look(ref heldSince, "PhobosMission_HeldSince", -1L);
        Scribe_Values.Look(ref lettered, "PhobosMission_Lettered");
        Scribe_Values.Look(ref letterHours, "PhobosMission_LetterHours", -1f);
        Scribe_References.Look(ref asked, "PhobosMission_Asked");
        Scribe_Values.Look(ref askedSlot, "PhobosMission_AskedSlot");
        Scribe_Defs.Look(ref unpinnedHeld, "PhobosMission_UnpinnedHeld");
        Scribe_Values.Look(ref unpinnedPad, "PhobosMission_UnpinnedPad");
    }
}

/// <summary>A mission that puts something in orbit (LC9a): on a heading, or into a geostationary slot, in degrees.</summary>
public class PhobosOrbitMission : PhobosMission
{
    public float headingDegrees;
    /// <summary>For a geostationary item: how far east of the launch tile's longitude it stands.</summary>
    public float slotDegrees;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref headingDegrees, "PhobosMission_Heading");
        Scribe_Values.Look(ref slotDegrees, "PhobosMission_Slot");
    }
}

/// <summary>How a mission stands now.</summary>
public enum MissionPads
{
    /// <summary>A pad holds its package and could launch it now.</summary>
    Ready,
    /// <summary>A pad holds it, and something stops a launch now.</summary>
    Blocked,
    /// <summary>None holds it, and an empty one takes its kind, so haulers bring one when there is one in stock.</summary>
    Coming,
    /// <summary>None holds it, and none is waiting for it.</summary>
    Missing,
    /// <summary>There is no pad there that could launch it.</summary>
    None,
}

/// <summary>How a mission stands now, the pad that is about, and the same in a sentence.</summary>
public readonly record struct MissionStanding(MissionPads State, IPhobosLaunchPoint? Point, string Says);

/// <summary>
/// What a kind of mission asks of a launch point, and how it launches (LC9a and LC10a). The match is worked out, never rolled: the lowest-numbered point
/// there that holds the package and whose checks pass.
/// </summary>
public class MissionWorker
{
    public PhobosMissionKindDef def = null!;

    /// <summary>Whether a point could serve this mission at all: it takes such an item.</summary>
    public virtual bool Serves(PhobosMission mission, IPhobosLaunchPoint point) => mission.item != null && point.CanTake(mission.item);

    /// <summary>Whether a point holds the mission's package.</summary>
    public virtual PackageFit Fit(PhobosMission mission, IPhobosLaunchPoint point) => LaunchPoints.Fit(point, mission.item, mission.fitted);

    /// <summary>Why a point that holds the package cannot launch it now, or null: the point's own checks; a kind adds its own after them.</summary>
    public virtual string? Why(PhobosMission mission, IPhobosLaunchPoint point) => LaunchPoints.Why(point) ?? PatrolBoxes.Refusal(mission);

    /// <summary>Launches it from a point that holds the package and is ready; false when nothing went.</summary>
    public virtual bool Launch(PhobosMission mission, IPhobosLaunchPoint point) => point.LaunchFor(mission);

    /// <summary>Which goes first of missions planned for one time, the lowest first (Framework 0.852.0, LC29).</summary>
    public virtual int OrderAtOnce(PhobosMission mission) => 0;

    /// <summary>The least time a mission of this kind may be held, in hours, whatever limit it was given: 0 unless something must happen first (Framework 0.850.0).</summary>
    public virtual int LeastHoldHours => 0;

    /// <summary>How long a mission may be held, in hours: its own limit, never under its kind's least.</summary>
    public int HoldHours(PhobosMission mission) => Math.Max(mission.holdLimitHours, LeastHoldHours);

    /// <summary>
    /// How the mission stands at a look once its time has come (Framework 0.850.0): as <see cref="Look"/> says, unless a kind must do something before it
    /// may launch, such as calling for keys; it then says what it waits on, and the mission is held. <paramref name="withinLimit"/>: whether it may still
    /// be held after this look.
    /// </summary>
    public virtual MissionStanding AtTime(PhobosMission mission, bool withinLimit) => Look(mission);

    /// <summary>Whether a launch screen may plan such a mission step by step (Framework 0.873.0, LC84): it then offers this kind beside its own.</summary>
    public virtual bool OffersPlanning => false;

    /// <summary>Why none can be planned now, as a sentence, such as having no launcher for it; null when one can. Asked each frame its choice is drawn.</summary>
    public virtual string? WhyNoPlanning => null;

    /// <summary>A new mission of this kind for the player to plan, with its steps' answers, sentence and key (Framework 0.873.0, LC84).</summary>
    public virtual MissionPlanning? NewPlanning() => null;

    /// <summary>A planned mission in one line, for a list or a screen: what goes, from where and when, or that it waits (Framework 0.873.0, LC84).</summary>
    public virtual string Line(PhobosMission mission)
    {
        float hours = (mission.tick - Find.TickManager.TicksAbs) / (float)GenDate.TicksPerHour;
        NamedArgument kind = (mission.item?.LabelCap.Resolve() ?? "?").Named("KIND"), place = mission.Place.Named("PLACE");
        return (mission.heldSince >= 0 ? "PhobosMission_LineHeld".Translate(kind, place, Math.Max(0f, HoldHours(mission) + hours).ToString("0.#").Named("HOURS"))
            : "PhobosMission_Line".Translate(kind, place, Math.Max(0f, hours).ToString("0.#").Named("HOURS"))).Resolve();
    }

    /// <summary>Why a mission can never go any more, as a sentence, so it is dropped and said (Framework 0.850.0); null while it can.</summary>
    public virtual string? Ended(PhobosMission mission) => null;

    /// <summary>The letter before a mission's time (Framework 0.850.0).</summary>
    public virtual TaggedString LetterText(PhobosMission mission, float hours, MissionStanding standing) =>
        (mission.order ? "PhobosMission_LetterOrdered" : "PhobosMission_Letter").Translate(mission.item!.label.Named("KIND"), mission.Place.Named("PLACE"),
            hours.ToString("0.#").Named("HOURS"), standing.Says.Named("STANDING"), HoldHours(mission).Named("LIMIT"));

    /// <summary>The message as a hold begins (Framework 0.850.0).</summary>
    public virtual TaggedString HoldBeginsText(PhobosMission mission, MissionStanding standing) =>
        "PhobosMission_HoldBegins".Translate(mission.item!.label.Named("KIND"), mission.Place.Named("PLACE"), standing.Says.Named("WHY"), HoldHours(mission).Named("LIMIT"));

    /// <summary>How the mission stands now.</summary>
    public virtual MissionStanding Look(PhobosMission mission)
    {
        List<IPhobosLaunchPoint> points = mission.Points();
        NamedArgument place = mission.Place.Named("PLACE"), kind = (mission.item?.label ?? "?").Named("KIND");
        if (points.Count == 0)
            return new(MissionPads.None, null, (mission.pinned != null ? "PhobosMission_PinGone" : "PhobosMission_NoPads").Translate(place, kind).Resolve());
        var why = new string?[points.Count];
        var views = new List<PadView>(points.Count);
        for (int i = 0; i < points.Count; i++)
        {
            PackageFit fit = Fit(mission, points[i]);
            if (fit == PackageFit.Fits) why[i] = Why(mission, points[i]);
            views.Add(new PadView(points[i].PadNumber, fit, why[i] == null));
        }
        int at = MissionRule.Choose(views);
        if (at >= 0) return new(MissionPads.Ready, points[at], "PhobosMission_Ready".Translate(Pad(points[at]), kind).Resolve());
        at = MissionRule.Holding(views);
        if (at >= 0) return new(MissionPads.Blocked, points[at], "PhobosMission_Blocked".Translate(Pad(points[at]), kind, why[at]!.Named("WHY")).Resolve());
        for (int i = 0; i < points.Count; i++)
            if (views[i].Fit == PackageFit.Empty && points[i].ChosenLoad == mission.item)
                return new(MissionPads.Coming, points[i], "PhobosMission_Coming".Translate(Pad(points[i]), kind).Resolve());
        string says = (mission.hull != null ? "PhobosMission_NoneAboard" : mission.pinned != null ? "PhobosMission_PinEmpty" : "PhobosMission_NoneHolds")
            .Translate(place, kind, Pad(points[0])).Resolve();
        // Only a home's silos are loaded by haulers, and only for a mission that launches by itself.
        if (mission.hull == null && points.Any(static point => point.FreeToAsk))
        {
            if (!FrameworkMod.Settings.topUpMachines) says += " " + "PhobosMission_TopUpOff".Translate("PhobosFramework_SettingTopUpMachines".Translate().Named("SETTING")).Resolve();
            else if (!mission.order) says += " " + "PhobosMission_AskedWhenOrdered".Translate().Resolve();
        }
        else if (mission.hull == null) says += " " + "PhobosMission_NoneFree".Translate().Resolve();
        return new(MissionPads.Missing, null, says);
    }

    static NamedArgument Pad(IPhobosLaunchPoint point) => point.PadName.CapitalizeFirst().Named("PAD");
}

/// <summary>Putting something in orbit (LC9a): a point that takes such an item serves, and launches it on the mission's heading.</summary>
public class MissionWorker_Orbit : MissionWorker
{
    public override bool Serves(PhobosMission mission, IPhobosLaunchPoint point) => mission is PhobosOrbitMission && base.Serves(mission, point);
}

/// <summary>
/// The missions the player planned, kept with the save (Framework 0.846.0; LC8a to LC12a in docs/development/launch-control.md). A letter comes before
/// each one's time. At its time, with its order on, the lowest-numbered ready pad of its home or hull that holds its package launches it; with none
/// ready it is held, and goes when the hold clears, or past its limit waits for the same time the next day. Where no pad holds its package, it chooses
/// the load of an empty one, behind the setting that tops machines up.
/// <para>Cost: nothing with no mission. With some, every 250 ticks a compare for each; the pads of its home are read for one with its order on, a day
/// or less before its time, for what they hold; their checks only once its time has come, and only of pads that hold its package.</para>
/// </summary>
public sealed class WorldComponent_PhobosMissions : WorldComponent
{
    /// <summary>How often missions are looked at, in ticks.</summary>
    public const int LookTicks = 250;

    List<PhobosMission> missions = new();
    /// <summary>The pads other missions count on, found again at every look; not saved.</summary>
    readonly HashSet<(Thing Owner, int Slot)> spoken = new();

    public WorldComponent_PhobosMissions(World world) : base(world) { }

    static readonly KeptWorldPart<WorldComponent_PhobosMissions> kept = new();
    public static WorldComponent_PhobosMissions? Current => kept.Get();

    /// <summary>The missions planned, the soonest first.</summary>
    public IReadOnlyList<PhobosMission> Missions => missions;

    public T Add<T>(T mission) where T : PhobosMission
    {
        missions.Add(mission);
        Sort();
        return mission;
    }

    public void Remove(PhobosMission mission) => missions.Remove(mission);

    // A stable sort: missions planned together for one time keep the order they were planned in.
    void Sort() => missions = missions.OrderBy(static mission => mission.tick).ThenBy(static mission => mission.kind?.Worker.OrderAtOnce(mission) ?? 0).ToList();

    /// <summary>Those of a hull's salvo behind its first (Framework 0.852.0, LC29a), found again at each look: the first speaks for them all.</summary>
    readonly HashSet<PhobosMission> behind = new(); // not saved: worked out again at each look

    void FindSalvos()
    {
        behind.Clear();
        for (int i = 1; i < missions.Count; i++)
            if (missions[i] is PhobosStrikeMission { hull: not null } strike)
                for (int j = 0; j < i; j++)
                    if (missions[j] is PhobosStrikeMission first && first.hull == strike.hull && first.tick == strike.tick && first.target == strike.target && first.order == strike.order)
                    {
                        behind.Add(strike);
                        break;
                    }
    }

    /// <summary>The planned strike whose keys are to be turned at a panel now, or null (Framework 0.850.0, LC23b).</summary>
    public PhobosStrikeMission? StrikeWaitingAt(Thing panel)
    {
        for (int i = 0; i < missions.Count; i++)
            if (missions[i] is PhobosStrikeMission strike && strike.WaitsAt(panel)) return strike;
        return null;
    }

    /// <summary>A strike's keys were turned and its missile left: its plan is done.</summary>
    internal void Struck(PhobosStrikeMission strike, IPhobosLaunchPoint from)
    {
        missions.Remove(strike);
        if (Seen.Wants("framework.mission-launch", from.Owner, "strike"))
            Seen.Note("framework.mission-launch", from.Owner, strike.item!.label + " from " + from.PadName + " at " + strike.TargetName, "strike",
                new[] { new KeyValuePair<string, double>("keys", strike.Turned.Count) });
    }

    /// <summary>Keeps a mission to one pad; null lets any pad of its home or hull serve.</summary>
    public void Pin(PhobosMission mission, IPhobosLaunchPoint? point)
    {
        // Keys called for at another silo are turned back.
        (mission as PhobosStrikeMission)?.TurnBack();
        mission.pinned = point?.Owner;
        mission.pinnedSlot = point?.Slot ?? 0;
        mission.unpinnedHeld = null;
        mission.unpinnedPad = null;
    }

    /// <summary>The parts a pad's load must have for the mission that asked for it, or null: any of its kind will do, or no mission asked.</summary>
    public IReadOnlyCollection<string>? PartsAskedFor(Thing owner, ThingDef item)
    {
        for (int i = 0; i < missions.Count; i++)
            if (missions[i].asked == owner && missions[i].item == item && missions[i].fitted is { } parts) return parts;
        return null;
    }

    public override void WorldComponentTick()
    {
        if (missions.Count == 0 || Find.TickManager.TicksGame % LookTicks != 0) return;
        long now = Find.TickManager.TicksAbs;
        FindSalvos();
        foreach (PhobosMission mission in missions.ToList())
        {
            if (!StillStands(mission))
            {
                missions.Remove(mission);
                continue;
            }
            Warn(mission, now);
            Step(mission, now);
        }
        Sort();
        AskForLoads(now);
    }

    /// <summary>Whether a mission can still go: its item exists, and its home or hull does. One kept to a pad that was taken down goes to any pad there.</summary>
    static bool StillStands(PhobosMission mission)
    {
        if (mission.item == null || mission.kind == null) return false;
        if (mission.kind.Worker.Ended(mission) is { } ended)
        {
            Messages.Message(ended, At(mission, null), MessageTypeDefOf.NeutralEvent, false);
            return false;
        }
        if (mission.hull != null)
        {
            if (!mission.hull.Destroyed && mission.hull.Faction == Faction.OfPlayer) return true;
            Messages.Message("PhobosMission_HullGone".Translate(Kind(mission), mission.Place.Named("PLACE")), MessageTypeDefOf.NeutralEvent, false);
            return false;
        }
        // A pad that moved with its ground (a gravship's) takes its mission along.
        if (mission.pinned is { Spawned: true } pad && pad.Map.Parent != mission.home) mission.home = pad.Map.Parent;
        if (mission.pinned is { Destroyed: true })
        {
            mission.pinned = null;
            if (mission.home is { HasMap: true })
                Messages.Message("PhobosMission_PadTakenDown".Translate(Kind(mission), mission.Place.Named("PLACE")), At(mission, null), MessageTypeDefOf.NeutralEvent, false);
        }
        if (mission.home is { HasMap: true } || mission.pinned != null) return true;
        Messages.Message("PhobosMission_HomeGone".Translate(Kind(mission)), MessageTypeDefOf.NeutralEvent, false);
        return false;
    }

    void Warn(PhobosMission mission, long now)
    {
        float hours = mission.letterHours >= 0f ? mission.letterHours : mission.kind!.letterHours;
        if (mission.lettered || now >= mission.tick || now < mission.tick - (long)(hours * GenDate.TicksPerHour)) return;
        mission.lettered = true;
        if (behind.Contains(mission)) return;
        MissionStanding standing = mission.kind!.Worker.Look(mission);
        Find.LetterStack.ReceiveLetter("PhobosMission_LetterLabel".Translate(Kind(mission)),
            mission.kind.Worker.LetterText(mission, (mission.tick - now) / (float)GenDate.TicksPerHour, standing),
            LetterDefOf.NeutralEvent, At(mission, standing.Point));
        if (Seen.Wants("framework.mission-letter", standing.Point?.Owner)) Seen.Note("framework.mission-letter", standing.Point?.Owner, mission.item!.label);
    }

    void Step(PhobosMission mission, long now)
    {
        if (now < mission.tick) return;
        MissionWorker worker = mission.kind!.Worker;
        long limit = (long)worker.HoldHours(mission) * GenDate.TicksPerHour;
        MissionStanding standing = mission.order ? worker.AtTime(mission, now - mission.tick < limit) : default;
        bool ready = mission.order && standing.State == MissionPads.Ready;
        (MissionStep step, long time, long held) = MissionRule.Look(now, mission.tick, mission.order, ready, mission.heldSince, limit, GenDate.TicksPerDay);
        if (step == MissionStep.Launch)
        {
            // What the pad is called is read before the launch, which may change what it holds.
            string pad = standing.Point!.PadName;
            if (worker.Launch(mission, standing.Point))
            {
                missions.Remove(mission);
                // A strike from a hull is always held a moment for its keys, and says where it is bound by itself.
                if (mission.heldSince >= 0 && mission is not PhobosStrikeMission) Messages.Message("PhobosMission_HoldCleared".Translate(Kind(mission), pad.Named("PAD")), At(mission, standing.Point), MessageTypeDefOf.PositiveEvent, false);
                string how = mission.hull != null ? "hull" : mission.heldSince >= 0 ? "held" : "home";
                if (Seen.Wants("framework.mission-launch", standing.Point.Owner, how)) Seen.Note("framework.mission-launch", standing.Point.Owner, mission.item!.label + " from " + pad, how);
                return;
            }
            // Its checks passed and it still did not go: held like any other, so it is said and never lost.
            FrameworkMod.Logger.Info($"A planned launch of {mission.item!.defName} from {pad} did not go, though nothing held it.");
            standing = new MissionStanding(MissionPads.Blocked, standing.Point, "PhobosMission_DidNotGo".Translate(pad.CapitalizeFirst().Named("PAD")).Resolve());
            (step, time, held) = MissionRule.Look(now, mission.tick, mission.order, false, mission.heldSince, limit, GenDate.TicksPerDay);
        }
        if (time != mission.tick) mission.lettered = false;
        mission.tick = time;
        mission.heldSince = held;
        string? key = step switch
        {
            MissionStep.BeginHold => "PhobosMission_HoldBegins",
            MissionStep.GiveUp => limit > 0 ? "PhobosMission_GaveUp" : "PhobosMission_DidNotWait",
            MissionStep.HoldAnotherDay => "PhobosMission_StillHeld",
            _ => null,
        };
        if (key == null || behind.Contains(mission)) return;
        Messages.Message(step == MissionStep.BeginHold ? worker.HoldBeginsText(mission, standing)
                : key.Translate(Kind(mission), mission.Place.Named("PLACE"), standing.Says.Named("WHY"), worker.HoldHours(mission).Named("LIMIT")),
            At(mission, standing.Point), step == MissionStep.BeginHold ? MessageTypeDefOf.NeutralEvent : MessageTypeDefOf.NegativeEvent, false);
        if (Seen.Wants("framework.mission-hold", standing.Point?.Owner, step.ToString()))
            Seen.Note("framework.mission-hold", standing.Point?.Owner, mission.item!.label + ": " + standing.Says, step.ToString());
    }

    /// <summary>Asks haulers for the loads no pad holds (LC11a): the lowest-numbered empty pad that takes anything is told to take the mission's kind, and
    /// keeps it after the launch (the owner's card lc-s2-load-after). Two missions never count on one pad.</summary>
    void AskForLoads(long now)
    {
        if (!FrameworkMod.Settings.topUpMachines) return;
        spoken.Clear();
        foreach (PhobosMission mission in missions)
        {
            if (!mission.order || mission.tick - now > GenDate.TicksPerDay) continue;
            List<IPhobosLaunchPoint> points = mission.Points();
            var views = points.Select(point => new PadLoadView(point.PadNumber, mission.kind!.Worker.Fit(mission, point), point.ChosenLoad == mission.item, point.FreeToAsk,
                spoken.Contains((point.Owner, point.Slot)), point.Owner == mission.asked && point.Slot == mission.askedSlot)).ToList();
            (LoadStep step, int at) = MissionRule.Load(views);
            if (at < 0) continue;
            IPhobosLaunchPoint chosen = points[at];
            spoken.Add((chosen.Owner, chosen.Slot));
            if (step != LoadStep.Ask) continue;
            chosen.AskFor(mission.item!);
            mission.asked = chosen.Owner;
            mission.askedSlot = chosen.Slot;
            Messages.Message("PhobosMission_Asked".Translate(Kind(mission), chosen.PadName.CapitalizeFirst().Named("PAD")), At(mission, chosen), MessageTypeDefOf.NeutralEvent, false);
            if (Seen.Wants("framework.mission-load-asked", chosen.Owner)) Seen.Note("framework.mission-load-asked", chosen.Owner, mission.item!.label);
        }
    }

    static NamedArgument Kind(PhobosMission mission) => mission.item!.label.Named("KIND");

    /// <summary>Where a letter or message about a mission points: the pad, else its hull, else its home.</summary>
    static LookTargets At(PhobosMission mission, IPhobosLaunchPoint? point) =>
        point?.Owner is { } owner ? new LookTargets(owner) : mission.hull != null ? new LookTargets(mission.hull) : mission.home != null ? new LookTargets(mission.home) : LookTargets.Invalid;

#pragma warning disable CS0618 // An older save's planned launch is what this reads.
    /// <summary>
    /// Takes over a launch planned before missions were (LC14a): its item, parts, heading or slot, time and order, kept to its launcher, unless that holds
    /// something else (the owner's card lc-s2-carry-pin), when any pad of its home serves and its line says so. Null when its launcher stands nowhere.
    /// The caller drops its own once this returns.
    /// </summary>
    public PhobosOrbitMission? CarryOver(SpacePlannedLaunch old, float letterHours = -1f)
    {
        if (old.launcher is not { Spawned: true } launcher || old.item == null) return null;
        var mission = new PhobosOrbitMission
        {
            kind = PhobosMissionKindDefOf.PhobosMission_Orbit, item = old.item, fitted = old.fitted, home = launcher.Map.Parent, pinned = launcher, tick = old.tick, order = old.order,
            lettered = old.lettered, letterHours = letterHours, headingDegrees = old.headingDegrees, slotDegrees = old.slotDegrees,
        };
        IPhobosLaunchPoint? pad = LaunchPoints.On(launcher.Map).FirstOrDefault(point => point.Owner == launcher);
        bool unpinned = pad != null && LaunchPoints.Fit(pad, mission.item, mission.fitted) is PackageFit.OtherItem or PackageFit.OtherParts;
        if (unpinned)
        {
            mission.pinned = null;
            mission.unpinnedHeld = pad!.Held;
            mission.unpinnedPad = pad.PadName;
        }
        FrameworkMod.Logger.Info($"A launch of {mission.item.defName} planned before Framework 0.846.0 is now a mission from {mission.Place}, "
            + (unpinned ? $"no longer kept to {mission.unpinnedPad}, which holds {mission.unpinnedHeld?.defName}." : "kept to its launcher."));
        string how = unpinned ? "unpinned" : "pinned";
        if (Seen.Wants("framework.mission-carried", launcher, how)) Seen.Note("framework.mission-carried", launcher, mission.item.label, how);
        return Add(mission);
    }
#pragma warning restore CS0618

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref missions, "PhobosMissions", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        missions ??= new List<PhobosMission>();
        // A mission whose mod is gone has no item or kind any more.
        missions.RemoveAll(static mission => mission?.item == null || mission.kind == null);
    }
}
