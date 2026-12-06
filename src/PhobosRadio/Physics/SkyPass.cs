using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>One pass over a place: when it rises and sets, the tick it stands highest, and the angle then between it and the place at the planet's centre.</summary>
public readonly record struct SkyPass(double Rises, double Sets, double Top, double TopAngle)
{
    public SkyPass Later(double ticks) => new(Rises + ticks, Sets + ticks, Top + ticks, TopAngle);
}

/// <summary>
/// A satellite's way across one place's sky, worked out from the clock alone (Radio 0.144.0; docs/development/radio-data-links.md, DL10). Game-free.
/// Times are ticks since the launch.
/// <para>
/// Radio 0.235.0 (SPL1 to SPL3 in docs/development/satellite-planner.md, the owner's card of 6 Dec 2026, "The planet turns"): the planet turns under
/// the orbit once a day, so the track moves west each lap and each pass over a place differs, but a day's passes repeat. They are found once, when
/// the track is made, by looking 360 times a lap through the day (as the orbit rule's old pass search did), each rising and setting then narrowed
/// to a hair and each pass's highest moment found; every later day reads them. A pass shorter than a look (about 15 seconds on a 90-minute lap)
/// may be missed: a labelled simplification. The orbit's own slow swing (the Earth's bulge turns its plane) is left out [A].
/// </para>
/// <para>
/// Made with no day (the planet still), every pass is the same, one lap apart, worked out in closed form: with the satellite at phase φ, the
/// cosine of the angle between it and the place, at the planet's centre, is cos δ · cos(φ − φ0), δ how far the place lies off the orbit's plane,
/// φ0 the phase of closest approach. Either way it is up while that angle is no more than acos(R ÷ (R + h) · cos ε) − ε for the least elevation ε.
/// </para>
/// <para>Cost of a turning track: 360 looks a lap for each lap of the day (5,760 on a 90-minute lap, 1,440 on the default 360), a few
/// trigonometric functions each, and about 30 more for each rising, setting and top. Kept by whoever makes it; never per tick.</para>
/// <para>
/// Radio 0.258.0 (docs/development/radio-from-orbit.md, OH3): the place may itself be in orbit, a home kept over its tile at
/// <c>watcherHeight</c>. Then the satellite is in view while the straight line between them stays above the grazing height (the planet
/// and its dense air), so the widest angle is acos(Rg ÷ Ra) + acos(Rg ÷ Rb), and distance and elevation come from both radii. Made by
/// <see cref="CirclingFromOrbit"/> and <see cref="FixedFromOrbit"/>; a place on the ground is worked out exactly as before.
/// </para>
/// </summary>
public sealed class SkyTrack
{
    const int LooksPerLap = 360, NarrowSteps = 40;

    /// <summary>The nearest two things in orbit are taken to pass, in metres [authored: two orbits that cross never meet in the game].</summary>
    public const double NearestCrosslinkMetres = 10_000;

    /// <summary>The least distance a link between a home in orbit and a satellite is worked out at, in metres [authored]: closer, nothing is gained.</summary>
    public const double LeastCrosslinkReferenceMetres = 500_000;

    readonly Vec3 place, u, v;
    readonly double alongU, alongV, planetRadius, height, fixedAngle, turnFrom, period, watcher, reference;
    readonly int lapTicks, dayTicks;
    readonly SkyPass[] passes;
    readonly int highest;

    /// <summary>Whether it stays where it is in the sky, never setting (a geostationary satellite).</summary>
    public bool Always { get; }

    /// <summary>Whether the place watching it is itself in orbit (Radio 0.258.0).</summary>
    public bool FromOrbit => watcher != planetRadius;

    SkyTrack(Vec3 place, Vec3 u, Vec3 v, double planetRadius, double height, int lapTicks, int dayTicks, double turnFrom, double period, SkyPass[] passes,
        double watcher, double reference)
    {
        this.place = place;
        this.u = u;
        this.v = v;
        alongU = place.Dot(u);
        alongV = place.Dot(v);
        this.planetRadius = planetRadius;
        this.height = height;
        this.lapTicks = lapTicks;
        this.dayTicks = dayTicks;
        this.turnFrom = turnFrom;
        this.period = period;
        this.passes = passes;
        this.watcher = watcher;
        this.reference = reference;
        for (int i = 1; i < passes.Length; i++)
            if (passes[i].TopAngle < passes[highest].TopAngle) highest = i;
    }

