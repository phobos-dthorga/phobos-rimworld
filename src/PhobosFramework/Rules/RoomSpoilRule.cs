using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// One closed room's time closed, as settling up reads it (step 4 of docs/development/rooms-that-close.md, SB4): how long it was
/// closed, how much of that its climate machines had power, the temperature its ledger wrote at closing, and the temperature outside it.
/// </summary>
/// <param name="Hours">Hours the room was closed.</param>
/// <param name="PoweredHours">Of those, hours its coolers and heaters had power. Counted from the closing, as power fails later rather than sooner [A].</param>
/// <param name="ClosedTemperature">The room's temperature when it closed, in °C: what its machines hold while they have power.</param>
/// <param name="OutsideTemperature">The temperature it drifts towards without power, in °C: the host's surroundings, read at opening.</param>
/// <param name="DriftHours">How quickly it drifts: the hours to close about two thirds of the gap (a time constant). An authored figure [A].</param>
public readonly record struct ClosedSpell(double Hours, double PoweredHours, float ClosedTemperature, float OutsideTemperature, double DriftHours);

/// <summary>
/// Food spoils by the hours a room was closed, and by whether its cold room had power (step 4 of rooms that close, SB4), so a closed
/// room is never a free freezer. Game-free: the host turns the answer into each rotting thing's progress at opening.
/// <para>
/// The rate at a temperature is the game's own [C: <c>GenTemperature.RotRateAtTemperature</c>, read in the 1.7 build]: nothing below
/// 0 °C, full speed from 10 °C, a straight line between. While powered, the room stays at the temperature it closed at. Unpowered, it
/// drifts towards the outside as a first-order lag (Newton's law of cooling: the gap shrinks by the same share each hour), a
/// simplification [A]: a real room's drift depends on its walls, its contents and the outside's own swings, none of which a closed room
/// keeps.
/// </para>
/// </summary>
public static class RoomSpoilRule
{
    /// <summary>The time constant a host uses when it knows nothing better: about two thirds of the gap closed in eight hours [A, authored].</summary>
    public const double DefaultDriftHours = 8.0;

    /// <summary>The step the unpowered drift is summed in, in hours. Fine enough that a whole day's figure moves by well under a tick's share.</summary>
    const double Step = 0.1;

    /// <summary>After this many time constants the room is taken as at the outside temperature (the gap is under a fifth of a percent).</summary>
    const double Settled = 6.0;

    /// <summary>How fast food rots at a temperature, as a share of full speed: the game's own rule [C].</summary>
    public static double RotRate(double temperature) => temperature < 0.0 ? 0.0 : temperature >= 10.0 ? 1.0 : temperature / 10.0;

    /// <summary>The room's temperature some hours after its power failed, by the first-order lag.</summary>
    public static double DriftedTemperature(double closedTemperature, double outsideTemperature, double hoursUnpowered, double driftHours)
    {
        if (hoursUnpowered <= 0.0) return closedTemperature;
        if (driftHours <= 0.0) return outsideTemperature;
        return outsideTemperature + (closedTemperature - outsideTemperature) * Math.Exp(-hoursUnpowered / driftHours);
    }

    /// <summary>
    /// The hours of full-speed rotting a closed spell is worth: powered hours at the closing temperature, then the unpowered hours as
    /// the room drifts. Multiply by ticks an hour and add to each rotting thing's progress. Never more than the hours closed.
    /// </summary>
    public static double FullSpeedHours(ClosedSpell spell)
    {
        double hours = Clean(spell.Hours);
        if (hours <= 0.0) return 0.0;
        double powered = Math.Min(Clean(spell.PoweredHours), hours);
        double total = powered * RotRate(spell.ClosedTemperature);
        double unpowered = hours - powered;
        if (unpowered <= 0.0) return total;

        double drift = Clean(spell.DriftHours);
        double settledAfter = drift <= 0.0 ? 0.0 : Math.Min(unpowered, Settled * drift);
        int steps = (int)Math.Ceiling(settledAfter / Step);
        for (int i = 0; i < steps; i++)
        {
            double from = i * Step, to = Math.Min(settledAfter, from + Step);
            double middle = DriftedTemperature(spell.ClosedTemperature, spell.OutsideTemperature, (from + to) / 2.0, drift);
            total += (to - from) * RotRate(middle);
        }
        total += (unpowered - settledAfter) * RotRate(spell.OutsideTemperature);
        return Math.Min(total, hours);
    }

    /// <summary>The ticks of rot progress to add to each rotting thing in the room at opening (the game counts progress in ticks at full speed).</summary>
    public static int RotTicks(ClosedSpell spell) => (int)Math.Round(FullSpeedHours(spell) * ElapsedRule.TicksPerHour);

    /// <summary>The hours a spell lasted, from the tick it closed and the tick it opened; nothing when either is unknown or out of order.</summary>
    public static double HoursClosed(int closedAtTick, int openedAtTick) =>
        closedAtTick < 0 || openedAtTick <= closedAtTick ? 0.0 : (openedAtTick - closedAtTick) / (double)ElapsedRule.TicksPerHour;

    static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) || value < 0.0 ? 0.0 : value;
}
