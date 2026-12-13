using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A meteor-scatter path open now: from which of our ends to which far end (a settlement, or another colony), how well, and how long a contact takes.</summary>
public sealed record MeteorLink(RelayNode Near, RelayNode Far, LinkEvaluation Link, Settlement? Settlement, Map? Colony, double PingsPerHour, double Minutes);

/// <summary>
/// Meteor scatter (Radio 0.455.0; docs/development/radio-meteor-scatter.md, MS2 and MS3; the owner's card of 13 Dec 2026, "Meteor scatter radio"). A home
/// station that can send weak-signal digital on VHF or UHF works a settlement of a faction that talks, or another colony's such station, 400 to about
/// 2,260 km away (the HF scale of the world, its own size), off the trails of meteors over the middle of the path. Every sum is the orbit bounce's
/// bistatic one through the one link budget, with a trail for the reflector; the rate of the hour and the world's showers decide how long a contact takes.
/// <para>Cost (the record's, stated before building): once a game hour a home map, worked out when first asked: one distance to each settlement, and for those
/// in reach one sum with each capable end of ours. Nothing per tick; the hour's answer is kept for the pane and the menu. The showers are three numbers a world.</para>
/// </summary>
public static class RadioMeteorScatter
{
    /// <summary>The bands it works on: VHF and UHF, by their middle frequency (the rules' own bands; meteor scatter is a VHF mode, worked a little on UHF).</summary>
    const double LowestMHz = 30.0, HighestMHz = 500.0;

    static readonly Dictionary<Map, (int Hour, List<MeteorLink> Links)> kept = new();
    static (int Seed, int[] Days)? showers;

    public static void Clear()
    {
        kept.Clear();
        showers = null;
    }

    static double MHz(BandDef band) => band.centreMHz > 0f ? band.centreMHz : (band.lowMHz + band.highMHz) / 2.0;

    static bool Works(BandDef band) => MHz(band) is >= LowestMHz and <= HighestMHz;

    /// <summary>The world's shower peaks, days of the year, from its seed (made once a world).</summary>
    public static int[] ShowerDays()
    {
        int seed = Find.World?.info?.Seed ?? 0;
        if (showers is not { } held || held.Seed != seed) showers = held = (seed, MeteorScatterRule.ShowerDays(seed, GenDate.DaysPerYear));
        return held.Days;
    }

    /// <summary>How many times the usual rate the world's showers give on a tile today.</summary>
    public static double ShowerFactor(PlanetTile tile) => MeteorScatterRule.ShowersFactor(GenLocalDate.DayOfYear(tile), ShowerDays(), GenDate.DaysPerYear);

    /// <summary>A home map's ends that can work it: weak-signal digital, on VHF or UHF.</summary>
    public static List<RelayNode> NearEnds(Map map) =>
        FactionDoctors.StationEnds(map).Where(node => RadioDigital.Can(node.End) && node.End.Bands.Any(Works)).ToList();

    /// <summary>The paths open from a home map now, the best for each far end, worked out once a game hour.</summary>
    public static List<MeteorLink> Open(Map map)
    {
        int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
        if (kept.TryGetValue(map, out var held) && held.Hour == hour) return held.Links;
        if (kept.Count > Find.Maps.Count + 2) kept.RemoveAll(pair => !Find.Maps.Contains(pair.Key));
        var links = Work(map, RadioRulesDef.Current);
        kept[map] = (hour, links);
        return links;
    }

    static List<MeteorLink> Work(Map map, RadioRulesDef rules)
    {
        if (!WorldPlaces.PlayersPlace(map) || RadioDigital.Mode is not { } digital) return new List<MeteorLink>();
        List<RelayNode> nears = NearEnds(map);
        if (nears.Count == 0) return new List<MeteorLink>();
        PlanetTile home = map.Tile;
        double rate = MeteorScatterRule.HourRate(GenLocalDate.HourFloat(home)) * ShowerFactor(home);
        var fars = new List<(RelayNode End, Settlement? Settlement, Map? Colony)>();
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
            if (settlement.Faction is { } faction && FactionDoctors.Talks(faction) && FactionDoctors.EndOf(settlement) is { } end && end.End.Bands.Any(Works))
                fars.Add((end, settlement, null));
        foreach (Map other in Find.Maps)
        {
            if (other == map || !WorldPlaces.PlayersPlace(other)) continue;
            foreach (RelayNode end in NearEnds(other)) fars.Add((end, null, other));
        }
        var best = new Dictionary<object, MeteorLink>();
        foreach (var far in fars)
        {
            double ground = Find.WorldGrid.ApproxDistanceInTiles(home, far.End.Tile) * rules.hfMetresPerWorldTile;
            if (MeteorScatterRule.Path(ground, rules.orbitPlanetRadiusMetres) is not { } path) continue;
            object key = (object?)far.Settlement ?? far.Colony!;
            foreach (RelayNode near in nears)
            {
                if (LinkBudgetService.EvaluateBounce(near, far.End, path.SlantMetres, path.SlantMetres, MeteorScatterRule.TrailSquareMetres, rules, digital,
                        path.ElevationRadians, path.ElevationRadians) is not { } link || link.Band is not { } band || !Works(band)) continue;
                // The sum was made with the trail's size at 144 MHz; on another band its size is its own.
                double margin = link.MarginDb + 10.0 * Math.Log10(MeteorScatterRule.TrailSquareMetresAt(MHz(band)) / MeteorScatterRule.TrailSquareMetres);
                double pings = MeteorScatterRule.PingsPerHour(rate, margin);
                double minutes = MeteorScatterRule.MinutesForContact(pings);
                if (!MeteorScatterRule.Open(minutes) || best.TryGetValue(key, out var had) && had.PingsPerHour >= pings) continue;
                best[key] = new MeteorLink(near, far.End, link, far.Settlement, far.Colony, pings, minutes);
            }
        }
        var links = best.Values.OrderByDescending(l => l.PingsPerHour).ToList();
        if (links.Count > 0 && Seen.Wants("radio.meteor-open", null, rate > MeteorScatterRule.DawnPingsPerHour ? "shower" : "usual"))
            Seen.Note("radio.meteor-open", null, links.Count + " open from " + map.Parent.LabelCap, rate > MeteorScatterRule.DawnPingsPerHour ? "shower" : "usual",
                new[] { new KeyValuePair<string, double>("pingsPerHour", links[0].PingsPerHour), new KeyValuePair<string, double>("minutes", links[0].Minutes) });
        return links;
    }

