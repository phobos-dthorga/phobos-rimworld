using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;

namespace Phobos.Radio.Services;

/// <summary>
/// A satellite tried in the planner before it is built (slice 16 of the 6 Dec 2026 round; SPL8 in docs/development/satellite-planner.md): a
/// kind, a silo, a heading and a launch time. Its orbit is worked out by the same rules as a real one's (<see cref="SatelliteOrbitRule"/>,
/// <see cref="SatelliteSky.TrackFor"/>), from the silo's tile at the launch time, so its track and cover are what a launch then would give.
/// Never saved: it lives while the planner is open [A]; saved plans are SPL11.
/// </summary>
public sealed class TrialSatellite
{
    /// <summary>How far one press turns the heading, in degrees [authored].</summary>
    public const float HeadingStep = 15f;

    public ThingDef Kind { get; private set; }
    public Building Silo { get; private set; }
    public float HeadingDegrees { get; private set; }
    /// <summary>For a geostationary one: how far east of the silo's longitude it stands, in degrees (SPL13).</summary>
    public float SlotDegrees { get; private set; }
    /// <summary>When it would launch, in absolute ticks.</summary>
    public long LaunchTick { get; private set; }
    /// <summary>Raised each time anything about it changes, so what was worked out from it is worked out again.</summary>
    public int Version { get; private set; }

    Vec3 u, v;
    readonly Dictionary<PlanetTile, SkyTrack?> tracks = new();

    public TrialSatellite(ThingDef kind, Building silo)
    {
        Kind = kind;
        Silo = silo;
        LaunchTick = Find.TickManager.TicksAbs;
        Plan();
    }

    public PhobosSatellitePayload Payload => PhobosSatellitePayload.Of(Kind);
    public bool Geostationary => Payload.Kind.geostationary;
    public double HeightMetres => Payload.Kind.heightMetres > 0f ? Payload.Kind.heightMetres : RadioRulesDef.Current.orbitHeightMetres;
    public PlanetTile SiloTile => Silo.Map?.Tile ?? PlanetTile.Invalid;

    public void SetKind(ThingDef kind) => Change(() => Kind = kind);
    public void SetSilo(Building silo) => Change(() => Silo = silo);
    public void Turn(float degrees) => Change(() => HeadingDegrees = ((HeadingDegrees + degrees) % 360f + 360f) % 360f);
    public void SetHeading(float degrees) => Change(() => HeadingDegrees = (degrees % 360f + 360f) % 360f);

    /// <summary>Moves a geostationary slot east or west, within the rules' reach of the silo.</summary>
    public void Slide(float degrees)
    {
        float reach = RadioRulesDef.Current.satelliteGeoSlotReachDegrees;
        Change(() => SlotDegrees = Mathf.Clamp(SlotDegrees + degrees, -reach, reach));
    }

    /// <summary>Launches at a moment, keeping the rest (the window search, SPL9).</summary>
    public void SetLaunch(long ticksAbs) => Change(() => LaunchTick = System.Math.Max(Find.TickManager.TicksAbs, ticksAbs));

    /// <summary>Its orbit's inclination, in degrees (SPL12): never below the silo's latitude.</summary>
    public float InclinationDegrees => Geostationary ? 0f : (float)(SatelliteOrbitRule.InclinationRadians(u, v) * Mathf.Rad2Deg);

    /// <summary>Moves the launch by whole hours, never before now.</summary>
    public void Shift(int hours) => Change(() => LaunchTick = System.Math.Max(Find.TickManager.TicksAbs, LaunchTick + (long)hours * GenDate.TicksPerHour));

    /// <summary>Hours from now to the launch, 0 once it is due.</summary>
    public float HoursAway => Mathf.Max(0f, (LaunchTick - Find.TickManager.TicksAbs) / (float)GenDate.TicksPerHour);

    void Change(System.Action change)
    {
        change();
        Plan();
    }

