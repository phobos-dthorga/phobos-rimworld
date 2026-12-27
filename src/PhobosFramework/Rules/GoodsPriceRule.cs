using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>How strongly a town's prices move with its goods (world industry slice 2, piece 1; Framework 0.779.0): a setting's steps [A, the owner's default].</summary>
public enum GoodsPriceStrength
{
    /// <summary>No change: prices as the game makes them.</summary>
    None,
    /// <summary>0.9 to 1.1 [A].</summary>
    Gentle,
    /// <summary>0.8 to 1.2: the owner's default (EC8's card 10).</summary>
    Ordinary,
    /// <summary>0.6 to 1.6 [A, EC8's wide end]: uneven, dearer further than cheaper.</summary>
    Wide,
}

/// <summary>How far down (cheaper, for a town with spare) and up (dearer, for one that lacks) a price may go from 1, as shares.</summary>
public readonly record struct GoodsPriceSpan(double Down, double Up);

/// <summary>
/// A town's price factor for a family of goods (world industry slice 2, piece 1, IN23, EC8; Framework 0.779.0), game-free: <b>the one place a regional
/// price is worked out</b> (the <c>goods-price</c> code guard). The target is the town's own goods, made and arriving against needed (the owner's
/// <c>wi2-price-basis</c>), so a town that makes a good sells it cheaply for good; the factor moves a third of the way to its target each quadrum [A], so
/// nothing jumps on the day it is added (IN13) and a price fades over about three quadrums after its cause.
/// </summary>
public static class GoodsPriceRule
{
    /// <summary>The share of the gap to its target a factor moves each quadrum [A]: about three quadrums to be felt, and to fade.</summary>
    public const double StepShare = 1.0 / 3.0;

    /// <summary>A setting's span (agent's steps [A]; the ordinary default the owner's).</summary>
    public static GoodsPriceSpan Span(GoodsPriceStrength strength) => strength switch
    {
        GoodsPriceStrength.None => new GoodsPriceSpan(0.0, 0.0),
        GoodsPriceStrength.Gentle => new GoodsPriceSpan(0.1, 0.1),
        GoodsPriceStrength.Wide => new GoodsPriceSpan(0.4, 0.6),
        _ => new GoodsPriceSpan(0.2, 0.2),
    };

    /// <summary>
    /// The price a town's goods point to: 1 less <see cref="GoodsPriceSpan.Down"/> at most where it has (makes, plus what deals bring:
    /// <paramref name="arriving"/>) more than it needs, 1 plus <see cref="GoodsPriceSpan.Up"/> at most where it lacks, by the gap over the larger of the
    /// two; 1 where it neither has nor needs any.
    /// </summary>
    public static double Target(double made, double need, double arriving, GoodsPriceSpan span)
    {
        double has = Clean(made) + Clean(arriving);
        need = Clean(need);
        double scale = Math.Max(has, need);
        if (scale <= 0.0) return 1.0;
        double gap = Math.Clamp((has - need) / scale, -1.0, 1.0);
        return gap >= 0.0 ? 1.0 - Math.Clamp(Clean(span.Down), 0.0, 0.99) * gap : 1.0 - Clean(span.Up) * gap;
    }

    /// <summary>A factor moved <paramref name="share"/> of the way from <paramref name="was"/> to <paramref name="target"/>.</summary>
    public static double Step(double was, double target, double share = StepShare)
    {
        if (double.IsNaN(was) || double.IsInfinity(was) || was <= 0.0) was = 1.0;
        if (double.IsNaN(target) || double.IsInfinity(target) || target <= 0.0) target = 1.0;
        return was + (target - was) * Math.Clamp(share, 0.0, 1.0);
    }

    static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) ? 0.0 : Math.Max(0.0, value);
}

/// <summary>
/// Every town's price factors by family (world industry slice 2, piece 1; Framework 0.779.0): built once a quadrum after the deliveries, from the town sums.
/// <b>Piece 1 moves nothing</b>: the table is shown, not used. A town new to it starts at 1, so adding it moves nothing at once; a town no longer summed is
/// dropped. Saved as one line a town, "family=factor;..." in key order, so a family added or removed by a mod costs no other its factor.
/// </summary>
public sealed class GoodsPriceTable
{
    readonly Dictionary<string, double[]> factors = new(StringComparer.Ordinal);
    readonly Dictionary<string, string> unbound = new(StringComparer.Ordinal);
    IReadOnlyList<GoodsFamilyFigures> bound = Array.Empty<GoodsFamilyFigures>();

    /// <summary>Towns in the table.</summary>
    public int Count => factors.Count + unbound.Count;

    /// <summary>A town's factors in the order of the families last bound, or none.</summary>
    public double[]? Of(string town) => factors.TryGetValue(town, out double[]? f) ? f : null;

    /// <summary>A town's factor for a family by its index in the families bound: 1 where none is known.</summary>
    public double Factor(string town, int family) =>
        factors.TryGetValue(town, out double[]? f) && family >= 0 && family < f.Length ? f[family] : 1.0;