    /// <summary>The paths somebody at this station can work, the best for each far end, for its pane and the menu.</summary>
    public static IEnumerable<MeteorLink> From(Thing station) =>
        station.Spawned ? Open(station.Map).Where(l => l.Near.End.Thing == station) : Enumerable.Empty<MeteorLink>();

    /// <summary>The path a colonist at this station would work: the best to a settlement not yet worked by meteor scatter, or else the best.</summary>
    public static MeteorLink? Next(Thing station)
    {
        var open = From(station).Where(l => l.Settlement != null).ToList();
        return open.FirstOrDefault(l => !RadioQsl.Cards.Any(card => card.Kind == QslContact.MeteorScatter && card.Settlement == l.Settlement)) ?? open.FirstOrDefault();
    }

    /// <summary>How long a colonist works the next path at this station, in ticks.</summary>
    public static int WorkTicks(Thing station) =>
        (int)(MeteorScatterRule.WorkMinutes(Next(station)?.Minutes ?? MeteorScatterRule.MostMinutes) * GenDate.TicksPerHour / 60.0);

    /// <summary>A colonist at a station works the next path (MS3): its card, a log line and a message. False with none open any more.</summary>
    public static bool Work(Thing station, Pawn op)
    {
        if (Next(station) is not { Settlement: { } settlement } chosen) return false;
        var link = new FactionDoctorLink(settlement.Faction, settlement, chosen.Link.MarginDb, chosen.Link.Band, chosen.Link.Mode, 0).WithOurEnd(chosen.Link);
        RadioQsl.Worked(link, op, station.Map.Tile, QslContact.MeteorScatter);
        string text = "PhobosRadioMeteor_Worked".Translate(op.LabelShort.Named("NAME"), settlement.LabelCap.Named("SETTLEMENT"), settlement.Faction.Name.Named("FACTION"),
            chosen.Minutes.ToString("0").Named("MINUTES")).Resolve();
        RadioLog.Add(RadioLogKind.Qsl, text, RadioQsl.ContactOf(link));
        Messages.Message(text, new LookTargets(op), MessageTypeDefOf.PositiveEvent, historical: false);
        op.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioMeteorDefOf.PhobosRadio_WorkedMeteor);
        string when = ShowerFactor(station.Map.Tile) > 2.0 ? "shower" : "usual";
        if (Seen.Wants("radio.meteor-worked", station, when))
            Seen.Note("radio.meteor-worked", station, settlement.LabelCap + ", " + chosen.Minutes.ToString("0") + " minutes", when,
                new[] { new KeyValuePair<string, double>("pingsPerHour", chosen.PingsPerHour) });
        return true;
    }

    /// <summary>
    /// The evening before a shower's peak, a letter to each home with a station that can work it (MS3). Asked once a game hour; it writes on the hour
    /// that is 18:00 at the home, the day before a peak, so it needs nothing saved.
    /// </summary>
    public static void Look()
    {
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || GenLocalDate.HourOfDay(map) != 18) continue;
            int tomorrow = (GenLocalDate.DayOfYear(map.Tile) + 1) % GenDate.DaysPerYear;
            if (!ShowerDays().Contains(tomorrow) || NearEnds(map).Count == 0) continue;
            Find.LetterStack.ReceiveLetter("PhobosRadioMeteor_ShowerLabel".Translate(), "PhobosRadioMeteor_Shower".Translate(map.Parent.LabelCap.Named("PLACE"),
                MeteorScatterRule.ShowerPeakFactor.ToString("0").Named("TIMES")).Resolve(), LetterDefOf.NeutralEvent, new LookTargets(map.Parent));
            if (Seen.Wants("radio.meteor-shower-letter", null)) Seen.Note("radio.meteor-shower-letter", null, map.Parent.LabelCap);
        }
    }
}

[DefOf]
public static class RadioMeteorDefOf
{
    public static JobDef PhobosRadio_WorkMeteor = null!;
    public static ThoughtDef PhobosRadio_WorkedMeteor = null!;

    static RadioMeteorDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioMeteorDefOf));
}
