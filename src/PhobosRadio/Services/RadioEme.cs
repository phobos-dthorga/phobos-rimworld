using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Space;

namespace Phobos.Radio.Services;

/// <summary>An object in orbit a bounce can come off: what it is, which way it lies from the planet's centre, how high, and how big to a radio.</summary>
public sealed record EmeReflector(WorldObject Owner, string Label, Vector3 Direction, double HeightMetres, double SquareMetres, bool Moves);

/// <summary>A bounce open now: off which object, from which of our ends to which far end (a settlement, or another colony), and how well.</summary>
public sealed record EmeLink(EmeReflector Reflector, RelayNode Near, RelayNode Far, LinkEvaluation Link, Settlement? Settlement, Map? Colony)
{
    /// <summary>The valley telescope whose dish it goes out from, or null for one from home (Radio 0.193.0).</summary>
    public Outpost_PhobosValley? ByValley => Near.Owner as Outpost_PhobosValley;
}

/// <summary>
/// The orbit bounce (Radio 0.132.0; docs/development/radio-eme-sstv-propaganda.md, EM2 to EM6; the owner's card of 1 Dec 2026: "contacts,
/// requests and colony links"). A home station that can send weak-signal digital on a band that reaches orbit bounces off an object both
/// ends see above the rules' least elevation: Odyssey's objects in orbit (still over the planet, as the game keeps them) and our satellites
/// (moving, in passes). The far end is a settlement of a faction that talks, anywhere, or another colony of ours. Every sum is the bistatic
/// one (<see cref="EmeRule"/>), through the one link budget.
/// <para>Cost (the record's, stated before building): once a game hour a home map, worked out when first asked: the objects in orbit (a few
/// dozen) against our horizon; for each one we see, the settlements and colonies that see it, and one sum for each with each of our ends.
/// Nothing per tick; the hour's answer is kept for the inspect pane, the call menu and the radar's data link.</para>
/// </summary>
public static class RadioEme
{
    private static readonly Dictionary<Map, (int Hour, List<EmeLink> Links)> kept = new();

    public static void Clear() => kept.Clear();

    /// <summary>What is in orbit to bounce off now: our satellites, and the orbit layer's objects the colony knows of (orbital surveillance's
    /// settings may hide some until a radar finds them).</summary>
    public static IEnumerable<EmeReflector> Reflectors(RadioRulesDef rules)
    {
        WorldGrid grid = Find.WorldGrid;
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
        {
            if (thing is WorldObject_PhobosSatellite satellite)
            {
                yield return new EmeReflector(thing, thing.LabelCap, satellite.Direction, satellite.HeightMetres, rules.satelliteReflectorSquareMetres, satellite.Moves);
                continue;
            }
            if (PlanetLayerDefOf.Orbit == null || !thing.Tile.Valid || thing.Tile.LayerDef != PlanetLayerDefOf.Orbit || GameComponent_PhobosOrbitWatch.Hides(thing)) continue;
            yield return new EmeReflector(thing, thing.LabelCap, grid.GetTileCenter(thing.Tile).normalized, rules.orbitHeightMetres, rules.orbitObjectSquareMetres, false);
        }
    }

    /// <summary>The angle at the planet's centre between a tile on the ground and a reflector, in radians.</summary>
    private static double AngleTo(PlanetTile tile, EmeReflector reflector) =>
        Vector3.Angle(Find.WorldGrid.GetTileCenter(tile), reflector.Direction) * Mathf.Deg2Rad;

    /// <summary>Whether a ground tile sees the reflector above the rules' least elevation, and the slant range if so.</summary>
    private static bool Sees(PlanetTile tile, EmeReflector reflector, RadioRulesDef rules, out double slantMetres, out double elevationRadians)
    {
        double angle = AngleTo(tile, reflector);
        elevationRadians = SpaceSightRule.ElevationRadians(angle, rules.orbitPlanetRadiusMetres, reflector.HeightMetres);
        slantMetres = SpaceSightRule.SlantMetres(angle, rules.orbitPlanetRadiusMetres, reflector.HeightMetres);
        return SpaceSightRule.Reaches(angle, rules.orbitPlanetRadiusMetres, reflector.HeightMetres, rules.orbitMinElevationDegrees * Mathf.Deg2Rad);
    }

