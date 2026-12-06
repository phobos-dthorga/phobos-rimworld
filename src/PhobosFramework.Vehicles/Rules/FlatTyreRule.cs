namespace Phobos.Framework.Vehicles.Rules;

/// <summary>
/// What a flat tyre costs a moving vehicle (the drivetrain's rolling resistance, Framework 0.104.0; run-flats since slice 31 of the 6 Dec 2026
/// round, FDP11 in docs/development/vehicle-fittings-depth.md). A wheel below <see cref="FlatBelow"/> of its health is flat; the share of
/// flat wheels raises the rolling resistance by <see cref="FlatDrag"/> times that share (a truck on all flats rolls at three times the
/// resistance), or by the run-flat drag where the tyres have run-flat inserts, which carry the wheel on a hard ring instead of the rim.
/// Game-free and tested.
/// </summary>
public static class FlatTyreRule
{
    /// <summary>The share of a wheel's health below which it is flat: 0.2 [A].</summary>
    public const float FlatBelow = 0.2f;

    /// <summary>How much a flat raises the rolling resistance, per share of wheels flat: 2 [A], so all flats roll at three times.</summary>
    public const double FlatDrag = 2;

    /// <summary>The factor on the rolling resistance for <paramref name="flatShare"/> of the wheels flat, at <paramref name="dragPerShare"/>
    /// (<see cref="FlatDrag"/>, or the run-flats' own).</summary>
    public static double RollingFactor(double flatShare, double dragPerShare)
    {
        if (flatShare <= 0 || dragPerShare <= 0) return 1;
        return 1 + dragPerShare * (flatShare > 1 ? 1 : flatShare);
    }
}
