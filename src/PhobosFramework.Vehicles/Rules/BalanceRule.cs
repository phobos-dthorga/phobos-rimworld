using System;

namespace Phobos.Framework.Rules;

// Framework 0.784.0 (docs/development/vehicle-working-machines.md, "3. Balance and tipping"; the finishing plan's step 1 in
// docs/development/machine-systems.md): how much a machine that lifts may safely hold at a reach, for an excavator, a crane or a building's
// fixed crane alike. The Fossor's loading reads it first (Framework 0.796.0, QuarryRule), and the grapple and the crane will follow. Game-free.
//
// A real load chart keeps to 75 % of the load that would tip the machine, or 87 % of what its hydraulics can lift, whichever is lower (ISO 10567,
// as Kubota's and Caterpillar's owner pages state it [S]). The tipping sum is the plain balance of moments about the edge the machine would tip
// over [C]; the machine's own weight is taken at its slewing centre, a counterweight behind it, and the front gear (boom and arm) halfway out to
// the load [A, simplifications; Framework 0.796.0 added the front gear, without which a 20-tonne digger lifted half as much again over the side
// at 6 m as a real chart allows]. Tipping does not depend on
// gravity, since load and machine weigh in the same field; what the hydraulics can lift does, since they push with a force [C].

/// <summary>A lifting machine, in tonnes and metres from its slewing centre. Authored per machine [A].</summary>
public readonly record struct BalanceSpec(
    double MachineTonnes,
    double FrontEdge,
    double SideEdge,
    double CounterweightTonnes,
    double CounterweightBehind,
    double HydraulicLiftTonnes,
    double FrontGearTonnes = 0);

/// <summary>What a machine may do with a load at a reach.</summary>
public enum BalanceVerdict
{
    /// <summary>Well within its chart.</summary>
    CanLift,
    /// <summary>Within its chart, near the limit.</summary>
    AtLimit,
    /// <summary>Past its chart: refused, unless the player has turned the safe limit off.</summary>
    CannotLift,
}

/// <summary>How much a lifting machine may safely hold at a reach. Game-free.</summary>
public static class BalanceRule
{
    /// <summary>The share of the tipping load a chart allows (ISO 10567 [S]).</summary>
    public const double TippingShare = 0.75;
    /// <summary>The share of the hydraulics' lift a chart allows (ISO 10567 [S]).</summary>
    public const double HydraulicShare = 0.87;
    /// <summary>From this share of the safe load on, a lift is at its limit [A].</summary>
    public const double LimitFrom = 0.9;

    /// <summary>
    /// The distance from the slewing centre to the edge it would tip over, for a load in this direction (0 degrees over the front, 90 over the
    /// side): the machine's footprint taken as a rectangle, so less over the side than over the front where its tracks are long. Soft ground
    /// (firmness below 1) lets the edge sink and draws it in [A].
    /// </summary>
    public static double TippingEdge(BalanceSpec spec, double degreesFromFront, double firmness = 1)
    {
        double angle = Math.Abs(degreesFromFront % 360) * Math.PI / 180;
        double cos = Math.Abs(Math.Cos(angle)), sin = Math.Abs(Math.Sin(angle));
        double front = cos > 1e-9 ? spec.FrontEdge / cos : double.PositiveInfinity;
        double side = sin > 1e-9 ? spec.SideEdge / sin : double.PositiveInfinity;
        return Math.Max(0, Math.Min(front, side)) * Math.Clamp(firmness, 0, 1);
    }

    /// <summary>
    /// The load in tonnes that would tip the machine at this reach, about this edge: the machine's weight and its counterweight hold it back,
    /// the load pulls it over, and so does the front gear, taken halfway out to the load, once that is past the edge. Infinite within the edge,
    /// where a load cannot tip it.
    /// </summary>
    public static double TippingLoad(BalanceSpec spec, double reach, double edge)
    {
        if (reach <= edge) return double.PositiveInfinity;
        double holding = spec.MachineTonnes * edge + spec.CounterweightTonnes * (spec.CounterweightBehind + edge)
            - spec.FrontGearTonnes * (reach / 2 - edge);
        return Math.Max(0, holding) / (reach - edge);
    }

    /// <summary>What the hydraulics can lift under this gravity, as a share of the home world's (1 on a planet like it; less on a moon).</summary>
    public static double HydraulicLift(BalanceSpec spec, double gravity = 1) =>
        gravity > 0 ? Math.Max(0, spec.HydraulicLiftTonnes) / gravity : double.PositiveInfinity;

    /// <summary>The safe load in tonnes at this reach and direction: 75 % of the tipping load or 87 % of the hydraulic lift, whichever is lower.</summary>
    public static double SafeLoad(BalanceSpec spec, double reach, double degreesFromFront, double firmness = 1, double gravity = 1)
    {
        double tipping = TippingLoad(spec, reach, TippingEdge(spec, degreesFromFront, firmness));
        return Math.Min(TippingShare * tipping, HydraulicShare * HydraulicLift(spec, gravity));
    }

    /// <summary>What the machine may do with this load: well within its chart, at its limit, or past it.</summary>
    public static BalanceVerdict Judge(double loadTonnes, double safeTonnes)
    {
        if (loadTonnes <= 0) return BalanceVerdict.CanLift;
        if (loadTonnes > safeTonnes) return BalanceVerdict.CannotLift;
        return loadTonnes >= LimitFrom * safeTonnes ? BalanceVerdict.AtLimit : BalanceVerdict.CanLift;
    }
}