    /// <summary>A home map's ends that can bounce: weak-signal digital, on a band that reaches orbit.</summary>
    public static List<RelayNode> NearEnds(Map map, RadioRulesDef rules) =>
        FactionDoctors.StationEnds(map).Where(node => RadioDigital.Can(node.End) && node.End.Bands.Any(band => SpacePath.Crosses(band, rules))).ToList();

    /// <summary>The bounces open from a home map now, the best a far end from home and from a valley telescope, worked out once a game hour.</summary>
    public static List<EmeLink> Open(Map map)
    {
        int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
        if (kept.TryGetValue(map, out var held) && held.Hour == hour) return held.Links;
        if (kept.Count > Find.Maps.Count + 2) kept.RemoveAll(pair => !Find.Maps.Contains(pair.Key));
        var links = Work(map, RadioRulesDef.Current);
        kept[map] = (hour, links);
        return links;
    }

    private static List<EmeLink> Work(Map map, RadioRulesDef rules)
    {
        var best = new Dictionary<(object Far, bool FromHome), EmeLink>();
        if (!WorldPlaces.PlayersPlace(map) || RadioDigital.Mode is not { } digital) return new List<EmeLink>();
        List<RelayNode> nears = NearEnds(map, rules);
        // Radio 0.193.0 (HT12): a valley's dish, worked from home over its link, from where it stands itself.
        nears.AddRange(Outpost_PhobosValley.BounceEnds(map));
        if (nears.Count == 0) return new List<EmeLink>();
        PlanetTile home = map.Tile;
        var fars = new List<(RelayNode End, Settlement? Settlement, Map? Colony)>();
        foreach (Settlement settlement in Find.WorldObjects.Settlements)
        {
            if (settlement.Faction is not { } faction || !FactionDoctors.Talks(faction) || FactionDoctors.EndOf(settlement) is not { } end) continue;
            // Radio 0.155.0 (SG5): its ground antenna, which has HF, and the beam its operator turns up at what it bounces off.
            fars.Add((end, settlement, null));
            if (SettlementRadios.EndTowardSky(settlement) is { } up) fars.Add((up, settlement, null));
        }
        foreach (Map other in Find.Maps)
        {
            if (other == map || !WorldPlaces.PlayersPlace(other)) continue;
            foreach (RelayNode end in NearEnds(other, rules)) fars.Add((end, null, other));
        }
        foreach (EmeReflector reflector in Reflectors(rules))
        {
            bool homeSees = Sees(home, reflector, rules, out double homeRange, out double homeHigh);
            if (!homeSees && nears.All(near => near.Tile == home)) continue;
            foreach (var far in fars)
            {
                if (!Sees(far.End.Tile, reflector, rules, out double farRange, out double farHigh)) continue;
                object key = (object?)far.Settlement ?? far.Colony!;
                foreach (RelayNode near in nears)
                {
                    // The best from home and the best from a valley are kept side by side: the valley's is no use to an antenna at home.
                    var ends = (key, near.Tile == home);
                    (double nearRange, double nearHigh) = (homeRange, homeHigh);
                    if (near.Tile == home ? !homeSees : !Sees(near.Tile, reflector, rules, out nearRange, out nearHigh)) continue;
                    if (LinkBudgetService.EvaluateBounce(near, far.End, nearRange, farRange, reflector.SquareMetres, rules, digital, nearHigh, farHigh) is not { InTouch: true } link) continue;
                    if (best.TryGetValue(ends, out var had) && had.Link.MarginDb >= link.MarginDb) continue;
                    best[ends] = new EmeLink(reflector, near, far.End, link, far.Settlement, far.Colony);
                }
            }
        }
        var links = best.Values.OrderByDescending(l => l.Link.MarginDb).ToList();
        if (links.FirstOrDefault(link => link.Settlement != null && link.Far.End.LooksUp) is { } beam && Seen.Wants("radio.bounce-town-beam", null))
            Seen.Note("radio.bounce-town-beam", null, beam.Far.Label, null, new[] { new KeyValuePair<string, double>("marginDb", beam.Link.MarginDb) });
        if (links.FirstOrDefault(link => link.ByValley != null) is { } valley && Seen.Wants("radio.telescope-valley", null, "bounce"))
            Seen.Note("radio.telescope-valley", null, valley.Far.Label, "bounce", new[] { new KeyValuePair<string, double>("marginDb", valley.Link.MarginDb) });
        if (links.Count > 0 && Seen.Wants("radio.bounce-open", null))
            Seen.Note("radio.bounce-open", null, links.Count + " open from " + map.Parent.LabelCap, links.Any(l => l.Colony != null) ? "colony" : "settlement",
                new[] { new KeyValuePair<string, double>("marginDb", links[0].Link.MarginDb) });
        return links;
    }

