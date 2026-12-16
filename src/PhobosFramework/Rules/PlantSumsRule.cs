using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// One power source on a net, as the plant's sums read it (docs/development/strategic-submarine-plant.md, SP1 and SP2).
/// </summary>
/// <param name="Watts">What it gives now, steadily, while it has fuel: a generator, a geothermal plant, a wind turbine at its present wind [A].</param>
/// <param name="FuelHeld">Its fuel now, in its own units; nothing for a source that burns none.</param>
/// <param name="FuelPerHour">What it burns an hour while switched on, whatever its load, as the game's generators do [C: <c>CompRefuelable.CompTick</c>]; nothing for none.</param>
/// <param name="SunWatts">For a source that follows the sun, what it gives in full sun; its output each hour is this by the sun's light [C:
/// <c>CompPowerPlantSolar.DesiredPowerOutput</c>, a straight line from nothing in the dark].</param>
public readonly record struct PlantSource(double Watts, double FuelHeld = 0.0, double FuelPerHour = 0.0, double SunWatts = 0.0)
{
    /// <summary>Whether it burns fuel at all.</summary>
    public bool Burns => FuelPerHour > 0.0;
}

/// <summary>One power net, or a whole plant summed across rooms: its sources, what its users draw, and its batteries.</summary>
/// <param name="ChargeEfficiency">The share of surplus that reaches the batteries [C: vanilla batteries keep half, <c>CompProperties_Battery.efficiency</c>].</param>
public readonly record struct PlantNet(
    IReadOnlyList<PlantSource> Sources,
    double DrawWatts,
    double StoredWattDays,
    double StoredMaxWattDays,
    double ChargeEfficiency = 0.5);

/// <summary>How a net came out of a spell: for each hour whether its users had power, each source's fuel left, and the charge left.</summary>
public sealed class NetRun
{
    public readonly List<bool> Powered = new();
    public double[] FuelLeft = Array.Empty<double>();
    public double StoredAfter;

    /// <summary>The hours, weighted, that its users had power.</summary>
    public double PoweredHours;

    /// <summary>The first hour, from the start, at which it failed; null if it never did.</summary>
    public double? FailedAfterHours;
}

/// <summary>What ends a patrol first (SB31): the one stock that runs out soonest.</summary>
public enum PatrolLimit
{
    None,
    Food,
    Water,
    Oxygen,
    CarbonDioxide,
    Fuel,
    Charge,
}

/// <summary>
/// Her plant's sums, game-free (Framework 0.734.0; docs/development/strategic-submarine-plant.md, SP1 to SP4; the hub's SB21 to SB23 and SB31):
/// a plant counted across rooms as one (the census is the cable, SB22), run hour by hour over a spell so it can say <b>how long each machine
/// ran</b>: the figure places that rest needed before their fuel and charge could settle (card <c>settle-indoor-air</c>). Nothing here knows a
/// submarine, a room or the game: a host hands over its nets and its hours.
/// </summary>
public static class PlantSumsRule
{
    /// <summary>Hours in a day: the game counts battery charge in watt-days.</summary>
    public const double HoursPerDay = 24.0;

    /// <summary>Several nets, or several rooms' nets, summed into one plant: the census is the cable (SB22). Their batteries add; the lowest
    /// charging efficiency stands for all [A: a plant is as good as its worst bank].</summary>
    public static PlantNet Join(IEnumerable<PlantNet> nets)
    {
        var sources = new List<PlantSource>();
        double draw = 0.0, stored = 0.0, max = 0.0, efficiency = 1.0;
        bool any = false;
        foreach (PlantNet net in nets)
        {
            sources.AddRange(net.Sources);
            draw += Clean(net.DrawWatts);
            stored += Clean(net.StoredWattDays);
            max += Clean(net.StoredMaxWattDays);
            if (net.StoredMaxWattDays > 0.0) efficiency = Math.Min(efficiency, Clean(net.ChargeEfficiency));
            any = true;
        }
        return new PlantNet(sources, draw, stored, max, any ? efficiency : 0.5);
    }

    /// <summary>What the sources give in an hour of this sun's light, counting a burning source only while it has fuel.</summary>
    public static double SupplyAt(IReadOnlyList<PlantSource> sources, IReadOnlyList<double> fuel, double sunGlow)
    {
        double supply = 0.0;
        for (int i = 0; i < sources.Count; i++)
        {
            PlantSource source = sources[i];
            if (source.Burns && fuel[i] <= 0.0) continue;
            supply += Clean(source.Watts) + Clean(source.SunWatts) * Math.Min(1.0, Clean(sunGlow));
        }
        return supply;
    }

