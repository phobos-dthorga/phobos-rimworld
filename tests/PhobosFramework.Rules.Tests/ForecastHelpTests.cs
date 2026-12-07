using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Help from afar adds to a forecast where it sees further (docs/development/radio-mail-answers.md, MA33).</summary>
public class ForecastHelpTests
{
    [Fact]
    public void TheChartAloneIsAForecast() => Assert.Equal(ForecastRule.Chart, ForecastRule.Best(ForecastRule.Skills(false, 0), ForecastRule.Chart));

    [Fact]
    public void AFullStationKeepsItsNearSkill()
    {
        double[] best = ForecastRule.Best(ForecastRule.FullStation, ForecastRule.Chart);
        Assert.Equal(ForecastRule.FullStation[0], best[0]);
        Assert.Equal(ForecastRule.Chart[3], best[3]);
    }

    [Fact]
    public void ANeighbourAcrossTheWindHelpsLess()
    {
        double[] half = ForecastRule.Scaled(ForecastRule.Neighbour, 0.5);
        Assert.Equal(ForecastRule.Neighbour[1] / 2, half[1], 6);
        Assert.Equal(0, ForecastRule.Scaled(ForecastRule.Neighbour, -1)[1]);
    }

    [Fact]
    public void ANeighbourIsBestADayAhead() => Assert.True(ForecastRule.Neighbour[1] > ForecastRule.Neighbour[0]);
}
