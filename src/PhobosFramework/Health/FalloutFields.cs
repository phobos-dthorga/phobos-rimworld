using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// Fallout lying on a map's ground, dosing the people there by its age, where they stand and their cover (Framework 0.364.0, placed on the
/// ground in 0.390.0; docs/development/radiation-bursts.md and docs/development/ground-fallout.md; the owner's choices of 28 Nov 2026, "our own
/// fallout, squeezed", and 30 Nov 2026, slice 1 of fallout in the ground). Each fall is a <see cref="Field"/>: its rate in the open at the first
/// hour on the plume's axis at ground zero, falling by the 7:10 rule (<see cref="FalloutRule"/>), and its shape on the ground
/// (<see cref="FalloutPatternRule"/>): heavy round ground zero, a plume downwind, patchy, a little everywhere. A fall lies until its hottest cell
/// is negligible (<see cref="FalloutRule.NegligibleGraysPerHour"/>), not for a set number of days. Every <see cref="IntervalTicks"/> ticks each
/// flesh person on the map takes the dose of that interval on their own cell, cut by their cover, or aboard a vehicle by its hull's share,
/// through <see cref="RadiationDoses"/> as "fallout", so only while D'thorga Medical's model is on; people who arrive later take it too.
/// Rimatomics' own fallout dose stands down on a map with a field (D'thorga Medical), and its sky, plants and clouds stay. The fields are saved
/// with the map: a few numbers each, never a grid. A fall saved before 0.390.0 has no shape: it lies evenly over the map until its own end day.
/// </summary>
public class MapComponent_PhobosFallout : MapComponent
{
    /// <summary>How often the field doses, in ticks: about a quarter of a game hour.</summary>
    public const int IntervalTicks = 600;
    const double TicksPerHour = 2500;
    /// <summary>Falls laid within this many ticks of each other on one map share the wind (authored: an in-game hour).</summary>
    const int SameWindTicks = 2500;

    public sealed class Field : IExposable
    {
        public int startTick;
        public int endTick;
        public float graysPerHour;
        public string source = "";
        /// <summary>False for a fall saved before Framework 0.390.0: it lies evenly over the whole map.</summary>
        public bool shaped;
        public float centreX, centreZ, heading, groundZeroRadius, plumeLength, plumeWidth, plumeSpread, patchiness, patchSize, everywhere;
        public int seed;

        /// <summary>Each cell's share of the rate, worked out when the overlay first wants it; never saved.</summary>
        internal float[]? shares;

        public FalloutShape Shape => new(centreX, centreZ, heading, groundZeroRadius, plumeLength, plumeWidth, plumeSpread, patchiness,
            patchSize, everywhere, seed);

        /// <summary>The share of the rate on a cell.</summary>
        public double ShareAt(IntVec3 cell) => shaped ? FalloutPatternRule.Share(Shape, cell.x + 0.5, cell.z + 0.5) : 1;

        /// <summary>The rate in the open on the plume's axis at ground zero, in grays an hour, at a tick.</summary>
        public double RateAt(int tick) => FalloutRule.RateAt((tick - startTick) / TicksPerHour, graysPerHour);

        public void ExposeData()
        {
            Scribe_Values.Look(ref startTick, "start");
            Scribe_Values.Look(ref endTick, "end");
            Scribe_Values.Look(ref graysPerHour, "rate");
            Scribe_Values.Look(ref source, "source", "");
            Scribe_Values.Look(ref shaped, "shaped", false);
            if (!shaped) return;
            Scribe_Values.Look(ref centreX, "x");
            Scribe_Values.Look(ref centreZ, "z");
            Scribe_Values.Look(ref heading, "heading");
            Scribe_Values.Look(ref groundZeroRadius, "groundZero");
            Scribe_Values.Look(ref plumeLength, "plumeLength");
            Scribe_Values.Look(ref plumeWidth, "plumeWidth");
            Scribe_Values.Look(ref plumeSpread, "plumeSpread");
            Scribe_Values.Look(ref patchiness, "patchiness");
            Scribe_Values.Look(ref patchSize, "patchSize");
            Scribe_Values.Look(ref everywhere, "everywhere");
            Scribe_Values.Look(ref seed, "seed");
        }
    }

