using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// A launch point a planned strike may go from (Framework 0.850.0; LC23a in docs/development/launch-control.md): one with a panel where launch keys are
/// turned. A strike silo's bay gives it.
/// </summary>
public interface IPhobosStrikePoint : IPhobosLaunchPoint
{
    /// <summary>The planned strike whose keys are to be turned here now, or null.</summary>
    PhobosStrikeMission? WaitingFor { get; }

    /// <summary>Calls whoever is still needed to turn the keys for this strike, and says who is coming or why nobody is. Asked again at every look while
    /// the strike waits, so it must not call anybody twice. The point launches by itself once enough have turned theirs.</summary>
    string CallKeys(PhobosStrikeMission mission);
}

/// <summary>A strike point whose crew is aboard already (Framework 0.852.0; LC28b in docs/development/launch-control.md), such as a boat's tube: nobody walks
/// to a panel, and the mission launches from it itself once their keys are turned (<see cref="TwoKeys.TurnAboard"/>).</summary>
public interface IPhobosCrewedStrikePoint : IPhobosStrikePoint
{
    /// <summary>Everyone aboard who might turn a key, those to be asked first in front.</summary>
    IReadOnlyList<Pawn> KeyCrew { get; }
}

/// <summary>
/// A strike planned for a time (Framework 0.850.0; LC23 in docs/development/launch-control.md): a missile, and the place it is to come down on. It never
/// leaves by the clock alone (the owner's card lc-strike-missions): at its time people are called to turn their keys, and it goes as they do.
/// </summary>
public class PhobosStrikeMission : PhobosMission
{
    public PlanetTile target = PlanetTile.Invalid;
    /// <summary>What the target was called when it was planned.</summary>
    public string targetName = "";
    /// <summary>Whether the player agreed that this strike starts a war. A place that made peace after an enemy's strike was planned is not struck without it.</summary>
    public bool warAccepted;
    /// <summary>The panel its keys are being turned at; it counts only while its time has come (<see cref="WaitsAt"/>).</summary>
    public Thing? keysAt;
    List<Pawn> turned = new();
    /// <summary>The same by number (Framework 0.1065.0): somebody awake in a far body who turns a key and comes back has turned it still.</summary>
    List<int> turnedBy = new();
    /// <summary>The time the turned keys were turned for: a key turned on another day counts for nothing.</summary>
    long turnedFor = -1;

    /// <summary>What it is aimed at, as it is called now.</summary>
    public string TargetName => Find.WorldObjects.MapParentAt(target)?.LabelCap ?? targetName;

    /// <summary>Who has turned a key for it at its present time.</summary>
    public IReadOnlyList<Pawn> Turned
    {
        get
        {
            if (turnedFor != tick) Forget();
            return turned;
        }
    }

    /// <summary>Whether this person has turned one, in whatever body: two keys are two people.</summary>
    public bool HasTurned(Pawn pawn) => Turned.Count > 0 && turnedBy.Contains(Identity.Persons.Of(pawn));

    void Forget()
    {
        turned.Clear();
        turnedBy.Clear();
    }

    /// <summary>Whether its keys are to be turned at this panel now: called there, its time come, and still to launch by itself.</summary>
    public bool WaitsAt(Thing panel) => keysAt == panel && order && tick <= Find.TickManager.TicksAbs;

    internal void Turn(Pawn pawn)
    {
        if (HasTurned(pawn)) return;
        turnedFor = tick;
        turned.Add(pawn);
        turnedBy.Add(Identity.Persons.Of(pawn));
    }

    internal void TurnBack()
    {
        Forget();
        keysAt = null;
    }

    /// <summary>Keys called for at another silo are turned back.</summary>
    public override void PadChanging() => TurnBack();

    /// <summary>A hull's strikes at one place and one time leave as a salvo (LC29a).</summary>
    public override bool SameSalvoAs(PhobosMission earlier) =>
        hull != null && earlier is PhobosStrikeMission first && first.hull == hull && first.tick == tick && first.target == target && first.order == order;

    /// <summary>The planned strike whose keys are to be turned at a panel now, or null (Framework 0.850.0, LC23b; here since 0.958.0, where it was
    /// the missions component's StrikeWaitingAt).</summary>
    public static PhobosStrikeMission? WaitingAt(Thing panel)
    {
        if (WorldComponent_PhobosMissions.Current is not { } planned) return null;
        IReadOnlyList<PhobosMission> missions = planned.Missions;
        for (int i = 0; i < missions.Count; i++)
            if (missions[i] is PhobosStrikeMission strike && strike.WaitsAt(panel)) return strike;
        return null;
    }

