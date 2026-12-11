using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class AlmanacRuleTests
{
    static readonly (string, bool, EconomyVerdict)[] NoneTurned = System.Array.Empty<(string, bool, EconomyVerdict)>();

    static AlmanacPlace Town(string name, double gap, double lost, EconomyCause cause, bool heard = true, int boom = 0) =>
        new("t" + name, name, heard, gap, lost, cause, boom);

    [Fact]
    public void AYearIsNamedByTheCauseThatMovedTheMostSilver()
    {
        var y = new AlmanacYear { year = 5502 };
        AlmanacRule.Note(y, EconomyVerdict.Normal, 10000, new[] { Town("Tarn", -0.2, -300, EconomyCause.Frost), Town("Holt", 0.1, 120, EconomyCause.GoodHarvest) }, NoneTurned, 0);
        AlmanacRule.Note(y, EconomyVerdict.Recession, 9000, new[] { Town("Tarn", -0.3, -400, EconomyCause.Frost), Town("Ford", -0.1, -500, EconomyCause.Robbed) }, NoneTurned, 1);
        Assert.Equal(EconomyCause.None, y.name);
        AlmanacRule.Note(y, EconomyVerdict.Recession, 9000, new[] { Town("Tarn", -0.05, -50, EconomyCause.None) }, NoneTurned, 0);
        AlmanacRule.Note(y, EconomyVerdict.Normal, 9500, new[] { Town("Holt", 0.2, 200, EconomyCause.GoodHarvest, boom: 2) }, new[] { ("Rim Accord", true, EconomyVerdict.Boom) }, 0);
        // Frost moved 700 silver, the roads 500, harvests 320: the year of the frost.
        Assert.Equal(4, y.quadrums);
        Assert.Equal(EconomyCause.Frost, y.name);
        Assert.Equal(2, y.worldHard);
        Assert.Equal(("Tarn", 1, -0.3), (y.worst!.Name, y.worst.Quadrum, y.worst.Figure));
        Assert.Equal("Holt", y.best!.Name);
        Assert.Equal(2, y.longestBoom!.Figure);
        Assert.Equal(2, y.frostTowns);
        Assert.Equal(1, y.fallen);
        Assert.Single(y.turned);
    }

    [Fact]
    public void AQuietYearIsNamedSo()
    {
        var y = new AlmanacYear();
        for (int q = 0; q < 4; q++) AlmanacRule.Note(y, EconomyVerdict.Normal, 10000, new[] { Town("Tarn", -0.01, -10, EconomyCause.TradeDown) }, NoneTurned, 0);
        // 40 silver over 40,000 is under the quiet share.
        Assert.Equal(EconomyCause.None, y.name);
    }

    [Fact]
    public void AYearIsKeptThroughASaveWithItsNamesAndAFarTownUnnamed()
    {
        var y = new AlmanacYear { year = 5503, rename = "The Year | We Ate Bark" };
        AlmanacRule.Note(y, EconomyVerdict.Normal, 1000, new[] { Town("Far;Town", -0.4, -90, EconomyCause.Hit, heard: false) }, new[] { ("Red Horizon", false, EconomyVerdict.Recession) }, 2);
        AlmanacYear back = AlmanacYear.Parse(y.ToLine())!;
        Assert.Equal(5503, back.year);
        Assert.Equal(1, back.quadrums);
        Assert.Equal("The Year / We Ate Bark", back.rename);
        Assert.False(back.worst!.Heard);
        Assert.Equal("Far,Town", back.worst.Name);
        Assert.Equal(EconomyCause.Hit, back.worst.Cause);
        Assert.Equal(-90, back.weights[(int)EconomyCause.Hit], 3);
        Assert.Equal((int)EconomyVerdict.Recession, back.turned[0].Figure);
        Assert.Equal(2, back.fallen);
        Assert.Null(AlmanacYear.Parse("nonsense"));
    }

    [Fact]
    public void TheYearsPictureKeepsEachQuadrumAndAnOldLineLeavesThemUnmeasured()
    {
        // A year begun at its third quadrum: the first two stay unmeasured.
        var y = new AlmanacYear { year = 5504, quadrums = 2 };
        AlmanacRule.Note(y, EconomyVerdict.Recession, 800, new[] { Town("Tarn", -0.2, -200, EconomyCause.Frost) }, NoneTurned, 0, 1000);
        AlmanacRule.Note(y, EconomyVerdict.Normal, 1050, new[] { Town("Tarn", 0.05, 50, EconomyCause.None) }, NoneTurned, 0, 1000);
        AlmanacYear back = AlmanacYear.Parse(y.ToLine())!;
        Assert.Equal(new[] { -1.0, -1.0, 800.0, 1050.0 }, back.output);
        Assert.Equal(1000.0, back.usual[2]);
        Assert.Equal(EconomyVerdict.Recession, back.verdicts[2]);
        Assert.Equal(EconomyVerdict.Normal, back.verdicts[3]);

        // A line saved before the picture had its figures (ten fields) still reads, with nothing measured.
        string old = string.Join("|", y.ToLine().Split('|').Take(10));
        AlmanacYear older = AlmanacYear.Parse(old)!;
        Assert.All(older.output, value => Assert.True(value < 0));
        Assert.Equal(4, older.quadrums);
    }

    [Fact]
    public void TwentyYearsAreKept()
    {
        var years = new List<AlmanacYear>();
        for (int i = 0; i < 25; i++) AlmanacRule.Keep(years, new AlmanacYear { year = 5500 + i });
        Assert.Equal(AlmanacRule.YearsKept, years.Count);
        Assert.Equal(5505, years[0].year);
        Assert.Equal(5524, years[^1].year);
    }

    [Fact]
    public void ThePlayersChoiceOfYearsIsKept()
    {
        var years = new List<AlmanacYear>();
        for (int i = 0; i < 25; i++) AlmanacRule.Keep(years, new AlmanacYear { year = 5500 + i }, 10);
        Assert.Equal(10, years.Count);
        Assert.Equal(5515, years[0].year);
        for (int i = 25; i < 80; i++) AlmanacRule.Keep(years, new AlmanacYear { year = 5500 + i }, 40);
        Assert.Equal(40, years.Count);
        Assert.Equal(5579, years[^1].year);
    }
}
