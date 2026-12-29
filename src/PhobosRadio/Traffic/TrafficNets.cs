using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Traffic;

/// <summary>
/// Which band a message of another side's goes on, and when it really goes (Radio 0.608.0; docs/development/signals-intelligence-ledger.md, "Nets and bands"; the owner's card
/// si-net-band of 29 Dec 2026: "A day band and a night band"). Two ends close enough talk on VHF or UHF; farther ones on shortwave, on the net's day band or its night band,
/// whichever carries at that hour, and a message waits when neither does. Pilots keep to the air band. Every answer is our one link sum on a usual day
/// (<see cref="LinkBudgetService.UsualMarginDb"/>), so it comes out the same after a load, and nothing of it is saved.
/// <para>Cost: nothing on its own. A net's two bands are picked once a quadrum, when first asked for: at most three pairs of towns, on two days and six hours, on each shortwave band both
/// have. After that a message costs a look at each near band, and with none of those two looks at the sky for each hour it waits.</para>
/// </summary>
public static class TrafficNets
{
    /// <summary>A net's band by day and by night; null for none that ever carries.</summary>
    public readonly record struct Bands(BandDef? Day, BandDef? Night);

    static readonly Dictionary<(TrafficNet Net, int Quadrum), Bands> picked = new();

    internal static void Clear() => picked.Clear();

    /// <summary>The bands a kind's messages may use of those both ends have. A pilot's kind takes the bands with a guard frequency, every other kind the rest.</summary>
    static IEnumerable<BandDef> Shared(PhobosTrafficKindDef kind, RadioEndpoint from, RadioEndpoint to)
    {
        List<BandDef> notOrdinary = PhobosTrafficRulesDef.Current.notOrdinary;
        foreach (BandDef band in from.Bands)
        {
            if (band.Microwave || band.skyOnly || !from.SendsOn(band) || !to.Bands.Contains(band)) continue;
            if (!kind.alsoOn.Contains(band) && (band.guardMHz > 0f || notOrdinary.Contains(band))) continue;
            yield return band;
        }
    }

    /// <summary>
    /// The band a message goes on and the tick it really goes at, asked to go at <paramref name="tick"/>; null where nothing carries it within the hours it may wait. A pilot calls
    /// whoever listens, so a flight's message always goes.
    /// </summary>
    public static (int Tick, BandDef Band)? Carry(PhobosTrafficKindDef kind, RelayNode from, RelayNode? to, int tick)
    {
        if (kind.onAirBand)
            return from.End.Bands.FirstOrDefault(static band => band.guardMHz > 0f) is { } air ? (tick, air) : null;
        if (kind.broadcast) return ToAll(kind, from, tick);
        if (to == null) return null;
        RadioRulesDef rules = RadioRulesDef.Current;
        PhobosTrafficRulesDef figures = PhobosTrafficRulesDef.Current;
        // Between the ground and orbit: the ordinary sum, which knows the way through the sky.
        if (!WorldPlaces.SameLayer(from.Tile, to.Tile))
            return LinkBudgetService.EvaluateWorld(from, to, rules) is { } up && up.Budget.Forward.MarginDb >= 0.0 ? (tick, up.Band) : null;
        BandDef? near = null;
        double most = 0.0;
        bool shortwave = false;
        foreach (BandDef band in Shared(kind, from.End, to.End))
        {
            if (band.path == BandPath.Hf)
            {
                shortwave = true;
                continue;
            }
            double margin = LinkBudgetService.UsualMarginDb(from, to, band, rules, figures.leastMetres);
            if (margin < most) continue;
            (near, most) = (band, margin);
        }
        if (near != null) return (tick, near);
        if (!shortwave) return null;
        Bands net = OfNet(kind, FactionOf(from), FactionOf(to), from, to, tick);
        if (net.Day == null && net.Night == null) return null;
        for (int hour = 0; hour < figures.waitHours; hour++)
        {
            int at = tick + hour * GenDate.TicksPerHour;
            double day = MarginAt(from, to, net.Day, at), night = net.Night == net.Day ? double.NegativeInfinity : MarginAt(from, to, net.Night, at);
            if (Math.Max(day, night) < 0.0) continue;
            return (at, day >= night ? net.Day! : net.Night!);
        }
        return null;
    }

    /// <summary>
    /// What is said to whoever listens (Radio 0.610.0): on the sender's own nearby band, or by shortwave where that is the kind's way or all there is, by day on the side's day band and by
    /// night on its night band. It goes whether anybody hears it or not. Null for a sender with no band for it.
    /// </summary>
    static (int Tick, BandDef Band)? ToAll(PhobosTrafficKindDef kind, RelayNode from, int tick)
    {
        if (!kind.farBands && Shared(kind, from.End, from.End).Where(static band => band.path != BandPath.Hf).OrderBy(static band => band.lowMHz).FirstOrDefault() is { } near) return (tick, near);
        Faction? side = FactionOf(from);
        Bands net = OfNet(kind, side, side, from, from, tick);
        float hour = GenDate.HourFloat((long)tick + Find.TickManager.gameStartAbsTick, Find.WorldGrid.LongLatOf(from.Tile).x);
        return (hour is >= 6f and < 18f ? net.Day ?? net.Night : net.Night ?? net.Day) is { } band ? (tick, band) : null;
    }

