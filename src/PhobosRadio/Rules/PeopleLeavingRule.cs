using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Rules;

/// <summary>Where a share of a town's leavers may go: another town (by its id) or the colony (<see cref="PeopleLeavingRule.Colony"/>), and how strongly it draws them.</summary>
public readonly record struct LeavingDestination(int Id, double Pull);

/// <summary>People who moved this quadrum: from a town, to another town or the colony, how many (fractions carried).</summary>
public readonly record struct PeopleMove(int From, int To, double People);

/// <summary>
/// People leaving hard times, and coming back (PL1 to PL3; docs/development/living-economy-next.md, the owner's answers of 10 Dec 2026: "by depth and length",
/// "yes, a few, behind a setting"). <b>No dice</b>: the share that leaves is a figure of the recession's depth below the town's usual and how many quadrums
/// it has lasted, and where they go is shared out by each destination's pull. Fractions of people are carried, so a small town loses a person when its
/// share has added up to one. The game's turn and the tuning replay both call it.
/// </summary>
public static class PeopleLeavingRule
{
    /// <summary>The colony as a destination.</summary>
    public const int Colony = -1;

    /// <summary>How many quadrums in a row a place's verdicts end in hard times.</summary>
    public static int HardRun(EconomyPlace place)
    {
        int run = 0;
        for (int i = place.verdicts.Count - 1; i >= 0 && place.verdicts[i] == EconomyVerdict.Recession; i--) run++;
        return run;
    }

    /// <summary>
    /// The share of a town's own people who leave this quadrum: none until hard times have lasted <see cref="EconomyFigures.recessionRun"/> quadrums;
    /// then <see cref="EconomyFigures.leaveShare"/> for each tenth of output below its usual, times the quadrums lasted since then (the first counts
    /// one), at most <see cref="EconomyFigures.leaveMost"/>.
    /// </summary>
    public static double Share(double gap, int hardRun, EconomyFigures f)
    {
        if (hardRun < Math.Max(1, f.recessionRun) || gap >= 0 || f.leaveShare <= 0) return 0;
        double depth = Math.Min(1.0, -gap) * 10.0, lasted = hardRun - Math.Max(1, f.recessionRun) + 1;
        return Math.Clamp(f.leaveShare * depth * lasted, 0, Math.Clamp(f.leaveMost, 0f, 1f));
    }

    /// <summary>
    /// How many leave a town, and where to: shared out by the destinations' pulls. With no destination they still leave, to wander; they are away but
    /// hosted nowhere, so never come back. Each move is added to both places (<see cref="EconomyPlace.away"/>, <see cref="EconomyPlace.guests"/>).
    /// </summary>
    public static List<PeopleMove> Leave(int from, EconomyPlace place, int born, IReadOnlyList<LeavingDestination> to, IDictionary<int, EconomyPlace> places, EconomyFigures f)
    {
        var moves = new List<PeopleMove>();
        double own = Math.Max(0, born - place.away), leaving = own * Share(place.Gap(f), HardRun(place), f);
        if (leaving <= 0) return moves;
        place.away += leaving;
        double pulls = to.Where(static d => d.Pull > 0).Sum(static d => d.Pull);
        if (pulls <= 0) return moves;
        foreach (LeavingDestination d in to)
        {
            if (d.Pull <= 0) continue;
            double share = leaving * d.Pull / pulls;
            moves.Add(new PeopleMove(from, d.Id, share));
            if (d.Id == Colony || !places.TryGetValue(d.Id, out EconomyPlace? host)) continue;
            host.guests[from] = (host.guests.TryGetValue(from, out double had) ? had : 0) + share;
        }
        return moves;
    }

    /// <summary>
    /// Coming back (PL3): a town out of hard times gets back <see cref="EconomyFigures.returnShare"/> of its people each other town hosts, each quadrum,
    /// until fewer than a tenth of a person is left there. Those who went to the colony or wandered off stay gone.
    /// </summary>
    public static double Return(int home, EconomyPlace place, IDictionary<int, EconomyPlace> places, EconomyFigures f)
    {
        if (place.run.Verdict == EconomyVerdict.Recession || place.away <= 0 || f.returnShare <= 0) return 0;
        double back = 0;
        foreach (KeyValuePair<int, EconomyPlace> each in places)
        {
            EconomyPlace host = each.Value;
            if (each.Key == home || !host.guests.TryGetValue(home, out double there)) continue;
            double coming = there < 0.1 ? there : there * Math.Clamp(f.returnShare, 0f, 1f);
            if ((there -= coming) < 1e-6) host.guests.Remove(home);
            else host.guests[home] = there;
            back += coming;
        }
        place.away = Math.Max(0, place.away - back);
        return back;
    }

    /// <summary>
    /// A place that grew or shrank has its kept outputs scaled to its new size [A], so its usual is a town of its size and its gap reads per head: a town that
    /// lost people is smaller, not deeper in hard times for it, and one that took them in is larger, not booming for it.
    /// </summary>
    public static void Rebase(EconomyPlace place, int before, int after)
    {
        if (before <= 0 || after <= 0 || before == after) return;
        double ratio = (double)after / before;
        for (int i = 0; i < place.outputs.Count; i++) place.outputs[i] *= ratio;
    }

    /// <summary>
    /// A place's people now: those it was founded with, less its own who are away, with the guests it hosts; never below one.
    /// </summary>
    public static int People(EconomyPlace place, int born) => Math.Max(1, (int)Math.Round(born - place.away + place.guests.Values.Sum(), MidpointRounding.AwayFromZero));
}
