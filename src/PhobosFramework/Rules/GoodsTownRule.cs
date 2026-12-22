using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>The town sums' figures (world industry IN11 to IN14). Every one is the agent's proposal [A], for the owner to revise and the replay to tune.</summary>
public sealed class GoodsTownFigures
{
    /// <summary>What a family makes in a place each size smaller than its least (IN14), as a share of what it would make there in full.</summary>
    public double PlaceStepShare = 0.25;
    /// <summary>What a town below a family's least tech level makes of it, as a share of the full figure: it trades for such goods instead.</summary>
    public double TechShortMake = 0.0;
    /// <summary>What a town below a family's least tech level wants of it, as a share of the full figure: a medieval town wants few components.</summary>
    public double TechShortNeed = 0.25;
    /// <summary>The most all of a town's halls together add to its output, as a share of it: what a client's workshop gives today (IN11).</summary>
    public double HallCap = 0.25;
    /// <summary>What a person needs in a quadrum, in silver: the economy's crafts and ordinary harvest together (6 + 4, <see cref="EconomyFigures"/>).</summary>
    public double NeedPerPerson = 10.0;
    /// <summary>How fast a town learns its usual share met, as the share of the gap it moves by each quadrum: about four years' memory, as for frost (IN13).</summary>
    public double UsualLearn = 0.25;
    /// <summary>
    /// What the ground does to a family it feeds (IN25 to IN27, Framework 0.772.0): a town on ground that gives none of the family's yields weighs it by
    /// <see cref="GroundBare"/>, one on the richest by <see cref="GroundRich"/>, in between by the yield's share. So an ore valley makes metal and a salt
    /// flat makes chemicals, and neither makes from nothing: <see cref="GoodsTownRule.Makes"/> still divides the same output [A].
    /// </summary>
    public double GroundBare = 0.25, GroundRich = 2.0;
    /// <summary>
    /// How far a town's own price for a family moves with its own spare or lack, either way, as a share of its usual worth (Framework 0.772.0): the 0.8 to
    /// 1.2 span the owner chose for EC8. Watch only: it decides only which deal settles first in the sums, never a price in the trade window.
    /// </summary>
    public double PriceSpan = 0.2;
    /// <summary>
    /// Deals felt in a town's fortunes (slice 2, piece 6; Framework 0.783.0): the most what its deals bring above its usual adds to a quadrum's output, and
    /// the most what they fail to bring below it takes away, each as a share of that output. The gain stays below the economy's boom line (0.05), so better
    /// deals alone never make a boom; the loss is held at the halls' own cap [A, both, for the replay to tune].
    /// </summary>
    public double FeltGainMost = 0.04, FeltLossMost = 0.25;
}

/// <summary>What a town's deals did to its fortunes in a quadrum (slice 2, piece 6): silver above or below its usual, and the family that moved it most.</summary>
/// <param name="Silver">Silver for its next output: below 0 a lack, above 0 plenty; 0 for nothing felt.</param>
/// <param name="Family">The index of the family that moved it most, in the direction of <paramref name="Silver"/>; -1 for none.</param>
public readonly record struct GoodsFelt(double Silver, int Family);