    void Plan()
    {
        tracks.Clear();
        Version++;
        if (!SiloTile.Valid) return;
        Vector3 over = Find.WorldGrid.GetTileCenter(SiloTile).normalized;
        (u, v) = SatelliteOrbitRule.Plane(WorldObject_PhobosSatellite.ToVec(over), HeadingDegrees * Mathf.Deg2Rad);
        // Geostationary: over the equator at the silo's longitude, as a real launch puts it.
        if (Geostationary) u = WorldObject_PhobosSatellite.ToVec(WorldObject_PhobosSatellite.GeoSlot(over, SlotDegrees));
    }

    /// <summary>Its clock at an absolute tick: ticks since its launch, below 0 before it.</summary>
    public double Clock(long ticksAbs) => ticksAbs - LaunchTick;

    /// <summary>Where it would stand at an absolute tick (at its launch point before the launch).</summary>
    public Vector3 DirectionAt(long ticksAbs)
    {
        if (Geostationary) return WorldObject_PhobosSatellite.ToUnity(u);
        long since = System.Math.Max(0L, ticksAbs - LaunchTick);
        double phase = SatelliteOrbitRule.Phase(since, Satellites.LapTicks);
        return WorldObject_PhobosSatellite.ToUnity(SatelliteOrbitRule.Direction(u, v, phase, SatelliteOrbitRule.TurnRadians(since, GenDate.TicksPerDay)));
    }

    /// <summary>Its way across a tile's sky, worked out once for each version.</summary>
    public SkyTrack? Track(PlanetTile tile)
    {
        bool up = SpacePath.InSpace(tile);
        if (!tile.Valid || !SiloTile.Valid || !up && !Phobos.Framework.WorldMap.WorldPlaces.OnSurface(tile)) return null;
        if (tracks.TryGetValue(tile, out SkyTrack? track)) return track;
        // Radio 0.258.0 (OH3): over a home in orbit, by crosslink, as a real satellite's.
        return tracks[tile] = up
            ? SatelliteSky.TrackFromOrbit(tile, Geostationary, WorldObject_PhobosSatellite.ToUnity(u), u, v, HeightMetres, 0.0, Satellites.LapTicks)
            : SatelliteSky.TrackFor(tile, Geostationary, WorldObject_PhobosSatellite.ToUnity(u), u, v, HeightMetres, 0.0, Satellites.LapTicks);
    }
}

/// <summary>
/// When to launch (slice 17 of the 6 Dec 2026 round; SPL9 in docs/development/satellite-planner.md). A satellite's track over the ground is
/// fixed by its silo and heading alone: the planet turns under it from its launch, so launching later only moves its passes later in the day.
/// So a window is about the satellites already up: the time of day whose passes fill the most of a place's gaps. Each day has the same windows.
/// <para>Cost: when asked only. One track for the heading tried (a day's passes, as for any satellite), then one walk of its passes for each
/// step through the day (96 at 15 minutes); the best heading tries 24 headings.</para>
/// </summary>
public static class LaunchWindows
{
    /// <summary>
    /// One window: when, the hours a day the place would then be covered with its longest gap, and the hours the trial satellite alone would
    /// cover there (Radio 0.316.0: with the place already covered all day, every window read "24 h, gap 0", and only these tell them apart).
    /// </summary>
    public readonly record struct Window(long Tick, float CoveredHours, float GapHours, float OwnHours);

    /// <summary>
    /// What already covers a place, before any launch (Radio 0.316.0; the owner, 7 Dec 2026, saw every window read "24 h, gap 0" over Amber
    /// Anchorage, which a geostationary satellite covered all day): the hours a day the satellites up now cover it, carrying the same
    /// (talk or data), and those of them that never set there.
    /// </summary>
    public readonly record struct Before(float CoveredHours, IReadOnlyList<string> NeverSet)
    {
        /// <summary>Whether it is covered all day already, so a launch can add no hours there.</summary>
        public bool AllDay => CoveredHours >= 24f - 0.05f;
    }

    /// <summary>What already covers a place for talk or data, before any launch.</summary>
    public static Before Already(PlanetTile place, bool data)
    {
        var never = new List<string>();
        foreach (WorldObject_PhobosSatellite satellite in Carrying(data))
            if (SatelliteSky.Track(satellite, place) is { Always: true }) never.Add(satellite.Label);
        return new Before((float)Phobos.Framework.Rules.SpanRule.Covered(OthersOver(place, data)) * 24f, never);
    }