    SkyTrack(double angle, double planetRadius, double height, double watcher, double reference)
    {
        fixedAngle = angle;
        this.planetRadius = planetRadius;
        this.height = height;
        this.watcher = watcher;
        this.reference = reference;
        lapTicks = 1;
        period = 1;
        passes = new[] { new SkyPass(double.NegativeInfinity, double.PositiveInfinity, 0, angle) };
        Always = true;
    }

    /// <summary>
    /// A circling satellite over a place, or null when it never stands the least elevation up there. With <paramref name="dayTicks"/> above 0 the
    /// planet turns under it once a day, from <paramref name="turnFromTick"/> (ticks since launch; where it stood then is where the planet
    /// standing still would have it).
    /// </summary>
    public static SkyTrack? Circling(Vec3 place, Vec3 u, Vec3 v, int lapTicks, double planetRadiusMetres, double heightMetres, double minElevationRadians,
        int dayTicks = 0, double turnFromTick = 0) =>
        heightMetres <= 0 ? null
            : Make(place, u, v, lapTicks, planetRadiusMetres, heightMetres, Math.Cos(WidestAngle(planetRadiusMetres, heightMetres, minElevationRadians)),
                dayTicks, turnFromTick, planetRadiusMetres, heightMetres);

    /// <summary>
    /// A circling satellite as a home in orbit <paramref name="watcherHeightMetres"/> up sees it (Radio 0.258.0, OH3): in view while the line
    /// between them clears <paramref name="grazingHeightMetres"/>. Null when it never is, or either is no higher than that.
    /// </summary>
    public static SkyTrack? CirclingFromOrbit(Vec3 place, Vec3 u, Vec3 v, int lapTicks, double planetRadiusMetres, double watcherHeightMetres,
        double heightMetres, double grazingHeightMetres, int dayTicks = 0, double turnFromTick = 0) =>
        CrosslinkWidestAngle(planetRadiusMetres, watcherHeightMetres, heightMetres, grazingHeightMetres) is not { } widest ? null
            : Make(place, u, v, lapTicks, planetRadiusMetres, heightMetres, Math.Cos(widest), dayTicks, turnFromTick,
                planetRadiusMetres + watcherHeightMetres, CrosslinkReferenceMetres(watcherHeightMetres, heightMetres));

    static SkyTrack? Make(Vec3 place, Vec3 u, Vec3 v, int lapTicks, double planetRadiusMetres, double heightMetres, double cosWidest, int dayTicks,
        double turnFromTick, double watcher, double reference)
    {
        if (lapTicks <= 0) return null;
        Vec3 p = place.Normalized, un = u.Normalized, vn = v.Normalized;
        if (dayTicks <= 0)
        {
            double alongU = p.Dot(un), alongV = p.Dot(vn);
            double cosOffPlane = Math.Min(1.0, Math.Sqrt(alongU * alongU + alongV * alongV));
            if (cosOffPlane < cosWidest || cosOffPlane <= 0) return null;
            double half = Math.Acos(Math.Clamp(cosWidest / cosOffPlane, -1.0, 1.0));
            if (half <= 0) return null;
            double top = Math.Atan2(alongV, alongU) / (2.0 * Math.PI) * lapTicks, halfTicks = lapTicks * half / (2.0 * Math.PI);
            var still = new[] { new SkyPass(top - halfTicks, top + halfTicks, top, Math.Acos(cosOffPlane)) };
            return new SkyTrack(p, un, vn, planetRadiusMetres, heightMetres, lapTicks, 0, 0, lapTicks, still, watcher, reference);
        }
        double days = PeriodTicks(lapTicks, dayTicks);
        var turning = new SkyTrack(p, un, vn, planetRadiusMetres, heightMetres, lapTicks, dayTicks, turnFromTick, days, Array.Empty<SkyPass>(), watcher, reference);
        SkyPass[] found = turning.FindPasses(cosWidest);
        return found.Length == 0 ? null : new SkyTrack(p, un, vn, planetRadiusMetres, heightMetres, lapTicks, dayTicks, turnFromTick, days, found, watcher, reference);
    }

