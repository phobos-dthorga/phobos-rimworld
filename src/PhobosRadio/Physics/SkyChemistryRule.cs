using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;

namespace Phobos.Radio.Physics;

/// <summary>One note of a molecule: its frequency, in MHz, and how warm it stands in an ordinary cloud, in kelvin; below 0 for a dark one.</summary>
public readonly record struct MoleculeNote(double MHz, double Kelvin);

/// <summary>A cloud of molecules in a world's galaxy: where it stands, how fast it comes or goes, how strong its notes are beside an ordinary one's, and how warm it is, in kelvin.</summary>
public sealed record MoleculeCloud(int Number, Vec3 Direction, double SpeedKms, double Strength, double WarmthK);

/// <summary>
/// Chemistry between the stars (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HT7). Game-free. Which molecules there are, and their notes, are Defs; a cloud's own are drawn
/// from the world's seed and the molecule's name, so one more molecule moves none of the others.
/// </summary>
public static class SkyChemistryRule
{
    public const int Clouds = 12;
    /// <summary>The width of a note that is told apart, in km/s, how many times over the noise a molecule must stand, and how wide a note is in a cloud.</summary>
    public const double ChannelKms = 0.8, Sure = 6, SpreadKms = 2.2;
    /// <summary>The energy between ammonia's first two notes, as a temperature (Ho and Townes 1983).</summary>
    const double AmmoniaK = 41.5;

    public static IReadOnlyList<MoleculeCloud> Of(int seed, Galaxy galaxy)
    {
        var made = new List<MoleculeCloud>(Clouds);
        for (int i = 0; i < Clouds; i++)
        {
            var dice = new SkyDice(seed, 2000 + i);
            // Spread round the plane, so every home has some that pass over it.
            double longitude = 2 * Math.PI * (i + dice.Between(0.1, 0.9)) / Clouds, latitude = dice.Bell() * 1.5 * Math.PI / 180, far = dice.Between(0.4, 5);
            double x = galaxy.OurKpc - far * Math.Cos(longitude), y = far * Math.Sin(longitude), kpc = Math.Max(0.5, Math.Sqrt(x * x + y * y));
            double speed = (galaxy.SpeedAt(kpc) * galaxy.OurKpc / kpc - galaxy.OurSpeedKms) * Math.Sin(longitude) + dice.Bell() * 5;
            made.Add(new MoleculeCloud(i, galaxy.Toward(longitude, latitude), Math.Round(Math.Clamp(speed, -75, 75)), dice.Between(0.55, 1.5), dice.Between(12, 55)));
        }
        return made;
    }

    /// <summary>Whether a cloud holds a molecule: by chance, but the likeliest cloud of a world always does, so every molecule is somewhere to be found.</summary>
    public static bool Holds(int seed, int cloud, string molecule, double chance)
    {
        int name = SkyDice.Of(molecule);
        double mine = Roll(cloud);
        if (mine < chance) return true;
        for (int other = 0; other < Clouds; other++)
            if (other != cloud && Roll(other) <= mine) return false;
        return true;

        double Roll(int number) => new SkyDice(unchecked(seed ^ name), 3000 + number).Between(0, 1);
    }

    /// <summary>The noise left in one channel of a note, in kelvin, after so many hours, both ways of the wave added.</summary>
    public static double NoiseK(double mhz, double systemK, double hours) =>
        systemK / Math.Sqrt(mhz * 1e6 * (ChannelKms / TelescopeRule.LightKms) * Math.Max(1, hours * 3600) * 2);

    /// <summary>How many times over the noise a molecule stands, all the notes a telescope can hear taken together.</summary>
    public static double Stands(IEnumerable<MoleculeNote> notes, double strength, double topMHz, double hours, Func<double, double> systemK)
    {
        double all = 0;
        foreach (MoleculeNote note in notes)
            if (note.MHz <= topMHz) all += Math.Pow(note.Kelvin * strength / NoiseK(note.MHz, systemK(note.MHz), hours), 2);
        return Math.Sqrt(all);
    }

    /// <summary>How many times higher ammonia's first note stands than its second in a cloud so warm (Ho and Townes's rotation temperature, thin gas).</summary>
    public static double AmmoniaRatio(double warmthK) => 3.0 / 5 * Math.Exp(AmmoniaK / warmthK);

    /// <summary>The warmth of a cloud from that: the sum the other way round.</summary>
    public static double WarmthK(double ratio) => AmmoniaK / Math.Log(5.0 / 3 * ratio);

    /// <summary>How strong a note is at a speed, beside its highest: one hump, a maser's few needles, or ammonia's five.</summary>
    public static double Line(double speedKms, double cloudKms, int needles, bool five)
    {
        double v = speedKms - cloudKms;
        if (needles >= 4) return Hump(v, 0.9) + 0.5 * Hump(v + 9, 0.8) + 0.35 * Hump(v - 14, 0.8) + 0.22 * Hump(v - 5, 0.8);
        if (needles > 0) return Hump(v, 0.9) + 0.4 * Hump(v - 3.2, 0.8) + 0.25 * Hump(v + 4, 0.8);
        if (five) return Hump(v, 1.6) + 0.28 * (Hump(v - 19.4, 1.4) + Hump(v + 19.4, 1.4) + Hump(v - 7.5, 1.4) + Hump(v + 7.5, 1.4));
        return Hump(v, SpreadKms);

        static double Hump(double off, double wide) => Math.Exp(-off * off / (2 * wide * wide));
    }
}