    List<Field> fields = new();

    // The overlay's derived state (never saved): each cell's rate in the open, the hour it was worked out for, and the drawer.
    float[]? rates;
    int ratesHour = -1;
    CellBoolDrawer? drawer;

    public MapComponent_PhobosFallout(Map map) : base(map) { }

    public bool Active => fields.Count > 0;

    public IReadOnlyList<Field> Fields => fields;

    /// <summary>Lays a fall: <paramref name="shape"/>'s numbers, lying until its hottest cell is negligible.</summary>
    public Field Add(float graysPerHourAtFirstHour, FalloutShape shape, string source) =>
        Add(graysPerHourAtFirstHour, shape, source, Find.TickManager.TicksGame)!;

    /// <summary>
    /// Lays a fall that came down at <paramref name="startTick"/>, which may be in the past (Framework 0.765.0: a ruin's fallout, as old as its
    /// strike), so it is as weak now as its age makes it; null where it would already be negligible.
    /// </summary>
    public Field? Add(float graysPerHourAtFirstHour, FalloutShape shape, string source, int startTick)
    {
        double hours = FalloutRule.HoursUntil(FalloutRule.NegligibleGraysPerHour, graysPerHourAtFirstHour * FalloutPatternRule.Most(shape));
        int endTick = startTick + (int)Math.Min(int.MaxValue / 2, Math.Ceiling(hours * TicksPerHour));
        if (endTick <= Find.TickManager.TicksGame) return null;
        var field = new Field
        {
            startTick = startTick,
            endTick = endTick,
            graysPerHour = graysPerHourAtFirstHour,
            source = source,
            shaped = true,
            centreX = (float)shape.CentreX,
            centreZ = (float)shape.CentreZ,
            heading = (float)shape.Heading,
            groundZeroRadius = (float)shape.GroundZeroRadius,
            plumeLength = (float)shape.PlumeLength,
            plumeWidth = (float)shape.PlumeWidth,
            plumeSpread = (float)shape.PlumeSpread,
            patchiness = (float)shape.Patchiness,
            patchSize = (float)shape.PatchSize,
            everywhere = (float)shape.Everywhere,
            seed = shape.Seed,
        };
        fields.Add(field);
        ratesHour = -1;
        return field;
    }

    /// <summary>The heading of a fall laid on this map within the last hour, if any: falls of one moment share the wind.</summary>
    public float? RecentWind()
    {
        int now = Find.TickManager.TicksGame;
        for (int i = fields.Count - 1; i >= 0; i--)
        {
            Field f = fields[i];
            if (f.shaped && f.groundZeroRadius > 0f && now - f.startTick <= SameWindTicks) return f.heading;
        }
        return null;
    }

    /// <summary>The rate in the open on a cell now, in grays an hour, from every fall on the map.</summary>
    public double RateOn(IntVec3 cell)
    {
        int now = Find.TickManager.TicksGame;
        double rate = 0;
        foreach (Field f in fields) rate += f.RateAt(now) * f.ShareAt(cell);
        return rate;
    }

