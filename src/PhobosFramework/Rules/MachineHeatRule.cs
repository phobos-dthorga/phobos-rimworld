using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Heat for any machine, game-free (Framework 0.624.0; docs/development/computers-kit.md, MH1 to MH4 and MH8). What a machine's parts draw
/// is drawn at the wall through its supply's efficiency, and all of the wall's draw ends as heat in the room (MH1: physics, not a choice;
/// the game's measure of heat for a watt is the caller's figure, <see cref="MachineHeatFigures.HeatPerWatt"/>). The parts run hotter than
/// the room by their draw times the cooler's figure (MH2). From <see cref="MachineHeatFigures.SlowsFromC"/> they slow, down to
/// <see cref="MachineHeatFigures.SlowestShare"/> just short of <see cref="MachineHeatFigures.StopsAtC"/> (MH3); at that point the machine
/// stops safely, and starts again only once its parts would run below <see cref="MachineHeatFigures.RestartsBelowC"/> (MH4). With the
/// player's setting "Machines slow and stop when too hot" off, a machine still warms its room and never slows or stops (MH8).
/// Nothing here runs every tick: a caller settles a machine when its draw changes or its room moves by <see cref="SettleStepC"/>.
/// </summary>
/// <remarks>
/// It becomes one system of the shared machine model when that model's building layer is built (MS13 in docs/development/machine-systems.md,
/// the owner's card of 12 Dec 2026). For the next game: a caller needs only watts, the room's temperature and the figures below.
/// </remarks>
public static class MachineHeatRule
{
    /// <summary>The room's change, in degrees, that is worth settling a machine again for (MH2: "by a degree").</summary>
    public const double SettleStepC = 1.0;

    /// <summary>What the wall gives for parts drawing <paramref name="partsWatts"/> on a supply of <paramref name="efficiency"/> (CK7: parts ÷ efficiency). No efficiency, or one above whole, counts as whole.</summary>
    public static double WallWatts(double partsWatts, double efficiency)
    {
        var parts = Math.Max(0, partsWatts);
        if (efficiency <= 0 || efficiency > 1 || double.IsNaN(efficiency)) return parts;
        return parts / efficiency;
    }

    /// <summary>The heat a second given to the room, in the game's measure: all of the wall's draw (MH1).</summary>
    public static double HeatPerSecond(double wallWatts, double heatPerWatt) => Math.Max(0, wallWatts) * Math.Max(0, heatPerWatt);

    /// <summary>How hot the parts run: the room plus their draw times the cooler's degrees a watt (MH2).</summary>
    public static double PartTemperature(double roomC, double partsWatts, double coolerCPerWatt) =>
        roomC + Math.Max(0, partsWatts) * Math.Max(0, coolerCPerWatt);

    /// <summary>
    /// The share of full speed at a part temperature (MH3): whole up to the slowing point, falling in a straight line to the slowest share just
    /// short of the stopping point, and nought from the stopping point on. With slowing off (MH8), always whole.
    /// </summary>
    public static double SpeedShare(double partC, MachineHeatFigures figures, bool slowsWhenHot = true)
    {
        if (!slowsWhenHot) return 1;
        if (partC >= figures.StopsAtC) return 0;
        if (partC <= figures.SlowsFromC) return 1;
        var span = figures.StopsAtC - figures.SlowsFromC;
        if (span <= 0) return 1;
        var into = (partC - figures.SlowsFromC) / span;
        return 1 - into * (1 - figures.SlowestShare);
    }

    /// <summary>
    /// Whether the machine is stopped for heat now, from whether it was (MH4): a running machine stops at the stopping point; a stopped one starts
    /// again only below the restart point, so it does not start and stop with every degree. With slowing off (MH8), it never stops.
    /// </summary>
    public static bool StoppedForHeat(bool wasStopped, double partC, MachineHeatFigures figures, bool slowsWhenHot = true)
    {
        if (!slowsWhenHot) return false;
        return wasStopped ? partC >= figures.RestartsBelowC : partC >= figures.StopsAtC;
    }

