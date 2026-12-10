using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Words painted onto a picture by code (Framework 0.590.0; first a boat's name and port, working boats WB58).</summary>
public class PixelLetteringRuleTests
{
    [Fact]
    public void LinesAreCapitalsWithoutAccents() => Assert.Equal("AUDEAMUS", PixelLetteringRule.Clean("Audéamus"));

    [Fact]
    public void UnknownCharactersAndExtraSpacesGo() => Assert.Equal("AMBER EYRIE", PixelLetteringRule.Clean("  Amber   Eyrie# "));

    [Fact]
    public void ALineWithNothingToLetterIsEmpty() => Assert.Equal("", PixelLetteringRule.Clean("龍穴"));

    [Fact]
    public void ALongLineIsCut() => Assert.Equal(PixelLetteringRule.MaxLetters, PixelLetteringRule.Clean(new string('A', 40)).Length);

    [Fact]
    public void EveryLetterAndDigitHasAShape()
    {
        foreach (char c in "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 '-.,&!?/") Assert.True(PixelLetteringRule.Has(c), c.ToString());
    }

    [Fact]
    public void TwoLinesAreSizedByTheWidestWithABorder()
    {
        Assert.True(PixelLetteringRule.Layout(new[] { "Audeamus", "Amber Eyrie" }, out int width, out int height, out bool[] ink, out bool[] halo));
        Assert.Equal(PixelLetteringRule.LineWidth("AMBER EYRIE") + 2, width);
        Assert.Equal(2 * 7 + PixelLetteringRule.LineGap + 2, height);
        Assert.Equal(width * height, ink.Length);
        Assert.Equal(width * height, halo.Length);
    }

    [Fact]
    public void NothingToLetterLaysOutNothing()
    {
        Assert.False(PixelLetteringRule.Layout(new string?[] { null, "  " }, out int width, out int height, out _, out _));
        Assert.Equal(0, width * height);
    }

    [Fact]
    public void TheHaloRingsTheInkAndNeverCoversIt()
    {
        PixelLetteringRule.Layout(new[] { "I" }, out int width, out int height, out bool[] ink, out bool[] halo);
        int inked = 0;
        for (int i = 0; i < ink.Length; i++)
        {
            Assert.False(ink[i] && halo[i]);
            if (ink[i]) inked++;
        }
        Assert.True(inked > 0);
        // The border is there for the halo: the corner pixels next to the I's top bar are ringed.
        Assert.True(halo[(height - 1) * width + 1]);
    }

    [Fact]
    public void TheTopLineIsAtTheTopOfThePicture()
    {
        // "I" over "." : the I's top bar is in the top letter row, the full stop only in the bottom line.
        PixelLetteringRule.Layout(new[] { "I", "." }, out int width, out int height, out bool[] ink, out _);
        bool topInk = false;
        for (int x = 0; x < width; x++) topInk |= ink[(height - 2) * width + x];
        Assert.True(topInk);
    }

    [Fact]
    public void LightInkIsRingedInDark()
    {
        Assert.True(PixelLetteringRule.DarkHalo(PixelLetteringRule.Lightness(1, 1, 1)));
        Assert.False(PixelLetteringRule.DarkHalo(PixelLetteringRule.Lightness(0.1, 0.1, 0.3)));
    }
}