    /// <summary>
    /// The best times over the next day to launch the trial satellite for a place, best first, at least an hour apart: by the hours covered
    /// together with the satellites already up that carry the same (talk or data), then the shorter longest gap, then the more hours the
    /// trial covers by itself.
    /// </summary>
    public static List<Window> For(TrialSatellite trial, PlanetTile place, bool data, int most = 3)
    {
        var windows = new List<Window>();
        if (trial.Track(place) is not { } track) return windows;
        List<(double, double)> others = OthersOver(place, data);
        RadioRulesDef rules = RadioRulesDef.Current;
        int day = GenDate.TicksPerDay, step = System.Math.Max(1, rules.satelliteWindowStepMinutes) * GenDate.TicksPerHour / 60;
        long now = Find.TickManager.TicksAbs;
        var all = new List<Window>();
        for (int at = 0; at < day; at += step)
        {
            // Launched "at" ticks from now and up for a long while: its passes over the day from now, as they will stand each day.
            (float covered, float gap, float own) = With(others, track, day - at);
            all.Add(new Window(now + at, covered * 24f, gap * 24f, own * 24f));
        }
        foreach (Window window in all.OrderByDescending(static w => System.Math.Round(w.CoveredHours, 1)).ThenBy(static w => w.GapHours)
            .ThenByDescending(static w => System.Math.Round(w.OwnHours, 1)).ThenBy(static w => w.Tick))
        {
            if (windows.Any(w => System.Math.Abs(w.Tick - window.Tick) < GenDate.TicksPerHour)) continue;
            windows.Add(window);
            if (windows.Count >= most) break;
        }
        return windows;
    }

    /// <summary>The heading, in steps of the trial's, that covers the place most, with its best window; the trial is left at that heading.</summary>
    public static float BestHeading(TrialSatellite trial, PlanetTile place, bool data)
    {
        float best = trial.HeadingDegrees, bestHours = -1f, bestGap = float.MaxValue, bestOwn = -1f;
        for (float heading = 0f; heading < 360f; heading += TrialSatellite.HeadingStep)
        {
            trial.SetHeading(heading);
            if (For(trial, place, data, 1) is not { Count: > 0 } found) continue;
            Window window = found[0];
            // Radio 0.316.0: where every heading leaves the place covered alike (covered all day already), the one the trial covers most by itself wins.
            bool same = System.Math.Abs(window.CoveredHours - bestHours) <= 0.05f;
            if (window.CoveredHours > bestHours + 0.05f || same && window.GapHours < bestGap - 0.05f
                || same && System.Math.Abs(window.GapHours - bestGap) <= 0.05f && window.OwnHours > bestOwn + 0.05f)
                (best, bestHours, bestGap, bestOwn) = (heading, window.CoveredHours, window.GapHours, window.OwnHours);
        }
        trial.SetHeading(best);
        return best;
    }

    static IEnumerable<WorldObject_PhobosSatellite> Carrying(bool data) =>
        Satellites.InOrbit().Where(s => !s.Dead && (data ? s.Payload.CarriesData : s.Payload.relaysCalls));

    static List<(double, double)> OthersOver(PlanetTile place, bool data)
    {
        var spans = new List<(double, double)>();
        double day = GenDate.TicksPerDay;
        foreach (WorldObject_PhobosSatellite satellite in Carrying(data))
        {
            if (SatelliteSky.Track(satellite, place) is not { } track) continue;
            AddPasses(spans, track, SatelliteSky.Clock(satellite), day);
        }
        return spans;
    }

    static (float Covered, float Gap, float Own) With(List<(double, double)> others, SkyTrack track, double clockNow)
    {
        var own = new List<(double, double)>();
        AddPasses(own, track, clockNow, GenDate.TicksPerDay);
        var spans = new List<(double, double)>(others);
        spans.AddRange(own);
        return ((float)Phobos.Framework.Rules.SpanRule.Covered(spans), (float)Phobos.Framework.Rules.SpanRule.LongestGap(spans),
            (float)Phobos.Framework.Rules.SpanRule.Covered(own));
    }

