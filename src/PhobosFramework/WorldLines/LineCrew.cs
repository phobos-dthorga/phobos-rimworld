using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>One machine in a caravan that can help along a line: how many times as fast each step goes with it (1 where it does nothing).</summary>
public sealed class LineMachine
{
    public LineMachine(string label) => Label = label;

    public string Label { get; }
    public float Carry { get; set; } = 1f;
    public float Dig { get; set; } = 1f;
    public float Raise { get; set; } = 1f;
    /// <summary>Why it stands idle though it could help, as words that follow its name and a colon; null when it helps.</summary>
    public string? Idle { get; set; }
    /// <summary>Uses it for so many hours: its fuel, and its wear if it has any.</summary>
    public Action<float>? Use { get; set; }

    internal double Factor(int step) => step switch { 0 => Carry, 1 => Dig, _ => Raise };
}

/// <summary>
/// The machines a caravan has with it (Framework 0.849.0; docs/development/world-lines.md, WL5). Whoever knows a kind of machine says so here once, at start-up; the vehicles part does for vehicles,
/// and another mod can for its own.
/// </summary>
public static class CaravanMachines
{
    static readonly List<Func<Caravan, bool, IEnumerable<LineMachine>>> sources = new();

    /// <summary>What a caravan can cross, sea and land, from whoever knows its boats (Framework 0.895.0; the vehicles part). Without one, every caravan keeps to land.</summary>
    public static Func<Caravan, (bool Sea, bool Land)>? Crosses { get; set; }

    /// <summary>Whether there is any boat in the game to lay something at sea with. Without one, nothing that lies only in water is spoken of.</summary>
    public static bool AnyBoats { get; set; }

    internal static (bool Sea, bool Land) CrossedBy(Caravan caravan) => Crosses?.Invoke(caravan) ?? (false, true);

    /// <summary>From now on this is asked which machines a caravan has for work along a line, on land or (true) at sea. Asked every 250 ticks while one works.</summary>
    public static void Register(Func<Caravan, bool, IEnumerable<LineMachine>> machines) => sources.Add(machines);

    public static List<LineMachine> Of(Caravan caravan, bool atSea)
    {
        var all = new List<LineMachine>();
        for (int i = sources.Count - 1; i >= 0; i--)
        {
            try
            {
                all.AddRange(sources[i](caravan, atSea));
            }
            catch (Exception error)
            {
                FrameworkMod.Logger.Warn("A kind of machine for lines across the world failed and helps no more: " + error);
                sources.RemoveAt(i);
            }
        }
        return all;
    }
}

/// <summary>What the machines with a caravan make of one kind of work now: how much faster it goes, who does what, and who stands idle and why. Worked out when asked for; the sums are <see cref="LineCrewRule"/>'s.</summary>
public sealed class LineCrew
{
    static readonly string[] StepKeys = { "PhobosLines_Carries", "PhobosLines_Digs", "PhobosLines_Raises" };

    readonly double[] shares;
    readonly double[] factors = { 1, 1, 1 };
    readonly List<LineMachine> helping;
    readonly List<LineMachine> idle;

    LineCrew(List<LineMachine> machines, double[] shares)
    {
        this.shares = shares;
        List<LineMachine> able = machines.Where(machine => Steps(machine).Any()).ToList();
        helping = able.Where(static machine => machine.Idle == null).ToList();
        idle = able.Where(static machine => machine.Idle != null).ToList();
        for (int step = 0; step < factors.Length; step++)
            factors[step] = LineCrewRule.Together(helping.Select(machine => machine.Factor(step)), PhobosWorldLineRulesDef.Current.mostTogether);
    }

    public static LineCrew Of(Caravan caravan, LineWorkShares shares, bool atSea) => new(CaravanMachines.Of(caravan, atSea), shares.ToArray());

    public bool Any => helping.Count > 0;

    /// <summary>How many times as fast as by hand.</summary>
    public float SpeedUp => (float)LineCrewRule.SpeedUp(shares, factors);

    /// <summary>The steps of this work a machine makes faster.</summary>
    IEnumerable<int> Steps(LineMachine machine) => Enumerable.Range(0, shares.Length).Where(step => shares[step] > 0 && machine.Factor(step) > 1);

    /// <summary>The crew has worked so many hours: each machine ran for as long as its own steps took.</summary>
    public void Work(float hours)
    {
        foreach (LineMachine machine in helping)
            machine.Use?.Invoke(hours * (float)Steps(machine).Sum(step => LineCrewRule.TimeAt(step, shares, factors)));
    }

    /// <summary>In words: who helps, with what and how much; and who does not, and why. Null with no machine of any use.</summary>
    public string? Text()
    {
        var said = new List<string>();
        if (Any)
            said.Add("PhobosLines_Helping".Translate(
                helping.Select(machine => machine.Label + " (" + Steps(machine).Select(static step => StepKeys[step].Translate().Resolve()).ToCommaList() + ")").ToCommaList().Named("MACHINES"),
                SpeedUp.ToString("0.0").Named("TIMES")).Resolve());
        foreach (LineMachine machine in idle) said.Add("PhobosLines_Idle".Translate(machine.Label.Named("MACHINE"), machine.Idle!.Named("REASON")).Resolve());
        return said.Count == 0 ? null : string.Join("\n", said);
    }
}
