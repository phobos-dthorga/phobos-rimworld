using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a vessel joined to a heat main can give or take (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md, HM102 and HM103): by Newton's
/// law towards the main's grade, a kilowatt figure for each kelvin of difference, and never more than brings it to the end of what it may give. Game-free.
/// </summary>
public static class HeatMainRule
{
    /// <summary>How much hotter than a grade a vessel must be to give to it, kelvin: heat needs a difference to go across.</summary>
    public const double Approach = 20;

    /// <summary>The heat a vessel keeps for itself: what it is set to give only above, and always the approach over the grade.</summary>
    static double Floor(double gradeKelvin, double setKelvin) => Math.Max(gradeKelvin + Approach, setKelvin);

    /// <summary>The joules a vessel can give to a grade over these seconds.</summary>
    /// <param name="capacity">Joules a kelvin it holds.</param>
    /// <param name="setKelvin">It gives only above this; 0 for no such setting.</param>
    /// <param name="conductance">Kilowatts for each kelvin of difference.</param>
    public static double Gives(double capacity, double kelvin, double gradeKelvin, double setKelvin, double conductance, double seconds)
    {
        double floor = Floor(gradeKelvin, setKelvin);
        return kelvin <= floor ? 0 : Math.Min(Across(capacity, kelvin - gradeKelvin, conductance, seconds), capacity * (kelvin - floor));
    }

    /// <summary>The joules a vessel would take from a grade over these seconds: up to the grade itself, or up to its setting where that is cooler.</summary>
    public static double Takes(double capacity, double kelvin, double gradeKelvin, double setKelvin, double conductance, double seconds)
    {
        double top = setKelvin > 0 ? Math.Min(gradeKelvin, setKelvin) : gradeKelvin;
        return kelvin >= top ? 0 : Math.Min(Across(capacity, gradeKelvin - kelvin, conductance, seconds), capacity * (top - kelvin));
    }

    static double Across(double capacity, double difference, double conductance, double seconds) =>
        capacity <= 0 ? 0 : capacity * difference * (1 - Math.Exp(-conductance * 1000 * seconds / capacity));

    /// <summary>What a main can hold something at that it warms from outside, kelvin: its setting, or the approach under the grade where that is cooler (HM111).</summary>
    public static double Holds(double gradeKelvin, double setKelvin) => Math.Min(setKelvin, gradeKelvin - Approach);

    /// <summary>The share of its full heat a radiator gives a room: all in one at 20 °C, less as the room nears the water's own heat.</summary>
    public static double RadiatorShare(double roomCelsius, double gradeCelsius) => gradeCelsius <= RoomCelsius ? 0 : Math.Clamp((gradeCelsius - roomCelsius) / (gradeCelsius - RoomCelsius), 0, 1);

    const double RoomCelsius = 20;

    /// <summary>
    /// The kilowatts a plant's waste gives to a grade (HM109): a share of the watts it loses, less what heated pipes took of them first, and only while the vessel
    /// that gives it is hotter than the grade by the approach.
    /// </summary>
    public static double Waste(double kelvin, double gradeKelvin, double share, double lostWatts, double takenWatts) =>
        kelvin < gradeKelvin + Approach ? 0 : Math.Max(0, share * Math.Max(0, lostWatts) - Math.Max(0, takenWatts)) / 1000;

    /// <summary>Whether a main with a setting of its own is hot enough to give.</summary>
    public static bool Ready(double kelvin, ProcessDevice main) => kelvin > main.SetKelvin;
}

/// <summary>One heat main: all the pipe of one grade that is joined, and what is on it.</summary>
public sealed class HeatNet
{
    /// <summary>Its grade's heat, kelvin: heat passes only from a hotter net to a cooler.</summary>
    public double Kelvin;
    /// <summary>What its pipes lose while it carries anything, kilowatts.</summary>
    public double Loses;

    /// <summary>Settled: what it lost, what its takers asked and were granted, and what its own givers offered and gave, kilowatts.</summary>
    public double Lost, Asked, Granted, Offered, Given;
    internal double LossLeft;
}

/// <summary>Something that has heat to give to a net.</summary>
public sealed class HeatGiver
{
    public int Net;
    /// <summary>Kilowatts it can give now.</summary>
    public double Offers;
    /// <summary>It burns fuel to give: it is asked only for what waste heat leaves (HM117).</summary>
    public bool Burns;
    /// <summary>What it gives would only have warmed the air round it: a taker of spare heat is given it last (HM123).</summary>
    public bool Loose;
    /// <summary>Its fire is in, so it can give before long though it may offer nothing yet: a banked boiler.</summary>
    public bool Able;
    /// <summary>Settled: what it gave, and whether anything it could serve went short of waste heat, so its fire is wanted even while it is still too cold to give.</summary>
    public double Gave;
    public bool Wanted;
}

/// <summary>Something that asks a net for heat.</summary>
public sealed class HeatTaker
{
    public const int FirstRank = 3, LastRank = 1, UsualRank = 2;