    /// <summary>A track's passes over the day from its clock now, as shares of the day.</summary>
    static void AddPasses(List<(double, double)> spans, SkyTrack track, double start, double day)
    {
        if (track.Always)
        {
            spans.Add((0.0, 1.0));
            return;
        }
        double end = start + day, at = start;
        for (int guard = 0; guard < 256; guard++)
        {
            SkyPass pass = track.PassOf(at);
            if (pass.Rises >= end || pass.Sets <= at) break;
            spans.Add(((System.Math.Max(pass.Rises, start) - start) / day, (System.Math.Min(pass.Sets, end) - start) / day));
            at = pass.Sets + 1.0;
        }
    }
}

/// <summary>
/// A launch the player planned (slice 17 of the 6 Dec 2026 round; SPL11): a kind, a silo, a heading or a geostationary slot, and the window,
/// kept with the save. A letter comes before the window; with its order on, the silo launches at the window if it is loaded with that kind and
/// can launch, and otherwise a message says why and the plan waits for the same window the next day.
/// </summary>
public sealed class PlannedLaunch : IExposable
{
    public ThingDef? kind;
    public Building? silo;
    public float headingDegrees;
    public float slotDegrees;
    public long tick;
    public bool order;
    public bool lettered;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref kind, "PhobosSatLaunch_Kind");
        Scribe_References.Look(ref silo, "PhobosSatLaunch_Silo");
        Scribe_Values.Look(ref headingDegrees, "PhobosSatLaunch_Heading");
        Scribe_Values.Look(ref slotDegrees, "PhobosSatLaunch_Slot");
        Scribe_Values.Look(ref tick, "PhobosSatLaunch_Tick");
        Scribe_Values.Look(ref order, "PhobosSatLaunch_Order");
        Scribe_Values.Look(ref lettered, "PhobosSatLaunch_Lettered");
    }
}

/// <summary>A place the colony plans to need a satellite over (SPL6): a tile picked on the globe and what it will need. The player's own data, saved.</summary>
public sealed class PlannedPlace : IExposable
{
    public PlanetTile tile = PlanetTile.Invalid;
    public string label = "";
    public bool voice = true;
    public bool data;

    public void ExposeData()
    {
        Scribe_Values.Look(ref tile, "PhobosSatPlace_Tile", PlanetTile.Invalid);
        Scribe_Values.Look(ref label, "PhobosSatPlace_Label", "");
        Scribe_Values.Look(ref voice, "PhobosSatPlace_Voice", true);
        Scribe_Values.Look(ref data, "PhobosSatPlace_Data", false);
    }
}

/// <summary>
/// The satellite planner's saved plans (slice 16 of the 6 Dec 2026 round; SPL6): the places the player plans to need a satellite over. Safe to
/// add to a running save (the game makes it on load); removing the mod leaves only these entries behind, which the game drops.
/// </summary>
public sealed class WorldComponent_PhobosSatellitePlans : WorldComponent
{
    List<PlannedPlace> places = new();
    List<PlannedLaunch> launches = new();

    /// <summary>How often planned launches are looked at, in ticks.</summary>
    const int LookTicks = 250;

    public WorldComponent_PhobosSatellitePlans(World world) : base(world) { }

    public IReadOnlyList<PlannedLaunch> Launches => launches;

    /// <summary>Plans the trial satellite's launch at a window (SPL11).</summary>
    public PlannedLaunch Plan(TrialSatellite trial, long tick)
    {
        var launch = new PlannedLaunch { kind = trial.Kind, silo = trial.Silo, headingDegrees = trial.HeadingDegrees, slotDegrees = trial.SlotDegrees, tick = tick };
        launches.Add(launch);
        launches.SortBy(static l => l.tick);
        if (Seen.Wants("radio.satellite-plan-added")) Seen.Note("radio.satellite-plan-added", trial.Silo, trial.Kind.label);
        return launch;
    }

    public void Remove(PlannedLaunch launch) => launches.Remove(launch);

