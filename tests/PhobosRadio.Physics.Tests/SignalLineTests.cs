using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>How well something was heard, hour by hour (Radio 0.215.0; docs/development/history-views.md, HV4).</summary>
public class SignalLineTests
{
    static SignalLine Of(params (int Hour, double? Db)[] heard)
    {
        var line = new SignalLine();
        foreach ((int hour, double? db) in heard) line.Add(hour, db);
        return line;
    }

    [Fact]
    public void WhatWasHeardIsKeptToTwoDecibels()
    {
        SignalLine line = Of((100, 13.4));
        Assert.True(line.At(100).Heard);
        Assert.InRange(line.At(100).MarginDb, 12.4, 14.4);
    }

    [Fact]
    public void TheBestOfAnHourStays()
    {
        SignalLine line = Of((100, null), (100, 4.0), (100, 20.0), (100, 8.0), (100, null));
        Assert.Equal(20.0, line.At(100).MarginDb);
        Assert.Equal(1, line.Count);
    }

    [Fact]
    public void ASilenceIsNotAnHourNobodyLookedIn()
    {
        SignalLine line = Of((100, 10.0), (101, null), (110, 10.0));
        Assert.True(line.At(101).Looked);
        Assert.False(line.At(101).Heard);
        Assert.False(line.At(107).Looked);
        Assert.False(line.At(99).Looked);
    }

    [Fact]
    public void WhatWasLastKnownStandsForTwoHours()
    {
        SignalLine line = Of((100, 10.0), (110, 2.0));
        Assert.True(line.At(102).Heard);
        Assert.False(line.At(103).Looked);
        Assert.True(line.At(112).Heard);
        Assert.False(line.At(113).Looked);
    }

    [Fact]
    public void OnlyFifteenDaysAreKept()
    {
        var line = new SignalLine();
        for (int hour = 0; hour < 1000; hour++) line.Add(hour, 10.0);
        Assert.Equal(SignalLine.Keep, line.Count);
        Assert.Equal(999, line.Last);
        Assert.Equal(1000 - SignalLine.Keep, line.First);
        line.Add(5000, 10.0);
        Assert.Equal(1, line.Count);
    }

    [Fact]
    public void AnHourBeforeTheLastIsLeftOut()
    {
        SignalLine line = Of((100, 10.0));
        Assert.False(line.Add(99, 30.0));
        Assert.Equal(1, line.Count);
    }

    [Fact]
    public void ItComesBackFromTheSaveAsItWas()
    {
        SignalLine line = Of((100, 13.0), (101, null), (105, -40.0), (106, 300.0));
        SignalLine? back = SignalLine.Read(line.Write());
        Assert.NotNull(back);
        Assert.Equal(line.Write(), back!.Write());
        for (int hour = 98; hour < 110; hour++) Assert.Equal(line.At(hour), back.At(hour));
        Assert.DoesNotContain(line.Write(), static letter => letter is '<' or '>' or '&');
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("5")]
    [InlineData("x ABC")]
    [InlineData("12 ")]
    public void WhatIsNoLineIsNone(string? text) => Assert.Null(SignalLine.Read(text));

    [Fact]
    public void TheHoursOfTheDayAreCountedOverTheDays()
    {
        var line = new SignalLine();
        // Ten days: heard at noon each day but two, never at midnight; nobody looks at six.
        for (int hour = 0; hour < 240; hour++)
            if (hour % 24 != 6) line.Add(hour, hour % 24 == 12 && hour / 24 >= 2 ? 8.0 : null);
        SignalOfDay[] hours = line.ByHourOfDay(static hour => hour % 24);
        Assert.Equal(24, hours.Length);
        Assert.Equal(10, hours[12].Looked);
        Assert.Equal(0.8, hours[12].Share, 6);
        Assert.Equal(8.0, hours[12].MarginDb, 6);
        Assert.Equal(0, hours[0].Heard);
        Assert.Equal(0, hours[6].Looked);
        Assert.True(hours.Where(static (_, hour) => hour != 12).All(static of => of.Heard == 0));
    }

    [Fact]
    public void TheShareHeardIsOfTheHoursSomebodyLookedIn()
    {
        SignalLine line = Of((100, 10.0), (101, null), (120, 10.0), (121, 10.0));
        Assert.Equal(0.75, line.ShareHeard(0), 6);
        Assert.Equal(1.0, line.ShareHeard(120), 6);
    }
}
