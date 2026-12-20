using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How a building machine's parts are mended, a plant's or any machine's on the shared model (Framework 0.812.0; docs/development/machine-systems.md,
/// slice 4, MS9 and MS12: the plants' PlantMendRule, written for them in Framework 0.426.0, made the one rule). What is lost is what mending takes: a
/// worn part takes the share of its materials it has lost, and one changed whole (a catalyst, or a machine's service, which is authored as the whole
/// job) takes them all. Which comes next: what the player asked for first, then the most worn below the level parts are kept above; one that cannot be
/// touched now (too hot) is passed over and holds up no other. Every figure is authored. Game-free.
/// </summary>
public static class MendRule
{
    /// <summary>The least share of a part's work that mending it takes, however little is wrong: it is opened and shut again all the same.</summary>
    public const double LeastWork = 0.2;
    /// <summary>How much of a part's health a blow takes for each share of the building's hit points it takes.</summary>
    public const double HitFactor = 2;

    static double Lost(double health, bool whole) => whole ? 1 : 1 - Math.Clamp(health, 0, 1);

    /// <summary>How many of one material: rounded up, so mending twice at half worn never costs less than once at the end.</summary>
    public static int Needs(int count, double health, bool whole) => count <= 0 ? 0 : (int)Math.Ceiling(count * Lost(health, whole) - 1e-6);

    /// <summary>The work it takes: a share of the whole by what is lost, never less than <see cref="LeastWork"/>; all of it for a part changed whole.</summary>
    public static double Work(double work, double health, bool whole) => Math.Max(0, work) * Math.Max(LeastWork, Lost(health, whole));

    /// <summary>What a part changed whole gives back of one material.</summary>
    public static int GivesBack(int count, double share) => count <= 0 || share <= 0 ? 0 : (int)Math.Floor(count * Math.Min(1, share) + 1e-6);

    /// <summary>The health a blow leaves the part it lands on.</summary>
    public static double AfterHit(double health, double damage, double hitPoints) =>
        hitPoints <= 0 || damage <= 0 ? health : Math.Max(0, health - damage / hitPoints * HitFactor);

    /// <summary>
    /// The part to mend next, or -1: those the player asked for first, then the most worn below the level they are kept above. One that cannot be touched now, being too
    /// hot, is passed over, so it holds up no other. Among parts alike, the first.
    /// </summary>
    public static int Next(int parts, Func<int, double> health, Func<int, bool> asked, Func<int, bool> left, Func<int, bool> canBeTouched, double keepAbove)
    {
        int best = -1;
        for (int part = 0; part < parts; part++)
        {
            bool wanted = asked(part) ? health(part) < 1 : health(part) < keepAbove && !left(part);
            if (!wanted || !canBeTouched(part)) continue;
            if (best < 0 || (asked(part) && !asked(best)) || (asked(part) == asked(best) && health(part) < health(best))) best = part;
        }
        return best;
    }

    /// <summary>
    /// The first of several jobs that is wanted, or -1: a machine's services, each wanted once its reading has gone past its level, taken in the order
    /// its Defs list them. The same rule as <see cref="Next"/>, every job as worn as the next and none asked by hand.
    /// </summary>
    public static int First(int jobs, Func<int, bool> wanted) => Next(jobs, _ => 0, _ => false, job => !wanted(job), _ => true, keepAbove: 1);
}
