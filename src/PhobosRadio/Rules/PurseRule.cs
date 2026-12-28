using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A purse's figures (Framework 0.824.0; world industry IN4, slice 3 piece 3) [A, for the replay to set]: the share of a quadrum's output put by
/// in ordinary times and in hard times, and how many quadrums of ordinary putting-by it holds at most.
/// </summary>
public readonly record struct PurseFigures(double Share, double HardShare, int MostQuadrums)
{
    /// <summary>2 in 100 of a quadrum's output, half that in hard times, and at most two years of it (docs/development/world-industry-slice-3.md, piece 3).</summary>
    public static readonly PurseFigures Standard = new(0.02, 0.01, 8);
}

/// <summary>
/// The sums of a town's purse for works (Framework 0.824.0; IN4 in docs/development/world-industry.md, piece 3 of
/// docs/development/world-industry-slice-3.md): game-free, with tests, and no dice. Each quadrum a town puts by a share of its output, less in
/// hard times and nothing while it has fallen to another, up to a most it can hold; works are paid from it. It is its own purse: radios keep their
/// savings apart (the owner, card wi3-purse, 18 Dec 2026).
/// </summary>
public static class PurseRule
{
    /// <summary>What a quadrum of <paramref name="output"/> silver puts by: its share by the verdict, or none for a town fallen, or no output.</summary>
    public static double In(double output, EconomyVerdict verdict, bool fallen, PurseFigures f)
    {
        if (fallen || !(output > 0) || double.IsInfinity(output)) return 0.0;
        return output * (verdict == EconomyVerdict.Recession ? f.HardShare : f.Share);
    }

    /// <summary>The most a purse holds for a town of this output: its ordinary share for <see cref="PurseFigures.MostQuadrums"/> quadrums.</summary>
    public static double Most(double output, PurseFigures f) => output > 0 && !double.IsInfinity(output) ? output * f.Share * Math.Max(0, f.MostQuadrums) : 0.0;

    /// <summary>A purse after a quadrum: what it had, and what goes in, never above its most. One already above its most (its town shrank) keeps what it has.</summary>
    public static double After(double had, double output, EconomyVerdict verdict, bool fallen, PurseFigures f)
    {
        had = Math.Max(0.0, double.IsNaN(had) ? 0.0 : had);
        double most = Most(output, f);
        if (had >= most) return had;
        return Math.Min(most, had + In(output, verdict, fallen, f));
    }

    /// <summary>What part of a gift of <paramref name="silver"/> goes to the purse: <paramref name="share"/> of it, never less than none.</summary>
    public static double Gift(double silver, double share) => silver > 0 && share > 0 ? silver * Math.Min(1.0, share) : 0.0;

    /// <summary>The share of a gift's worth that goes to a town's purse for works (Framework 0.860.0; the owner, card wi3-push: a gift fills it) [A].</summary>
    public const double GiftShare = 0.25;

    /// <summary>What is left of the gifts in a purse after it paid <paramref name="cost"/>: its own silver goes first.</summary>
    public static double GivenAfter(double has, double given, double cost) => Math.Clamp(Math.Min(given, has - cost), 0.0, Math.Max(0.0, given));

    /// <summary>Whether a purse can pay a cost, and could not without what was given to it.</summary>
    public static bool NeedsGift(double has, double given, int cost) => given > 0 && has >= cost && has - given < cost;

    /// <summary>How much silver a purse is short of a cost, whole silver rounded up: 0 when it can pay.</summary>
    public static int ShortBy(double has, int cost) => cost <= 0 ? 0 : Math.Max(0, (int)Math.Ceiling(cost - Math.Max(0.0, has)));
}