/// <summary>
/// What a town makes and needs, by family (world industry IN11 to IN14; Framework 0.769.0), game-free. <b>Nothing here moves a price, a verdict,
/// stock or a trip</b>: these are the sums a later slice feeds the living economy, and the first slice only watches them.
/// <para>Every array is by family, in the order of the <see cref="GoodsFamilyFigures"/> list given, in silver a quadrum.</para>
/// </summary>
public static class GoodsTownRule
{
    /// <summary>
    /// What a town makes (IN11): its present output, <b>divided</b> among the families by each one's share of an ordinary town, its size against the
    /// family's least place (IN14), its tech level against the family's least, and its ground (<paramref name="ground"/>, a factor by family, 1 where
    /// none is given). Then its halls (<paramref name="hallWork"/>: the worth of each family's halls' work) are added, all of them together never
    /// more than <see cref="GoodsTownFigures.HallCap"/> of the output, so no silver comes from nothing. Without halls the sum is the output exactly.
    /// </summary>
    public static double[] Makes(double output, int place, int tech, IReadOnlyList<GoodsFamilyFigures> families, GoodsTownFigures figures,
        IReadOnlyList<double>? ground = null, IReadOnlyList<double>? hallWork = null)
    {
        int n = families.Count;
        var made = new double[n];
        output = Clean(output);
        if (n == 0 || output <= 0.0) return made;
        var weights = new double[n];
        for (int i = 0; i < n; i++)
        {
            GoodsFamilyFigures family = families[i];
            double weight = Clean(family.MakeShare) * PlaceFactor(place, family.LeastPlace, figures) * (tech < family.LeastTech ? Clean(figures.TechShortMake) : 1.0);
            weights[i] = weight * (ground != null && i < ground.Count ? Clean(ground[i]) : 1.0);
        }
        double sum = weights.Sum();
        if (sum <= 0.0)
        {
            // A town whose ground and level rule out every family still makes its output: spread by the ordinary shares alone.
            for (int i = 0; i < n; i++) weights[i] = Clean(families[i].MakeShare);
            sum = weights.Sum();
        }
        if (sum <= 0.0) return made;
        for (int i = 0; i < n; i++) made[i] = output * weights[i] / sum;
        if (hallWork == null) return made;
        double halls = 0.0;
        for (int i = 0; i < n && i < hallWork.Count; i++) halls += Clean(hallWork[i]);
        if (halls <= 0.0) return made;
        double scale = Math.Min(1.0, Clean(figures.HallCap) * output / halls);
        for (int i = 0; i < n && i < hallWork.Count; i++) made[i] += Clean(hallWork[i]) * scale;
        return made;
    }

    /// <summary>A family's factor for a place's size (IN14): full at or above its least place, <see cref="GoodsTownFigures.PlaceStepShare"/> for each size short of it.</summary>
    public static double PlaceFactor(int place, int leastPlace, GoodsTownFigures figures) =>
        place >= leastPlace ? 1.0 : Math.Pow(Math.Clamp(figures.PlaceStepShare, 0.0, 1.0), leastPlace - place);

    /// <summary>
    /// What a town needs (IN12): a basket by its people and tech level (each family's share of <see cref="GoodsTownFigures.NeedPerPerson"/>, less for
    /// goods above its level), plus its halls' inputs (<paramref name="hallInputs"/>, from <see cref="HallInputs"/>).
    /// </summary>
    public static double[] Needs(int people, int tech, IReadOnlyList<GoodsFamilyFigures> families, GoodsTownFigures figures, IReadOnlyList<double>? hallInputs = null)
    {
        int n = families.Count;
        var needs = new double[n];
        double basket = Math.Max(0, people) * Clean(figures.NeedPerPerson);
        for (int i = 0; i < n; i++)
        {
            GoodsFamilyFigures family = families[i];
            needs[i] = basket * Clean(family.NeedShare) * (tech < family.LeastTech ? Clean(figures.TechShortNeed) : 1.0);
            if (hallInputs != null && i < hallInputs.Count) needs[i] += Clean(hallInputs[i]);
        }
        return needs;
    }

    /// <summary>
    /// What a hall's work of <paramref name="workWorth"/> silver needs in inputs, by family, from its family's row of the input table: the product's
    /// worth is the work over the share the work adds, and the rest of it is inputs, split as the row's shares say. Inputs no family sorts are left out.
    /// </summary>
    public static double[] HallInputs(double workWorth, GoodsInputRow? row, IReadOnlyList<GoodsFamilyFigures> families)
    {
        var inputs = new double[families.Count];
        workWorth = Clean(workWorth);
        if (row == null || workWorth <= 0.0 || row.WorkShare <= 0.0) return inputs;
        double product = workWorth / row.WorkShare;
        double material = product - workWorth;
        for (int i = 0; i < families.Count; i++)
            if (row.Shares.TryGetValue(families[i].Key, out double share)) inputs[i] = material * Clean(share);
        return inputs;
    }

    /// <summary>The share of each family's need that is met (1 where nothing is needed, never above 1): <paramref name="has"/> is what is at hand, made or brought.</summary>
    public static double[] Met(IReadOnlyList<double> has, IReadOnlyList<double> needs)
    {
        var met = new double[needs.Count];
        for (int i = 0; i < needs.Count; i++)
        {
            double need = Clean(needs[i]);
            met[i] = need <= 0.0 ? 1.0 : Math.Clamp(Clean(i < has.Count ? has[i] : 0.0) / need, 0.0, 1.0);
        }
        return met;
    }

