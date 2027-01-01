using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class MailTextRuleTests
{
    [Fact]
    public void ALetterWeighsItsWordsAndItsHeading()
    {
        Assert.Equal(MailTextRule.HeadingKilobytes, MailTextRule.Kilobytes(null, "", null), 9);
        Assert.Equal(MailTextRule.HeadingKilobytes + 1.5, MailTextRule.Kilobytes(new string('a', 1000), null, new string('b', 500)), 9);
    }

    [Fact]
    public void LettersOfAnotherScriptWeighMore() => Assert.True(MailTextRule.Kilobytes("竜穴竜穴") > MailTextRule.Kilobytes("abcd"));

    [Fact]
    public void ColourComesOffAndBoldStays() =>
        Assert.Equal("New stock is due in <b>23 days</b>.", MailTextRule.OnPaper("New stock is due in <b><color=#D09B61FF>23 days</color></b>."));

    [Fact]
    public void ColourTagsInAnyCaseComeOff() => Assert.Equal("Paid 40 silver.", MailTextRule.OnPaper("Paid <COLOR=#ffffff>40</Color> silver."));

    [Fact]
    public void WordsWithNoColourAreTheSameText()
    {
        const string words = "Our trader has most of this: <b>steel</b>.";
        Assert.Same(words, MailTextRule.OnPaper(words));
    }

    [Fact]
    public void AnUnfinishedTagIsLeftAsItIs() => Assert.Equal("a <color=#fff", MailTextRule.OnPaper("a <color=#fff"));

    [Theory]
    [InlineData("Our trader () has most of this.", "()")]
    [InlineData("Toxo  and Bluffhurst.", "two spaces")]
    [InlineData("Others near us who trade: Toxo .", "a space before a stop")]
    [InlineData("Toxo , Bluffhurst.", "a space before a stop")]
    public void AnEmptyValueIsFound(string words, string hole) => Assert.Contains(hole, MailTextRule.Holes(words));

    [Theory]
    [InlineData("Others near us who trade: Toxo (a village, 120 km south).")]
    [InlineData("First line.\n  An indented line.")]
    [InlineData("")]
    public void AWholeLetterHasNoHoles(string words) => Assert.Empty(MailTextRule.Holes(words));
}
