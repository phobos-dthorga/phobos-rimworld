using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Who is written of with nobody asking, and where to (Radio 0.224.0; docs/development/radio-care-mail.md, CL31 and CL32).</summary>
public class CareMailRuleTests
{
    const double Never = double.PositiveInfinity;
    static readonly CareNeed Well = new(false, false, false, Never, Never);

    [Fact]
    public void ABreakdownComesBeforeAPatient_AndAPatientBeforeSomebodyLow()
    {
        CareNeed broken = Well with { Broken = true }, grave = Well with { Grave = true }, low = Well with { Low = true };
        Assert.Equal(3, CareMailRule.First(new[] { Well, low, grave, broken, broken }));
        Assert.Equal(1, CareMailRule.First(new[] { low, grave }));
        Assert.Equal(0, CareMailRule.First(new[] { low, low }));
        Assert.Equal(-1, CareMailRule.First(new[] { Well, Well }));
        Assert.Equal(-1, CareMailRule.First(new List<CareNeed>()));
    }

    [Fact]
    public void NobodyIsWrittenOfTwiceWithinFiveDays()
    {
        CareNeed broken = Well with { Broken = true };
        Assert.Equal(CareErrand.None, CareMailRule.Errand(broken with { DaysSinceTroubles = 4.9 }));
        Assert.Equal(CareErrand.Breakdown, CareMailRule.Errand(broken with { DaysSinceTroubles = 5.0 }));
        Assert.Equal(CareErrand.None, CareMailRule.Errand(Well with { Low = true, DaysSinceTroubles = 1 }));
        // Troubles and readings are counted apart: an illness does not wait for a sad week.
        Assert.Equal(CareErrand.Readings, CareMailRule.Errand(broken with { Grave = true, DaysSinceTroubles = 1 }));
        Assert.Equal(CareErrand.None, CareMailRule.Errand(Well with { Grave = true, DaysSinceReadings = 2 }));
    }

    [Fact]
    public void GoodwillIsSpentDownToTheFloor_AndNoFurther()
    {
        var asks = new CarePlace(false, false, false, 20, 10);
        Assert.True(CareMailRule.Allowed(asks, false, 20));
        Assert.False(CareMailRule.Allowed(asks with { GoodwillLeft = 19 }, false, 20));
        Assert.True(CareMailRule.Allowed(asks with { GoodwillLeft = 0 }, false, 0));
        Assert.False(CareMailRule.Allowed(asks with { GoodwillLeft = 100 }, false, CareMailRule.NeverSpend));
        Assert.True(CareMailRule.Allowed(asks with { Free = true, GoodwillLeft = 80 }, false, CareMailRule.NeverSpend));
    }

    [Fact]
    public void WhoeverMayOnlyWriteToOurOwn_WritesToNobodyElse()
    {
        var places = new[] { new CarePlace(false, true, true, 90, 1), new CarePlace(true, false, true, 0, 300), new CarePlace(false, false, false, 60, 2) };
        Assert.Equal(new[] { 1 }, CareMailRule.Order(places, true, 0));
    }

    [Fact]
    public void WhoeverKnowsThemComesFirst_ThenOurOwn_ThenWhoeverAsksNothing()
    {
        var places = new[]
        {
            new CarePlace(false, false, false, 60, 1), new CarePlace(false, false, true, 90, 50), new CarePlace(false, false, true, 90, 20), new CarePlace(true, false, true, 0, 400),
            new CarePlace(false, true, false, 40, 900),
        };
        Assert.Equal(new[] { 4, 3, 2, 1, 0 }, CareMailRule.Order(places, false, 20));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(465)]
    public void ALookAsksAboutAFewPlaces_HoweverManyThereAre_AndComesToAllInTurn(int count)
    {
        List<int> order = Enumerable.Range(0, count).ToList();
        int next = 0;
        var seen = new HashSet<int>();
        for (int looks = 0; looks * CareMailRule.PlacesEachLook < count; looks++)
        {
            List<int> few = CareMailRule.Few(order, ref next);
            Assert.Equal(CareMailRule.PlacesEachLook, few.Count);
            Assert.Equal(few.OrderBy(static place => place), few);
            if (looks == 0) Assert.Equal(new[] { 0, 1, 2, 3 }, few);
            seen.UnionWith(few);
        }
        Assert.Equal(count, seen.Count);
        Assert.Empty(CareMailRule.Few(new List<int>(), ref next));
    }

    [Fact]
    public void AnAnswerThatComesAfterTheBreakdownIsNotAskedFor()
    {
        Assert.True(CareMailRule.InTime(null, 500));
        Assert.True(CareMailRule.InTime(12, 12));
        Assert.False(CareMailRule.InTime(6, 12));
    }

    [Fact]
    public void TheFloorsOfferedHoldTheFirst_AndGoUp()
    {
        Assert.Contains(CareMailRule.DefaultFloor, CareMailRule.Floors);
        Assert.Equal(CareMailRule.Floors.OrderBy(static floor => floor), CareMailRule.Floors);
        Assert.Equal(CareMailRule.NeverSpend, CareMailRule.Floors[^1]);
    }
}