    /// <summary>
    /// The widest angle at the planet's centre between two things in orbit at which the straight line between them still clears the grazing
    /// height, in radians: acos(Rg ÷ Ra) + acos(Rg ÷ Rb). Null when either is no higher than that.
    /// </summary>
    public static double? CrosslinkWidestAngle(double planetRadiusMetres, double heightAMetres, double heightBMetres, double grazingHeightMetres)
    {
        double grazing = planetRadiusMetres + grazingHeightMetres;
        if (heightAMetres <= grazingHeightMetres || heightBMetres <= grazingHeightMetres) return null;
        return Math.Acos(grazing / (planetRadiusMetres + heightAMetres)) + Math.Acos(grazing / (planetRadiusMetres + heightBMetres));
    }

    /// <summary>The distance a link between two orbits is worked out at: the gap between them, and never less than <see cref="LeastCrosslinkReferenceMetres"/>.</summary>
    public static double CrosslinkReferenceMetres(double heightAMetres, double heightBMetres) =>
        Math.Max(Math.Abs(heightBMetres - heightAMetres), LeastCrosslinkReferenceMetres);

    /// <summary>
    /// How long before its passes over every place repeat, in ticks: a day where its lap divides one (every lap the settings offer does), else
    /// the least whole number of laps and days alike, up to ten days; past that, the whole laps nearest a day, so the passes drift a little each
    /// day (a labelled simplification).
    /// </summary>
    public static double PeriodTicks(int lapTicks, int dayTicks)
    {
        long a = lapTicks, b = dayTicks;
        while (b != 0) (a, b) = (b, a % b);
        long both = (long)lapTicks / a * dayTicks;
        return both <= 10L * dayTicks ? both : lapTicks * Math.Max(1.0, Math.Round((double)dayTicks / lapTicks));
    }

    /// <summary>A satellite that keeps its place in the sky, or null when it stands too low there.</summary>
    public static SkyTrack? Fixed(double angleRadians, double planetRadiusMetres, double heightMetres, double minElevationRadians) =>
        !OrbitRule.Reaches(angleRadians, planetRadiusMetres, heightMetres, minElevationRadians) ? null
            : new SkyTrack(angleRadians, planetRadiusMetres, heightMetres, planetRadiusMetres, heightMetres);

    /// <summary>A satellite that keeps its place as a home in orbit sees it (Radio 0.258.0, OH3), or null when the planet stands between them.</summary>
    public static SkyTrack? FixedFromOrbit(double angleRadians, double planetRadiusMetres, double watcherHeightMetres, double heightMetres, double grazingHeightMetres) =>
        CrosslinkWidestAngle(planetRadiusMetres, watcherHeightMetres, heightMetres, grazingHeightMetres) is not { } widest || angleRadians > widest ? null
            : new SkyTrack(angleRadians, planetRadiusMetres, heightMetres, planetRadiusMetres + watcherHeightMetres,
                CrosslinkReferenceMetres(watcherHeightMetres, heightMetres));

    /// <summary>The widest angle at the planet's centre at which it is still the least elevation up.</summary>
    public static double WidestAngle(double planetRadiusMetres, double heightMetres, double minElevationRadians) =>
        Math.Acos(Math.Clamp(planetRadiusMetres / (planetRadiusMetres + heightMetres) * Math.Cos(minElevationRadians), -1.0, 1.0)) - minElevationRadians;

    /// <summary>Whether the planet turns under it.</summary>
    public bool Turns => dayTicks > 0;

    /// <summary>The cosine of the angle between it and the place, at the planet's centre.</summary>
    double CosAt(double tick)
    {
        double phase = 2.0 * Math.PI * tick / lapTicks;
        if (!Turns) return alongU * Math.Cos(phase) + alongV * Math.Sin(phase);
        Vec3 here = SatelliteOrbitRule.Turn(place, SatelliteOrbitRule.TurnRadians(tick - turnFrom, dayTicks));
        return here.Dot(u) * Math.Cos(phase) + here.Dot(v) * Math.Sin(phase);
    }

