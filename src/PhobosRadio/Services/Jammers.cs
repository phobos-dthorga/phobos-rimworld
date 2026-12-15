using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Emitters;
using Phobos.Framework.Persistence;
using BurnThroughRule = Phobos.Framework.Rules.BurnThroughRule;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The jammer buildings (slice 14 of the 6 Dec 2026 round; JAM1, JAM2 and JAM12 in docs/development/radio-jammers.md): where they are, what each
/// sends, and every change the player makes to them. They join D'thorga Framework's one list of emitters (GAT5), so the radio's noise snapshot hears
/// them as it hears every other jammer, by its own physics: a jammer's watts spread over the bands it covers, fewer bands meaning more in each.
/// <para><b>Cost:</b> the list of jammers is kept as they are built and taken down (never a search of the map); the emitter list reads it at most
/// once a second; each jammer's heat is worked out on its rare tick. A band jammer's frequencies are kept per set of bands, as the radio keeps the
/// bands a list of frequencies covers by the list itself (<see cref="RadioJamming.BandsIn"/>), so a change of bands costs one lookup.</para>
/// </summary>
public static class Jammers
{
    static readonly List<CompJammer> all = new();
    static readonly PerGame game = new(() =>
    {
        all.Clear();
        version++;
    });
    static int version;
    static readonly Dictionary<long, IReadOnlyList<FloatRange>> rangesByBands = new();
    static List<BandDef>? bands;

    /// <summary>Every band a jammer can cover, low to high: those people talk on, never a dish's narrow beam.</summary>
    public static IReadOnlyList<BandDef> AllBands => bands ??= DefDatabase<BandDef>.AllDefsListForReading.Where(static band => !band.Microwave)
        .OrderBy(static band => band.centreMHz).ToList();

    internal static void Add(CompJammer jammer)
    {
        game.Check();
        if (all.Contains(jammer)) return;
        all.Add(jammer);
        version++;
    }

    internal static void Remove(CompJammer jammer)
    {
        game.Check();
        if (all.Remove(jammer)) version++;
    }

    /// <summary>Changes whenever a jammer is built or taken down, so a screen keeps its own list and fills it again only then (Radio
    /// 0.247.1: the console made a new list every frame).</summary>
    public static int Version
    {
        get
        {
            game.Check();
            return version;
        }
    }

    /// <summary>The jammer buildings on this map, sending or not, into <paramref name="into"/> (emptied first).</summary>
    public static void On(Map map, List<CompJammer> into)
    {
        game.Check();
        into.Clear();
        foreach (CompJammer jammer in all)
            if (jammer.parent.Map == map) into.Add(jammer);
    }

    /// <summary>How many jammer buildings stand on this map, without making a list (an inspect pane asks each frame).</summary>
    public static int CountOn(Map map)
    {
        game.Check();
        int count = 0;
        foreach (CompJammer jammer in all)
            if (jammer.parent.Map == map) count++;
        return count;
    }

    /// <summary>Every jammer building in the game, for the allies' check.</summary>
    internal static IReadOnlyList<CompJammer> All
    {
        get
        {
            game.Check();
            return all;
        }
    }

    /// <summary>The emitter list's source: every jammer building on this map that sends now.</summary>
    public static IEnumerable<Emitter> OnMap(Map map)
    {
        game.Check();
        for (int i = 0; i < all.Count; i++)
        {
            CompJammer jammer = all[i];
            if (jammer.parent.Map != map || !jammer.Live) continue;
            string kind = jammer.Spot ? "spot" : jammer.Props.picksBands ? "band" : "barrage";
            if (Seen.Wants("radio.jammer-building", jammer.parent, kind))
                Seen.Note("radio.jammer-building", jammer.parent, jammer.Watts.ToString("0") + " W over " + SpanText(jammer), kind);
            // Radio 0.325.0 (JAM7): with the radar horns, a radius in cells, so the map's radars (ours and raiders' vehicles') take it by burn-through.
            yield return Emitter.Jammer(jammer.parent.TrueCenter(), jammer.RadarCells, jammer.parent.Faction, jammer.parent, jammer.Watts, jammer.Mhz);
        }
    }

    /// <summary>The frequencies a set of bands covers, each band from edge to edge (since Radio 0.248.0: a narrow range now means a spot's slice),
    /// kept per set so the radio's own cache holds.</summary>
    internal static IReadOnlyList<FloatRange> RangesFor(IReadOnlyList<BandDef> picked)
    {
        long mask = 0;
        IReadOnlyList<BandDef> known = AllBands;
        for (int i = 0; i < known.Count && i < 63; i++)
            if (picked.Contains(known[i])) mask |= 1L << i;
        if (rangesByBands.TryGetValue(mask, out var ranges)) return ranges;
        var made = new List<FloatRange>();
        for (int i = 0; i < known.Count && i < 63; i++)
            if ((mask & (1L << i)) != 0) made.Add(new FloatRange(known[i].lowMHz, known[i].highMHz));
        rangesByBands[mask] = made;
        return made;
    }