    /// <summary>
    /// Looks at the planned launches every <see cref="LookTicks"/>: a letter before each window, and at the window a launch by order, or the
    /// plan carried to the same window the next day. Cost: nothing with none planned; a short walk of the list otherwise.
    /// </summary>
    public override void WorldComponentTick()
    {
        if (launches.Count == 0 || Find.TickManager.TicksGame % LookTicks != 0) return;
        long now = Find.TickManager.TicksAbs;
        RadioRulesDef rules = RadioRulesDef.Current;
        for (int i = launches.Count - 1; i >= 0; i--)
        {
            PlannedLaunch launch = launches[i];
            if (launch.silo is not { Spawned: true } silo || launch.kind == null)
            {
                Messages.Message("PhobosSatPlan_LaunchGone".Translate(), MessageTypeDefOf.NeutralEvent, false);
                launches.RemoveAt(i);
                continue;
            }
            if (!launch.lettered && now >= launch.tick - (long)(rules.satelliteWindowLetterHours * GenDate.TicksPerHour))
            {
                launch.lettered = true;
                Find.LetterStack.ReceiveLetter("PhobosSatPlan_WindowLabel".Translate(launch.kind.LabelCap.Named("KIND")),
                    (launch.order ? "PhobosSatPlan_WindowOrdered" : "PhobosSatPlan_Window").Translate(launch.kind.LabelCap.Named("KIND"), silo.Map.Parent.LabelCap.Named("PLACE"),
                        ((launch.tick - now) / (float)GenDate.TicksPerHour).ToString("0.#").Named("HOURS")), LetterDefOf.NeutralEvent, silo);
                if (Seen.Wants("radio.satellite-plan-letter")) Seen.Note("radio.satellite-plan-letter", silo, launch.kind.label);
            }
            if (now < launch.tick) continue;
            if (launch.order)
            {
                string? why = Satellites.LaunchRefusal(silo)
                    ?? (silo.GetComp<CompSatelliteSilo>()?.LoadedKind != launch.kind ? "PhobosSatPlan_WrongKind".Translate(launch.kind.LabelCap.Named("KIND")).Resolve() : null);
                if (why == null)
                {
                    Satellites.Launch(silo, launch.headingDegrees * Mathf.Deg2Rad, launch.slotDegrees);
                    launches.RemoveAt(i);
                    if (Seen.Wants("radio.satellite-plan-launch")) Seen.Note("radio.satellite-plan-launch", silo, launch.kind.label);
                    continue;
                }
                Messages.Message("PhobosSatPlan_LaunchHeld".Translate(launch.kind.LabelCap.Named("KIND"), why.Named("WHY")), silo, MessageTypeDefOf.RejectInput, false);
            }
            // The same window comes back the next day.
            launch.tick += GenDate.TicksPerDay;
            launch.lettered = false;
        }
    }

    public static WorldComponent_PhobosSatellitePlans? Current => Find.World?.GetComponent<WorldComponent_PhobosSatellitePlans>();

    public IReadOnlyList<PlannedPlace> Places => places;

    public void Add(PlanetTile tile)
    {
        places.Add(new PlannedPlace { tile = tile, label = "PhobosSatPlan_PlannedLabel".Translate((places.Count + 1).Named("NUMBER")).Resolve() });
        if (Seen.Wants("radio.satellite-planned-place")) Seen.Note("radio.satellite-planned-place", null, "tile " + tile);
    }

    public void Remove(PlannedPlace place) => places.Remove(place);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref places, "PhobosSatPlan_Places", LookMode.Deep);
        Scribe_Collections.Look(ref launches, "PhobosSatPlan_Launches", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            places ??= new List<PlannedPlace>();
            launches ??= new List<PlannedLaunch>();
            launches.RemoveAll(static l => l.kind == null);
        }
    }
}

/// <summary>What the planner offers to try (SPL8): every kind of satellite there is, and the colony's silos.</summary>
public static class SatelliteChoices
{
    public static List<ThingDef> Kinds()
    {
        var kinds = new List<ThingDef> { RadioSatelliteDefOf.PhobosRadio_Satellite };
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            if (def.HasModExtension<PhobosSatellitePayload>() && !kinds.Contains(def)) kinds.Add(def);
        return kinds;
    }

    public static IEnumerable<Building> Silos() =>
        Find.Maps.Where(static map => map.IsPlayerHome).SelectMany(static map => map.listerBuildings.allBuildingsColonist)
            .Where(static building => building.TryGetComp<CompSatelliteSilo>() != null);
}
