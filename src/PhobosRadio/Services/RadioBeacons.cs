using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One beacon heard by a station's beacon monitor this hour: where, on which band, how far, and the weakest power step heard.</summary>
public sealed record BeaconHeard(Settlement Settlement, string Call, BandDef Band, double Km, double WeakestWatts, double MarginDb);

/// <summary>
/// The planet's beacon chain (Radio 0.112.0; docs/development/radio-hf-upgrades.md, "Beacons round the world", the owner's cards of 30 Nov
/// 2026: power steps, a chain round the world, marks on the world map and the logbook, heard through the beacon monitor only).
/// <para>The chain is <see cref="RadioRulesDef.beaconChainCount"/> towns of factions that keep a radio, spread round the planet's surface
/// (<see cref="BeaconRule.Spread"/>), chosen once and kept in the save; a town that is gone is replaced by the next farthest at the next
/// hour. Each sends as <c>PhobosRadio_Beacon</c> says: the real chain's five bands, 100 W, Morse, then its dashes stepping down to 0.1 W.
/// A station with the beacon monitor hears each beacon on each band through its own antennas, by the same link budget every call uses
/// (only the beacon-to-us direction), and the weakest step it hears is <see cref="BeaconRule.WeakestHeardWatts"/>.</para>
/// <para>Cost: once a game hour for each station with a monitor, and when its tab asks for an hour not yet worked: the chain's beacons times
/// their bands times the station's antennas (18 × 5 × a few), each a link over HF's tables with no walk over the ground. Nothing per tick;
/// the world map's marks read what is kept.</para>
/// </summary>
public static class RadioBeacons
{
    const string BeaconDefName = "PhobosRadio_Beacon";
    static List<int> chainIds = new();
    static List<int> logged = new();
    static int chainCheckedHour = -1;
    static readonly Dictionary<CompRadio, (int hour, List<BeaconHeard> heard)> heardBy = new();
    static readonly Dictionary<BandDef, RadioEndpoint> ends = new();