    /// <summary>The bands a jammer covers: a spot's one band, its picked ones, or every band for a barrage jammer.</summary>
    public static IReadOnlyList<BandDef> Covered(CompJammer jammer) => jammer.Props.picksBands ? jammer.CoveredBands : AllBands;

    /// <summary>The width a jammer spreads its watts over, in Hz, as the radio's snapshot works it out (a spot's slice included).</summary>
    public static double SpanHz(CompJammer jammer) => NoiseService.SpanOfRanges(jammer.Mhz);

    // ---- The spot (Radio 0.248.0; slice 18 of the 6 Dec 2026 round, JAM3) ----

    static readonly Dictionary<(BandDef, int, int), IReadOnlyList<FloatRange>> slices = new();

    /// <summary>How wide a spot of this width index is on this band, in Hz: one channel for the rules' 0, never wider than the band.</summary>
    public static double SpotWidthHz(BandDef band, int width)
    {
        List<float> widths = RadioRulesDef.Current.spotWidthsHz;
        float hz = widths.Count == 0 ? 0f : widths[Mathf.Clamp(width, 0, widths.Count - 1)];
        double wanted = hz <= 0f ? band.ChannelWidthHz : hz;
        return System.Math.Min(wanted, (band.highMHz - band.lowMHz) * 1e6);
    }

    /// <summary>A spot's slice as the emitter list wants it, kept per band, place and width so the radio's own table of slices holds.</summary>
    internal static IReadOnlyList<FloatRange> SliceRanges(BandDef band, int step, int width)
    {
        if (slices.TryGetValue((band, step, width), out var known)) return known;
        (double low, double high) = SpotJamming.SliceAt(band.lowMHz, band.highMHz, BandPlace.FractionOf(step, BandPlaces.Count), SpotWidthHz(band, width));
        IReadOnlyList<FloatRange> made = new List<FloatRange> { new((float)low, (float)high) };
        slices[(band, step, width)] = made;
        return made;
    }

    /// <summary>A spot's slice in MHz, for the console and the inspect pane.</summary>
    public static (double Low, double High) SliceOf(CompJammer jammer) => jammer.SpotBand is not { } band ? (0, 0)
        : SpotJamming.SliceAt(band.lowMHz, band.highMHz, BandPlace.FractionOf(jammer.SpotStep, BandPlaces.Count), SpotWidthHz(band, jammer.SpotWidth));

    /// <summary>Whether a spot jammer's slice covers any of a net at this place on this band (its spill alone drowns nobody).</summary>
    public static bool SpotReaches(CompJammer jammer, BandDef band, in BandPlace place)
    {
        if (!jammer.Spot || jammer.SpotBand != band) return false;
        // Radio 0.328.0 (EW23): a net with no place (a hopper not ridden) is never under a spot; it hears only the slice's share of the band.
        if (!place.Known) return false;
        (double low, double high) = SliceOf(jammer);
        return SpotJamming.Covered(band.lowMHz, band.highMHz, low, high, place, band.ChannelWidthHz, band.ChannelWidthHz) > 0.0;
    }

    /// <summary>Switches a band jammer to a spot on this band, or back to its bands. Null when done; the reason when refused.</summary>
    public static string? ToggleSpot(CompJammer jammer, BandDef band)
    {
        if (!jammer.Props.picksBands) return "PhobosJammer_CoversAll".Translate().Resolve();
        if (jammer.Spot)
        {
            jammer.SetSpot(false, jammer.SpotBand, jammer.SpotStep, jammer.SpotWidth);
            return null;
        }
        if (!jammer.SpotFitted) return "PhobosJammer_SpotNeedsExciter".Translate().Resolve();
        jammer.SetSpot(true, band, jammer.SpotStep, jammer.SpotWidth);
        NoteSpot(jammer);
        return null;
    }

    /// <summary>Moves a spot along its band by places. Null when done; the reason when refused.</summary>
    public static string? MoveSpot(CompJammer jammer, int by)
    {
        if (!jammer.Spot) return "PhobosJammer_NoSpot".Translate().Resolve();
        jammer.SetSpot(true, jammer.SpotBand, Mathf.Clamp(jammer.SpotStep + by, 0, BandPlaces.Count - 1), jammer.SpotWidth);
        NoteSpot(jammer);
        return null;
    }

    /// <summary>Widens or narrows a spot by a step of the rules' widths. Null when done; the reason when refused.</summary>
    public static string? WidenSpot(CompJammer jammer, int by)
    {
        if (!jammer.Spot) return "PhobosJammer_NoSpot".Translate().Resolve();
        int most = Mathf.Max(0, RadioRulesDef.Current.spotWidthsHz.Count - 1);
        jammer.SetSpot(true, jammer.SpotBand, jammer.SpotStep, Mathf.Clamp(jammer.SpotWidth + by, 0, most));
        NoteSpot(jammer);
        return null;
    }

    // ---- The follower (Radio 0.263.0; slice 19 of the 6 Dec 2026 round, JAM4) ----