    public override void MapComponentTick()
    {
        if (fields.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        if (now % IntervalTicks != 0) return;
        if (fields.RemoveAll(f => now >= f.endTick) > 0) ratesHour = -1;
        if (fields.Count == 0 || !RadiationDoses.Active) return;
        double most = 0;
        var doses = new double[fields.Count];
        for (int i = 0; i < fields.Count; i++)
        {
            Field f = fields[i];
            doses[i] = FalloutRule.DoseBetween((now - IntervalTicks - f.startTick) / TicksPerHour, (now - f.startTick) / TicksPerHour, f.graysPerHour);
            most += doses[i] * (f.shaped ? FalloutPatternRule.Most(f.Shape) : 1);
        }
        if (most < RadiationBurstRule.LeastGrays / 100) return;
        try
        {
            Dose(doses);
        }
        catch (Exception error)
        {
            FrameworkMod.Logger.Error("Fallout on " + (map.Parent?.Label ?? "a map") + " could not dose this time; it will try again. " + error);
        }
    }

    void Dose(double[] doses)
    {
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
        {
            if (pawn.Dead) continue;
            double outside = 0;
            for (int i = 0; i < fields.Count; i++) outside += doses[i] * fields[i].ShareAt(pawn.Position);
            if (outside <= 0) continue;
            double pass = FalloutRule.Pass(ShelterCovers.Of(pawn));
            if (LargeBlasts.TakerFor(pawn) is { } taker)
            {
                foreach ((Pawn inside, float share) in taker.Aboard(pawn)) Give(inside, outside * pass * share);
                continue;
            }
            Give(pawn, outside * pass);
        }
    }

    static void Give(Pawn pawn, double grays)
    {
        if (pawn.Dead || pawn.RaceProps is not { IsFlesh: true } || grays <= 0) return;
        if (RadiationDoses.Give(pawn, (float)grays, "fallout") && Seen.Wants("health.fallout-dose", pawn))
        {
            Seen.Note("health.fallout-dose", pawn, (grays * 1000).ToString("0.0") + " mGy this quarter hour");
        }
    }

    // The overlay: drawn only while the player has it on and this map is in view.

    public override void MapComponentUpdate()
    {
        if (!FalloutOverlay.Drawing || fields.Count == 0 || Find.CurrentMap != map) return;
        int hour = (int)(Find.TickManager.TicksGame / TicksPerHour);
        drawer ??= new CellBoolDrawer(index => rates != null && rates[index] >= FalloutRule.NegligibleGraysPerHour, () => Color.white,
            index => rates == null ? Color.clear : FalloutOverlay.ColourFor(rates[index]), map.Size.x, map.Size.z, FalloutOverlay.Opacity);
        if (hour != ratesHour)
        {
            WorkOutRates();
            ratesHour = hour;
            drawer.SetDirty();
        }
        drawer.MarkForDraw();
        drawer.CellBoolDrawerUpdate();
        if (Seen.Wants("health.fallout-overlay", null)) Seen.Note("health.fallout-overlay", null, fields.Count + " falls on " + (map.Parent?.Label ?? "a map"));
    }

    public override void MapComponentOnGUI()
    {
        if (!FalloutOverlay.Drawing || fields.Count == 0 || Find.CurrentMap != map || rates == null) return;
        IntVec3 cell = UI.MouseCell();
        if (!cell.InBounds(map)) return;
        float rate = rates[map.cellIndices.CellToIndex(cell)];
        if (rate < FalloutRule.NegligibleGraysPerHour) return;
        GenMapUI.DrawThingLabel(GenMapUI.LabelDrawPosFor(cell), FalloutOverlay.Reading(rate), Color.white);
    }

    void WorkOutRates()
    {
        int count = map.cellIndices.NumGridCells;
        rates = rates?.Length == count ? rates : new float[count];
        Array.Clear(rates, 0, count);
        int now = Find.TickManager.TicksGame;
        foreach (Field f in fields)
        {
            float rate = (float)f.RateAt(now);
            if (!f.shaped)
            {
                for (int i = 0; i < count; i++) rates[i] += rate;
                continue;
            }
            if (f.shares?.Length != count)
            {
                f.shares = new float[count];
                FalloutShape shape = f.Shape;
                for (int i = 0; i < count; i++)
                {
                    IntVec3 c = map.cellIndices.IndexToCell(i);
                    f.shares[i] = (float)FalloutPatternRule.Share(shape, c.x + 0.5, c.z + 0.5);
                }
            }
            for (int i = 0; i < count; i++) rates[i] += rate * f.shares[i];
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref fields, "PhobosFallout_Fields", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) fields ??= new List<Field>();
    }
}

/// <summary>Where blasts lay fallout, and where D'thorga Medical asks whether a map has ours (so Rimatomics' own dose stands down).</summary>
public static class FalloutFields
{
    /// <summary>
    /// Lays fallout from a blast at <paramref name="centre"/> on <paramref name="map"/>: its rate in the open at the first hour on the plume's
    /// axis at ground zero, in grays an hour, lying as <paramref name="pattern"/> says (the default when null), with <paramref name="edge"/> as
    /// its ground zero's radius where the pattern names none. The plume drifts on the wind: a new heading, or the one a fall on this map took
    /// within the hour. The player is told which way, once per wind.
    /// </summary>
    public static void Lay(Map? map, float graysPerHourAtFirstHour, IntVec3 centre, PhobosFalloutPattern? pattern, float edge, string source)
    {
        if (map == null || Persistence.RememberedPart.Of<MapComponent_PhobosFallout>(map) is not { } fallout || graysPerHourAtFirstHour <= 0f) return;
        float? wind = fallout.RecentWind();
        float heading = wind ?? Rand.Range(0f, 360f);
        FalloutShape shape = (pattern ?? PhobosFalloutPattern.Default).Shape(centre, heading, Math.Max(1f, edge), Rand.Int);
        fallout.Add(graysPerHourAtFirstHour, shape, source);
        Logged(map, graysPerHourAtFirstHour, shape, source, "at " + centre);
        if (wind == null)
        {
            string text = Dosimeter.CanSeeFallout
                ? "PhobosFramework_FalloutComingDown".Translate(WorldPlaces.Compass(heading).Named("DIRECTION"))
                : "PhobosFramework_FalloutComingDownUnseen".Translate(WorldPlaces.Compass(heading).Named("DIRECTION"));
            Messages.Message(text, new TargetInfo(centre.ClampInsideMap(map), map), MessageTypeDefOf.NegativeEvent);
        }
        if (Seen.Wants("health.fallout-laid", null, "ground zero"))
        {
            Seen.Note("health.fallout-laid", null, source + ", drifting to compass point " + FalloutPatternRule.CompassPoint(heading), "ground zero");
        }
    }

