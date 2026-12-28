using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Wearing tools and balance (Framework 0.784.0): docs/development/vehicle-working-machines.md, sections 2 and 3.</summary>
public class WorkingMachineRuleTests
{
    [Fact]
    public void AToolWearsByItsWork()
    {
        // The Kelly's bit: a quarter an hour at the plain pace, its figure kept.
        Assert.Equal(0.25, ToolWearRule.Loss(0.25, 1, 1, 1, 1), 9);
        Assert.Equal(1.0, ToolWearRule.Loss(0.25, 2, 1, 2, 1), 9);
        Assert.Equal(0.5, ToolWearRule.Loss(0.25, 1, 1, 1, 2), 9);
    }

    [Fact]
    public void NoWorkOrWearOffMeansNoWear()
    {
        Assert.Equal(0, ToolWearRule.Loss(0.25, 0, 1, 1, 1));
        Assert.Equal(0, ToolWearRule.Loss(0.25, 1, 0, 1, 1));
        Assert.Equal(0, ToolWearRule.Loss(0.25, 1, 1, 1, 0));
        Assert.Equal(0, ToolWearRule.Loss(0.25, -1, 1, 1, 1));
    }

    [Fact]
    public void ABluntToolWorksSlowerThenStops()
    {
        Assert.Equal(1, ToolWearRule.WorkFactor(1));
        Assert.Equal(1, ToolWearRule.WorkFactor(0.5));
        Assert.Equal(0.75, ToolWearRule.WorkFactor(0.49));
        Assert.Equal(0.5, ToolWearRule.WorkFactor(0.2));
        Assert.Equal(0, ToolWearRule.WorkFactor(0));
        Assert.Equal(0, ToolWearRule.WorkFactor(double.NaN));
    }

    [Fact]
    public void AToolsOwnStagesCountInAnyOrder()
    {
        var stages = new[] { new ToolStage(0.3, 0.4), new ToolStage(0.6, 0.7) };
        Assert.Equal(0.7, ToolWearRule.WorkFactor(0.5, stages));
        Assert.Equal(0.4, ToolWearRule.WorkFactor(0.1, stages));
        Assert.Equal(0, ToolWearRule.Share(5, 0));
        Assert.Equal(0.5, ToolWearRule.Share(5, 10));
    }

    static readonly BalanceSpec Digger = new(MachineTonnes: 20, FrontEdge: 2, SideEdge: 1.3, CounterweightTonnes: 4, CounterweightBehind: 2.5,
        HydraulicLiftTonnes: 12);

    [Fact]
    public void TheTippingLoadIsABalanceOfMoments()
    {
        // About the front edge 2 m out, a load at 6 m: (20 * 2 + 4 * 4.5) / 4 = 14.5 t.
        Assert.Equal(14.5, BalanceRule.TippingLoad(Digger, 6, 2), 9);
        Assert.True(double.IsPositiveInfinity(BalanceRule.TippingLoad(Digger, 1.5, 2)));
        // The boom and arm, halfway out to the load, pull it over too: 2 t at 3 m, 1 m past the edge, take 2 t·m off the holding.
        BalanceSpec withGear = Digger with { FrontGearTonnes = 2 };
        Assert.Equal(14.5 - 2.0 / 4, BalanceRule.TippingLoad(withGear, 6, 2), 9);
    }

    [Fact]
    public void TheSideHoldsLessThanTheFront()
    {
        double front = BalanceRule.SafeLoad(Digger, 6, 0);
        double side = BalanceRule.SafeLoad(Digger, 6, 90);
        Assert.True(side < front);
        Assert.Equal(1.3, BalanceRule.TippingEdge(Digger, 90), 9);
        Assert.Equal(2, BalanceRule.TippingEdge(Digger, 180), 9);
    }

    [Fact]
    public void SoftGroundHoldsLess()
    {
        Assert.True(BalanceRule.SafeLoad(Digger, 6, 0, firmness: 0.8) < BalanceRule.SafeLoad(Digger, 6, 0));
    }

    [Fact]
    public void TheChartTakesTheLowerOfTheTwoLimits()
    {
        // Far out, tipping rules: at 8 m, 75 % of (40 + 18) / 6 t.
        Assert.Equal(0.75 * 58 / 6, BalanceRule.SafeLoad(Digger, 8, 0), 9);
        // Close in, the hydraulics rule: 87 % of 12 t.
        Assert.Equal(0.87 * 12, BalanceRule.SafeLoad(Digger, 3, 0), 9);
        // On a moon the hydraulics lift more; tipping does not change.
        Assert.Equal(0.87 * 12 / 0.5, BalanceRule.SafeLoad(Digger, 1, 0, gravity: 0.5), 9);
    }

    [Fact]
    public void ALiftIsJudgedAgainstTheChart()
    {
        Assert.Equal(BalanceVerdict.CanLift, BalanceRule.Judge(5, 10));
        Assert.Equal(BalanceVerdict.AtLimit, BalanceRule.Judge(9.5, 10));
        Assert.Equal(BalanceVerdict.AtLimit, BalanceRule.Judge(10, 10));
        Assert.Equal(BalanceVerdict.CannotLift, BalanceRule.Judge(10.1, 10));
        Assert.Equal(BalanceVerdict.CanLift, BalanceRule.Judge(0, 0));
    }
}