    /// <summary>Every pass over one period, by looking <see cref="LooksPerLap"/> times a lap, starting where it is down.</summary>
    SkyPass[] FindPasses(double cosWidest)
    {
        int looks = (int)Math.Round(period / lapTicks * LooksPerLap);
        double step = period / looks;
        double Over(int k) => CosAt(k * step) - cosWidest;
        int start = -1;
        for (int k = 0; k < looks && start < 0; k++)
            if (Over(k) < 0) start = k;
        if (start < 0)
        {
            // Up all day: one pass the length of the period, which meets the next.
            int best = 0;
            for (int k = 1; k < looks; k++) if (Over(k) > Over(best)) best = k;
            double top = TopNear(best * step, step, 0, period);
            return new[] { new SkyPass(0, period, top, Math.Acos(Math.Clamp(CosAt(top), -1.0, 1.0))) };
        }
        var found = new List<SkyPass>();
        bool up = false;
        int peak = 0;
        double rises = 0, peakOver = double.NegativeInfinity;
        for (int k = start + 1; k <= start + looks; k++)
        {
            double over = Over(k);
            if (over >= 0 && !up)
            {
                up = true;
                rises = Edge((k - 1) * step, k * step, rising: true, cosWidest);
                peak = k;
                peakOver = over;
            }
            else if (over >= 0 && over > peakOver) (peak, peakOver) = (k, over);
            else if (over < 0 && up)
            {
                up = false;
                double sets = Edge((k - 1) * step, k * step, rising: false, cosWidest);
                double top = TopNear(peak * step, step, rises, sets);
                found.Add(new SkyPass(rises, sets, top, Math.Acos(Math.Clamp(CosAt(top), -1.0, 1.0))));
            }
        }
        return found.ToArray();
    }

    /// <summary>Where between two looks it rises (or sets), to a hair.</summary>
    double Edge(double before, double after, bool rising, double cosWidest)
    {
        for (int i = 0; i < NarrowSteps; i++)
        {
            double middle = (before + after) / 2;
            if (CosAt(middle) >= cosWidest == rising) after = middle;
            else before = middle;
        }
        return (before + after) / 2;
    }

    /// <summary>The moment it stands highest near a look, kept within its pass.</summary>
    double TopNear(double near, double step, double rises, double sets)
    {
        double low = Math.Max(rises, near - step), high = Math.Min(sets, near + step);
        const double Golden = 0.6180339887498949;
        for (int i = 0; i < NarrowSteps && high - low > 1e-9; i++)
        {
            double a = high - Golden * (high - low), b = low + Golden * (high - low);
            if (CosAt(a) > CosAt(b)) high = b;
            else low = a;
        }
        return (low + high) / 2;
    }

    /// <summary>The angle between the satellite and the place at the planet's centre.</summary>
    public double AngleAt(double tick) => Always ? fixedAngle : Math.Acos(Math.Clamp(CosAt(tick), -1.0, 1.0));

    public double ElevationAt(double tick) => ElevationOf(AngleAt(tick));

    public double SlantAt(double tick) => SlantOf(AngleAt(tick));

    /// <summary>
    /// Its elevation at an angle from the place: over the ground's horizon, or from a home in orbit over that home's own (Radio 0.258.0), which
    /// may be below it: atan2(Rb cos θ − Ra, Rb sin θ).
    /// </summary>
    double ElevationOf(double angle)
    {
        if (!FromOrbit) return OrbitRule.ElevationRadians(angle, planetRadius, height);
        double far = planetRadius + height;
        return Math.Atan2(far * Math.Cos(angle) - watcher, far * Math.Sin(angle));
    }

    /// <summary>Its distance at an angle from the place; from a home in orbit, by both radii, and never nearer than <see cref="NearestCrosslinkMetres"/>.</summary>
    double SlantOf(double angle)
    {
        if (!FromOrbit) return OrbitRule.SlantMetres(angle, planetRadius, height);
        double far = planetRadius + height;
        return Math.Max(NearestCrosslinkMetres, Math.Sqrt(Math.Max(0.0, watcher * watcher + far * far - 2.0 * watcher * far * Math.Cos(angle))));
    }

