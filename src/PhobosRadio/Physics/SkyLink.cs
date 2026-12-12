using System;
using System.Collections.Generic;
using Phobos.Framework.Space;

namespace Phobos.Radio.Physics;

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
    public const double SecondsPerTick = Phobos.Framework.Computing.TransferRule.SecondsPerTick;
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
