using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// One wire across the country with the ground as the way back (Framework 0.455.0; docs/development/remote-power.md, RP3 and RP9). Game-free.
/// <para>The loss is the real sum: a current of watts ÷ volts through the wire's ohms turns current² × ohms into heat. The voltage is taken to be held up along the way, as real long lines of
/// this kind do with regulators, so the sum is added up over the length: what arrives = sent ÷ (1 + sent × ohms ÷ volts²). Little power goes very far; however much is sent, no more than
/// volts² ÷ ohms ever arrives.</para>
/// </summary>
public static class PowerLineRule
{
    /// <summary>What arrives of what is sent.</summary>
    public static double Arrives(double sent, double ohms, double volts) => sent <= 0 ? 0 : sent / (1 + sent * Math.Max(0, ohms) / (volts * volts));

    /// <summary>What must be sent for so much to arrive, or infinity where the wire cannot carry it.</summary>
    public static double MustSend(double wanted, double ohms, double volts)
    {
        if (wanted <= 0) return 0;
        double left = 1 - wanted * Math.Max(0, ohms) / (volts * volts);
        return left <= 0 ? double.PositiveInfinity : wanted / left;
    }

    /// <summary>The most one place is given through so many ohms: where half of what is sent arrives. Beyond it almost all that is added only warms the wire.</summary>
    public static double Carries(double ohms, double volts) => ohms <= 0 ? double.PositiveInfinity : volts * volts / (2 * ohms);

    /// <summary>The wire's ohms for one tile.</summary>
    public static double TileOhms(double ohmsPerKilometre) => Math.Max(0, ohmsPerKilometre) * WorldScaleRule.KilometresPerTile;

    /// <summary>
    /// The chance a stretch falls in a day: a small one when it is new and seen to, more each year nobody looks at it, more where it rains much (storms), and twice as much under trees.
    /// </summary>
    public static double FallChance(double chancePerDay, double yearsUntended, double rainfallMm, bool trees) =>
        Math.Min(1, Math.Max(0, chancePerDay) * (1 + Math.Max(0, yearsUntended)) * (0.5 + Math.Min(4000, Math.Max(0, rainfallMm)) / 2000) * (trees ? 2 : 1));

    /// <summary>How much more work a stretch is on rising ground: 0 for flat, 1 for small hills, 2 for large ones, 3 for mountains.</summary>
    public static double WorkFactor(int steepness) => steepness <= 0 ? 1 : steepness == 1 ? 1.15 : steepness == 2 ? 1.4 : 1.8;
}

/// <summary>A town's contract for power (Framework 0.455.0; RP6): what it wants, what it pays, and how it takes being left in the dark. Game-free.</summary>
public static class PowerContractRule
{
    /// <summary>What a town of so many people would take, in watts, to the nearest 500.</summary>
    public static int Wants(int people, double wattsPerPerson, int least, int most) =>
        Math.Max(least, Math.Min(most, (int)Math.Round(Math.Max(0, people) * wattsPerPerson / 500) * 500));

    /// <summary>Silver for so many watts over some days.</summary>
    public static double Pay(double watts, double days, double silverPerKilowattDay) => Math.Max(0, watts) / 1000 * Math.Max(0, days) * Math.Max(0, silverPerKilowattDay);

    /// <summary>Whether they count as left in the dark: less than half of what was agreed.</summary>
    public static bool Dark(double gets, double agreed) => gets < agreed / 2;

    /// <summary>How much goodwill being cut off without notice costs: more the longer they relied on it, up to a limit. Never negative.</summary>
    public static int Anger(double daysRelied, int first, double daysForOneMore, int most) =>
        Math.Min(most, Math.Max(0, first) + (daysForOneMore <= 0 ? 0 : (int)Math.Floor(Math.Max(0, daysRelied) / daysForOneMore)));
}