    /// <summary>Its keys were turned and its missile left: its plan is done.</summary>
    internal void Struck(IPhobosLaunchPoint from)
    {
        WorldComponent_PhobosMissions.Current?.Remove(this);
        if (Seen.Wants("framework.mission-launch", from.Owner, "strike"))
            Seen.Note("framework.mission-launch", from.Owner, item!.label + " from " + from.PadName + " at " + TargetName, "strike",
                new[] { new KeyValuePair<string, double>("keys", Turned.Count) });
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref target, "PhobosMission_Target", PlanetTile.Invalid);
        Scribe_Values.Look(ref targetName, "PhobosMission_TargetName", "");
        Scribe_Values.Look(ref warAccepted, "PhobosMission_WarAccepted");
        Scribe_References.Look(ref keysAt, "PhobosMission_KeysAt");
        Scribe_Collections.Look(ref turned, "PhobosMission_KeysTurned", LookMode.Reference);
        if (Scribe.mode != LoadSaveMode.Saving || turnedBy.Count > 0) Scribe_Collections.Look(ref turnedBy, "PhobosMission_KeysTurnedBy", LookMode.Value);
        Scribe_Values.Look(ref turnedFor, "PhobosMission_KeysTurnedFor", -1L);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        turned ??= new List<Pawn>();
        turnedBy ??= new List<int>();
        if (turnedBy.Count != turned.Count || turned.Contains(null!))
        {
            turned.RemoveAll(static pawn => pawn == null);
            turnedBy = turned.ConvertAll(Identity.Persons.Of);
        }
        targetName ??= "";
    }
}

/// <summary>The kind of mission that strikes a place (Framework 0.850.0, LC23): the world part's, with the strike itself, since Framework 0.958.0.</summary>
[DefOf]
public static class PhobosStrikeKindDefOf
{
    public static PhobosMissionKindDef PhobosMission_Strike = null!;
    static PhobosStrikeKindDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PhobosStrikeKindDefOf));
}

/// <summary>
/// Striking a place at a planned time (Framework 0.850.0; LC23a and LC23b in docs/development/launch-control.md). A point serves it that takes such a load
/// and has a panel for the keys; beyond the point's own checks, the target must still be one <see cref="MissileOrders"/> allows, and a strike that would
/// start a war must have been agreed to. At its time the keys are called for, one where the two-keys setting is off, and the mission is held until they
/// are turned; the point then launches it.
/// </summary>
public class MissionWorker_Strike : MissionWorker
{
    /// <summary>Someone has to walk to the panel, so a strike always waits at least this long [authored].</summary>
    public override int LeastHoldHours => 2;

    /// <summary>A strike from a hull is always held a moment for its keys, and says where it is bound by itself.</summary>
    public override bool SaysHoldCleared => false;

    public override bool Serves(PhobosMission mission, IPhobosLaunchPoint point) => mission is PhobosStrikeMission && point is IPhobosStrikePoint && base.Serves(mission, point);

    public override string? Why(PhobosMission mission, IPhobosLaunchPoint point)
    {
        if (mission is not PhobosStrikeMission strike) return base.Why(mission, point);
        if (Itself(strike, point) is { } why) return why;
        // Keys being turned at one panel are not left for another that came ready since.
        foreach (IPhobosLaunchPoint other in LaunchPoints.On(point.Owner.MapHeld))
            if (other.Owner != point.Owner && other is IPhobosStrikePoint panel && panel.WaitingFor == strike && Fit(strike, other) == PackageFit.Fits && Itself(strike, other) == null)
                return "PhobosMission_KeysElsewhere".Translate(other.PadName.Named("PAD")).Resolve();
        return null;
    }

    /// <summary>Why this point alone could not strike the target now, or null; its own keys, being turned for this strike, do not stop it.</summary>
    static string? Itself(PhobosStrikeMission strike, IPhobosLaunchPoint point)
    {
        bool waitsHere = point is IPhobosStrikePoint panel && panel.WaitingFor == strike;
        foreach (LaunchCheck check in point.Checks())
            if (!check.Passed && !(waitsHere && check.Id == CompPhobosLaunchBay.KeysCheck)) return check.Why;
        if (PatrolBoxes.Refusal(strike) is { } away) return away;
        if (MissileOrders.Refusal(point.Tile, PhobosLaunchLoadExtension.Of(strike.item), strike.target) is { } refused) return refused;
        return !strike.warAccepted && MissileOrders.WouldStartWar(PhobosLaunchLoadExtension.Of(strike.item), strike.target) is { } faction ? "PhobosMission_WouldStartWar".Translate(faction.Name.Named("FACTION")).Resolve() : null;
    }

    public override MissionStanding Look(PhobosMission mission)
    {
        MissionStanding standing = base.Look(mission);
        return standing.State == MissionPads.Ready && mission is PhobosStrikeMission strike && standing.Point is IPhobosStrikePoint point && point.WaitingFor == strike
            ? new(MissionPads.Blocked, point, "PhobosMission_KeysWaited".Translate(point.PadName.CapitalizeFirst().Named("PAD"), strike.Turned.Count.Named("TURNED"), TwoKeys.NeededPlanned.Named("NEEDED")).Resolve())
            : standing;
    }