    /// <summary>How high it climbs, in radians: its elevation at the closest approach of its highest pass in a day (Radio 0.235.0; before it, every pass's).</summary>
    public double Highest => ElevationOf(passes[highest].TopAngle);

    /// <summary>How high the pass under way at a tick, or the next one, climbs (Radio 0.235.0).</summary>
    public double HighestOf(double tick) => ElevationOf(PassOf(tick).TopAngle);

    public double HeightMetres => height;

    /// <summary>
    /// The distance its link was worked out at, against which a farther way costs (Radio 0.258.0): its height over the ground, or from a home in
    /// orbit <see cref="CrosslinkReferenceMetres"/>.
    /// </summary>
    public double ReferenceMetres => reference;

    /// <summary>How long its highest pass lasts, in ticks; endless for one that never sets.</summary>
    public double PassTicks => Always ? double.PositiveInfinity : passes[highest].Sets - passes[highest].Rises;

    public int LapTicks => lapTicks;

    /// <summary>A day in ticks where the planet turns under it, else 0 (Radio 0.235.0).</summary>
    public int DayTicks => dayTicks;

    /// <summary>How long before its passes repeat, in ticks: a day where the planet turns, a lap where it stands still (Radio 0.235.0).</summary>
    public double RepeatTicks => period;

    /// <summary>Its passes over one <see cref="RepeatTicks"/>, in order (Radio 0.235.0).</summary>
    public IReadOnlyList<SkyPass> Passes => passes;

    /// <summary>The pass under way at a tick, or the next one; with which of <see cref="Passes"/> it is. One that never sets has always been up.</summary>
    public SkyPass PassOf(double tick) => PassOf(tick, out _);

    public SkyPass PassOf(double tick, out int index)
    {
        index = 0;
        if (Always) return passes[0];
        double n = Math.Floor((tick - passes[0].Rises) / period), local = tick - n * period;
        for (int i = 0; i < passes.Length; i++)
            if (passes[i].Sets > local)
            {
                index = i;
                return passes[i].Later(n * period);
            }
        return passes[0].Later((n + 1) * period);
    }

    /// <summary>The pass under way at a tick, or the next one: when it rises and when it sets. One that never sets has always been up.</summary>
    public (double Rises, double Sets) PassAt(double tick)
    {
        SkyPass pass = PassOf(tick);
        return (pass.Rises, pass.Sets);
    }

    public bool UpAt(double tick) => PassAt(tick).Rises <= tick;

    /// <summary>A tick at which it stands as high as it ever does.</summary>
    public double HighestTick => Always ? 0.0 : passes[highest].Top;

    /// <summary>A few moments that stand for a whole pass, from its highest to near its setting: an antenna may hear best at any of them.</summary>
    public IEnumerable<double> Moments()
    {
        yield return HighestTick;
        if (Always) yield break;
        double rest = passes[highest].Sets - HighestTick;
        yield return HighestTick + 0.5 * rest;
        yield return HighestTick + 0.9 * rest;
    }

    /// <summary>
    /// Where it stands in the sky, as seen facing across its path: how far along it (−1 where it would rise, 1 where it would set, on a flat horizon)
    /// and how high (0 the horizon, 1 straight overhead). For one that never moves, along is nothing.
    /// </summary>
    public (double Along, double Up) SkyAt(double tick)
    {
        double slant = Math.Max(1.0, SlantAt(tick));
        double along = Always ? 0.0 : (planetRadius + height) * Math.Sin(2.0 * Math.PI * (tick - PassOf(tick).Top) / lapTicks) / slant;
        // Radio 0.258.0: from a home in orbit two orbits pass close, so the picture's along is kept to its picture.
        if (FromOrbit) along = Math.Clamp(along, -1.0, 1.0);
        return (along, Math.Sin(ElevationAt(tick)));
    }
}

/// <summary>A modem both a place and a satellite have, with the signal over the noise each would hear were the satellite straight overhead, in the modem's own width.</summary>
public readonly record struct SkyModem(ModemFigures Figures, double DownSnrDb, double UpSnrDb);

