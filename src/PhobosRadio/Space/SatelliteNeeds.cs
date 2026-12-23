using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Space;

namespace Phobos.Radio.Services;

/// <summary>What wants a satellite (SPL6 in docs/development/satellite-planner.md).</summary>
public enum SatelliteNeedKind { Home, GroundStation, Planned, Town, Aircraft, Telescope }

/// <summary>One line of the planner's needs: what it wants, and what the next day gives it (each from 0 to 1 of the day).</summary>
public sealed class SatelliteNeed
{
    public string Label = "";
    public SatelliteNeedKind Kind;
    public PlanetTile Tile = PlanetTile.Invalid;
    public PlannedPlace? Planned;
    /// <summary>A few words under the label: whom a town or an aircraft shares its satellites with, or how long a telescope can wait.</summary>
    public string Note = "";
    public bool WantsVoice = true, WantsData = true;
    public float Voice, VoiceGap, Data, DataGap, VoiceTrial = -1f, DataTrial = -1f;
    /// <summary>With a trial: whether it never comes into view here as it is aimed (for a town or an aircraft, never while its home sees it too),
    /// so it adds nothing whenever it is launched (Radio 0.547.0, LC79).</summary>
    public bool TrialNever;
    /// <summary>The home a town or an aircraft shares its satellites with, by name; empty for every other line.</summary>
    public string SharedHome = "";
    /// <summary>The longest gap it bears, as a share of the day: a telescope's memory fills after that; 1 for every other.</summary>
    public float GapLimit = 1f;
    /// <summary>
    /// For a home, while a satellite in orbit has its own fast downlink (Radio 0.418.0, RS7): what those downlinks bring it in a day and by which
    /// station, or what it lacks to hear them. Empty for every other line, and while no satellite has one.
    /// </summary>
    public string FastDown = "";
    /// <summary>Whether <see cref="FastDown"/> says the home hears no fast downlink.</summary>
    public bool FastMissing;

    /// <summary>Short of what it wants: talk less than half the day, no data at all, or a gap longer than it bears.</summary>
    public bool Short => WantsVoice && Voice < 0.5f || WantsData && (Data <= 0f || DataGap > GapLimit);
}

/// <summary>
/// The planner's needs (SPL6; slice 16 of the 6 Dec 2026 round, and its owed part on the owner's card of 6 Dec 2026, "Now"): the colony's
/// settlements, far ground stations and planned places, as in Radio 0.239.0; and since Radio 0.256.0 the <b>towns</b> mail is ordered from by
/// satellite, the colony's <b>aircraft</b> in flight and each <b>radio telescope</b> in orbit. A town or an aircraft talks home only while one
/// satellite sees both ends, so its figures are the hours the two share a satellite; a telescope sends its strips down only over a home or a
/// far ground station, and bears a gap only as long as its memory lasts.
/// <para>Cost: asked only while the planner's needs or trial view is open, every 250 ticks: each satellite's kept day of passes (a few
/// passes) over each place, and for a town or an aircraft over its home as well. Which aircraft are aloft is kept from the hourly look.</para>
/// </summary>
public static class SatelliteNeeds
{
    public static List<SatelliteNeed> Read(TrialSatellite? trial)
    {
        var needs = new List<SatelliteNeed>();
        // Radio 0.258.0 (radio-from-orbit.md, OH3): every home a satellite may serve, a home in orbit too.
        bool fast = Satellites.InOrbit().Any(static satellite => !satellite.Dead && satellite.DownlinkRadio != null);
        foreach (Map map in Find.Maps)
            if (SatelliteSky.HomeUnder(map) && map.Parent is { } home)
            {
                SatelliteNeed line = Over(new SatelliteNeed { Label = home.LabelCap, Kind = SatelliteNeedKind.Home, Tile = map.Tile }, trial);
                if (fast) FastDown(line, map);
                needs.Add(line);
            }
        foreach (IGroundSite site in GroundStations.Sites())
            if (site is WorldObject place) needs.Add(Over(new SatelliteNeed { Label = place.LabelCap, Kind = SatelliteNeedKind.GroundStation, Tile = place.Tile, WantsVoice = false }, trial));
        Towns(needs, trial);
        Planned(needs, trial);
        Aircraft(needs, trial);
        Telescopes(needs);
        return needs;
    }

    // ---- Places that need it themselves ----

