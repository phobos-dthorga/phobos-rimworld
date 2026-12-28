using System;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Where something was seen, kept by its corners (Framework 0.461.0).</summary>
public class TrackRuleTests
{
    static GlobePoint Place(double degreesEast, double degreesNorth = 0.0)
    {
        double lat = degreesNorth * Math.PI / 180.0, lon = degreesEast * Math.PI / 180.0;
        return new GlobePoint(Math.Cos(lat) * Math.Cos(lon), Math.Sin(lat), Math.Cos(lat) * Math.Sin(lon));
    }

    static TrackLine Straight(int looks)
    {
        var line = new TrackLine();
        for (int i = 0; i < looks; i++) line.Add(i * 250, Place(i * 0.1), 3000f, 600, 100000);
        return line;
    }

    [Fact]
    public void A_straight_flight_is_two_points_however_often_it_was_looked_at() => Assert.Equal(2, Straight(40).Points.Count);

    [Fact]
    public void Between_its_points_it_is_where_it_was()
    {
        TrackPoint? at = Straight(40).At(3875);
        Assert.NotNull(at);
        Assert.True(SkyRule.Angle(at!.Value.At, Place(1.55)) < 0.0001);
    }

    [Fact]
    public void A_turn_is_kept()
    {
        TrackLine line = Straight(20);
        for (int i = 1; i < 20; i++) line.Add(4750 + i * 250, Place(1.9, i * 0.1), 3000f, 600, 100000);
        Assert.Equal(3, line.Points.Count);
        Assert.True(SkyRule.Angle(line.At(4750)!.Value.At, Place(1.9)) < 0.0005);
    }

    [Fact]
    public void Points_are_never_further_apart_than_the_longest()
    {
        var line = new TrackLine();
        for (int i = 0; i <= 40; i++) line.Add(i * 250, Place(i * 0.1), 0f, 600, 2500);
        Assert.Equal(5, line.Points.Count);
    }

    [Fact]
    public void Unseen_it_is_nowhere()
    {
        TrackLine line = Straight(5);
        line.Add(5000, Place(3.0), 0f, 600, 100000);
        line.Add(5250, Place(3.1), 0f, 600, 100000);
        Assert.Null(line.At(3000));
        Assert.Null(line.At(-1));
        Assert.Null(line.At(9000));
        Assert.NotNull(line.At(5100));
        Assert.NotNull(line.At(500));
    }

    [Fact]
    public void An_older_look_changes_nothing()
    {
        TrackLine line = Straight(5);
        line.Add(500, Place(50.0), 0f, 600, 100000);
        Assert.Equal(1000, line.Last);
    }

    [Fact]
    public void What_is_forgotten_leaves_the_rest_as_it_was()
    {
        var line = new TrackLine();
        for (int i = 0; i <= 40; i++) line.Add(i * 250, Place(i * 0.1), 0f, 600, 2500);
        line.Forget(5200);
        Assert.Equal(5000, line.First);
        Assert.NotNull(line.At(5200));
        line.Forget(20000);
        Assert.Empty(line.Points);
    }

    [Fact]
    public void It_comes_back_from_its_text()
    {
        TrackLine line = Straight(20);
        line.Add(9000, Place(-120.5, -42.25), 12000f, 600, 100000);
        TrackLine back = TrackLine.Read(line.Write());
        Assert.Equal(line.Points.Count, back.Points.Count);
        for (int i = 0; i < line.Points.Count; i++)
        {
            Assert.Equal(line.Points[i].Tick, back.Points[i].Tick);
            Assert.Equal(line.Points[i].Fresh, back.Points[i].Fresh);
            Assert.Equal(line.Points[i].Metres, back.Points[i].Metres);
            Assert.True(SkyRule.Angle(line.Points[i].At, back.Points[i].At) < 0.0002);
        }
    }

    [Fact]
    public void Text_nobody_can_read_is_an_empty_line()
    {
        Assert.Empty(TrackLine.Read(null).Points);
        Assert.Empty(TrackLine.Read("not a line, 1 2, 3 4 5 x").Points);
    }
}

/// <summary>What a window said when last looked at (Framework 0.461.0).</summary>
public class LookedAtRuleTests
{
    [Fact]
    public void Nothing_is_new_at_a_first_look()
    {
        var looked = new LookedAt();
        Assert.Null(looked.Changed("HF", "silent", 10.0));
        Assert.Null(looked.Changed("VHF", "heard", 10.0));
        Assert.Null(looked.Changed("HF", "silent", 10.1));
    }

    [Fact]
    public void What_changed_since_says_what_it_was_for_as_long_as_the_look_lasts()
    {
        var looked = new LookedAt();
        looked.Changed("HF", "heard", 10.0);
        Assert.Equal("heard", looked.Changed("HF", "silent", 60.0));
        Assert.Equal("heard", looked.Changed("HF", "silent", 61.0));
        Assert.Null(looked.Changed("HF", "silent", 90.0));
    }

    [Fact]
    public void A_row_that_was_not_there_is_new()
    {
        var looked = new LookedAt();
        looked.Changed("HF", "heard", 10.0);
        Assert.Null(looked.Changed("HF", "heard", 60.0));
        Assert.Equal("", looked.Changed("UHF", "heard", 60.0));
    }

    [Fact]
    public void It_goes_on_from_a_save()
    {
        var looked = new LookedAt();
        looked.Changed("HF", "heard", 10.0);
        var back = new LookedAt(looked.Said);
        Assert.Equal("heard", back.Changed("HF", "silent", 1.0));
    }

    [Fact]
    public void Long_rows_are_compared_by_their_beginning()
    {
        var looked = new LookedAt();
        string text = new('a', 500);
        looked.Changed("past", text, 10.0);
        Assert.Null(looked.Changed("past", text, 60.0));
        Assert.Equal(LookedAt.Longest, looked.Said["past"].Length);
    }
}
