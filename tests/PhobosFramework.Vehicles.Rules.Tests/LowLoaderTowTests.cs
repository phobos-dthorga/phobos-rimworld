using System;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>
/// A Fossor on the Haulwright HW30 behind a Talus (docs/development/vehicle-low-loader.md, "Speed, as a check"): the share of its own speed the truck
/// keeps on the world map. The trailer's description and the player guide say where it crawls, so a change to the towing rules that moves
/// these must move those texts too.
/// </summary>
public class LowLoaderTowTests
{
    const double TalusKg = 10300, TrailerKg = 5500, FossorKg = 21400;
    const double SmallHills = 0.02, LargeHills = 0.05, Mountains = 0.08, RoadKeeps = 0.5;
    const double Crawl = DrivetrainModel.CrawlFloor;

    /// <summary>The Talus: the heavy diesel drivetrain (PhobosDrivetrain_HeavyDiesel) at its own 220 kW, 11 cells a second.</summary>
    static DrivetrainSpec Talus() => new()
    {
        RatedPowerKw = 220, IdleRpm = 700, LaunchRpm = 1100, RatedRpm = 3000,
        Gears = new[] { 4.0, 2.4, 1.5, 1.0, 0.8 }, FinalDrive = 4.1, UpshiftRpm = 2400, DownshiftRpm = 1300,
        Efficiency = 0.88, WheelRadius = 0.38, DrivenShare = 0.5, DragArea = 2.4, IndicatedEfficiency = 0.40, DesignSpeed = 11,
    };

    static double Share(double towedKg, double pathCost, double grade)
    {
        DrivetrainSpec spec = Talus();
        double cap = DrivetrainModel.Evaluate(spec, new DriveConditions
        {
            EngineRunning = true, Speed = spec.DesignSpeed, MassKg = TalusKg, TowedMassKg = towedKg,
            RollingResistance = DrivetrainModel.RollingResistanceForPathCost(pathCost), Grip = DrivetrainModel.GripForPathCost(pathCost),
            Grade = grade, ClutchCapacity = 1, DrivenWheelsWorking = 1,
        }).Cap;
        return Math.Min(1, cap);
    }

    [Theory]
    [InlineData(0, 1.00)]
    [InlineData(SmallHills, 1.00)]
    [InlineData(LargeHills, 0.97)]
    [InlineData(Mountains, 0.66)]
    public void OnARoadItKeepsItsSpeedUntilTheMountains(double country, double share) =>
        Assert.InRange(Share(TrailerKg + FossorKg, 0, country * RoadKeeps), share - 0.05, share + 0.05);

    [Theory]
    [InlineData(1, 0, 1.00)]
    [InlineData(1, SmallHills, 0.68)]
    [InlineData(1, LargeHills, 0.57)]
    [InlineData(2, 0, 0.81)]
    [InlineData(2, SmallHills, 0.66)]
    public void OffTheRoadItSlowsWithTheGroundAndTheHills(double pathCost, double grade, double share) =>
        Assert.InRange(Share(TrailerKg + FossorKg, pathCost, grade), share - 0.05, share + 0.05);

    [Theory]
    [InlineData(1, Mountains)]
    [InlineData(2, LargeHills)]
    [InlineData(2, Mountains)]
    [InlineData(3, 0)]
    [InlineData(3, SmallHills)]
    [InlineData(4, 0)]
    public void OnSoftGroundAndSteepHillsItCrawls(double pathCost, double grade) =>
        Assert.Equal(Crawl, Share(TrailerKg + FossorKg, pathCost, grade), 3);

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(3)]
    public void EmptyItCostsAlmostNothingOnLevelGround(double pathCost) =>
        Assert.InRange(Share(TrailerKg, pathCost, 0), 0.95, 1);
}
