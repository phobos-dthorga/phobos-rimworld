using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>A research that goes faster with one to study (docs/development/vehicle-f35b-keeping.md, JK21).</summary>
public class ResearchStudyRuleTests
{
    [Theory]
    [InlineData(false, 1.5f, 1f)]
    [InlineData(true, 1.5f, 1.5f)]
    [InlineData(true, 0.5f, 1f)]
    [InlineData(true, float.NaN, 1f)]
    public void One_to_study_speeds_it_and_nothing_ever_slows_it(bool hasOne, float faster, float factor) =>
        Assert.Equal(factor, ResearchStudyRule.Factor(hasOne, faster));
}