    /// <summary>
    /// Switches a band jammer with the spot exciter and the follower's receiver to follow, or back. Following, it listens across its picked
    /// bands between bursts (a real jammer's look-through, on its own aerials) and puts its spot on the pirate or propaganda station it hears
    /// there, once an hour and at once when switched on. Null when done; the reason when refused.
    /// </summary>
    public static string? ToggleFollow(CompJammer jammer)
    {
        if (!jammer.Props.picksBands) return "PhobosJammer_CoversAll".Translate().Resolve();
        if (jammer.Following)
        {
            jammer.SetFollowing(false);
            return null;
        }
        if (!jammer.SpotFitted) return "PhobosJammer_SpotNeedsExciter".Translate().Resolve();
        if (!jammer.FollowerFitted) return "PhobosJammer_FollowNeedsReceiver".Translate().Resolve();
        if (jammer.Bands.Count == 0) return "PhobosJammer_FollowNeedsBands".Translate().Resolve();
        jammer.SetFollowing(true);
        if (Seen.Wants("radio.jammer-follow", jammer.parent, "On")) Seen.Note("radio.jammer-follow", jammer.parent, BandNames(jammer.Bands), "On");
        Follow(jammer);
        return null;
    }

    /// <summary>
    /// What a follower listens for, once a game hour (Radio 0.263.0, JAM4): the stations of D'thorga Radio's pirate and propaganda broadcasts this
    /// home hears, on the air now, on a band it was set to. It puts its spot on the first it hears, at its width, and says so; with nobody on
    /// the air it holds its spot where it was [A]. <b>Who it can follow, labelled</b>: only those stations have a band and a place of their own
    /// yet; raiders' radios (EW17) and frequency hopping (EW23) are not built.
    /// <para>Cost: once a game hour per following jammer, the broadcast stations' search (every faction's nearest town in reach).</para>
    /// </summary>
    internal static void Follow(CompJammer jammer)
    {
        int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
        if (jammer.FollowedHour == hour) return;
        jammer.FollowedHour = hour;
        Map map = jammer.parent.Map;
        if (!RadioPropaganda.On || map == null || !map.IsPlayerHome) return;
        RadioRulesDef rules = RadioRulesDef.Current;
        if (!RadioPropaganda.OnAirHours(map, rules)) return;
        foreach (RadioPropaganda.Station station in RadioPropaganda.StationsFor(map, rules))
        {
            if (RadioPropaganda.AirOf(station, map, rules) is not ({ } band, var place) || !jammer.Bands.Contains(band)) continue;
            // Radio 0.328.0 (EW23): a hopper is ridden, not sat on. The spot keeps its place and width; the receiver follows each hop.
            if (RadioPropaganda.Hops(station.Faction, rules))
            {
                if (jammer.RidesHopsOf == station.Faction) return;
                if (!jammer.Spot || jammer.SpotBand != band) jammer.SetSpot(true, band, jammer.SpotStep, jammer.SpotWidth);
                jammer.RidesHopsOf = station.Faction;
                if (Seen.Wants("radio.jammer-rides-hops", jammer.parent)) Seen.Note("radio.jammer-rides-hops", jammer.parent, station.Faction.Name + " on " + band.ShortLabel);
                Messages.Message("PhobosJammer_RidesHops".Translate(jammer.parent.LabelShort.Named("JAMMER"), station.Faction.Name.Named("FACTION"),
                    band.ShortLabel.Named("BAND")).Resolve(), jammer.parent, MessageTypeDefOf.NeutralEvent, historical: false);
                return;
            }
            jammer.RidesHopsOf = null;
            int step = Mathf.Clamp(Mathf.RoundToInt((float)(place.Fraction * BandPlaces.Count - 0.5)), 0, BandPlaces.Count - 1);
            if (jammer.Spot && jammer.SpotBand == band && jammer.SpotStep == step) return;
            jammer.SetSpot(true, band, step, jammer.SpotWidth);
            if (Seen.Wants("radio.jammer-follow", jammer.parent, "Found"))
                Seen.Note("radio.jammer-follow", jammer.parent, station.Faction.Name + " on " + band.ShortLabel + " at " + BandPlaces.FrequencyText(BandPlaces.MHzAt(band, step)), "Found");
            Messages.Message("PhobosJammer_Follows".Translate(jammer.parent.LabelShort.Named("JAMMER"), station.Faction.Name.Named("FACTION"),
                band.ShortLabel.Named("BAND")).Resolve(), jammer.parent, MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
    }

    /// <summary>
    /// The jammer on this map riding a hopping station's hops on this band (Radio 0.328.0, EW23): following, with power, its spot on the band and
    /// locked on that faction. Null when none: then the hopper is heard as the average over the band. Cost: a walk of the jammers (a few), from
    /// the station's place, read hourly and by the console.
    /// </summary>
    public static CompJammer? RidingHops(Map map, Faction faction, BandDef band)
    {
        for (int i = 0; i < all.Count; i++)
        {
            CompJammer jammer = all[i];
            if (jammer.parent.Map == map && jammer.Following && jammer.HasPower && jammer.RidesHopsOf == faction && jammer.Spot && jammer.SpotBand == band) return jammer;
        }
        return null;
    }

    /// <summary>Seen in play: a spot set or moved, with its band, edges and width. Only on the player's press.</summary>
    static void NoteSpot(CompJammer jammer)
    {
        (double low, double high) = SliceOf(jammer);
        if (Seen.Wants("radio.jammer-spot", jammer.parent))
            Seen.Note("radio.jammer-spot", jammer.parent, jammer.SpotBand!.ShortLabel + " " + BandPlaces.FrequencyText(low) + " to " + BandPlaces.FrequencyText(high), null,
            new[] { new KeyValuePair<string, double>("widthKHz", (high - low) * 1000.0) });
    }

    /// <summary>A spot as players read it: its band and its edges.</summary>
    public static string SpotText(CompJammer jammer)
    {
        (double low, double high) = SliceOf(jammer);
        return "PhobosJammer_SpotCovers".Translate(jammer.SpotBand!.ShortLabel.Named("BAND"), BandPlaces.FrequencyText(low).Named("FROM"),
            BandPlaces.FrequencyText(high).Named("TO")).Resolve();
    }

    /// <summary>How dense its noise is, from 0 (a thin barrage) to 1 (all of a heavy jammer in one narrow band): power per hertz on a scale from
    /// -60 to -30 dBW a hertz [authored, for the console's brightness only].</summary>
    public static float Density(CompJammer jammer)
    {
        double span = SpanHz(jammer);
        if (span <= 0) return 0f;
        double dbwPerHz = 10.0 * System.Math.Log10(jammer.Watts / span);
        return Mathf.Clamp01((float)((dbwPerHz + 60.0) / 30.0));
    }

    static string SpanText(CompJammer jammer) => (SpanHz(jammer) / 1e6).ToString("0.###") + " MHz";

    // ---- What the player changes ----

    /// <summary>Switches a jammer to send, or to standby.</summary>
    public static void SetSending(CompJammer jammer, bool on) => jammer.SetSending(on);

    /// <summary>Picks a band on a band jammer, or lets it go. Null when done; the reason when refused.</summary>
    public static string? ToggleBand(CompJammer jammer, BandDef band)
    {
        if (!jammer.Props.picksBands) return "PhobosJammer_CoversAll".Translate().Resolve();
        var picked = jammer.Bands.ToList();
        if (picked.Remove(band))
        {
            jammer.SetBands(picked);
            return null;
        }
        if (picked.Count >= jammer.Props.mostBands)
            return "PhobosJammer_MostBands".Translate(jammer.Props.mostBands.Named("COUNT")).Resolve();
        picked.Add(band);
        jammer.SetBands(picked);
        return null;
    }

    /// <summary>Its heat on its rare tick: rising while it sends, falling otherwise; at its limit it rests until cooled, and the player is told.</summary>
    internal static void TickRare(CompJammer jammer)
    {
        const float hourTicks = GenDate.TicksPerHour;
        float heat = jammer.Heat;
        bool sends = jammer.Live;
        heat += sends ? GenTicks.TickRareInterval / (jammer.HoursToHot * hourTicks) : -GenTicks.TickRareInterval / (jammer.Props.hoursToCool * hourTicks);
        heat = Mathf.Clamp01(heat);
        // Radio 0.263.0 (JAM4): a follower listens while it has power, sending or not.
        if (jammer.Following && jammer.HasPower) Follow(jammer);
        // Radio 0.325.0 (JAM5): the protected gap finds the colony's own nets by itself (the owner: "everything's automated by computers").
        // Seen in play (Radio 0.325.0, row 2025): an amplifier stage or cooling at work, with what they make of its watts and hours.
        if (sends && (jammer.DrawFactor != 1f || jammer.HoursToHot != jammer.Props.hoursToHot) && Seen.Wants("radio.jammer-upgraded", jammer.parent))
            Seen.Note("radio.jammer-upgraded", jammer.parent, jammer.Watts.ToString("0") + " W, " + jammer.HoursToHot.ToString("0") + " h to hot", null,
                new[] { new KeyValuePair<string, double>("watts", jammer.Watts), new KeyValuePair<string, double>("hoursToHot", jammer.HoursToHot) });
        if (jammer.GapNotchDb > 0f)
        {
            jammer.SetGapSteps(sends ? OurPlaces(jammer.parent.Map) : 0UL);
            if (jammer.GapSteps != 0 && Seen.Wants("radio.jammer-gap", jammer.parent))
                Seen.Note("radio.jammer-gap", jammer.parent, CompJammer.PlacesIn(jammer.GapSteps) + " of our nets kept clear", null,
                    new[] { new KeyValuePair<string, double>("notchDb", jammer.GapNotchDb) });
        }
        bool rest = jammer.Resting;
        if (!rest && heat >= 1f)
        {
            rest = true;
            Messages.Message("PhobosJammer_Rests".Translate(jammer.parent.LabelShort.Named("JAMMER")), jammer.parent, MessageTypeDefOf.NeutralEvent, historical: false);
            if (Seen.Wants("radio.jammer-rest", jammer.parent)) Seen.Note("radio.jammer-rest", jammer.parent, jammer.HoursToHot.ToString("0") + " h to hot");
        }
        else if (rest && heat <= jammer.Props.restUntil) rest = false;
        jammer.SetHeat(heat, rest);
    }

    /// <summary>The jammer's inspect lines: what it covers, whether it sends, and its heat.</summary>
    internal static string InspectText(CompJammer jammer)
    {
        var text = new StringBuilder();
        text.Append(jammer.Spot ? SpotText(jammer) : jammer.Props.picksBands
            ? jammer.Bands.Count == 0 ? "PhobosJammer_NoBands".Translate().Resolve() : "PhobosJammer_Covers".Translate(BandNames(jammer.Bands).Named("BANDS")).Resolve()
            : "PhobosJammer_CoversEverything".Translate().Resolve());
        if (jammer.Following) text.Append('\n').Append("PhobosJammer_Following".Translate(BandNames(jammer.Bands).Named("BANDS")).Resolve());
        text.Append('\n');
        string state = jammer.Resting ? "PhobosJammer_StateResting".Translate().Resolve()
            : !jammer.HasPower ? "PhobosJammer_StateNoPower".Translate().Resolve()
            : jammer.Live ? "PhobosJammer_StateSending".Translate(jammer.Watts.ToString("N0").Named("WATTS")).Resolve()
            : "PhobosJammer_StateStandby".Translate().Resolve();
        text.Append(state).Append('\n');
        text.Append("PhobosJammer_Heat".Translate(jammer.Heat.ToStringPercent().Named("HEAT")).Resolve());
        if (jammer.Aimed) text.Append('\n').Append("PhobosJammer_Beam".Translate(BearingText(jammer.BeamBearing).Named("BEARING"), jammer.BeamDbi.ToString("0").Named("GAIN")).Resolve());
        if (jammer.RadarCells > 0f) text.Append('\n').Append("PhobosJammer_RadarReach".Translate(jammer.RadarCells.ToString("0").Named("CELLS"), jammer.RadarTiles.ToString("0.#").Named("TILES")).Resolve());
        if (jammer.GapNotchDb > 0f) text.Append('\n').Append("PhobosJammer_Gap".Translate(CompJammer.PlacesIn(jammer.GapSteps).Named("COUNT"), jammer.GapShare.ToStringPercent().Named("SHARE")).Resolve());
        if (jammer.OverPrinting) text.Append('\n').Append("PhobosJammer_OverPrintingNow".Translate().Resolve());
        if (JammerHunters.InspectLine(jammer.Hunt, jammer.parent, jammer: true) is { } hunted) text.Append('\n').Append(hunted);
        return text.ToString();
    }

    // ---- Slice 20 (Radio 0.325.0): aimed, radar, over-printing, the gap ----

    /// <summary>How far one press turns an aimed jammer's beam, in degrees: sixteen points of the compass [authored].</summary>
    public const float BeamStep = 22.5f;

    /// <summary>Turns an aimed jammer's beam by steps, clockwise for a positive number (JAM6). Null when done; the reason when refused.</summary>
    public static string? TurnBeam(CompJammer jammer, int steps)
    {
        if (!jammer.Aimed) return "PhobosJammer_BeamNeedsArray".Translate().Resolve();
        jammer.SetBearing((float)BeamRule.Normalise(jammer.BeamBearing + steps * BeamStep));
        if (Seen.Wants("radio.jammer-beam", jammer.parent))
            Seen.Note("radio.jammer-beam", jammer.parent, BearingText(jammer.BeamBearing), null, new[] { new KeyValuePair<string, double>("bearing", jammer.BeamBearing) });
        return null;
    }

    /// <summary>A bearing as players read it: degrees and the compass point.</summary>
    public static string BearingText(float bearing)
    {
        string[] points = { "N", "NNE", "NE", "ENE", "E", "ESE", "SE", "SSE", "S", "SSW", "SW", "WSW", "W", "WNW", "NW", "NNW" };
        int point = Mathf.RoundToInt(bearing / BeamStep) % points.Length;
        return bearing.ToString("000") + "\u00B0 " + points[point];
    }

    /// <summary>The bearing from a jammer's cell to another, degrees clockwise from north (the map's +z), for the beam's gain toward it.</summary>
    public static double BearingTo(IntVec3 from, IntVec3 to) => BeamRule.Normalise(System.Math.Atan2(to.x - from.x, to.z - from.z) * 180.0 / System.Math.PI);

    /// <summary>Switches a jammer with the spot exciter to over-print a pirate or propaganda station with our own broadcast, or back to noise (JAM10).</summary>
    public static string? ToggleOverPrint(CompJammer jammer)
    {
        if (!jammer.Props.picksBands) return "PhobosJammer_CoversAll".Translate().Resolve();
        if (!jammer.OverPrinting && !jammer.SpotFitted) return "PhobosJammer_SpotNeedsExciter".Translate().Resolve();
        jammer.SetOverPrinting(!jammer.OverPrinting);
        return null;
    }

    /// <summary>
    /// Whether a live over-printing jammer on this map covers a station on the air at this band and place (JAM10): its spot on it, or the
    /// whole band picked. Listeners then hear ours instead, which counts as the evening's counter-broadcast. Cost: a walk of the jammers, once
    /// an hour per station in the broadcast hours.
    /// </summary>
    public static CompJammer? OverPrints(Map map, BandDef band, in BandPlace place)
    {
        for (int i = 0; i < all.Count; i++)
        {
            CompJammer jammer = all[i];
            if (jammer.parent.Map != map || !jammer.Live || !jammer.OverPrinting) continue;
            if (jammer.Spot ? SpotReaches(jammer, band, place) : jammer.Bands.Contains(band)) return jammer;
        }
        return null;
    }

    /// <summary>
    /// The colony's own nets' places on a map, one bit a place, for the protected gap (JAM5): every powered station of ours the net counted.
    /// Read at the jammer's rare tick, never inside the noise snapshot (which the net's own pass makes).
    /// </summary>
    static ulong OurPlaces(Map map)
    {
        ulong steps = 0;
        IReadOnlyList<CompRadio> stations = RadioNet.For(map).Stations;
        for (int i = 0; i < stations.Count; i++)
            if (stations[i].parent.Faction == Faction.OfPlayer) steps |= 1UL << Mathf.Clamp(BandPlaces.Step(stations[i]), 0, 63);
        return steps;
    }

    /// <summary>
    /// How far another faction's radar at <paramref name="site"/> still sees a traveller near one of the player's homes through a radar jammer
    /// there (JAM7, with the burn-through sum, RD5), in world tiles; infinite where none covers it. The field is the jammer's radius in tiles
    /// around its home; a traveller outside every field is not hidden. Cost: a walk of the jammers, only when another faction's radar is asked
    /// about one of the player's aircraft.
    /// </summary>
    public static double RadarSeesThroughTiles(PlanetTile site, PlanetTile at)
    {
        double through = double.PositiveInfinity;
        for (int i = 0; i < all.Count; i++)
        {
            CompJammer jammer = all[i];
            float radius = jammer.RadarTiles;
            if (radius <= 0f || !jammer.Live || jammer.parent.Faction != Faction.OfPlayer || jammer.parent.Map is not { } map) continue;
            if (!WorldPlaces.SameLayer(map.Tile, at) || WorldPlaces.TilesApart(map.Tile, at) > radius) continue;
            through = System.Math.Min(through, BurnThroughRule.Range(WorldPlaces.TilesApart(map.Tile, site), radius));
        }
        return through;
    }

    /// <summary>The bands' short names, joined.</summary>
    public static string BandNames(IEnumerable<BandDef> list) => string.Join(", ", list.Select(static band => band.ShortLabel));

    // ---- Who is drowned ----

    /// <summary>
    /// How far the jamming here raises the noise a receiver on this band hears, in dB, against its floor without it: the same sums the radio's
    /// link budget makes (its noise snapshot; one channel's width; the call-out receiver's noise figure). 0 when no jammer reaches it.
    /// </summary>
    public static double FloorRaiseDb(Map map, IntVec3 cell, BandDef band, in BandPlace place = default)
    {
        if (!RadioMod.Settings.jammingReachesRadios) return 0.0;
        NoiseService noise = RadioNet.For(map).Noise;
        if (noise.JammerCount == 0) return 0.0;
        float metresPerCell = RadioMod.Settings.metresPerCell;
        double bandwidth = band.channelWidthHz > 0f ? band.channelWidthHz : 12500.0;
        double jamming = noise.JammingDbm(cell, metresPerCell, bandwidth, band, place);
        if (double.IsNegativeInfinity(jamming)) return 0.0;
        double floor = NoiseFloor.TotalDbm(bandwidth, RadioRulesDef.Current.callOutNoiseFigureDb, noise.LocalNoiseDbm(cell, metresPerCell));
        return NoiseFloor.WithJammingDbm(floor, jamming) - floor;
    }

    /// <summary>Whether a raise of the floor drowns a radio, by the radio's own rule.</summary>
    public static bool Drowns(double raiseDb) => raiseDb >= RadioRulesDef.Current.jammingRaisesFloorDb;
}

/// <summary>An allied town our jammers drown: which, on which bands, and for how many hours so far.</summary>
public readonly record struct DrownedTown(Settlement Town, IReadOnlyList<BandDef> Bands, int Hours);

/// <summary>
/// Allies resent our jamming (slice 14 of the 6 Dec 2026 round; "Risk and settings" in docs/development/radio-jammers.md): an allied or neutral
/// town that talks on a band one of our jammers covers, near enough for the noise to reach it, is drowned; after some hours its faction is warned of,
/// and after more it loses goodwill, a point at a time, never below the floor of the rules. Behind the setting "Allies resent our jamming", on.
/// <para>How near is a gameplay simplification, labelled: a jammer reaches a town's VHF and UHF radios over about the horizon (the neighbouring
/// tiles), and its HF radios much further, by the sky, both authored in the rules [A]. A town on a map of ours is never counted.</para>
/// <para><b>Cost:</b> once an in-game hour, and nothing unless a jammer of ours sends: then one pass over the world's settlements, each measured to
/// each sending jammer (a handful), and only those near enough asked what they talk on.</para>
/// </summary>
public sealed class GameComponent_PhobosJammedAllies : GameComponent
{
    const int CheckEvery = GenDate.TicksPerHour;

    Dictionary<Faction, int> hours = new();
    HashSet<Faction> warned = new();
    List<Faction>? keys;
    List<int>? values;
    List<Faction>? warnedList;
    // Radio 0.312.0 (MA28): factions that bear our noise until a tick, and towns that moved their radios to a clear place in the band (town ID to place).
    Dictionary<Faction, long> bearing = new();
    Dictionary<int, int> moved = new();
    List<Faction>? bearKeys;
    List<long>? bearValues;
    List<int>? movedKeys, movedValues;

    public GameComponent_PhobosJammedAllies(Game game) { }

    public static GameComponent_PhobosJammedAllies? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosJammedAllies>();

    /// <summary>How many hours a faction's towns have been drowned, near enough in a row.</summary>
    public int HoursOf(Faction faction) => hours.TryGetValue(faction, out int h) ? h : 0;

    /// <summary>The factions drowned at the last hourly count (Radio 0.314.0, MA52: a jammer's week names them).</summary>
    public IReadOnlyCollection<Faction> DrownedLast => drownedLast;
    HashSet<Faction> drownedLast = new();

    /// <summary>Whether a faction bears our noise now, persuaded by a letter (MA28): it loses no goodwill for it while it does.</summary>
    public bool Bears(Faction faction) => bearing.TryGetValue(faction, out long until) && Find.TickManager.TicksAbs < until;

    /// <summary>The faction bears our noise for so many days from now.</summary>
    public void Bear(Faction faction, float days) => bearing[faction] = Find.TickManager.TicksAbs + (long)(days * GenDate.TicksPerDay);

    /// <summary>The place a town moved its radios to, or -1.</summary>
    public int MovedStep(Settlement town) => moved.Count > 0 && moved.TryGetValue(town.ID, out int step) ? step : -1;

    /// <summary>The town moves its radios to this place in the band, for good.</summary>
    public void MoveTown(Settlement town, int step) => moved[town.ID] = step;

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % CheckEvery != 97) return;
        RadioRulesDef rules = RadioRulesDef.Current;
        var drownedNow = new HashSet<Faction>();
        var example = new Dictionary<Faction, Settlement>();
        var bandsOf = new Dictionary<Faction, IReadOnlyList<BandDef>>();
        if (RadioMod.Settings.alliesResentJamming && RadioMod.Settings.jammingReachesRadios)
        {
            foreach (DrownedTown town in Drowned(Jammers.All))
            {
                Faction faction = town.Town.Faction;
                if (!drownedNow.Add(faction)) continue;
                example[faction] = town.Town;
                bandsOf[faction] = town.Bands;
            }
        }
        JammedFriends.Hourly(drownedNow);
        // Radio 0.327.0 (slice 21): other factions take bearings on our jammers, in the same hour.
        JammerHunters.Hourly(Jammers.All);
        drownedLast = drownedNow;
        foreach (Faction faction in hours.Keys.ToList())
        {
            if (drownedNow.Contains(faction)) continue;
            int left = hours[faction] - 1;
            if (left > 0) hours[faction] = left;
            else
            {
                hours.Remove(faction);
                warned.Remove(faction);
            }
        }
        foreach (Faction faction in drownedNow)
        {
            int h = HoursOf(faction) + 1;
            hours[faction] = h;
            Settlement town = example[faction];
            if (h >= rules.jammerAlliesWarnHours && warned.Add(faction))
            {
                Messages.Message("PhobosJammer_AlliesWarned".Translate(faction.Name.Named("FACTION"), town.LabelCap.Named("TOWN")), town, MessageTypeDefOf.CautionInput, historical: true);
                if (Seen.Wants("radio.jammer-allies", null, "warned")) Seen.Note("radio.jammer-allies", null, faction.Name + ", " + town.LabelCap + ", " + h + " h", "warned");
                // Radio 0.312.0 (MA28): the drowned town writes to say so.
                JammedFriends.Write(town, h, bandsOf[faction]);
            }
            if (Bears(faction)) continue;
            int past = h - rules.jammerAlliesWarnHours;
            if (past <= 0 || past % Mathf.Max(1, rules.jammerAlliesHoursPerGoodwill) != 0) continue;
            if (faction.GoodwillWith(Faction.OfPlayer) <= rules.jammerAlliesGoodwillFloor) continue;
            faction.TryAffectGoodwillWith(Faction.OfPlayer, -1, canSendMessage: true, canSendHostilityLetter: true, reason: JammerDefOf.PhobosRadio_JammedTheirRadios);
            if (Seen.Wants("radio.jammer-allies", null, "goodwill")) Seen.Note("radio.jammer-allies", null, faction.Name + ", " + town.LabelCap + ", " + h + " h", "goodwill");
        }
    }

