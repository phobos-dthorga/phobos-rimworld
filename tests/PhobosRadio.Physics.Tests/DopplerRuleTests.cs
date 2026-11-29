using System;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class DopplerRuleTests
{
    private const double LowOrbitSpeed = 7_670;

    [Fact]
    public void OnTheHorizonTheShiftIsAboutThreeAndAHalfKilohertzOnTwoMetresAndTenOnSeventyCentimetres()
    {
        Assert.InRange(DopplerRule.ShiftHz(145.9, LowOrbitSpeed, 0), 3_600, 3_800);
        Assert.InRange(DopplerRule.ShiftHz(435.0, LowOrbitSpeed, 0), 10_900, 11_300);
    }

    [Fact]
    public void StraightOverheadThereIsNoShift()
    {
        Assert.Equal(0, DopplerRule.ShiftHz(435.0, LowOrbitSpeed, Math.PI / 2), 6);
    }

    [Fact]
    public void AnUntrackedShiftCostsMoreOnTheHigherBandAndNeverPastTheCap()
    {
        double vhf = DopplerRule.LossDb(DopplerRule.ShiftHz(145.9, LowOrbitSpeed, 0), 12_500, 10);
        double uhf = DopplerRule.LossDb(DopplerRule.ShiftHz(435.0, LowOrbitSpeed, 0), 12_500, 10);
        Assert.InRange(vhf, 3.5, 4.5);
        Assert.InRange(uhf, 8.0, 9.5);
        Assert.Equal(10, DopplerRule.LossDb(10_000, 500, 10), 6);   // Morse's narrow filter: past it at once
        Assert.Equal(0, DopplerRule.LossDb(0, 12_500, 10), 6);
    }
}