/// <summary>
/// What a place and a satellite could pass each other as data (Radio 0.144.0, DL10). The link is worked out once, as if the satellite stood straight
/// overhead; lower in the sky it is farther, which costs 20 log10 of how many times farther, and a station that does not follow the shift in its
/// signal loses what <see cref="DopplerRule"/> says. Both directions lose the same.
/// </summary>
public sealed record SkyLink(IReadOnlyList<SkyModem> Modems, double FrequencyMHz, double SpeedMetresPerSecond, double DopplerCapDb, bool Tracks)
{
    /// <summary>The place's antenna by height (Radio 0.155.0), or null where it hears alike at any: what it gains lower down is told against overhead.</summary>
    public SkyPattern? Pattern { get; init; }

    /// <summary>The share of the time the place may use it (Radio 0.150.0): less than 1 while it runs in the pauses between calls.</summary>
    public double Share { get; init; } = 1.0;

    /// <summary>The most it can pass on each way, in bits a second (Radio 0.179.0, DL24): the microwave way home from a far ground station. No limit by default.</summary>
    public double CapBps { get; init; } = double.PositiveInfinity;

    /// <summary>The same link in the room the place's channels leave for data (Radio 0.150.0): by Shannon's limit a modem wider than that narrows to it.</summary>
    public SkyLink Within(DataRoom room, double channelWidthHz, DataSpeedChoice choice)
    {
        if (room == DataRoom.Unlimited) return this;
        double width = room.Channels * channelWidthHz;
        bool fits = true;
        if (choice == DataSpeedChoice.Shannon)
            foreach (SkyModem modem in Modems) fits &= modem.Figures.BandwidthHz <= width;
        if (fits || !room.Any) return room.Share >= 1 ? this : this with { Share = room.Share };
        var narrowed = new List<SkyModem>(Modems.Count);
        foreach (SkyModem modem in Modems)
        {
            ModemFigures figures = modem.Figures.Within(width, out double gain);
            narrowed.Add(new SkyModem(figures, modem.DownSnrDb + gain, modem.UpSnrDb + gain));
        }
        return this with { Modems = narrowed, Share = room.Share };
    }

    /// <summary>The speeds at a moment, in bits a second: down to the place and up from it; nothing while it is not up.</summary>
    public (double Down, double Up) SpeedAt(SkyTrack track, double tick, DataSpeedChoice choice)
    {
        (double down, double up, _) = At(track, tick, choice);
        return (down, up);
    }

    /// <summary>How wide the modem is that runs fastest at a moment, either way, in Hz; nothing while none does.</summary>
    public double WidthAt(SkyTrack track, double tick, DataSpeedChoice choice) => At(track, tick, choice).WidthHz;

    (double Down, double Up, double WidthHz) At(SkyTrack track, double tick, DataSpeedChoice choice)
    {
        (double farther, double shift) = LowerAt(track, tick);
        double down = 0.0, up = 0.0, width = 0.0;
        foreach (SkyModem modem in Modems)
        {
            double loss = LossDb(farther, shift, modem);
            double downSnr = modem.DownSnrDb - loss, upSnr = modem.UpSnrDb - loss;
            double downs = DataSpeed.AcknowledgedBps(modem.Figures, downSnr, upSnr, choice), ups = DataSpeed.AcknowledgedBps(modem.Figures, upSnr, downSnr, choice);
            if (downs > down || ups > up) width = Math.Max(width, modem.Figures.BandwidthHz);
            down = Math.Max(down, downs);
            up = Math.Max(up, ups);
        }
        return (Math.Min(CapBps, down * Share), Math.Min(CapBps, up * Share), width);
    }

    /// <summary>
    /// How far short of carrying anything it falls at a moment, in dB each way, by the modem that comes nearest (0 or less: that way closes;
    /// Radio 0.153.1).
    /// </summary>
    public (double Down, double Up) ShortAt(SkyTrack track, double tick, DataSpeedChoice choice)
    {
        (double farther, double shift) = LowerAt(track, tick);
        (double Down, double Up) best = (double.PositiveInfinity, double.PositiveInfinity);
        foreach (SkyModem modem in Modems)
        {
            double loss = LossDb(farther, shift, modem), need = modem.Figures.LeastDb(choice);
            (double Down, double Up) here = (need - modem.DownSnrDb + loss, need - modem.UpSnrDb + loss);
            if (Math.Max(here.Down, here.Up) < Math.Max(best.Down, best.Up)) best = here;
        }
        return best;
    }

