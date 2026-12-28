using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class ArmsKnowledgeRuleTests
{
    [Fact]
    public void HeardInSilenceTellsTheOwnerNothing()
    {
        ArmsWord word = ArmsKnowledgeRule.Learn(ArmsWord.Bare, 100, ArmsWord.NotKnown, LoadsKnown.Unknown, told: false);
        Assert.Equal(ArmsWord.Bare, word);
        Assert.False(word.Told);
    }

    [Fact]
    public void WhatWasSeenInSilenceNeverShowsInTheToldPart()
    {
        // A satellite the colony does not know of counts her tubes; later a ping, which her crew hears, tells no count.
        ArmsWord seen = ArmsKnowledgeRule.Learn(ArmsWord.Bare, 100, 8, LoadsKnown.Unknown, told: false);
        ArmsWord pinged = ArmsKnowledgeRule.Learn(seen, 500, ArmsWord.NotKnown, LoadsKnown.Unknown, told: true);
        Assert.Equal(8, pinged.Launchers);
        Assert.Equal(500, pinged.ToldTick);
        Assert.Equal(ArmsWord.NotKnown, pinged.ToldLaunchers);
    }

    [Fact]
    public void WhatIsNotLearnedNowStands()
    {
        ArmsWord told = ArmsKnowledgeRule.Learn(ArmsWord.Bare, 100, 8, LoadsKnown.Nuclear, told: true);
        ArmsWord heard = ArmsKnowledgeRule.Learn(told, 900, ArmsWord.NotKnown, LoadsKnown.Unknown, told: false);
        Assert.Equal(told, heard);
        Assert.Equal(new ArmsWord(8, LoadsKnown.Nuclear, 100, 100, 8, LoadsKnown.Nuclear), told);
    }

    [Fact]
    public void ANewerCountAndLoadTakeTheOlderOnesPlace()
    {
        ArmsWord first = ArmsKnowledgeRule.Learn(ArmsWord.Bare, 100, 8, LoadsKnown.Plain, told: true);
        ArmsWord later = ArmsKnowledgeRule.Learn(first, 300, 6, LoadsKnown.None, told: false);
        Assert.Equal(6, later.Launchers);
        Assert.Equal(LoadsKnown.None, later.Loads);
        Assert.Equal(300, later.LoadsTick);
        Assert.Equal(8, later.ToldLaunchers);
        Assert.Equal(LoadsKnown.Plain, later.ToldLoads);
    }

    [Theory]
    [InlineData(false, false, false, false)] // Nobody knows of her: a secret boat at her berth is not found.
    [InlineData(false, false, true, false)]
    [InlineData(true, false, false, false)] // Known, at sea, no fact of where: unfound, which is the whole of deterrence.
    [InlineData(true, false, true, true)] // Known, at her berth: a berth does not move.
    [InlineData(true, true, false, true)] // A hunter holds her.
    [InlineData(false, true, false, true)]
    public void FoundIsKnowingWhere(bool knows, bool where, bool home, bool found) => Assert.Equal(found, ArmsKnowledgeRule.Found(knows, where, home));

    [Fact]
    public void AWordComesBackFromAFactAsItWent()
    {
        var word = new ArmsWord(8, LoadsKnown.Nuclear, 40, 50, 6, LoadsKnown.Plain);
        Assert.Equal(word, ArmsKnowledgeRule.Read(ArmsKnowledgeRule.Detail(word)));
        Assert.Equal(ArmsWord.Bare, ArmsKnowledgeRule.Read(ArmsKnowledgeRule.Detail(ArmsWord.Bare)));
    }

    [Fact]
    public void AFactWithFewerNumbersSaysNothingOfTheRest()
    {
        Assert.Equal(ArmsWord.Bare, ArmsKnowledgeRule.Read(new int[0]));
        Assert.Equal(new ArmsWord(8, LoadsKnown.Unknown, ArmsWord.NotKnown, ArmsWord.NotKnown, ArmsWord.NotKnown, LoadsKnown.Unknown), ArmsKnowledgeRule.Read(new[] { 8, 99 }));
    }
}