    /// <summary>A place's own day: talk by the satellites that relay calls, mail and data by those that carry it, and the same with the trial satellite.</summary>
    static SatelliteNeed Over(SatelliteNeed line, TrialSatellite? trial)
    {
        var talk = new List<KitSpan>();
        var data = new List<KitSpan>();
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            if (satellite.Dead || SatelliteSky.Track(satellite, line.Tile) is not { } track) continue;
            Add(satellite.Payload, SpansOver(track, SatelliteSky.Clock(satellite), double.NegativeInfinity, Color.white), talk, data);
        }
        List<KitSpan>? ghost = trial?.Track(line.Tile) is { } trialTrack ? SpansOver(trialTrack, SteadyClock(trial), double.NegativeInfinity, Color.white) : null;
        return Sum(line, talk, data, trial, ghost);
    }

    /// <summary>
    /// What the fast downlinks of the satellites in orbit bring a home in a day (Radio 0.418.0, RS7), so the planner shows where a dish would earn
    /// its keep: the sum of each one's day by the station that hears it best, or the gear the home lacks. Read with the needs, every 250 ticks
    /// while the view is open; each downlink's figures are <see cref="SatelliteSky.Downlink"/>'s, kept there.
    /// </summary>
    static void FastDown(SatelliteNeed line, Map home)
    {
        double bits = 0, most = 0;
        Thing? best = null;
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            if (satellite.Dead || satellite.DownlinkRadio == null || SatelliteSky.Downlink(satellite, home) is not { Sky: { DayDownBits: > 0 } sky, Station: { } station }) continue;
            bits += sky.DayDownBits;
            if (sky.DayDownBits > most) (most, best) = (sky.DayDownBits, station);
        }
        line.FastMissing = best == null;
        line.FastDown = best == null ? "PhobosRadioSky_FastDownNone".Translate(line.Label.Named("HOME")).Resolve()
            : "PhobosSatPlan_NeedFast".Translate(RadioData.Size(bits).Named("SIZE"), best.LabelShort.Named("STATION")).Resolve();
    }

    // ---- Two ends that must see one satellite ----

    /// <summary>
    /// The towns mail is ordered from regularly, where no ground way joins them to the home that orders: talk and data while that town and
    /// the home see one satellite at once [A]. A way through two satellites is not counted.
    /// </summary>
    static void Towns(List<SatelliteNeed> needs, TrialSatellite? trial)
    {
        var seen = new HashSet<Settlement>();
        foreach (MailOrder order in MailOrders.Orders)
        {
            if (order is not { town: { Destroyed: false } town, home: { Destroyed: false } home } || !seen.Add(town) || home.HasMap && SatelliteMail.Joined(home.Map, town)) continue;
            needs.Add(Shared(new SatelliteNeed { Label = town.LabelCap, Kind = SatelliteNeedKind.Town, Tile = town.Tile }, home, trial));
        }
    }

    /// <summary>The player's planned places; one picked on another faction's town is that town, sharing satellites with the nearest home.</summary>
    static void Planned(List<SatelliteNeed> needs, TrialSatellite? trial)
    {
        if (WorldComponent_PhobosSatellitePlans.Current is not { } plans) return;
        foreach (PlannedPlace planned in plans.Places)
        {
            var line = new SatelliteNeed { Label = planned.label, Kind = SatelliteNeedKind.Planned, Tile = planned.tile, Planned = planned, WantsVoice = planned.voice, WantsData = planned.data };
            if (TownAt(planned.tile) is { } town && NearestHome(town.Tile) is { } home)
            {
                line.Label = town.LabelCap;
                needs.Add(Shared(line, home, trial));
            }
            else needs.Add(Over(line, trial));
        }
    }

    /// <summary>The colony's aircraft in flight, from the hourly look: talk home while the aircraft, where it is now, and its home see one satellite [A].</summary>
    static void Aircraft(List<SatelliteNeed> needs, TrialSatellite? trial)
    {
        foreach (HeardTrack track in LastHeard.Aloft())
        {
            if (track.about is not { Destroyed: false } at || (track.home is { Destroyed: false } heard ? heard : NearestHome(at.Tile)) is not { } home) continue;
            needs.Add(Shared(new SatelliteNeed { Label = track.name, Kind = SatelliteNeedKind.Aircraft, Tile = at.Tile, WantsData = false }, home, trial));
        }
    }

    static SatelliteNeed Shared(SatelliteNeed line, WorldObject home, TrialSatellite? trial)
    {
        line.SharedHome = home.LabelCap;
        line.Note = "PhobosSatPlan_NeedWith".Translate(home.LabelCap.Named("HOME")).Resolve();
        var talk = new List<KitSpan>();
        var data = new List<KitSpan>();
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            if (satellite.Dead || SatelliteSky.Track(satellite, line.Tile) is not { } there || SatelliteSky.Track(satellite, home.Tile) is not { } here) continue;
            double clock = SatelliteSky.Clock(satellite);
            Add(satellite.Payload, Both(there, here, clock, double.NegativeInfinity), talk, data);
        }
        List<KitSpan>? ghost = trial?.Track(line.Tile) is { } trialThere && trial.Track(home.Tile) is { } trialHere
            ? Both(trialThere, trialHere, SteadyClock(trial), double.NegativeInfinity) : null;
        return Sum(line, talk, data, trial, ghost);
    }

    /// <summary>
    /// The trial's clock for what it would give in a whole day once it is up (Radio 0.547.0; LC66 in docs/development/launch-control.md, the
    /// owner's card of 23 Dec 2026: "A whole day once it is up"), as a best time's hours are measured (<see cref="LaunchWindowRule.SteadyClock"/>).
    /// Before, a trial was counted only after its launch within the next day, so one set a day ahead read "+0 h" at every place.
    /// </summary>
    static double SteadyClock(TrialSatellite trial) => LaunchWindowRule.SteadyClock(Find.TickManager.TicksAbs, trial.LaunchTick, GenDate.TicksPerDay);

    static List<KitSpan> Both(SkyTrack there, SkyTrack here, double clock, double earliest) =>
        KitTimeStrip.Overlap(SpansOver(there, clock, earliest, Color.white), SpansOver(here, clock, earliest, Color.white), Color.white);

    // ---- Telescopes ----

    /// <summary>Each radio telescope in orbit: the hours it is over a home or a far ground station to send its strips down, and the gap its memory bears.</summary>
    static void Telescopes(List<SatelliteNeed> needs)
    {
        var downs = new List<PlanetTile>();
        foreach (Map map in Find.Maps)
            if (SatelliteSky.HomeUnder(map)) downs.Add(map.Tile);
        foreach (IGroundSite site in GroundStations.Sites())
            if (site is WorldObject place) downs.Add(place.Tile);
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
        {
            if (satellite.Dead || satellite.Payload.telescope is not { } telescope) continue;
            var spans = new List<KitSpan>();
            foreach (PlanetTile tile in downs)
                if (SatelliteSky.Track(satellite, tile) is { } track) spans.AddRange(SpansOver(track, SatelliteSky.Clock(satellite), double.NegativeInfinity, Color.white));
            float bears = (float)(SkySurveyRule.HoursItHolds(satellite.Payload.MemoryBits, telescope.StripBits, telescope.hoursPerStrip) / GenDate.HoursPerDay);
            var line = new SatelliteNeed
            {
                Label = satellite.LabelCap, Kind = SatelliteNeedKind.Telescope, WantsVoice = false, GapLimit = Mathf.Min(1f, bears),
                Note = "PhobosSatPlan_NeedTelescope".Translate(bears.ToString("0.#").Named("DAYS")).Resolve(),
                Data = KitTimeStrip.Covered(spans), DataGap = KitTimeStrip.LongestGap(spans),
            };
            needs.Add(line);
        }
    }

    // ---- Sums ----

    static void Add(PhobosSatellitePayload payload, List<KitSpan> spans, List<KitSpan> talk, List<KitSpan> data)
    {
        if (payload.relaysCalls) talk.AddRange(spans);
        if (payload.CarriesData) data.AddRange(spans);
    }

    static SatelliteNeed Sum(SatelliteNeed line, List<KitSpan> talk, List<KitSpan> data, TrialSatellite? trial, List<KitSpan>? ghost)
    {
        (line.Voice, line.VoiceGap) = (KitTimeStrip.Covered(talk), KitTimeStrip.LongestGap(talk));
        (line.Data, line.DataGap) = (KitTimeStrip.Covered(data), KitTimeStrip.LongestGap(data));
        if (trial == null) return line;
        if (ghost == null)
        {
            line.TrialNever = true;
            return line;
        }
        if (trial.Payload.relaysCalls) line.VoiceTrial = KitTimeStrip.Covered(talk.Concat(ghost).ToList());
        if (trial.Payload.CarriesData) line.DataTrial = KitTimeStrip.Covered(data.Concat(ghost).ToList());
        return line;
    }

    static Settlement? TownAt(PlanetTile tile) => Find.WorldObjects.SettlementAt(tile) is { Destroyed: false, Faction: { IsPlayer: false } } town ? town : null;

    static WorldObject? NearestHome(PlanetTile tile) => Find.WorldObjects.Settlements
        .Where(static home => home.Faction == Faction.OfPlayer && WorldPlaces.OnSurface(home.Tile))
        .OrderBy(home => WorldPlaces.TilesApart(home.Tile, tile)).FirstOrDefault();

    /// <summary>
    /// A track's passes over the next day as spans of it, starting at its clock now (<paramref name="start"/>) and never before its clock reads
    /// <paramref name="earliest"/> (a trial satellite's launch). Moved here from the planner window (Radio 0.256.0).
    /// </summary>
    public static List<KitSpan> SpansOver(SkyTrack track, double start, double earliest, Color colour) =>
        SpaceCover.SpansOver(track, start, earliest, colour);
}