    /// <summary>
    /// What standing lower than straight overhead does to the signal at a moment: the farther way with what the antenna hears less (or, below 0, more)
    /// there than overhead, in dB, and the shift of a station that does not follow it, in Hz.
    /// </summary>
    (double FartherDb, double ShiftHz) LowerAt(SkyTrack track, double tick)
    {
        double farther = 20.0 * Math.Log10(Math.Max(1.0, track.SlantAt(tick) / track.ReferenceMetres)), elevation = track.ElevationAt(tick);
        if (Pattern is { } pattern && pattern.Shape != SkyShape.Even) farther += pattern.GainAt(90.0) - pattern.GainAt(elevation * 180.0 / Math.PI);
        return (farther, Tracks || track.Always ? 0.0 : DopplerRule.ShiftHz(FrequencyMHz, SpeedMetresPerSecond, elevation));
    }

    double LossDb(double fartherDb, double shiftHz, SkyModem modem) =>
        fartherDb + (shiftHz <= 0 ? 0.0 : DopplerRule.LossDb(shiftHz, modem.Figures.BandwidthHz, DopplerCapDb));

    /// <summary>Whether another link would carry the same, to a twentieth of a decibel: what is worked out from one then stands for the other.</summary>
    public bool SameAs(SkyLink other)
    {
        if (Share != other.Share || CapBps != other.CapBps || Pattern != other.Pattern || Modems.Count != other.Modems.Count || Tracks != other.Tracks || FrequencyMHz != other.FrequencyMHz || DopplerCapDb != other.DopplerCapDb
            || SpeedMetresPerSecond != other.SpeedMetresPerSecond) return false;
        for (int i = 0; i < Modems.Count; i++)
            if (!Equals(Modems[i].Figures, other.Modems[i].Figures) || Math.Abs(Modems[i].DownSnrDb - other.Modems[i].DownSnrDb) > 0.05
                || Math.Abs(Modems[i].UpSnrDb - other.Modems[i].UpSnrDb) > 0.05) return false;
        return true;
    }
}

/// <summary>What one interval carried: the bits, and the tick it was done by (the interval's end when the bits ran on).</summary>
public readonly record struct SkyCarried(double Bits, double Until);

/// <summary>One place, one satellite: its way across the sky, the link, and what a whole pass carries each way by the chosen rule of speed.</summary>
public sealed class SkyFigures
{
    /// <summary>In-world seconds in a tick: a game hour is 2,500 ticks.</summary>
    public const double SecondsPerTick = 3600.0 / 2500.0;
    /// <summary>The longest step a pass is summed in, in ticks, and the fewest steps in a pass.</summary>
    const double StepTicks = 10.0;
    const int LeastSteps = 40;

    public SkyTrack Track { get; }
    public SkyLink Link { get; }
    public DataSpeedChoice Choice { get; }
    /// <summary>In-world ticks in a day.</summary>
    const double TicksPerDay = 60000.0;

    /// <summary>
    /// The bits a whole pass carries down to the place and up from it; for one that never sets, an hour's worth. Radio 0.235.0 (SPL3): with the
    /// planet turning each pass differs, and this is the most any of a day's passes carries, so it is above nothing wherever any pass carries.
    /// </summary>
    public double DownBits { get; }
    public double UpBits { get; }
    /// <summary>What all of a day's passes carry together, each way (Radio 0.235.0); for one that never sets, a day's worth.</summary>
    public double DayDownBits { get; }
    public double DayUpBits { get; }
    readonly double[] passDown = Array.Empty<double>(), passUp = Array.Empty<double>();

