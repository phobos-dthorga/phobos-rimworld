namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// When a parked vehicle with its "Idle to charge" switch on runs its engine to charge its battery (Framework 0.568.0; the owner's card of 10 Dec 2026, after
/// a camp's radios fell silent once the parked vehicles' batteries ran low). Game-free and tested.
/// <para>It starts when the battery falls below the start line, or as soon as the charge reserve holds any load off (a radio, a heater), and runs until the
/// battery is above the stop line with nothing held, so it does not flick on and off at one line. The lines are the route loops' own (the rules Def's
/// <c>loopChargeStartBelow</c> and <c>loopChargeStopAbove</c>), so a vehicle waiting at a loop's stop and one parked at a camp keep their batteries alike.
/// A vehicle with no battery reading never idles for it.</para>
/// </summary>
public static class ParkedChargeRule
{
    /// <param name="running">It is idling to charge now (the last answer).</param>
    /// <param name="charge">The battery's charge, 0 to 1; NaN with no battery.</param>
    /// <param name="reserveHolds">The charge reserve holds at least one load off now.</param>
    public static bool Runs(bool running, double charge, bool reserveHolds, double startBelow, double stopAbove)
    {
        if (double.IsNaN(charge)) return false;
        if (reserveHolds) return true;
        return RouteRule.ChargesAtStop(running, charge, startBelow, stopAbove);
    }
}