    public int Net;
    public double Asks;
    /// <summary>1 to 3: those of a higher rank are served first (HM107), those of one rank alike.</summary>
    public int Rank = UsualRank;
    /// <summary>It is only there to be rid of heat: it is given what is left once everybody else is served, and no fire is ever burned for it (Framework 0.1040.0, HM123).</summary>
    public bool Spare;
    /// <summary>Settled: what it got, and whether its main has heat for it, or soon will, though it may have asked for none.</summary>
    public double Got;
    public bool There;
}

/// <summary>A let-down valve's way from a hotter net to a cooler (HM118).</summary>
public sealed class HeatStep
{
    public int From, To;
    /// <summary>Settled: kilowatts that went down it.</summary>
    public double Passed;
}

/// <summary>
/// Heat as a ledger (Framework 0.1027.0; docs/development/machines-and-chemistry/works-heat.md, HM104 to HM107): one sum for all the mains of a map at each look,
/// with no pressure, no rate and nothing held in a pipe. Waste heat is used before any is made: each net's own, then what a let-down valve brings from the nearest
/// hotter net; then fires, in the same order. On each net the pipes' own loss comes first, then the takers by rank, and those of one rank get the same share of what
/// they asked. A cooling tower gets only what is left after all that, and never from a fire: what a machine must be rid of to go on (a turbine's) before what would
/// have gone into the air anyway. What nobody asks for stays where it was. Game-free.
/// </summary>
public static class HeatLedgerRule
{
    const double Nothing = 1e-9;

    /// <summary>Where heat comes from, in one pass over the nets.</summary>
    [Flags]
    enum Of
    {
        /// <summary>A main with no fire: a machine that must be rid of it.</summary>
        Main = 1,
        /// <summary>What a machine loses to the air round it.</summary>
        Losses = 2,
        Fire = 4,
    }

    static bool Is(HeatGiver giver, Of from) => (from & (giver.Burns ? Of.Fire : giver.Loose ? Of.Losses : Of.Main)) != 0;

    public static void Settle(IReadOnlyList<HeatNet> nets, IReadOnlyList<HeatGiver> givers, IReadOnlyList<HeatTaker> takers, IReadOnlyList<HeatStep> steps)
    {
        foreach (HeatNet net in nets)
        {
            net.Lost = net.Asked = net.Granted = net.Offered = net.Given = 0;
            net.LossLeft = Math.Max(0, net.Loses);
        }
        foreach (HeatTaker taker in takers)
        {
            taker.Got = 0;
            taker.There = false;
            if (!taker.Spare) nets[taker.Net].Asked += Math.Max(0, taker.Asks);
        }
        foreach (HeatGiver giver in givers)
        {
            giver.Gave = 0;
            giver.Wanted = false;
            nets[giver.Net].Offered += Math.Max(0, giver.Offers);
        }
        foreach (HeatStep step in steps) step.Passed = 0;
        if (takers.Count == 0) return;
        List<List<(int net, List<HeatStep> way)>> sources = Sources(nets, steps);
        Pass(Of.Main | Of.Losses, spare: false, sources, nets, givers, takers);
        // A fire is wanted by what waste heat has left short, whether or not it is hot enough to give yet.
        for (int n = 0; n < nets.Count; n++)
        {
            if (Short(n, spare: false, takers) <= Nothing) continue;
            foreach ((int source, _) in sources[n])
            {
                foreach (HeatGiver giver in givers) giver.Wanted |= giver.Burns && giver.Net == source;
            }
        }
        Pass(Of.Fire, spare: false, sources, nets, givers, takers);
        Pass(Of.Main, spare: true, sources, nets, givers, takers);
        Pass(Of.Losses, spare: true, sources, nets, givers, takers);
        foreach (HeatTaker taker in takers)
        {
            taker.There = Fed(sources[taker.Net], givers);
            // What a tower could take is no want of the works: it has asked for what it was given.
            if (taker.Spare) nets[taker.Net].Asked += taker.Got;
        }
    }

    /// <summary>Each net's own first, so nothing goes down a valve that its own net could use; then what comes from above.</summary>
    static void Pass(Of from, bool spare, List<List<(int net, List<HeatStep> way)>> sources, IReadOnlyList<HeatNet> nets, IReadOnlyList<HeatGiver> givers, IReadOnlyList<HeatTaker> takers)
    {
        for (int n = 0; n < nets.Count; n++) Serve(n, sources[n][0], from, spare, nets, givers, takers);
        for (int n = 0; n < nets.Count; n++)
        {
            for (int s = 1; s < sources[n].Count; s++) Serve(n, sources[n][s], from, spare, nets, givers, takers);
        }
    }

    /// <summary>Whether each net has heat, or soon will: from a giver of its own or of a hotter net valves lead down from.</summary>
    public static bool[] Fed(IReadOnlyList<HeatNet> nets, IReadOnlyList<HeatGiver> givers, IReadOnlyList<HeatStep> steps) => Sources(nets, steps).ConvertAll(from => Fed(from, givers)).ToArray();