    /// <summary>
    /// The allied and neutral towns these jammers drown now (those of them that are the player's and send), with the bands and the hours so far:
    /// every jammer's for the hourly check, one map's for its console.
    /// </summary>
    public static List<DrownedTown> Drowned(IReadOnlyList<CompJammer> jammers)
    {
        var found = new List<DrownedTown>();
        RadioRulesDef rules = RadioRulesDef.Current;
        var sending = new List<CompJammer>();
        foreach (CompJammer jammer in jammers)
        {
            if (!jammer.Live || jammer.parent.Faction != Faction.OfPlayer || jammer.parent.Map is not { } map || !map.Tile.Valid) continue;
            sending.Add(jammer);
        }
        if (sending.Count == 0) return found;
        float reach = Mathf.Max(rules.jammerAlliesNearTiles, rules.jammerAlliesHfTiles);
        GameComponent_PhobosJammedAllies? tally = Current;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { } faction || faction.IsPlayer || faction.Hidden || faction.HostileTo(Faction.OfPlayer) || town.HasMap) continue;
            List<BandDef>? hit = null;
            List<BandDef>? talks = null;
            bool fromOrbit = false;
            foreach (CompJammer jammer in sending)
            {
                // Radio 0.260.0 (radio-from-orbit.md, OH10): a jammer in orbit falls on every town in its footprint, above HF, which the
                // ionosphere screens from it most hours [simplification].
                bool up = SpacePath.InSpace(jammer.parent.Map.Tile);
                float tiles = up ? 0f : WorldPlaces.TilesApart(jammer.parent.Map.Tile, town.Tile);
                if (up ? !SpacePath.InView(jammer.parent.Map.Tile, town.Tile) : tiles > reach) continue;
                talks ??= SettlementRadios.EndOf(town)?.End.Bands.ToList() ?? new List<BandDef>();
                foreach (BandDef band in Jammers.Covered(jammer))
                {
                    if (!talks.Contains(band) || up && band.path == BandPath.Hf) continue;
                    float most = band.path == BandPath.Hf ? rules.jammerAlliesHfTiles : rules.jammerAlliesNearTiles;
                    if (tiles > most) continue;
                    // Radio 0.248.0 (JAM8): a spot drowns the town only where its slice sits on the town's radios.
                    if (jammer.Spot && !Jammers.SpotReaches(jammer, band, BandPlaces.OfTown(town))) continue;
                    hit ??= new List<BandDef>();
                    if (!hit.Contains(band)) hit.Add(band);
                    fromOrbit |= up;
                }
            }
            if (hit == null) continue;
            found.Add(new DrownedTown(town, hit, tally?.HoursOf(faction) ?? 0));
            // Test row 2013: a jammer in orbit drowns a town below it (OH10).
            if (fromOrbit && Seen.Wants("radio.jammer-orbit")) Seen.Note("radio.jammer-orbit", null, town.LabelCap);
        }
        return found;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            hours.RemoveAll(static pair => pair.Key == null);
            warnedList = warned.Where(static f => f != null).ToList();
        }
        Scribe_Collections.Look(ref hours, "PhobosJammedAlliesHours", LookMode.Reference, LookMode.Value, ref keys, ref values);
        Scribe_Collections.Look(ref warnedList, "PhobosJammedAlliesWarned", LookMode.Reference);
        if (Scribe.mode == LoadSaveMode.Saving) bearing.RemoveAll(static pair => pair.Key == null || pair.Value < Find.TickManager.TicksAbs);
        Scribe_Collections.Look(ref bearing, "PhobosJammedAlliesBearing", LookMode.Reference, LookMode.Value, ref bearKeys, ref bearValues);
        Scribe_Collections.Look(ref moved, "PhobosJammedAlliesMoved", LookMode.Value, LookMode.Value, ref movedKeys, ref movedValues);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            hours ??= new Dictionary<Faction, int>();
            hours.RemoveAll(static pair => pair.Key == null);
            bearing ??= new Dictionary<Faction, long>();
            bearing.RemoveAll(static pair => pair.Key == null);
            moved ??= new Dictionary<int, int>();
            warned = new HashSet<Faction>(warnedList?.Where(static f => f != null) ?? Enumerable.Empty<Faction>());
        }
    }
}

[DefOf]
public static class JammerDefOf
{
    /// <summary>Why a faction's goodwill fell: our jamming drowned its town's radios (slice 14 of the 6 Dec 2026 round).</summary>
    public static HistoryEventDef PhobosRadio_JammedTheirRadios = null!;

    static JammerDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(JammerDefOf));
}