    /// <summary>A faction's settlement reached by a bounce for a request (EM5), as a link for the call; null with none.</summary>
    public static FactionDoctorLink? ReachFor(Map map, Faction faction)
    {
        if (!FactionDoctors.Talks(faction)) return null;
        EmeLink? link = Open(map).FirstOrDefault(l => l.Settlement?.Faction == faction);
        return link?.Settlement is { } settlement
            ? new FactionDoctorLink(faction, settlement, link.Link.MarginDb, link.Link.Band, link.Link.Mode, 0).WithOurEnd(link.Link)
            : null;
    }

    /// <summary>Whether two colonies share an open bounce (EM6).</summary>
    public static bool Linked(Map a, Map b) => Open(a).Any(l => l.Colony == b) || Open(b).Any(l => l.Colony == a);

    /// <summary>The bounces somebody at this station can work, the best for each far end, for its pane and the menu: from its own ends, and from a valley telescope in touch with this home (Radio
    /// 0.193.0), whose transmitter any working station here sends with over the valley's link.</summary>
    public static IEnumerable<EmeLink> From(Thing station)
    {
        if (!station.Spawned) return Enumerable.Empty<EmeLink>();
        return Open(station.Map).Where(l => l.Near.End.Thing == station || l.ByValley != null && RadioFlare.Works(station)).DistinctBy(l => (object?)l.Settlement ?? l.Colony);
    }

    /// <summary>
    /// A colonist at a station works a bounce (EM4): the best open one to a settlement not yet worked by bounce, its card earned; or, every one
    /// worked, the best again, with no card. False with none open.
    /// </summary>
    public static bool Work(Thing station, Pawn op)
    {
        var open = From(station).Where(l => l.Settlement != null).ToList();
        if (open.Count == 0) return false;
        EmeLink chosen = open.FirstOrDefault(l => !RadioQsl.Cards.Any(card => card.Kind == QslContact.Bounce && card.Settlement == l.Settlement)) ?? open[0];
        Settlement settlement = chosen.Settlement!;
        var link = new FactionDoctorLink(settlement.Faction, settlement, chosen.Link.MarginDb, chosen.Link.Band, chosen.Link.Mode, 0).WithOurEnd(chosen.Link);
        RadioQsl.Worked(link, op, station.Map.Tile, QslContact.Bounce);
        string text = "PhobosRadioEme_Worked".Translate(op.LabelShort.Named("NAME"), settlement.LabelCap.Named("SETTLEMENT"), settlement.Faction.Name.Named("FACTION"),
            chosen.Reflector.Label.Named("OBJECT"), chosen.Link.MarginDb.ToString("0").Named("MARGIN")).Resolve();
        RadioLog.Add(RadioLogKind.Qsl, text, RadioQsl.ContactOf(link));
        Messages.Message(text, new LookTargets(op), MessageTypeDefOf.PositiveEvent, historical: false);
        op.needs?.mood?.thoughts?.memories?.TryGainMemory(RadioEmeDefOf.PhobosRadio_WorkedBounce);
        if (Seen.Wants("radio.bounce-worked", station, chosen.Reflector.Moves ? "satellite" : "orbit"))
            Seen.Note("radio.bounce-worked", station, settlement.LabelCap + " off " + chosen.Reflector.Label, chosen.Reflector.Moves ? "satellite" : "orbit",
                new[] { new KeyValuePair<string, double>("marginDb", chosen.Link.MarginDb) });
        return true;
    }
}

[DefOf]
public static class RadioEmeDefOf
{
    public static JobDef PhobosRadio_WorkBounce = null!;
    public static ThoughtDef PhobosRadio_WorkedBounce = null!;

    static RadioEmeDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioEmeDefOf));
}