    /// <summary>
    /// Lays fallout that came down at <paramref name="startTick"/>, in the past, round <paramref name="centre"/> on a map made since (Framework
    /// 0.765.0: what a nuclear strike left on a town's ruin, met by whoever goes there), as weak as its age makes it. Nobody saw it come down, so
    /// there is no message: whoever makes the map says so. False where it is negligible by now.
    /// </summary>
    public static bool LaySince(Map? map, float graysPerHourAtFirstHour, IntVec3 centre, PhobosFalloutPattern? pattern, float edge, string source, int startTick)
    {
        if (map == null || Persistence.RememberedPart.Of<MapComponent_PhobosFallout>(map) is not { } fallout || graysPerHourAtFirstHour <= 0f) return false;
        FalloutShape shape = (pattern ?? PhobosFalloutPattern.Default).Shape(centre, Rand.Range(0f, 360f), Math.Max(1f, edge), Rand.Int);
        if (fallout.Add(graysPerHourAtFirstHour, shape, source, startTick) is null) return false;
        int age = Find.TickManager.TicksGame - startTick;
        Logged(map, graysPerHourAtFirstHour, shape, source, "at " + centre + ", laid " + age.ToStringTicksToPeriod() + " ago");
        if (Seen.Wants("health.fallout-laid", null, "aged"))
            Seen.Note("health.fallout-laid", null, source + ", " + (age / (float)GenDate.TicksPerDay).ToString("0.#") + " days old", "aged");
        return true;
    }