    static double MarginAt(RelayNode from, RelayNode to, BandDef? band, int tick)
    {
        if (band == null) return double.NegativeInfinity;
        int ahead = tick - Find.TickManager.TicksGame;
        // Never nought: "now" takes in this minute's storms and flares, and an hour's answer must not depend on when it is asked for.
        return HfService.Ahead(ahead == 0 ? 1 : ahead, () => LinkBudgetService.UsualMarginDb(from, to, band, RadioRulesDef.Current, PhobosTrafficRulesDef.Current.leastMetres));
    }

    static Faction? FactionOf(RelayNode end) => end.Owner switch
    {
        WorldObject place => place.Faction,
        SkyFlight flight => flight.faction,
        Faction faction => faction,
        _ => null,
    };

    /// <summary>
    /// The day band and the night band of the net these two sides talk on, for the quadrum a tick falls in. Picked by how often each band both have carries between a few of the sides' own
    /// towns, the same ones each time it is worked out: a side's main station and towns spread through its list. With no such pair, between the two ends themselves.
    /// </summary>
    public static Bands OfNet(PhobosTrafficKindDef kind, Faction? first, Faction? second, RelayNode from, RelayNode to, int tick)
    {
        int quadrum = (int)(((long)tick + Find.TickManager.gameStartAbsTick) / GenDate.TicksPerQuadrum);
        TrafficNet net = TrafficRule.NetOf(first?.loadID ?? -1, second?.loadID ?? -1, kind.net);
        if (picked.TryGetValue((net, quadrum), out Bands held)) return held;
        PhobosTrafficRulesDef figures = PhobosTrafficRulesDef.Current;
        List<(RelayNode From, RelayNode To)> pairs = PairsOf(first, second, figures.samplePairs);
        if (pairs.Count == 0) pairs.Add((from, to));
        var bands = new List<BandDef>();
        foreach ((RelayNode a, RelayNode b) in pairs)
            foreach (BandDef band in Shared(kind, a.End, b.End))
                if (band.path == BandPath.Hf && !bands.Contains(band)) bands.Add(band);
        Bands made = new(Pick(bands, pairs, quadrum, figures.dayHours, figures.sampleDays), Pick(bands, pairs, quadrum, figures.nightHours, figures.sampleDays));
        // Last quadrum's picks are asked for again only by a look back over its last hours.
        if (picked.Count > 400) picked.Clear();
        return picked[(net, quadrum)] = made;
    }

    static BandDef? Pick(List<BandDef> bands, List<(RelayNode From, RelayNode To)> pairs, int quadrum, List<int> hours, List<int> days)
    {
        if (bands.Count == 0) return null;
        long begins = (long)quadrum * GenDate.TicksPerQuadrum - Find.TickManager.gameStartAbsTick;
        var margins = new List<IReadOnlyList<double>>(bands.Count);
        foreach (BandDef band in bands)
        {
            var looks = new List<double>(pairs.Count * hours.Count * days.Count);
            foreach ((RelayNode a, RelayNode b) in pairs)
            {
                // The hour by the sender's own clock.
                float zone = GenDate.TimeZoneAt(Find.WorldGrid.LongLatOf(a.Tile).x);
                foreach (int day in days)
                    foreach (int hour in hours)
                        looks.Add(MarginAt(a, b, band, (int)(begins + (long)day * GenDate.TicksPerDay + (long)((hour - zone) * GenDate.TicksPerHour))));
            }
            margins.Add(looks);
        }
        int at = TrafficRule.BestBand(margins);
        return at < 0 ? null : bands[at];
    }

    /// <summary>A few pairs of towns of two sides, or of one side with itself, that send on shortwave: the first side's first town with towns spread through the other's list.</summary>
    static List<(RelayNode, RelayNode)> PairsOf(Faction? first, Faction? second, int most)
    {
        var pairs = new List<(RelayNode, RelayNode)>();
        if (first == null || first.IsPlayer) return pairs;
        Faction other = second is { IsPlayer: false } ? second : first;
        // Either way round it is the same net, so the same pairs.
        if (other != first && other.loadID < first.loadID) (first, other) = (other, first);
        List<RelayNode> ours = WithHf(first), theirs = other == first ? ours : WithHf(other);
        if (ours.Count == 0) return pairs;
        RelayNode main = ours[0];
        List<RelayNode> others = theirs.Where(town => town.Tile != main.Tile && WorldPlaces.SameLayer(town.Tile, main.Tile)).ToList();
        for (int i = 0; i < Math.Min(most, others.Count); i++) pairs.Add((main, others[i * others.Count / Math.Min(most, others.Count)]));
        return pairs;
    }

