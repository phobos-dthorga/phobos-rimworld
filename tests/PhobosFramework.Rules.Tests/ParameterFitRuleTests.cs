using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class ParameterFitRuleTests
{
    [Fact]
    public void NothingFittedLeavesAParameterAlone()
    {
        Assert.Equal(1f, ParameterFitRule.Factor(null, "Cooling", "rate"));
        Assert.True(float.IsNaN(ParameterFitRule.Floor(new Dictionary<(string, string), float>(), "Cooling", "rate")));
        Assert.Equal(2f, ParameterFitRule.Fitted(2f, 1f, float.NaN));
    }

    [Fact]
    public void AFactorForEverySystemAndOneForThisSystemBothCount()
    {
        var factors = new Dictionary<(string system, string name), float>();
        ParameterFitRule.AddFactor(factors, "", "rate", 1.5f);
        ParameterFitRule.AddFactor(factors, "Cooling", "rate", 2f);
        Assert.Equal(3f, ParameterFitRule.Factor(factors, "Cooling", "rate"), 4);
        Assert.Equal(1.5f, ParameterFitRule.Factor(factors, "Engine", "rate"), 4);
    }

    [Fact]
    public void TwoFactorsOnOneParameterMultiply()
    {
        var factors = new Dictionary<(string system, string name), float>();
        ParameterFitRule.AddFactor(factors, "Cooling", "rate", 1.35f);
        ParameterFitRule.AddFactor(factors, "Cooling", "rate", 2f);
        Assert.Equal(2.7f, ParameterFitRule.Factor(factors, "Cooling", "rate"), 4);
    }

    [Fact]
    public void TheHighestFloorCounts()
    {
        var floors = new Dictionary<(string system, string name), float>();
        ParameterFitRule.AddFloor(floors, "", "autopilot", 0.5f);
        ParameterFitRule.AddFloor(floors, "Avionics", "autopilot", 1f);
        ParameterFitRule.AddFloor(floors, "Avionics", "autopilot", 0.2f);
        Assert.Equal(1f, ParameterFitRule.Floor(floors, "Avionics", "autopilot"));
        Assert.Equal(0.5f, ParameterFitRule.Floor(floors, "Engine", "autopilot"));
    }

    [Fact]
    public void AFloorHoldsAMovedValueUpButNeverPullsItDown()
    {
        Assert.Equal(1f, ParameterFitRule.Fitted(0f, 1f, 1f));
        Assert.Equal(3f, ParameterFitRule.Fitted(2f, 1.5f, 1f));
    }
}