    /// <summary>
    /// The ground's factor for each family (Framework 0.772.0), for <see cref="Makes"/>: 1 for a family no ground yield feeds; for one it does, from
    /// <see cref="GoodsTownFigures.GroundBare"/> to <see cref="GoodsTownFigures.GroundRich"/> by the best share among the yields <paramref name="yields"/>
    /// names (a ground sheet's yield name to its share, 0 to 1).
    /// </summary>
    public static double[] GroundFactors(IReadOnlyList<GoodsFamilyFigures> families, IReadOnlyDictionary<string, double> yields, GoodsTownFigures figures)
    {
        var factors = new double[families.Count];
        for (int i = 0; i < families.Count; i++)
        {
            List<string> fed = families[i].GroundYields;
            if (fed.Count == 0) { factors[i] = 1.0; continue; }
            double best = 0.0;
            foreach (string name in fed)
                if (yields.TryGetValue(name, out double share)) best = Math.Max(best, Math.Clamp(Clean(share), 0.0, 1.0));
            factors[i] = Clean(figures.GroundBare) + (Clean(figures.GroundRich) - Clean(figures.GroundBare)) * best;
        }
        return factors;
    }

    /// <summary>
    /// A town's own price for a family, as a share of its usual worth (Framework 0.772.0): cheaper where it makes more than it needs, dearer where it
    /// lacks, by at most <see cref="GoodsTownFigures.PriceSpan"/> either way; 1 where it neither makes nor needs it.
    /// </summary>
    public static double PriceShare(double made, double need, GoodsTownFigures figures)
    {
        // One rule for a regional price (Framework 0.779.0): the price table's target, with this one span both ways.
        double span = Math.Clamp(figures.PriceSpan, 0.0, 0.99);
        return GoodsPriceRule.Target(made, need, 0.0, new GoodsPriceSpan(span, span));
    }

    /// <summary>
    /// The share of each family's need its deals bring (slice 2, piece 6): what they bring in silver over the need, never above 1; 0 where nothing is
    /// needed. What a town makes itself is left out on purpose: it follows the town's own output, which the economy has already counted, so a poor
    /// harvest is never felt twice.
    /// </summary>
    public static double[] BroughtShare(IReadOnlyList<double> brought, IReadOnlyList<double> needs)
    {
        var share = new double[needs.Count];
        for (int i = 0; i < needs.Count; i++)
        {
            double need = Clean(needs[i]);
            share[i] = need <= 0.0 ? 0.0 : Math.Clamp(Clean(i < brought.Count ? brought[i] : 0.0) / need, 0.0, 1.0);
        }
        return share;
    }

    /// <summary>
    /// Deals felt in fortunes (slice 2, piece 6, IN18; the owner's card <c>wi2-verdicts</c>, "only the change from its usual"): each family's change from
    /// its usual share brought, times its need, is silver the town has or lacks against its usual. Summed, it is held to
    /// <see cref="GoodsTownFigures.FeltGainMost"/> of <paramref name="output"/> above and <see cref="GoodsTownFigures.FeltLossMost"/> below. No dice, and
    /// nothing from nothing: a town whose deals bring what they always did feels nothing.
    /// </summary>
    /// <param name="halls">What its halls' work came to above or below its usual, in silver (slice 3, piece 4): held with the rest.</param>
    public static GoodsFelt OutputChange(IReadOnlyList<double> change, IReadOnlyList<double> needs, double output, GoodsTownFigures figures, double halls = 0.0)
    {
        double sum = double.IsNaN(halls) || double.IsInfinity(halls) ? 0.0 : halls;
        int n = Math.Min(change.Count, needs.Count);
        var each = new double[n];
        for (int i = 0; i < n; i++)
        {
            double c = double.IsNaN(change[i]) || double.IsInfinity(change[i]) ? 0.0 : Math.Clamp(change[i], -1.0, 1.0);
            each[i] = c * Clean(needs[i]);
            sum += each[i];
        }
        output = Clean(output);
        double silver = Math.Clamp(sum, -Clean(figures.FeltLossMost) * output, Clean(figures.FeltGainMost) * output);
        if (silver == 0.0) return new GoodsFelt(0.0, -1);
        int most = -1;
        for (int i = 0; i < n; i++)
            if (Math.Sign(each[i]) == Math.Sign(silver) && (most < 0 || Math.Abs(each[i]) > Math.Abs(each[most]))) most = i;
        return new GoodsFelt(silver, most);
    }

    static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) ? 0.0 : Math.Max(0.0, value);
}