    /// <summary>One hour to come: the band a net would be on, and what it would have to spare here on a usual day, in dB; minus infinity where it would not be heard.</summary>
    public readonly record struct HourAhead(BandDef? Band, double MarginDb);

    /// <summary>
    /// When a net can be heard from here over the next hours (Radio 0.610.0; docs/development/signals-intelligence-desk.md, SI18): of the towns it may be, on the band it takes at that hour, by
    /// the sums that carry every message, so the forecast and what is then heard come from one place. Storms, flares and jammers to come are nobody's to know. Null for a net with no towns: a
    /// pilot's, or one whose sides are gone.
    /// <para>Cost: two to six link sums an hour asked for; a window keeps the answer for the hour.</para>
    /// </summary>
    internal static List<HourAhead>? Forecast(TrafficNet net, IReadOnlyList<RelayNode> ours, int hours)
    {
        PhobosTrafficKindDef? kind = DefDatabase<PhobosTrafficKindDef>.AllDefsListForReading.Find(each => each.net == net.Word && !each.onAirBand);
        Faction? first = TrafficLedger.FactionOf(net.Faction), second = TrafficLedger.FactionOf(net.Other);
        if (kind == null || ours.Count == 0 || first == null || first.IsPlayer || second is { IsPlayer: true }) return null;
        PhobosTrafficRulesDef figures = PhobosTrafficRulesDef.Current;
        PlanetTile here = ours[0].Tile;
        double near = double.NegativeInfinity;
        BandDef? nearOn = null;
        if (!kind.farBands)
            foreach (Settlement town in Find.WorldObjects.Settlements.Where(town => !town.Destroyed && (town.Faction == first || town.Faction == second) && WorldPlaces.SameLayer(town.Tile, here))
                         .OrderBy(town => WorldPlaces.TilesApart(town.Tile, here)).Take(figures.samplePairs))
                if (SettlementRadios.EndOf(town) is { } end)
                    foreach (BandDef band in Shared(kind, end.End, end.End))
                        if (band.path != BandPath.Hf)
                            foreach (RelayNode one in ours)
                                if (one.End.Bands.Contains(band) && LinkBudgetService.UsualMarginDb(end, one, band, RadioRulesDef.Current, figures.leastMetres) is var margin && margin > near)
                                    (near, nearOn) = (margin, band);
        List<(RelayNode From, RelayNode To)> pairs = PairsOf(first, second, figures.samplePairs);
        if (pairs.Count == 0 && WithHf(first) is { Count: > 0 } alone) pairs.Add((alone[0], alone[0]));
        if (nearOn == null && pairs.Count == 0) return null;
        var ahead = new List<HourAhead>(hours);
        int now = Find.TickManager.TicksGame;
        for (int hour = 0; hour < hours; hour++)
        {
            int at = now + hour * GenDate.TicksPerHour;
            BandDef? on = near >= 0.0 ? nearOn : null;
            double best = near >= 0.0 ? near : double.NegativeInfinity;
            foreach ((RelayNode a, RelayNode b) in pairs)
            {
                Bands bands = OfNet(kind, first, second, a, b, at);
                BandDef? band = kind.broadcast ? ToAll(kind, a, at)?.Band : MarginAt(a, b, bands.Day, at) >= MarginAt(a, b, bands.Night, at) ? bands.Day : bands.Night;
                if (band == null) continue;
                foreach (RelayNode one in ours)
                    if (one.End.Bands.Contains(band) && WorldPlaces.SameLayer(a.Tile, one.Tile) && MarginAt(a, one, band, at) is var margin && margin > best) (on, best) = (band, margin);
            }
            ahead.Add(new HourAhead(best >= 0.0 ? on : null, best >= 0.0 ? best : double.NegativeInfinity));
        }
        return ahead;
    }

    static List<RelayNode> WithHf(Faction faction)
    {
        var found = new List<RelayNode>();
        foreach (Settlement town in Find.WorldObjects.Settlements.Where(town => town.Faction == faction && !town.Destroyed).OrderBy(static town => town.ID))
            if (SettlementRadios.EndOf(town) is { } end && end.End.Bands.Any(static band => band.path == BandPath.Hf)) found.Add(end);
        return found;
    }

    /// <summary>Where in a band this net sits, in MHz.</summary>
    public static double FrequencyMHz(TrafficNet net, BandDef band) =>
        TrafficRule.FrequencyMHz(net, band.lowMHz, band.highMHz, band.channelWidthHz > 0f ? band.channelWidthHz : 25000.0);
}
