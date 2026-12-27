using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>An aircraft that comes down where it is (AR37 and AR38): its glide, its slide, and what they cost.</summary>
public class ForcedLandingRuleTests
{
    static SlideCell Soil(int _) => new(1, 0, false);

    [Fact]
    public void ItsGlideKeepsTheTimeARealOneWouldStayUp()
    {
        // 60 m at 4.5 forward for each down is 270 m, at 45 m/s six seconds.
        Assert.Equal(6, ForcedLandingRule.SecondsUp(60, 4.5, 45, 1), 9);
        // Lower down is less, and an airframe shot to pieces glides half as far.
        Assert.Equal(3, ForcedLandingRule.SecondsUp(30, 4.5, 45, 1), 9);
        Assert.Equal(3, ForcedLandingRule.SecondsUp(60, 4.5, 45, 0), 9);
        Assert.Equal(0, ForcedLandingRule.SecondsUp(60, 4.5, 0, 1));
        Assert.Equal(0, ForcedLandingRule.SecondsUp(-5, 4.5, 45, 1));
    }

    [Fact]
    public void FromAHoverItFirstGathersSpeed_AndItNeverDropsLikeAStone()
    {
        Assert.Equal(30, ForcedLandingRule.Range(6, 5, 5, 2), 9);
        Assert.Equal(30, ForcedLandingRule.Range(6, 5, 7, 2), 9);
        Assert.Equal(30 - 25 / 4.0, ForcedLandingRule.Range(6, 5, 0, 2), 9);
        Assert.Equal(0, ForcedLandingRule.Range(0.1, 5, 0, 1));
        // From speed 7 to a touch-down at 2, braking 2 a second: 11.25 cells. From a hover, three seconds of fall at the touch-down speed.
        Assert.Equal(11.25, ForcedLandingRule.Least(7, 2, 2, 3), 9);
        Assert.Equal(6, ForcedLandingRule.Least(0, 2, 2, 3), 9);
    }

    [Theory]
    [InlineData(0, 30)]
    [InlineData(20, 12)]
    [InlineData(-45, 25)]
    [InlineData(120, 14)]
    [InlineData(-170, 40)]
    public void TheWayToAPointIsTheWayThatEndsThere(double turn, double straight)
    {
        var from = new FlightPose(100, 80, 33);
        RunPath asked = ForcedLandingRule.Glide(from, 8, turn, straight);
        FlightPose end = asked.At(asked.Length);
        Assert.Equal(FlightPathRule.Normalise(33 + turn), end.Heading, 6);
        RunPath found = ForcedLandingRule.GlideTo(from, 8, end.X, end.Z);
        FlightPose there = found.At(found.Length);
        Assert.Equal(end.X, there.X, 6);
        Assert.Equal(end.Z, there.Z, 6);
        Assert.True(ForcedLandingRule.Cost(found) <= ForcedLandingRule.Cost(asked) + 1e-6);
    }

    [Fact]
    public void APointInsideItsTurnIsReachedTheLongWay_AndATurnCostsMoreThanItsLength()
    {
        var from = new FlightPose(0, 0, 0);
        // Eight cells to its right is the middle of its right turn: it goes round by the left.
        RunPath round = ForcedLandingRule.GlideTo(from, 8, 8, 0);
        Assert.Equal(-1, round.FirstTurn);
        FlightPose there = round.At(round.Length);
        Assert.Equal(8, there.X, 6);
        Assert.Equal(0, there.Z, 6);
        Assert.True(ForcedLandingRule.Cost(round) > 40);
        RunPath ahead = ForcedLandingRule.GlideTo(from, 8, 0, 20);
        Assert.Equal(20, ForcedLandingRule.Cost(ahead), 6);
        RunPath aside = ForcedLandingRule.GlideTo(from, 8, 20, 0);
        Assert.True(ForcedLandingRule.Cost(aside) > aside.Length);
        Assert.True(ForcedLandingRule.Cost(aside) > 20);
    }

    [Fact]
    public void AStripStopsItInItsOwnLandingRoll()
    {
        Slide slide = ForcedLandingRule.Run(1, 25, 30000, Soil);
        Assert.Equal(25, slide.Cells, 6);
        Assert.Equal(SlideEnd.Stopped, slide.End);
        Assert.Equal(0, slide.IntoWalls);
        // The brakes that do it are the ones its speed falls by.
        double brakes = ForcedLandingRule.Brakes(5, 25);
        Assert.Equal(25, 5 * 5 / (2 * brakes), 9);
    }