    /// <summary>
    /// Lays fallout drifting in from a blast on another tile, <paramref name="from"/>: it enters at the map's edge facing that tile and spreads
    /// inward, wider for its journey (authored: twice the pattern's width), with no ground zero on this map.
    /// </summary>
    public static void DriftIn(Map? map, float graysPerHourAtFirstHour, PlanetTile from, PhobosFalloutPattern? pattern, string source)
    {
        if (map == null || Persistence.RememberedPart.Of<MapComponent_PhobosFallout>(map) is not { } fallout || graysPerHourAtFirstHour <= 0f) return;
        double toward = from.Valid && from != map.Tile ? Find.WorldGrid.GetHeadingFromTo(map.Tile, from) : Rand.Range(0f, 360f);
        IntVec3 middle = map.Center;
        (double x, double z) = FlightPathRule.EdgePoint(middle.x, middle.z, toward, 0, map.Size.x - 1, 0, map.Size.z - 1);
        var entry = new IntVec3((int)Math.Round(x), 0, (int)Math.Round(z));
        float heading = (float)FlightPathRule.Normalise(toward + 180);
        FalloutShape shape = (pattern ?? PhobosFalloutPattern.Default).Shape(entry, heading, 0f, Rand.Int, groundZero: false, widthFactor: 2f);
        fallout.Add(graysPerHourAtFirstHour, shape, source);
        Logged(map, graysPerHourAtFirstHour, shape, source, "drifting in at " + entry);
        string text = Dosimeter.CanSeeFallout
            ? "PhobosFramework_FalloutDriftingIn".Translate(WorldPlaces.Compass((float)toward).Named("DIRECTION"))
            : "PhobosFramework_FalloutDriftingInUnseen".Translate(WorldPlaces.Compass((float)toward).Named("DIRECTION"));
        Messages.Message(text, new TargetInfo(entry.ClampInsideMap(map), map), MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("health.fallout-laid", null, "drifting in"))
        {
            Seen.Note("health.fallout-laid", null, source + ", from compass point " + FalloutPatternRule.CompassPoint(toward), "drifting in");
        }
    }

    /// <summary>Fallout as Framework 0.364.0 to 0.389.x laid it, kept for other modders: now laid at the map's middle with the default
    /// pattern; the days are no longer read, as fallout lies until it is negligible.</summary>
    [Obsolete("Framework 0.390.0: use Lay(map, rate, centre, pattern, edge, source) or DriftIn. Removed at the next major version.")]
    public static void Lay(Map? map, float graysPerHourAtFirstHour, float days, string source)
    {
        if (map == null || days <= 0f) return;
        Lay(map, graysPerHourAtFirstHour, map.Center, null, 0f, source);
    }

    /// <summary>Whether a map has fallout of ours lying on it.</summary>
    public static bool Active(Map? map) => Persistence.RememberedPart.Of<MapComponent_PhobosFallout>(map) is { Active: true };

    /// <summary>The rate in the open on a cell, in grays an hour; 0 with no fallout.</summary>
    public static double RateOn(Map? map, IntVec3 cell) => Persistence.RememberedPart.Of<MapComponent_PhobosFallout>(map) is { Active: true } fallout ? fallout.RateOn(cell) : 0;

    static void Logged(Map map, float rate, FalloutShape shape, string source, string where)
    {
        double days = FalloutRule.HoursUntil(FalloutRule.NegligibleGraysPerHour, rate * FalloutPatternRule.Most(shape)) / 24;
        FrameworkMod.Logger.Info("Fallout lies on " + (map.Parent?.Label ?? "a map") + " from " + source + " " + where + ": " + rate.ToString("0.##")
            + " Gy an hour in the open at the first hour on the plume's axis, drifting " + shape.Heading.ToString("0") + " degrees, falling by the 7:10 rule"
            + " until negligible in about " + days.ToString("0") + " days.");
    }
}