    public static void Clear()
    {
        chainIds = new List<int>();
        logged = new List<int>();
        chainCheckedHour = -1;
        heardBy.Clear();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref chainIds, "PhobosRadioBeaconChain", LookMode.Value);
        Scribe_Collections.Look(ref logged, "PhobosRadioBeaconsLogged", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            chainIds ??= new List<int>();
            logged ??= new List<int>();
            chainCheckedHour = -1;
            heardBy.Clear();
        }
    }

    static int Hour => Find.TickManager.TicksAbs / GenDate.TicksPerHour;

    /// <summary>The beacon's set (its Def), or null when no mod gives one.</summary>
    static ThingDef? BeaconDef => DefDatabase<ThingDef>.GetNamedSilentFail(BeaconDefName);

    /// <summary>The bands the chain sends on: the beacon Def's.</summary>
    public static IReadOnlyList<BandDef> Bands => BeaconDef?.GetCompProperties<CompProperties_Radio>()?.bands ?? (IReadOnlyList<BandDef>)new List<BandDef>();

    /// <summary>A beacon's end on one band, made once a band: the beacon Def's set, upright, on that band alone.</summary>
    static RadioEndpoint? EndOn(BandDef band)
    {
        if (ends.TryGetValue(band, out RadioEndpoint? held)) return held;
        if (BeaconDef is not { } def || SettlementRadios.EndFor(def) is not { } whole) return null;
        var radio = whole.Thing.TryGetComp<CompRadio>()!;
        return ends[band] = new RadioEndpoint(whole.Thing, IntVec3.Zero, radio, new[] { band }, whole.AntennaHeightMetres, whole.AntennaGainDbi,
            new List<FeedSegment>(), whole.AntennaLabel);
    }

    static bool CanBeBeacon(Settlement settlement) =>
        settlement.Faction is { IsPlayer: false, defeated: false } && WorldPlaces.OnSurface(settlement.Tile) && SettlementRadios.HasHf(settlement);

    /// <summary>The chain's towns now, choosing or refilling it at most once a game hour.</summary>
    public static IReadOnlyList<Settlement> Chain()
    {
        var byId = new Dictionary<int, Settlement>();
        foreach (Settlement settlement in Find.WorldObjects.Settlements) if (CanBeBeacon(settlement)) byId[settlement.ID] = settlement;
        int want = RadioRulesDef.Current.beaconChainCount;
        if (Hour != chainCheckedHour && (chainIds.Count < want || chainIds.Any(id => !byId.ContainsKey(id))))
        {
            chainCheckedHour = Hour;
            Choose(byId, want);
        }
        var chain = new List<Settlement>();
        foreach (int id in chainIds) if (byId.TryGetValue(id, out Settlement? settlement)) chain.Add(settlement);
        return chain;
    }

    static void Choose(Dictionary<int, Settlement> byId, int want)
    {
        var candidates = byId.Values.OrderBy(s => s.ID).ToList();
        if (candidates.Count == 0) return;
        var points = new List<(double, double, double)>(candidates.Count);
        foreach (Settlement settlement in candidates)
        {
            Vector3 p = Find.WorldGrid.GetTileCenter(settlement.Tile).normalized;
            points.Add((p.x, p.y, p.z));
        }
        var kept = new List<int>();
        for (int i = 0; i < candidates.Count; i++) if (chainIds.Contains(candidates[i].ID)) kept.Add(i);
        // The first beacon, for a new chain: the town the world's seed picks, so a world keeps its chain from load to load.
        int seed = Find.World.info.Seed;
        int first = 0;
        for (int i = 1; i < candidates.Count; i++)
            if (Gen.HashCombineInt(seed, candidates[i].ID) < Gen.HashCombineInt(seed, candidates[first].ID)) first = i;
        int before = chainIds.Count;
        chainIds = BeaconRule.Spread(points, kept, want, first).Select(i => candidates[i].ID).ToList();
        if (chainIds.Count != before && Seen.Wants("radio.beacon-chain", null)) Seen.Note("radio.beacon-chain", null, chainIds.Count + " beacons");
    }

    /// <summary>
    /// What a station's beacon monitor hears this hour, nearest first within each band in the chain's band order; worked out once a game
    /// hour. Empty without the monitor, power, an HF station on the planet's surface, or a beacon Def.
    /// </summary>
    public static IReadOnlyList<BeaconHeard> Heard(CompRadio station)
    {
        if (heardBy.TryGetValue(station, out var held) && held.hour == Hour) return held.heard;
        if (heardBy.Count > 16) heardBy.Clear();
        var heard = Work(station);
        heardBy[station] = (Hour, heard);
        return heard;
    }

    static List<BeaconHeard> Work(CompRadio station)
    {
        var heard = new List<BeaconHeard>();
        if (station.parent.Map is not { } map || !WorldPlaces.OnSurface(map.Tile) || !RadioFlare.Works(station.parent)
            || RadioUpgrades.Figure(station.parent, RadioDigital.BeaconMonitor, 0f) < 1f) return heard;
        var rules = RadioRulesDef.Current;
        ModeDef? mode = BeaconDef?.GetCompProperties<CompProperties_Radio>()?.mode;
        List<RadioEndpoint> ours = RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell).ToList();
        if (ours.Count == 0) return heard;
        double site = RelayNode.SiteOf(map.Tile);
        IReadOnlyList<Settlement> chain = Chain();
        foreach (BandDef band in Bands)
        {
            if (EndOn(band) is not { } beacon) continue;
            var onBand = new List<BeaconHeard>();
            foreach (Settlement town in chain)
            {
                if (town.Tile == map.Tile) continue;
                double best = double.NegativeInfinity;
                foreach (RadioEndpoint end in ours)
                {
                    if (!end.Bands.Contains(band)) continue;
                    LinkEvaluation? link = LinkBudgetService.EvaluateHfWorld(end, map.Tile, site, beacon, town.Tile, RelayNode.SiteOf(town.Tile), rules, mode);
                    // The beacon's signal to us: the link's direction from its far end (B) to us (A).
                    if (link != null && link.Budget.Reverse.MarginDb > best) best = link.Budget.Reverse.MarginDb;
                }
                if (BeaconRule.WeakestHeardWatts(best, rules.marginalDb) is not { } watts) continue;
                double km = SpacePath.Apart(map.Tile, town.Tile) * rules.hfMetresPerWorldTile / 1000.0;
                onBand.Add(new BeaconHeard(town, QslCalls.Of(town) + "/B", band, km, watts, best));
            }
            onBand.Sort((a, b) => a.Km.CompareTo(b.Km));
            heard.AddRange(onBand);
        }
        if (Seen.On) NoteHours(heard, station.parent);
        if (heard.Count > 0 && Seen.Wants("radio.beacon-steps", station.parent))
            Seen.Note("radio.beacon-steps", station.parent, heard.Count + " beacons heard, weakest step " + heard.Min(h => h.WeakestWatts).ToString("0.#") + " W",
                null, new[] { new KeyValuePair<string, double>("weakestWatts", heard.Min(h => h.WeakestWatts)) });
        return heard;
    }

    /// <summary>The first step each beacon was heard at by a station this session, and the hour, for test row 897. Filled only while notes are taken.</summary>
    static readonly Dictionary<(int Station, string Call, BandDef Band), (int Hour, double Watts)> firstSteps = new();

    static void NoteHours(List<BeaconHeard> heard, Thing station)
    {
        if (!Seen.Wants("radio.beacon-hours", station)) return;
        int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
        foreach (BeaconHeard each in heard)
        {
            var key = (station.thingIDNumber, each.Call, each.Band);
            if (!firstSteps.TryGetValue(key, out (int Hour, double Watts) first)) firstSteps[key] = (hour, each.WeakestWatts);
            else if (hour != first.Hour && System.Math.Abs(each.WeakestWatts - first.Watts) > 0.001 && Seen.On)
            {
                Seen.Note("radio.beacon-hours", station, each.Call + " on " + each.Band.label, null, new[] { new KeyValuePair<string, double>("firstWatts", first.Watts),
                    new KeyValuePair<string, double>("laterWatts", each.WeakestWatts), new KeyValuePair<string, double>("hoursApart", hour - first.Hour) });
                firstSteps.Clear();
                return;
            }
        }
    }

    /// <summary>What every beacon monitor on a map hears this hour, for the world map's marks: each beacon once, at its best band.</summary>
    public static IEnumerable<BeaconHeard> HeardOn(Map map)
    {
        var best = new Dictionary<Settlement, BeaconHeard>();
        foreach (CompRadio station in RadioNet.For(map).Stations)
        {
            if (RadioUpgrades.Figure(station.parent, RadioDigital.BeaconMonitor, 0f) < 1f) continue;
            foreach (BeaconHeard h in Heard(station))
                if (!best.TryGetValue(h.Settlement, out BeaconHeard? held) || h.MarginDb > held.MarginDb) best[h.Settlement] = h;
        }
        return best.Values;
    }

    /// <summary>Once a game hour: each home's monitors listen, and a beacon heard for the first time goes in the logbook once.</summary>
    public static void Hourly()
    {
        if (Find.Maps == null) return;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map) || !WorldPlaces.OnSurface(map.Tile)) continue;
            foreach (CompRadio station in RadioNet.For(map).Stations)
            {
                if (RadioUpgrades.Figure(station.parent, RadioDigital.BeaconMonitor, 0f) < 1f) continue;
                IReadOnlyList<BeaconHeard> heard = Heard(station);
                // Radio 0.215.0 (docs/development/history-views.md, HV4): each band's best, or that it was silent, while somebody's monitor listened.
                if (RadioFlare.Works(station.parent))
                    foreach (BandDef band in Bands)
                        SignalBook.Note(SignalBook.Band(map, band), heard.Any(h => h.Band == band) ? heard.Where(h => h.Band == band).Max(h => h.MarginDb) : null);
                foreach (BeaconHeard h in heard)
                {
                    if (logged.Contains(h.Settlement.ID)) continue;
                    logged.Add(h.Settlement.ID);
                    TownRadios.Heard(h.Settlement, h.Band);
                    RadioLog.Add(RadioLogKind.Watch, "PhobosRadioBeacon_Logged".Translate(h.Call.Named("CALL"), h.Settlement.LabelCap.Named("PLACE"),
                            h.Km.ToString("N0").Named("KM"), h.Band.label.Named("BAND"), Watts(h.WeakestWatts).Named("WATTS")).Resolve(),
                        new RadioLogContact(h.Call, h.Band, BeaconDef?.GetCompProperties<CompProperties_Radio>()?.mode,
                            "PhobosRadioBeacon_Report".Translate(Watts(h.WeakestWatts).Named("WATTS")).Resolve(), 0f, h.Settlement.Faction));
                    if (Seen.Wants("radio.beacon-logged", station.parent)) Seen.Note("radio.beacon-logged", station.parent, h.Call + ", " + h.Band.label);
                }
            }
        }
    }

    /// <summary>A step's power as a player reads it: 100, 10, 1 or 0.1.</summary>
    public static string Watts(double watts) => watts.ToString(watts < 1 ? "0.#" : "0");
}
