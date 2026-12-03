using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>
/// A satellite's way across one place's sky, worked out from the clock alone (Radio 0.144.0; docs/development/radio-data-links.md, DL10). Game-free.
/// The planet does not turn under the orbit, so every pass over a place is the same as the last, one lap later. Times are ticks since the launch.
/// <para>
/// With the satellite at phase φ on its circle, the cosine of the angle between it and the place, at the planet's centre, is
/// cos δ · cos(φ − φ0): δ is how far the place lies off the orbit's plane, φ0 the phase of closest approach. It is up while that angle is no more
/// than acos(R ÷ (R + h) · cos ε) − ε for the least elevation ε.
/// </para>
/// </summary>
public sealed class SkyTrack
{
    readonly double cosOffPlane, closestPhase, halfWidth, planetRadius, height;
    readonly int lapTicks;

    /// <summary>Whether it stays where it is in the sky, never setting (a geostationary satellite).</summary>
    public bool Always { get; }

    SkyTrack(double cosOffPlane, double closestPhase, double halfWidth, double planetRadius, double height, int lapTicks, bool always)
    {
        this.cosOffPlane = Math.Min(1.0, cosOffPlane);
        this.closestPhase = closestPhase;
        this.halfWidth = halfWidth;
        this.planetRadius = planetRadius;
        this.height = height;
        this.lapTicks = lapTicks;
        Always = always;
    }

    /// <summary>A circling satellite over a place, or null when it never stands the least elevation up there.</summary>
    public static SkyTrack? Circling(Vec3 place, Vec3 u, Vec3 v, int lapTicks, double planetRadiusMetres, double heightMetres, double minElevationRadians)
    {
        if (lapTicks <= 0 || heightMetres <= 0) return null;
        Vec3 p = place.Normalized;
        double alongU = p.Dot(u.Normalized), alongV = p.Dot(v.Normalized);
        double cosOffPlane = Math.Sqrt(alongU * alongU + alongV * alongV);
        double cosWidest = Math.Cos(WidestAngle(planetRadiusMetres, heightMetres, minElevationRadians));
        if (cosOffPlane < cosWidest || cosOffPlane <= 0) return null;
        double half = Math.Acos(Math.Clamp(cosWidest / cosOffPlane, -1.0, 1.0));
        return half <= 0 ? null : new SkyTrack(cosOffPlane, Math.Atan2(alongV, alongU), half, planetRadiusMetres, heightMetres, lapTicks, always: false);
    }

    /// <summary>A satellite that keeps its place in the sky, or null when it stands too low there.</summary>
    public static SkyTrack? Fixed(double angleRadians, double planetRadiusMetres, double heightMetres, double minElevationRadians) =>
        !OrbitRule.Reaches(angleRadians, planetRadiusMetres, heightMetres, minElevationRadians) ? null
            : new SkyTrack(Math.Cos(angleRadians), 0, Math.PI, planetRadiusMetres, heightMetres, 1, always: true);

    /// <summary>The widest angle at the planet's centre at which it is still the least elevation up.</summary>
    public static double WidestAngle(double planetRadiusMetres, double heightMetres, double minElevationRadians) =>
        Math.Acos(Math.Clamp(planetRadiusMetres / (planetRadiusMetres + heightMetres) * Math.Cos(minElevationRadians), -1.0, 1.0)) - minElevationRadians;

    double OffClosest(double tick) => Always ? 0.0 : 2.0 * Math.PI * tick / lapTicks - closestPhase;

    /// <summary>The angle between the satellite and the place at the planet's centre.</summary>
    public double AngleAt(double tick) => Math.Acos(Math.Clamp(cosOffPlane * Math.Cos(OffClosest(tick)), -1.0, 1.0));

    public double ElevationAt(double tick) => OrbitRule.ElevationRadians(AngleAt(tick), planetRadius, height);

    public double SlantAt(double tick) => OrbitRule.SlantMetres(AngleAt(tick), planetRadius, height);

    /// <summary>How high it climbs, in radians: its elevation at closest approach.</summary>
    public double Highest => OrbitRule.ElevationRadians(Math.Acos(cosOffPlane), planetRadius, height);

    public double HeightMetres => height;

    /// <summary>How long a pass lasts, in ticks; endless for one that never sets.</summary>
    public double PassTicks => Always ? double.PositiveInfinity : lapTicks * halfWidth / Math.PI;

    public int LapTicks => lapTicks;

    /// <summary>The pass under way at a tick, or the next one: when it rises and when it sets. One that never sets has always been up.</summary>
    public (double Rises, double Sets) PassAt(double tick)
    {
        if (Always) return (double.NegativeInfinity, double.PositiveInfinity);
        double half = PassTicks / 2.0, first = closestPhase / (2.0 * Math.PI) * lapTicks;
        double lap = Math.Floor((tick - first + half) / lapTicks);
        double middle = first + lap * lapTicks;
        if (middle + half <= tick) middle += lapTicks;
        return (middle - half, middle + half);
    }

    public bool UpAt(double tick) => PassAt(tick).Rises <= tick;

    /// <summary>A tick at which it stands as high as it ever does.</summary>
    public double HighestTick => Always ? 0.0 : closestPhase / (2.0 * Math.PI) * lapTicks;

    /// <summary>A few moments that stand for a whole pass, from its highest to near its setting: an antenna may hear best at any of them.</summary>
    public IEnumerable<double> Moments()
    {
        yield return HighestTick;
        if (Always) yield break;
        yield return HighestTick + 0.25 * PassTicks;
        yield return HighestTick + 0.45 * PassTicks;
    }

    /// <summary>
    /// Where it stands in the sky, as seen facing across its path: how far along it (−1 where it would rise, 1 where it would set, on a flat horizon)
    /// and how high (0 the horizon, 1 straight overhead). For one that never moves, along is nothing.
    /// </summary>
    public (double Along, double Up) SkyAt(double tick)
    {
        double slant = Math.Max(1.0, SlantAt(tick));
        double along = Always ? 0.0 : (planetRadius + height) * Math.Sin(OffClosest(tick)) / slant;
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
        double farther = 20.0 * Math.Log10(Math.Max(1.0, track.SlantAt(tick) / track.HeightMetres)), elevation = track.ElevationAt(tick);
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
    /// <summary>The bits a whole pass carries down to the place and up from it; for one that never sets, an hour's worth.</summary>
    public double DownBits { get; }
    public double UpBits { get; }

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
            return;
        }
        (double rises, double sets) = track.PassAt(0);
        DownBits = Carry(rises, sets, double.PositiveInfinity, down: true).Bits;
        UpBits = Carry(rises, sets, double.PositiveInfinity, down: false).Bits;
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
        double bits = 0, at = from, longest = Math.Min(StepTicks, Track.PassTicks / LeastSteps);
        while (at < to)
        {
            (double rises, double sets) = Track.PassAt(at);
            double start = Math.Max(at, rises), end = Math.Min(to, sets);
            if (start >= to) break;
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
        // What is left of the pass under way, or the whole of the next one; then whole passes by count; then the last one summed.
        double sets = Track.PassAt(from).Sets;
        SkyCarried first = Carry(from, sets, bits, down);
        double left = bits - first.Bits;
        if (left <= 1e-6) return first.Until;
        double whole = Math.Ceiling(left / each) - 1;
        double rises = Track.PassAt(sets + 1e-6).Rises + whole * Track.LapTicks;
        return Carry(rises, rises + Track.PassTicks, left - whole * each, down).Until;
    }
}
