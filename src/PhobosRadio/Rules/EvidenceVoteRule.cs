using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>
/// The weights a joint research project's field is found by (Framework 0.686.0; the repository's docs/development/radio-data-links.md, DL89), each the whole
/// of one kind of evidence's vote. All authored [A], chosen by scripts/joint-fields.py against the projects whose field is pinned: the best of 648 tries
/// put 192 of 226 right, against 172 for the old cascade. A rules Def may hold one, so each can be changed in XML.
/// </summary>
public class JointFieldVoteFigures
{
    /// <summary>What it unlocks, by the fields' own tests.</summary>
    public float unlocks = 2f;
    /// <summary>The architect tabs and thing categories of what it unlocks, by what the pinned projects' things in them are.</summary>
    public float learned = 1.5f;
    /// <summary>Its own name.</summary>
    public float name = 2.5f;
    /// <summary>Its description.</summary>
    public float description = 1.5f;
    /// <summary>The research it needs, and what needs it.</summary>
    public float neighbours = 0.75f;
    /// <summary>The other projects on its research tab (Framework 0.688.1): small, so a tab that mixes every field says little, and a mod's own tab, all of one
    /// field, settles what its other evidence leaves level. It put all 21 of IRBM's projects under strategic weapons, and left the grade at 193 of 226.</summary>
    public float tab = 0.5f;
    /// <summary>The least the winning field needs, or the project is general.</summary>
    public float least = 0.75f;
    /// <summary>The least things of a known field an architect tab or a thing category needs before it leans to one.</summary>
    public int learnFrom = 3;
}

/// <summary>
/// Kinds of evidence, each casting one vote of its own weight shared between the answers it points to by how strongly it points to each (Framework
/// 0.686.0). The answer with most votes wins, if it has enough. So no single kind decides alone, as the first in a cascade would, and a kind that points
/// everywhere at once counts for little anywhere. Game-free.
/// </summary>
public static class EvidenceVoteRule
{
    /// <summary>Each answer's part of the whole: scores of 3 and 1 are 0.75 and 0.25. Nothing, or nothing above nought, is no part.</summary>
    public static Dictionary<T, double> Shares<T>(IReadOnlyDictionary<T, double> scores) where T : notnull
    {
        double total = scores.Values.Where(value => value > 0).Sum();
        return total <= 0 ? new Dictionary<T, double>() : scores.Where(pair => pair.Value > 0).ToDictionary(pair => pair.Key, pair => pair.Value / total);
    }

    /// <summary>Adds one kind of evidence's vote, of this weight, to the totals.</summary>
    public static void Add<T>(Dictionary<T, double> totals, IReadOnlyDictionary<T, double> scores, double weight) where T : notnull
    {
        if (weight <= 0) return;
        foreach (KeyValuePair<T, double> share in Shares(scores))
            totals[share.Key] = totals.GetValueOrDefault(share.Key) + share.Value * weight;
    }

    /// <summary>The answer with most votes, the lowest in order on a tie; the default when none has at least <paramref name="least"/>.</summary>
    public static T? Winner<T>(IReadOnlyDictionary<T, double> totals, double least, Func<T, int> order) where T : notnull
    {
        if (totals.Count == 0) return default;
        KeyValuePair<T, double> best = totals.OrderByDescending(pair => pair.Value).ThenBy(pair => order(pair.Key)).First();
        return best.Value >= least ? best.Key : default;
    }
}