    public SkyFigures(SkyTrack track, SkyLink link, DataSpeedChoice choice)
    {
        Track = track;
        Link = link;
        Choice = choice;
        if (track.Always)
        {
            (double down, double up) = link.SpeedAt(track, 0, choice);
            DownBits = down * 3600.0;
            UpBits = up * 3600.0;
            DayDownBits = down * TicksPerDay * SecondsPerTick;
            DayUpBits = up * TicksPerDay * SecondsPerTick;
            return;
        }
        // Each of the passes over one repeat, summed once and kept with these figures.
        IReadOnlyList<SkyPass> passes = track.Passes;
        passDown = new double[passes.Count];
        passUp = new double[passes.Count];
        double days = TicksPerDay / track.RepeatTicks;
        for (int i = 0; i < passes.Count; i++)
        {
            passDown[i] = Carry(passes[i].Rises, passes[i].Sets, double.PositiveInfinity, down: true).Bits;
            passUp[i] = Carry(passes[i].Rises, passes[i].Sets, double.PositiveInfinity, down: false).Bits;
            DownBits = Math.Max(DownBits, passDown[i]);
            UpBits = Math.Max(UpBits, passUp[i]);
            DayDownBits += passDown[i] * days;
            DayUpBits += passUp[i] * days;
        }
    }

    /// <summary>What the pass under way at a tick, or the next one, carries each way (Radio 0.235.0); for one that never sets, an hour's worth.</summary>
    public (double Down, double Up) PassAt(double tick)
    {
        if (Track.Always) return (DownBits, UpBits);
        Track.PassOf(tick, out int index);
        return (passDown[index], passUp[index]);
    }

    public (double Down, double Up) SpeedAt(double tick) => Link.SpeedAt(Track, tick, Choice);

    public double PassBits(bool down) => down ? DownBits : UpBits;

    /// <summary>
    /// What goes one way between two ticks, up to the bits wanted: only while it is up, the speed taken at the middle of each short step. However
    /// short its pass, none of it is missed between two looks.
    /// </summary>
    public SkyCarried Carry(double from, double to, double wanted, bool down)
    {
        if (wanted <= 0) return new SkyCarried(0, from);
        if (Track.Always)
        {
            (double d, double u) = Link.SpeedAt(Track, 0, Choice);
            double speed = (down ? d : u) * SecondsPerTick;
            if (speed <= 0 || to <= from) return new SkyCarried(0, to);
            double takes = wanted / speed;
            return takes <= to - from ? new SkyCarried(wanted, from + takes) : new SkyCarried(speed * (to - from), to);
        }
        double bits = 0, at = from;
        while (at < to)
        {
            (double rises, double sets) = Track.PassAt(at);
            double start = Math.Max(at, rises), end = Math.Min(to, sets);
            if (start >= to) break;
            // Radio 0.235.0: each pass in steps of its own length, since with the planet turning they differ.
            double longest = Math.Min(StepTicks, (sets - rises) / LeastSteps);
            int steps = Math.Max(1, (int)Math.Ceiling((end - start) / longest));
            double step = (end - start) / steps;
            for (int i = 0; i < steps; i++)
            {
                (double d, double u) = Link.SpeedAt(Track, start + (i + 0.5) * step, Choice);
                double here = (down ? d : u) * SecondsPerTick * step;
                if (here > 0 && bits + here >= wanted) return new SkyCarried(wanted, start + (i + (wanted - bits) / here) * step);
                bits += here;
            }
            // On to the next pass: a hair past the setting, so the same one is not found again.
            at = Math.Max(end, sets) + 1e-6;
        }
        return new SkyCarried(bits, to);
    }

    /// <summary>The tick by which these bits would be across, starting at a tick and using every pass; null when nothing ever gets through.</summary>
    public double? FinishAfter(double from, double bits, bool down)
    {
        if (bits <= 0) return from;
        double each = PassBits(down);
        if (each <= 0) return null;
        if (Track.Always) return from + bits / each * 2500.0;
        // Radio 0.235.0: the passes repeat, a day apart where the planet turns. One repeat summed from the start; then whole repeats by count; then
        // the rest summed (over two repeats, so no step's rounding leaves it short).
        double repeat = Track.RepeatTicks, perRepeat = 0;
        foreach (double bitsOfPass in down ? passDown : passUp) perRepeat += bitsOfPass;
        SkyCarried first = Carry(from, from + repeat, bits, down);
        double left = bits - first.Bits;
        if (left <= 1e-6) return first.Until;
        double whole = Math.Max(0, Math.Ceiling(left / perRepeat) - 1);
        double start = from + repeat * (1 + whole);
        return Carry(start, start + 2 * repeat, left - whole * perRepeat, down).Until;
    }
}