    /// <summary>Whether a machine could run at all in this room: its parts at full draw stay short of the stopping point (the full rack on a stock fan "would never start").</summary>
    public static bool CanRun(double roomC, double partsWatts, double coolerCPerWatt, MachineHeatFigures figures, bool slowsWhenHot = true) =>
        !slowsWhenHot || PartTemperature(roomC, partsWatts, coolerCPerWatt) < figures.StopsAtC;

    /// <summary>The warmest room a machine can run in at this draw and cooler, for the "what would fix it" line (MH6). No draw or no cooler figure: no limit.</summary>
    public static double WarmestRoomC(double partsWatts, double coolerCPerWatt, MachineHeatFigures figures) =>
        partsWatts <= 0 || coolerCPerWatt <= 0 ? double.PositiveInfinity : figures.StopsAtC - partsWatts * coolerCPerWatt;

    /// <summary>Whether a machine last settled at <paramref name="lastRoomC"/> and <paramref name="lastPartsWatts"/> needs settling again.</summary>
    public static bool NeedsSettling(double lastRoomC, double roomC, double lastPartsWatts, double partsWatts) =>
        double.IsNaN(lastRoomC) || Math.Abs(roomC - lastRoomC) >= SettleStepC || Math.Abs(partsWatts - lastPartsWatts) > 1e-6;

    /// <summary>Everything a machine's pane and its owner read, worked out once (MH1 to MH4, MH6).</summary>
    public static MachineHeat Settle(double roomC, double partsWatts, double efficiency, double coolerCPerWatt, bool wasStopped,
        MachineHeatFigures figures, bool slowsWhenHot = true)
    {
        var wall = WallWatts(partsWatts, efficiency);
        var partC = PartTemperature(roomC, partsWatts, coolerCPerWatt);
        var stopped = StoppedForHeat(wasStopped, partC, figures, slowsWhenHot);
        var speed = stopped ? 0 : SpeedShare(partC, figures, slowsWhenHot);
        return new MachineHeat(wall, HeatPerSecond(wall, figures.HeatPerWatt), partC, speed, stopped);
    }
}

/// <summary>
/// The figures heat for a machine is worked out by. <see cref="Computers"/> holds the record's [authored] ones (MH3, MH4): slowing from 85 °C,
/// four tenths of full speed just short of 100 °C, stopped at 100 °C, and a restart below 90 °C [the agent's choice, a margin of ten degrees;
/// real chips stay off until reset, and no maker publishes a margin], at <see cref="RealHeatPerWatt"/>.
/// </summary>
/// <param name="HeatPerWatt">The game's heat a second for each watt drawn at the wall (MH1).</param>
public readonly record struct MachineHeatFigures(double SlowsFromC, double StopsAtC, double SlowestShare, double RestartsBelowC, double HeatPerWatt)
{
    /// <summary>The vanilla heater's own scale: 21 heat a second for 175 W (its Def's <c>energyPerSecond</c> and <c>basePowerConsumption</c>, read 12 Dec 2026).</summary>
    public const double HeaterHeatPerWatt = 21.0 / 175.0;

    /// <summary>
    /// A real watt's heat (the owner's card of 12 Dec 2026, "Real proportion"): the game's heater counts as a real 2,000 W heater [authored: a common
    /// size of portable electric heater], so 21 heat a second for 2,000 W. A machine's watts are real-world sizes; the game's heater's 175 W is not.
    /// </summary>
    public const double RealHeatPerWatt = 21.0 / 2000.0;

    /// <summary>The computers kit's figures, at a real watt's heat.</summary>
    public static MachineHeatFigures Computers => new(85, 100, 0.4, 90, RealHeatPerWatt);
}

/// <summary>One machine as settled: watts at the wall, heat a second into the room, its parts' temperature, its share of full speed, and whether it stopped for heat.</summary>
public readonly record struct MachineHeat(double WallWatts, double HeatPerSecond, double PartC, double SpeedShare, bool StoppedForHeat);