    /// <summary>Empties the table (world industry turned off: prices return to the game's at once).</summary>
    public void Clear()
    {
        factors.Clear();
        unbound.Clear();
    }

    /// <summary>
    /// The quadrum's step: each summed town's factor moved a third of the way to its target (<see cref="GoodsPriceRule.Target"/>, with what its deals in
    /// force bring counted as had). A town not summed this quadrum leaves the table.
    /// <para><paramref name="traded"/> (Framework 0.937.0, YD27): what the colony itself took from each town and brought it in the quadrum, by town and family
    /// (<see cref="ColonyTradeBook.In"/>): taken counts as needed there, brought as had. Null for none.</para>
    /// </summary>
    public void Update(IReadOnlyDictionary<string, IndustryTownSums> sums, IReadOnlyList<GoodsFamilyFigures> families, GoodsPriceSpan span,
        double share = GoodsPriceRule.StepShare, IReadOnlyDictionary<(string Town, string Family), (double Took, double Gave)>? traded = null)
    {
        Bind(families);
        int n = families.Count;
        foreach (string gone in factors.Keys.Where(key => !sums.ContainsKey(key)).ToList()) factors.Remove(gone);
        foreach (KeyValuePair<string, IndustryTownSums> each in sums)
        {
            IndustryTownSums s = each.Value;
            if (!factors.TryGetValue(each.Key, out double[]? was) || was.Length != n)
            {
                // A town's first quadrum in the table holds it at 1: adding the mod, or a town new to the world, moves nothing that quadrum (IN13).
                factors[each.Key] = Enumerable.Repeat(1.0, n).ToArray();
                continue;
            }
            for (int i = 0; i < n; i++)
            {
                double made = i < s.Makes.Length ? s.Makes[i] : 0.0, need = i < s.Needs.Length ? s.Needs[i] : 0.0;
                double arriving = i < s.Has.Length ? Math.Max(0.0, s.Has[i] - made) : 0.0;
                if (traded != null && traded.TryGetValue((each.Key, families[i].Key), out (double Took, double Gave) colony)) (need, arriving) = (need + colony.Took, arriving + colony.Gave);
                was[i] = GoodsPriceRule.Step(was[i], GoodsPriceRule.Target(made, need, arriving, span), share);
            }
        }
    }

    /// <summary>Maps saved lines onto the families' order, once the families are known; a family the line lacks starts at 1.</summary>
    public void Bind(IReadOnlyList<GoodsFamilyFigures> families)
    {
        if (ReferenceEquals(bound, families) && unbound.Count == 0) return;
        if (families.Count == 0) return;
        // Factors bound to an older order are carried by key.
        if (!ReferenceEquals(bound, families))
        {
            foreach (KeyValuePair<string, double[]> each in factors) unbound[each.Key] = LineOf(each.Value, bound);
            factors.Clear();
        }
        foreach (KeyValuePair<string, string> each in unbound)
        {
            Dictionary<string, double> read = Read(each.Value);
            factors[each.Key] = families.Select(f => read.TryGetValue(f.Key, out double v) ? v : 1.0).ToArray();
        }
        unbound.Clear();
        bound = families;
    }

    /// <summary>The table as saved lines: town keys and their lines, in key order.</summary>
    public (List<string> Towns, List<string> Lines) ToLines()
    {
        var towns = new List<string>();
        var lines = new List<string>();
        foreach (KeyValuePair<string, double[]> each in factors.OrderBy(static p => p.Key, StringComparer.Ordinal))
        {
            towns.Add(each.Key);
            lines.Add(LineOf(each.Value, bound));
        }
        foreach (KeyValuePair<string, string> each in unbound.OrderBy(static p => p.Key, StringComparer.Ordinal))
        {
            towns.Add(each.Key);
            lines.Add(each.Value);
        }
        return (towns, lines);
    }

    /// <summary>Back from saved lines; bound to the families at the next <see cref="Bind"/> or <see cref="Update"/>. A pair that does not read is passed over.</summary>
    public void Restore(IReadOnlyList<string>? towns, IReadOnlyList<string>? lines)
    {
        Clear();
        bound = Array.Empty<GoodsFamilyFigures>();
        for (int i = 0; i < Math.Min(towns?.Count ?? 0, lines?.Count ?? 0); i++)
            if (!string.IsNullOrEmpty(towns![i])) unbound[towns[i]] = lines![i] ?? "";
    }

    static string LineOf(double[] values, IReadOnlyList<GoodsFamilyFigures> families) => string.Join(";",
        Enumerable.Range(0, Math.Min(values.Length, families.Count)).OrderBy(i => families[i].Key, StringComparer.Ordinal)
            .Select(i => families[i].Key + "=" + values[i].ToString("0.####", CultureInfo.InvariantCulture)));

    static Dictionary<string, double> Read(string line)
    {
        var read = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (string pair in line.Split(';'))
        {
            int at = pair.IndexOf('=');
            if (at > 0 && double.TryParse(pair.Substring(at + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out double v)
                && !double.IsNaN(v) && !double.IsInfinity(v) && v > 0.0) read[pair.Substring(0, at)] = v;
        }
        return read;
    }
}