    /// <summary>
    /// Runs a net over a spell's hours: each hour its sources give what they can, burning sources use their fuel whether or not it is needed,
    /// surplus goes into the batteries at their efficiency, and a shortfall comes out of them. An hour the batteries cannot cover is an hour
    /// without power, whole [A: the game's users go off together when a net cannot meet them]. A net that failed comes back in a later hour that
    /// meets its draw (the sun rising), as the game's do.
    /// </summary>
    public static NetRun Run(PlantNet net, IReadOnlyList<SpellHour> hours)
    {
        var run = new NetRun();
        int count = net.Sources.Count;
        var fuel = new double[count];
        for (int i = 0; i < count; i++) fuel[i] = Clean(net.Sources[i].FuelHeld);
        double stored = Math.Min(Clean(net.StoredWattDays), Clean(net.StoredMaxWattDays));
        double max = Clean(net.StoredMaxWattDays), draw = Clean(net.DrawWatts), efficiency = Clean(net.ChargeEfficiency);
        double at = 0.0;
        foreach (SpellHour hour in hours)
        {
            double weight = Clean(hour.Weight);
            double supply = SupplyAt(net.Sources, fuel, hour.SunGlow);
            for (int i = 0; i < count; i++)
                if (net.Sources[i].Burns) fuel[i] = Math.Max(0.0, fuel[i] - net.Sources[i].FuelPerHour * weight);
            double balance = (supply - draw) * weight / HoursPerDay;
            bool powered;
            if (balance >= 0.0)
            {
                stored = Math.Min(max, stored + balance * efficiency);
                powered = true;
            }
            else if (stored >= -balance)
            {
                stored += balance;
                powered = true;
            }
            else
            {
                stored = 0.0;
                powered = draw <= 0.0;
            }
            run.Powered.Add(powered);
            if (powered) run.PoweredHours += weight;
            else run.FailedAfterHours ??= at;
            at += weight;
        }
        run.FuelLeft = fuel;
        run.StoredAfter = stored;
        return run;
    }

    /// <summary>
    /// The hours of full-speed rotting a room is worth over a spell, hour by hour: at the temperature it held while its climate machines had
    /// power, drifting towards each hour's outside air while they had none (the first-order lag of <see cref="RoomSpoilRule.DriftedTemperature"/>),
    /// and back to its held air once power returns [A: a cooler pulls a room back within the hour].
    /// </summary>
    public static double RoomRotHours(double heldTemperature, IReadOnlyList<bool> powered, IReadOnlyList<SpellHour> hours, double driftHours) =>
        RoomSpell(heldTemperature, powered, hours, driftHours).rotHours;

    /// <summary>As <see cref="RoomRotHours"/>, with the room's temperature at the spell's end: what it wakes to.</summary>
    public static (double rotHours, double endTemperature) RoomSpell(double heldTemperature, IReadOnlyList<bool> powered, IReadOnlyList<SpellHour> hours,
        double driftHours)
    {
        double total = 0.0, temperature = heldTemperature;
        for (int i = 0; i < hours.Count; i++)
        {
            double weight = Clean(hours[i].Weight);
            if (i < powered.Count && powered[i]) temperature = heldTemperature;
            else temperature = RoomSpoilRule.DriftedTemperature(temperature, hours[i].Temperature, weight, driftHours);
            total += weight * RoomSpoilRule.RotRate(temperature);
        }
        return (total, temperature);
    }

    /// <summary>
    /// Hours the plant's charge lasts at a draw over what its sources give: infinity when they cover it. Watt-days over watts, in hours.
    /// </summary>
    public static double ChargeHours(double storedWattDays, double drawWatts, double supplyWatts)
    {
        double shortfall = Clean(drawWatts) - Clean(supplyWatts);
        return shortfall <= 0.0 ? double.PositiveInfinity : Clean(storedWattDays) * HoursPerDay / shortfall;
    }

    /// <summary>Hours a source's fuel lasts at its burn: infinity for a source that burns none.</summary>
    public static double FuelHours(PlantSource source) => source.Burns ? Clean(source.FuelHeld) / source.FuelPerHour : double.PositiveInfinity;

    /// <summary>
    /// Days left before something runs out (SB31), and which: the shortest of the stocks given, each in days, null for one that does not run
    /// out (made aboard as fast as it is used). None when nothing runs out.
    /// </summary>
    public static (double? days, PatrolLimit limit) DaysLeft(IEnumerable<(PatrolLimit limit, double? days)> stocks)
    {
        double? best = null;
        PatrolLimit which = PatrolLimit.None;
        foreach ((PatrolLimit limit, double? days) in stocks)
        {
            if (days is not { } d || double.IsInfinity(d) || double.IsNaN(d)) continue;
            d = Math.Max(0.0, d);
            if (best == null || d < best)
            {
                best = d;
                which = limit;
            }
        }
        return (best, which);
    }

    static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) || value < 0.0 ? 0.0 : value;
}