    static bool Fed(List<(int net, List<HeatStep> way)> sources, IReadOnlyList<HeatGiver> givers)
    {
        foreach ((int source, _) in sources)
        {
            foreach (HeatGiver giver in givers)
            {
                if (giver.Net == source && (giver.Able || giver.Offers > Nothing)) return true;
            }
        }
        return false;
    }

    /// <summary>Of several nets that could warm one thing, the one that does (HM111): one that has heat before one that has none, then the coolest.</summary>
    public static int Best(IReadOnlyList<int> among, IReadOnlyList<HeatNet> nets, bool[] fed)
    {
        int best = among[0];
        foreach (int net in among)
        {
            if (fed[net] != fed[best] ? fed[net] : nets[net].Kelvin < nets[best].Kelvin) best = net;
        }
        return best;
    }

    /// <summary>For each net, where its heat may come from: itself, then every hotter net a run of valves leads down from, the nearest in heat first.</summary>
    static List<List<(int net, List<HeatStep> way)>> Sources(IReadOnlyList<HeatNet> nets, IReadOnlyList<HeatStep> steps)
    {
        var all = new List<List<(int, List<HeatStep>)>>(nets.Count);
        for (int n = 0; n < nets.Count; n++)
        {
            var found = new List<(int net, List<HeatStep> way)> { (n, new List<HeatStep>()) };
            for (int i = 0; i < found.Count; i++)
            {
                foreach (HeatStep step in steps)
                {
                    if (step.To != found[i].net || nets[step.From].Kelvin <= nets[step.To].Kelvin || found.Exists(each => each.net == step.From)) continue;
                    found.Add((step.From, new List<HeatStep>(found[i].way) { step }));
                }
            }
            found.Sort(1, found.Count - 1, Comparer<(int net, List<HeatStep> way)>.Create((a, b) =>
                nets[a.net].Kelvin != nets[b.net].Kelvin ? nets[a.net].Kelvin.CompareTo(nets[b.net].Kelvin) : a.net.CompareTo(b.net)));
            all.Add(found);
        }
        return all;
    }

    static double Short(int net, bool spare, IReadOnlyList<HeatTaker> takers)
    {
        double left = 0;
        foreach (HeatTaker taker in takers)
        {
            if (taker.Net == net && taker.Spare == spare) left += Math.Max(0, taker.Asks - taker.Got);
        }
        return left;
    }

    /// <summary>Serves one net's takers from one source, as far as that goes: first what the pipes on the way lose, then the takers, by rank.</summary>
    static void Serve(int net, (int net, List<HeatStep> way) source, Of from, bool spare, IReadOnlyList<HeatNet> nets, IReadOnlyList<HeatGiver> givers, IReadOnlyList<HeatTaker> takers)
    {
        double wanted = Short(net, spare, takers);
        if (wanted <= Nothing) return;
        double there = 0;
        foreach (HeatGiver giver in givers)
        {
            if (giver.Net == source.net && Is(giver, from)) there += Math.Max(0, giver.Offers - giver.Gave);
        }
        if (there <= Nothing) return;
        double left = there;
        // The way down: each net it goes through, the hottest first, loses its own before anything reaches the next.
        for (int w = source.way.Count - 1; w >= 0; w--)
        {
            left -= Lose(nets[source.way[w].From], left);
            double through = Math.Min(left, wanted + LossBelow(source.way, w, nets));
            source.way[w].Passed += through;
        }
        left -= Lose(nets[net], left);
        double granted = Math.Min(left, wanted);
        Grant(net, granted, spare, takers);
        nets[net].Granted += granted;
        double used = there - left + granted;
        if (used <= 0) return;
        nets[source.net].Given += used;
        foreach (HeatGiver giver in givers)
        {
            if (giver.Net == source.net && Is(giver, from)) giver.Gave += used * Math.Max(0, giver.Offers - giver.Gave) / there;
        }
    }

    /// <summary>What the nets below a step on the way still have to lose.</summary>
    static double LossBelow(List<HeatStep> way, int step, IReadOnlyList<HeatNet> nets)
    {
        double loss = 0;
        for (int w = step; w >= 0; w--) loss += nets[way[w].To].LossLeft;
        return loss;
    }

    static double Lose(HeatNet net, double left)
    {
        double lost = Math.Min(net.LossLeft, left);
        net.LossLeft -= lost;
        net.Lost += lost;
        return lost;
    }

    static void Grant(int net, double kilowatts, bool spare, IReadOnlyList<HeatTaker> takers)
    {
        for (int rank = HeatTaker.FirstRank; rank >= HeatTaker.LastRank && kilowatts > Nothing; rank--)
        {
            double asked = 0;
            foreach (HeatTaker taker in takers)
            {
                if (taker.Net == net && taker.Rank == rank && taker.Spare == spare) asked += Math.Max(0, taker.Asks - taker.Got);
            }
            if (asked <= 0) continue;
            double share = Math.Min(1, kilowatts / asked);
            foreach (HeatTaker taker in takers)
            {
                if (taker.Net == net && taker.Rank == rank && taker.Spare == spare) taker.Got += share * Math.Max(0, taker.Asks - taker.Got);
            }
            kilowatts -= asked * share;
        }
    }
}
