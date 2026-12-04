using System;

namespace Phobos.Radio.Physics;

/// <summary>How a quarrel between two towns ended, once the colony had its say.</summary>
public enum QuarrelEnd { Backed, Peace, Failed, Out }

/// <summary>
/// The world writing to the colony (Radio 0.196.0; docs/development/radio-mail.md, slice 5): how often, who is likelier to, what an honest stranger's silver comes to, and what
/// a colony's words are worth. Game-free. <b>Every figure is authored.</b>
/// </summary>
public static class WorldPostRule
{
    /// <summary>The chance in one game hour that a letter is written, for one every so many days.</summary>
    public static double HourlyChance(double days) => days <= 0 ? 0 : Math.Min(1.0, 1.0 / (24.0 * days));

    /// <summary>How much likelier somebody writes whom the colony has written to.</summary>
    public const double KnownWeight = 4;
    /// <summary>The distance at which a town writes half as often as a neighbour, in tiles.</summary>
    public const double HalfTiles = 30;

    /// <summary>How likely a town is to be the one that writes: friends most, near ones more, and less for each letter that was never answered.</summary>
    public static double Weight(double tiles, bool known, int unanswered) =>
        (known ? KnownWeight : 1) * HalfTiles / (HalfTiles + Math.Max(0, tiles)) / (1 + Math.Max(0, unanswered));

    // ---- Strangers with silver to move ----

    /// <summary>How often the same stranger asks again before they are heard of no more.</summary>
    public const int MostAsks = 3;
    const double AskMore = 1.5;

    /// <summary>What they ask for the next time: more, in round figures.</summary>
    public static int NextPrice(int silver) => Round(silver * AskMore);

    /// <summary>What an honest one sends back, for all the colony has sent.</summary>
    public static int Returned(int sent, double times) => Round(sent * times);

    /// <summary>To the nearest ten, as people write sums.</summary>
    public static int Round(double silver) => Math.Max(10, (int)Math.Round(silver / 10.0) * 10);

    // ---- What words are worth ----

    /// <summary>The chance that two towns listen to somebody who urges peace, by how well they talk (Social, 0 to 20): never hopeless and never sure.</summary>
    public static double PeaceChance(int social) => Math.Clamp(0.25 + 0.03 * social, 0.25, 0.85);

    /// <summary>The chance that a doctor's letter is enough to save somebody they have never seen, by how good they are (Medical, 0 to 20).</summary>
    public static double AdviceChance(int medical) => Math.Clamp(0.04 * medical, 0, 0.7);

    /// <summary>The chance that they notice a letter was opened before it was sent on.</summary>
    public const double NoticedChance = 0.5;
}