    [Fact]
    public void HalfTheSpeedIsAQuarterOfTheSlide_AndWetGroundStopsItSooner()
    {
        Assert.Equal(0.25, ForcedLandingRule.Energy(2.5, 5), 9);
        Assert.Equal(6.25, ForcedLandingRule.Run(0.25, 25, 30000, Soil).Cells, 6);
        Assert.Equal(12.5, ForcedLandingRule.Run(1, 25, 30000, _ => new SlideCell(2, 0, false)).Cells, 6);
        Assert.Equal(50, ForcedLandingRule.Run(1, 25, 30000, _ => new SlideCell(0.5, 0, false)).Cells, 6);
    }

    [Fact]
    public void AStrongWallStopsIt_AWeakOneBreaksAndCostsItEnergy()
    {
        // 15 t at full speed deal 375; a cell of soil before the wall takes a little off.
        Slide strong = ForcedLandingRule.Run(1, 25, 15000, i => new SlideCell(1, i == 5 ? 400 : 0, false));
        Assert.Equal(SlideEnd.Hit, strong.End);
        Assert.Equal(5, strong.Cells, 9);
        Assert.Equal(0.8, strong.IntoWalls, 6);
        Assert.Equal(0, strong.Broke);

        Slide weak = ForcedLandingRule.Run(1, 25, 15000, i => new SlideCell(1, i == 5 ? 75 : 0, false));
        Assert.Equal(SlideEnd.Stopped, weak.End);
        Assert.Equal(1, weak.Broke);
        // 75 of the 300 it had left there: 0.8 × 75/300.
        Assert.Equal(0.2, weak.IntoWalls, 6);
        Assert.Equal(20, weak.Cells, 6);
    }

    [Fact]
    public void DeepWaterEndsTheSlideThere()
    {
        Slide slide = ForcedLandingRule.Run(1, 25, 15000, i => new SlideCell(1, 0, i == 3));
        Assert.Equal(SlideEnd.Swallowed, slide.End);
        Assert.Equal(3, slide.Cells);
    }

    [Fact]
    public void ASlideIsWalkedStepByStepToTheSameEnd()
    {
        // What the aircraft does cell by cell, against what the picture said.
        double energy = 0.9;
        int cells = 0;
        while (energy > 0)
        {
            energy = ForcedLandingRule.AfterCell(energy, 1.2, 18);
            cells++;
        }
        Slide drawn = ForcedLandingRule.Run(0.9, 18, 20000, _ => new SlideCell(1.2, 0, false));
        Assert.Equal(cells, (int)Math.Ceiling(drawn.Cells - 1e-9));
        Assert.Equal(0.9 * 18 / 1.2, drawn.Cells, 6);
    }

    [Fact]
    public void IceNeverSlidesForEver()
    {
        Assert.Equal(ForcedLandingRule.MostCells, ForcedLandingRule.Run(1, 25, 15000, _ => new SlideCell(0, 0, false)).Cells);
    }

    [Fact]
    public void ASoftLandingIsMendable_AWallIsNot()
    {
        Assert.Equal(0.05, ForcedLandingRule.PartShare(0, 0), 9);
        Assert.Equal(0.20, ForcedLandingRule.PartShare(1, 0), 9);
        Assert.True(ForcedLandingRule.PartShare(1, 0) < ForcedLandingRule.FallPartShare);
        Assert.True(ForcedLandingRule.PartShare(1, ForcedLandingRule.WreckedAbove) > ForcedLandingRule.FallPartShare);
        Assert.Equal(1, ForcedLandingRule.PartShare(1, 5));
        Assert.True(ForcedLandingRule.CrewHarm(1, 0) < ForcedLandingRule.CrewHarm(1, 0.5));
        Assert.True(ForcedLandingRule.StruckHarm(0.1) < ForcedLandingRule.StruckHarm(1));
    }

    [Fact]
    public void SpiltFuelCatchesByHowMuchOfItThereIs()
    {
        Assert.Equal(20, ForcedLandingRule.Spilled(100, 0.2), 9);
        Assert.Equal(80, ForcedLandingRule.Spilled(100, 1), 9);
        Assert.Equal(0, ForcedLandingRule.FireChance(0, burning: true));
        Assert.Equal(1, ForcedLandingRule.FireChance(5, burning: true));
        Assert.InRange(ForcedLandingRule.FireChance(15, false), 0.08, 0.12);
        Assert.InRange(ForcedLandingRule.FireChance(100, false), 0.48, 0.52);
        Assert.True(ForcedLandingRule.FireChance(300, false) > 0.85);
    }
}
