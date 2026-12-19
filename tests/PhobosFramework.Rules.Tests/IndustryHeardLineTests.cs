using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>What a colony heard of a town's goods, kept in a save (Framework 0.803.0; the mid-work review's card rv-heard-saved).</summary>
public class IndustryHeardLineTests
{
    static List<GoodsFamilyFigures> Families(params string[] keys)
    {
        var families = new List<GoodsFamilyFigures>();
        foreach (string key in keys) families.Add(new GoodsFamilyFigures { Key = key });
        return families;
    }

    static IndustryTownSums Sums() => new()
    {
        Makes = new[] { 120.5, 0.0, 40.0 }, Needs = new[] { 60.0, 0.0, 80.0 }, Met = new[] { 1.0, 1.0, 0.5 }, Change = new[] { 0.0, 0.0, -0.25 }, Learnt = true,
    };

    [Fact]
    public void A_line_reads_back_as_it_was_written()
    {
        List<GoodsFamilyFigures> families = Families("metals", "crops", "cloth");
        string line = IndustryHeardLine.Line(7, 2, 3, Sums(), new[] { 0.9, 1.0, 1.15 }, families);
        Assert.True(IndustryHeardLine.Read(line, families, out int quadrum, out int buys, out int sells, out IndustryTownSums sums, out double[]? prices));
        Assert.Equal((7, 2, 3), (quadrum, buys, sells));
        Assert.True(sums.Learnt);
        Assert.Equal(new[] { 120.5, 0.0, 40.0 }, sums.Makes);
        Assert.Equal(new[] { 60.0, 0.0, 80.0 }, sums.Needs);
        Assert.Equal(new[] { 1.0, 1.0, 0.5 }, sums.Met);
        Assert.Equal(new[] { 0.0, 0.0, -0.25 }, sums.Change);
        Assert.Equal(new[] { 0.9, 1.0, 1.15 }, prices);
    }

    [Fact]
    public void Figures_follow_their_family_when_the_families_change()
    {
        string line = IndustryHeardLine.Line(4, 0, 1, Sums(), null, Families("metals", "crops", "cloth"));
        // Cloth now comes first, metals is gone, and tools is new.
        Assert.True(IndustryHeardLine.Read(line, Families("cloth", "tools", "crops"), out _, out _, out _, out IndustryTownSums sums, out double[]? prices));
        Assert.Equal(new[] { 40.0, 0.0, 0.0 }, sums.Makes);
        Assert.Equal(new[] { 80.0, 0.0, 0.0 }, sums.Needs);
        Assert.Equal(new[] { 0.5, 1.0, 1.0 }, sums.Met);
        Assert.Null(prices);
    }

    [Fact]
    public void A_family_neither_made_nor_needed_is_left_out_unless_priced()
    {
        List<GoodsFamilyFigures> families = Families("metals", "crops", "cloth");
        Assert.DoesNotContain("crops", IndustryHeardLine.Line(1, 0, 0, Sums(), null, families));
        Assert.Contains("crops=0,0,1,0,1", IndustryHeardLine.Line(1, 0, 0, Sums(), new[] { 1.0, 1.0, 1.0 }, families));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("seven;1;1;1")]
    [InlineData("7;1;1")]
    public void A_line_that_is_not_ours_is_refused(string? line) =>
        Assert.False(IndustryHeardLine.Read(line, Families("metals"), out _, out _, out _, out _, out _));

    [Fact]
    public void A_family_with_broken_figures_reads_as_nothing()
    {
        Assert.True(IndustryHeardLine.Read("3;0;0;0|metals=12,x,1,0|crops=5,6,0.5,0", Families("metals", "crops"), out _, out _, out _, out IndustryTownSums sums, out _));
        Assert.Equal(new[] { 0.0, 5.0 }, sums.Makes);
        Assert.Equal(new[] { 1.0, 0.5 }, sums.Met);
        Assert.False(sums.Learnt);
    }
}
