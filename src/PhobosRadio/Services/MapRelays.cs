using System.Collections.Generic;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Radio.Services;

/// <summary>
/// What carries a colonist's call home on one map, in the order it is tried (Radio 0.120.0; docs/development/radio-life-on-the-air.md, RN19).
/// The owner, 1 Dec 2026: relays as "a first-class function/class", then "second-class, third-class" as you go down. Kit first, people
/// last: a station or its repeater, then a vehicle's cross-band radio, and only when neither answers, another colonist who hears the caller.
/// </summary>
public enum RelayClass
{
    /// <summary>Nothing carries the call.</summary>
    None = 0,
    /// <summary>A station of the colony's, directly or through its repeater: served on a channel, or waiting for one.</summary>
    Station = 1,
    /// <summary>A vehicle's cross-band radio on the map (Radio 0.25.0), on to a station between tiles.</summary>
    Vehicle = 2,
    /// <summary>Another colonist who hears the caller set to set and is in touch by kit themselves (RN19): urgent traffic only.</summary>
    Person = 3,
}

/// <summary>A colonist's way home for a call: its class, the colonist relaying (for <see cref="RelayClass.Person"/>), and that hop's outcome and margin; by kit, the caller's own line's margin.</summary>
public readonly record struct MapWayHome(RelayClass Class, Pawn? Via = null, LinkOutcome Hop = LinkOutcome.Workable, double HopMarginDb = double.PositiveInfinity)
{
    public bool Found => Class != RelayClass.None;

    /// <summary>A faint hop to the relaying colonist, where detail may be lost.</summary>
    public bool Faint => Via != null && Hop == LinkOutcome.Marginal;
}

/// <summary>
/// The one place a colonist's way home on a map is decided, class by class (Radio 0.120.0). Between tiles the relays are <see cref="RelayNodes"/>
/// (masts, posts, convoys, aircraft, satellites), searched by one chain rule; this is the map's end of the same idea.
/// <para>A person relays (RN19) only for urgent traffic (a call for help, a sighting), only when no kit answers, and only one: a colonist who
/// relays must reach home by kit, never through another person. Directed nets work this way in practice: net control passes traffic on for
/// stations that cannot hear each other.</para>
/// <para>Cost (the record's, stated before building): by kit, two reads of what the net already holds. A person, only for an urgent call whose
/// caller no kit carries: one walk over the map's free colonists reading flags and positions, then at most the rules' few link sums
/// (<see cref="RadioRulesDef.personRelayLooked"/>), nearest first; a caller with nobody to relay looks again only after the rules' wait.</para>
/// </summary>
public static class MapRelays
{
    private static readonly List<(Pawn Pawn, int DistanceSquared)> nearest = new();

    /// <summary>How this colonist reaches home by kit alone: a station (served, or waiting for a channel), else a cross-band vehicle; None.</summary>
    public static RelayClass ByKit(Pawn pawn, RadioNet net)
    {
        if (net.ServedBy(pawn) != null || net.IsBusy(pawn)) return RelayClass.Station;
        return RadioAdvice.InTouch(pawn) ? RelayClass.Vehicle : RelayClass.None;
    }

    /// <summary>An urgent call's way home: by kit, in class order, else a person who hears the caller; None when nothing carries it.</summary>
    public static MapWayHome ForUrgent(Pawn caller, RadioNet net, RadioRulesDef rules)
    {
        RelayClass kit = ByKit(caller, net);
        return kit != RelayClass.None ? new MapWayHome(kit, HopMarginDb: SpareByKit(caller, kit, net)) : PersonFor(caller, net, rules);
    }

    /// <summary>What a colonist's own line home by kit has to spare (Radio 0.178.0): to the station, or through the vehicle, whose whole way it is.</summary>
    static double SpareByKit(Pawn caller, RelayClass kit, RadioNet net)
    {
        if (kit == RelayClass.Station) return net.TryGetBest(caller, out var link) && link != null ? link.MarginDb : double.PositiveInfinity;
        foreach (RemoteHome home in RemoteReach.Of(caller)) return home.Speech ? home.MarginDb : double.PositiveInfinity;
        return double.PositiveInfinity;
    }

    /// <summary>Whether this colonist could be asked for a person's relay at all: a hand-held of their own (the cheap test, before any search).</summary>
    public static bool CouldAsk(Pawn caller) => PawnHandhelds.First(caller) != null;

    /// <summary>
    /// The nearest colonist who hears this caller's hand-held and reaches home by kit, tried nearest first up to the rules' count; None when
    /// nobody does. A faint hop still carries the call, with the chance its detail is lost.
    /// </summary>
    public static MapWayHome PersonFor(Pawn caller, RadioNet net, RadioRulesDef rules)
    {
        if (!caller.Spawned || !CouldAsk(caller)) return default;
        Map map = caller.Map;
        int range = rules.personRelayCells * rules.personRelayCells;
        int keep = System.Math.Max(1, rules.personRelayLooked);
        nearest.Clear();
        foreach (Pawn other in map.mapPawns.FreeColonistsSpawned)
        {
            if (other == caller || !CanRelay(other)) continue;
            int d = (other.Position - caller.Position).LengthHorizontalSquared;
            if (d > range) continue;
            int at = nearest.Count;
            while (at > 0 && nearest[at - 1].DistanceSquared > d) at--;
            if (at >= keep) continue;
            nearest.Insert(at, (other, d));
            if (nearest.Count > keep) nearest.RemoveAt(nearest.Count - 1);
        }
        MapWayHome found = default;
        foreach (var (other, _) in nearest)
        {
            // Kit first, even for the relay: a colonist the net does not count (a slave, a guest) is never asked.
            if (ByKit(other, net) == RelayClass.None || PawnHandhelds.First(other) == null) continue;
            if (net.HandheldLink(caller, other) is not { } link || link.Outcome == LinkOutcome.NoContact) continue;
            found = new MapWayHome(RelayClass.Person, other, link.Outcome, link.MarginDb);
            break;
        }
        nearest.Clear();
        return found;
    }

    /// <summary>Able to take a call down and pass it on: up, awake, in their right mind, able to hear and talk.</summary>
    private static bool CanRelay(Pawn pawn) =>
        RadioUsers.Able(pawn);

    /// <summary>
    /// The relay stops a moment to take the call down (RN19's "who notices"): a short wait, where nothing ordered or urgent is put aside, and
    /// back to what they were doing after.
    /// </summary>
    public static void Pause(Pawn relay, int ticks)
    {
        if (ticks <= 0 || !relay.Spawned || relay.Drafted || !RadioAdvice.Interruptible(relay)) return;
        Job wait = JobMaker.MakeJob(JobDefOf.Wait);
        wait.expiryInterval = ticks;
        relay.jobs.StartJob(wait, JobCondition.InterruptForced, null, resumeCurJobAfterwards: true);
    }
}
