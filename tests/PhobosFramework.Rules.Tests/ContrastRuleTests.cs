using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Framework 0.530.0: WCAG 2.2 contrast, and colours from elsewhere made readable (docs/development/readable-colours.md).</summary>
public class ContrastRuleTests
{
    static readonly Rgb Black = new(0f, 0f, 0f), White = new(1f, 1f, 1f);

    [Fact]
    public void BlackOnWhiteIsTwentyOne()
    {
        Assert.Equal(21.0, ContrastRule.Ratio(Black, White), 6);
        Assert.Equal(1.0, ContrastRule.Ratio(White, White), 6);
        Assert.Equal(ContrastRule.Ratio(Black, White), ContrastRule.Ratio(White, Black), 9);
    }

    [Fact]
    public void LuminanceMatchesWcag()
    {
        // #777777 is WCAG's known borderline grey: 4.48:1 on white.
        float grey = 0x77 / 255f;
        Assert.Equal(4.48, ContrastRule.Ratio(new Rgb(grey, grey, grey), White), 2);
    }

    [Fact]
    public void AFadedColourReadsLess()
    {
        Rgb paper = PaperRule.Typing.Paper, ink = PaperRule.Typing.Ink;
        Assert.True(ContrastRule.RatioFaded(ink, paper, 0.5f) < ContrastRule.Ratio(ink, paper));
        Assert.Equal(1.0, ContrastRule.RatioFaded(ink, paper, 0f), 6);
    }

    [Fact]
    public void AReadableColourIsLeftAlone()
    {
        Rgb ink = new(0.1f, 0.1f, 0.1f);
        Assert.Equal(ink, ContrastRule.Readable(ink, White, ContrastRule.Words));
    }

    [Fact]
    public void AColourFromElsewhereIsMovedOnlyAsFarAsItMustBe()
    {
        // A pale yellow edge on white card: moved until it shows, and no further.
        Rgb pale = new(0.95f, 0.95f, 0.6f);
        Rgb moved = ContrastRule.Readable(pale, PaperRule.Card.Paper, ContrastRule.Lines);
        double ratio = ContrastRule.Ratio(moved, PaperRule.Card.Paper);
        Assert.InRange(ratio, ContrastRule.Lines, ContrastRule.Lines + 0.05);
    }

    [Fact]
    public void AGroundFromElsewhereIsMovedUntilItsWordsRead()
    {
        // A stamp's face in a bright yellow faction colour, under cream words: darkened until they read.
        Rgb cream = new(0.95f, 0.93f, 0.87f), yellow = new(0.58f, 0.55f, 0.09f);
        Assert.True(ContrastRule.Ratio(cream, yellow) < ContrastRule.Words);
        Assert.True(ContrastRule.Ratio(cream, ContrastRule.GroundFor(cream, yellow, ContrastRule.Words)) >= ContrastRule.Words);
    }

    [Fact]
    public void WhatNothingCanReachGivesTheBestThereIs()
    {
        Rgb middle = new(0.5f, 0.5f, 0.5f);
        Rgb best = ContrastRule.Readable(middle, middle, 21.0);
        Assert.True(best == Black || best == White);
    }
}

/// <summary>Framework 0.530.0: every paper standard can be read, at the faintest each of its inks is ever drawn (the owner, 7 Dec 2026).</summary>
public class PaperRuleTests
{
    public static TheoryData<string> Standards()
    {
        var names = new TheoryData<string>();
        foreach (PaperStandard standard in PaperRule.All) names.Add(standard.Name);
        return names;
    }

    static PaperStandard Named(string name) => System.Linq.Enumerable.Single(PaperRule.All, s => s.Name == name);

    [Theory]
    [MemberData(nameof(Standards))]
    public void ItsWordsRead(string name)
    {
        PaperStandard paper = Named(name);
        Assert.True(ContrastRule.Ratio(paper.Ink, paper.Paper) >= ContrastRule.Words, name + ": ink");
        Assert.True(ContrastRule.RatioFaded(paper.Ink, paper.Paper, PaperRule.QuietShare) >= ContrastRule.Words, name + ": quieter lines");
    }

    [Theory]
    [MemberData(nameof(Standards))]
    public void ItsSignatureAndPostmarksShow(string name)
    {
        PaperStandard paper = Named(name);
        Assert.True(ContrastRule.RatioFaded(paper.Pen, paper.Paper, PaperRule.PenShare) >= ContrastRule.Marks, name + ": pen");
        Assert.NotEmpty(paper.Marks);
        foreach (Rgb mark in paper.Marks)
            Assert.True(ContrastRule.RatioFaded(mark, paper.Paper, PaperRule.FaintestMarkShare) >= ContrastRule.Marks, name + ": postmark " + mark);
    }

    [Theory]
    [MemberData(nameof(Standards))]
    public void ItsLinesShow(string name)
    {
        PaperStandard paper = Named(name);
        Assert.True(ContrastRule.Ratio(paper.Edge, paper.Paper) >= ContrastRule.Lines, name + ": edge");
        Assert.True(ContrastRule.RatioFaded(paper.Ink, paper.Paper, PaperRule.RuleShare) >= ContrastRule.Lines, name + ": rule under the heading");
    }

    [Fact]
    public void AnEdgeFromElsewhereShows()
    {
        // A faction colour much like the card itself, and the gilt edge on parchment.
        Assert.True(ContrastRule.Ratio(PaperRule.Edged(PaperRule.Card, new Rgb(0.9f, 0.9f, 0.88f), 2).Edge, PaperRule.Card.Paper) >= ContrastRule.Lines);
        Assert.True(ContrastRule.Ratio(PaperRule.Edged(PaperRule.Parchment, new Rgb(0.86f, 0.68f, 0.20f), 3).Edge, PaperRule.Parchment.Paper) >= ContrastRule.Lines);
    }

    [Fact]
    public void EveryStockHasAStandard()
    {
        foreach (CardStock stock in System.Enum.GetValues(typeof(CardStock))) Assert.Contains(PaperRule.Of(stock), PaperRule.All);
    }
}