/// <summary>
/// A town's usual share met for each family (world industry IN13: only change counts), as its harvest has a usual. The first quadrum watched sets
/// the usual and counts nothing, so adding the mod, or a family new to the list, starts no recession; after that the usual moves towards each
/// quadrum's share by <see cref="GoodsTownFigures.UsualLearn"/>. Keyed by family, so a family added or removed by a mod costs no other its usual.
/// </summary>
public sealed class GoodsUsual
{
    readonly Dictionary<string, double> usual = new(StringComparer.Ordinal);

    public IReadOnlyDictionary<string, double> Values => usual;

    /// <summary>Back from saved keys and values; a key with no value, or two lists of different lengths, keeps what pairs.</summary>
    public static GoodsUsual FromLists(IReadOnlyList<string>? keys, IReadOnlyList<double>? values)
    {
        var made = new GoodsUsual();
        if (keys == null || values == null) return made;
        for (int i = 0; i < Math.Min(keys.Count, values.Count); i++)
            if (!string.IsNullOrEmpty(keys[i]) && !double.IsNaN(values[i])) made.usual[keys[i]] = Math.Clamp(values[i], 0.0, 1.0);
        return made;
    }

    /// <summary>The usual as one saved line, "family=share;..." in key order, invariant figures (Framework 0.772.0).</summary>
    public string ToLine() => string.Join(";", usual.OrderBy(pair => pair.Key, StringComparer.Ordinal)
        .Select(pair => pair.Key + "=" + pair.Value.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture)));

    /// <summary>Back from <see cref="ToLine"/>; a pair that does not read is passed over.</summary>
    public static GoodsUsual FromLine(string? line)
    {
        var made = new GoodsUsual();
        foreach (string pair in (line ?? "").Split(';'))
        {
            int at = pair.IndexOf('=');
            if (at > 0 && double.TryParse(pair.Substring(at + 1), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double value)
                && !double.IsNaN(value)) made.usual[pair.Substring(0, at)] = Math.Clamp(value, 0.0, 1.0);
        }
        return made;
    }

    /// <summary>The key a town's halls' usual work is kept under, beside its families'; no family Def may be named so.</summary>
    const string Halls = "halls";

    /// <summary>
    /// The change in a town's halls' work from its usual (slice 3, piece 4; Framework 0.860.0), both as shares of its output, then learns. A town with no
    /// halls yet has a usual of none, so its first hall is a gain; a town that never had one keeps nothing.
    /// </summary>
    public double TurnHalls(double share, GoodsTownFigures figures)
    {
        double now = double.IsNaN(share) ? 0.0 : Math.Clamp(share, 0.0, 1.0), was = usual.TryGetValue(Halls, out double had) ? had : 0.0;
        double next = was + (now - was) * Math.Clamp(figures.UsualLearn, 0.0, 1.0);
        if (next < 0.0005) usual.Remove(Halls);
        else usual[Halls] = next;
        return now - was;
    }

    /// <summary>
    /// This quadrum's change from the usual for each family (the share met now less the usual; 0 for a family seen the first time), then learns.
    /// </summary>
    public double[] Turn(IReadOnlyList<GoodsFamilyFigures> families, IReadOnlyList<double> met, GoodsTownFigures figures) => Turn(families, met, null, figures);

    /// <summary>
    /// As <see cref="Turn(IReadOnlyList{GoodsFamilyFigures}, IReadOnlyList{double}, GoodsTownFigures)"/>, but a family not yet known starts its usual
    /// only where <paramref name="seen"/> says so (slice 2, piece 6: the share its deals bring, first seen when a deal first brings it), so the first
    /// deal a town ever has sets its usual and counts no gain. A known family learns every quadrum, seen or not.
    /// </summary>
    public double[] Turn(IReadOnlyList<GoodsFamilyFigures> families, IReadOnlyList<double> met, IReadOnlyList<bool>? seen, GoodsTownFigures figures)
    {
        var change = new double[families.Count];
        double learn = Math.Clamp(figures.UsualLearn, 0.0, 1.0);
        for (int i = 0; i < families.Count; i++)
        {
            string key = families[i].Key;
            double now = i < met.Count && !double.IsNaN(met[i]) ? Math.Clamp(met[i], 0.0, 1.0) : 1.0;
            if (!usual.TryGetValue(key, out double was))
            {
                if (seen != null && !(i < seen.Count && seen[i])) continue;
                usual[key] = now;
                continue;
            }
            change[i] = now - was;
            usual[key] = was + (now - was) * learn;
        }
        return change;
    }
}