    public override MissionStanding AtTime(PhobosMission mission, bool withinLimit)
    {
        MissionStanding standing = base.Look(mission);
        if (standing.State != MissionPads.Ready || mission is not PhobosStrikeMission strike || standing.Point is not IPhobosStrikePoint point) return standing;
        // Never ready by the clock alone: it stays held until the keys are turned, and the point launches it then. From a hull her crew is at the panel, so
        // the mission itself launches once their keys are turned (LC28b).
        if (point is IPhobosCrewedStrikePoint crewed && withinLimit)
        {
            (bool turned, string says) = TwoKeys.TurnAboard(point.Owner, strike, crewed.KeyCrew);
            return turned ? standing : new(MissionPads.Blocked, point, says);
        }
        return new(MissionPads.Blocked, point, withinLimit ? point.CallKeys(strike) : "PhobosMission_KeysLate".Translate().Resolve());
    }

    /// <summary>Only the keys launch a strike: a silo's panel as the last is turned, and a hull's tube here, once her crew has turned theirs.</summary>
    public override bool Launch(PhobosMission mission, IPhobosLaunchPoint point) =>
        mission is PhobosStrikeMission strike && point is IPhobosCrewedStrikePoint && strike.WaitsAt(point.Owner) && strike.Turned.Count >= TwoKeys.NeededPlanned && point.LaunchFor(mission);

    /// <summary>Decoys leave ahead of the warheads (LC29), as they do in a boat's standing order.</summary>
    public override int OrderAtOnce(PhobosMission mission) => PhobosLaunchLoadExtension.Of(mission.item)?.warhead == WarheadKind.Decoy ? 0 : 1;

    public override string? Ended(PhobosMission mission)
    {
        if (mission is not PhobosStrikeMission strike) return null;
        MapParent? at = strike.target.Valid ? Find.WorldObjects.MapParentAt(strike.target) : null;
        NamedArgument target = strike.targetName.Named("TARGET");
        if (at == null) return "PhobosMission_TargetGone".Translate(target).Resolve();
        return at.Faction is { IsPlayer: false } ? null : "PhobosMission_TargetNotTheirs".Translate(target).Resolve();
    }

    public override TaggedString LetterText(PhobosMission mission, float hours, MissionStanding standing)
    {
        if (mission is not PhobosStrikeMission { order: true } strike) return base.LetterText(mission, hours, standing);
        return (strike.hull != null ? "PhobosMission_LetterStrikeAboard" : "PhobosMission_LetterStrike").Translate(strike.item!.label.Named("KIND"), strike.TargetName.Named("TARGET"), strike.Place.Named("PLACE"), hours.ToString("0.#").Named("HOURS"),
            TwoKeys.NeededPlanned.Named("KEYS"), HoldHours(strike).Named("LIMIT"), standing.Says.Named("STANDING"));
    }

    public override TaggedString HoldBeginsText(PhobosMission mission, MissionStanding standing) => mission is PhobosStrikeMission strike
        ? "PhobosMission_StrikeTime".Translate(strike.TargetName.Named("TARGET"), strike.Place.Named("PLACE"), standing.Says.Named("WHY"), HoldHours(strike).Named("LIMIT"))
        : base.HoldBeginsText(mission, standing);

    /// <summary>Plans a strike: a load of this kind from a home, at a place, at a time. Null when it may not be aimed there.</summary>
    public static PhobosStrikeMission? Plan(ThingDef load, MapParent home, IPhobosLaunchPoint? only, PlanetTile target, long tick, bool warAccepted) =>
        Plan(load, home, null, home.Tile, only, target, tick, warAccepted);

    /// <summary>The same from a hull's tubes (Framework 0.852.0, LC28b), worked from her patrol box where she has one, else from where she is now.</summary>
    public static PhobosStrikeMission? Plan(ThingDef load, Thing hull, IPhobosLaunchPoint? only, PlanetTile target, long tick, bool warAccepted) =>
        Plan(load, null, hull, PatrolBoxes.PlaceOf(hull), only, target, tick, warAccepted);

    static PhobosStrikeMission? Plan(ThingDef load, MapParent? home, Thing? hull, PlanetTile from, IPhobosLaunchPoint? only, PlanetTile target, long tick, bool warAccepted)
    {
        if (WorldComponent_PhobosMissions.Current is not { } missions || MissileOrders.Refusal(from, PhobosLaunchLoadExtension.Of(load), target) != null) return null;
        var mission = new PhobosStrikeMission
        {
            kind = PhobosStrikeKindDefOf.PhobosMission_Strike, item = load, home = home, hull = hull, target = target, warAccepted = warAccepted, tick = tick, order = true,
            targetName = Find.WorldObjects.MapParentAt(target)?.LabelCap ?? WorldPlaces.Describe(target),
        };
        missions.Add(mission);
        if (only != null) missions.Pin(mission, only);
        return mission;
    }
}
