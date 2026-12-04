using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class UnextendedRuleTests
{
    class Top { }
    class Switch : Top { }
    class Louver : Switch { }
    class FineLouver : Louver { }
    class Fuel : Top { }
    class Shelf<T> : Top { }
    class BookShelf : Shelf<string> { }

    static HashSet<Type> Of(params Type[] kinds) => UnextendedRule.Of(kinds, kind => kind.BaseType);

    [Fact]
    public void OnlyKindsWithNothingBuiltOnThemAreLeft()
    {
        Assert.Equal(new[] { typeof(FineLouver), typeof(Fuel) }.ToHashSet(), Of(typeof(Switch), typeof(Louver), typeof(FineLouver), typeof(Fuel)));
    }

    [Fact]
    public void AKindInBetweenThatWasNotGivenIsWalkedThrough() => Assert.Equal(new[] { typeof(FineLouver) }.ToHashSet(), Of(typeof(Switch), typeof(FineLouver)));

    [Fact]
    public void AGenericKindFilledInAndBuiltOnIsNotLeft() => Assert.Equal(new[] { typeof(BookShelf) }.ToHashSet(), Of(typeof(Shelf<string>), typeof(BookShelf)));

    [Fact]
    public void NothingGivenLeavesNothing() => Assert.Empty(Of());

    /// <summary>The promise the game's lookup rests on: for a kind that is left, "is it this kind or one built on it" and "is it exactly this kind" are one question.</summary>
    [Fact]
    public void ForAKindThatIsLeftExactlyThisAndBuiltOnThisAgree()
    {
        Type[] kinds = { typeof(Top), typeof(Switch), typeof(Louver), typeof(FineLouver), typeof(Fuel), typeof(Shelf<string>), typeof(BookShelf) };
        foreach (Type asked in Of(kinds))
        {
            foreach (Type had in kinds) Assert.Equal(asked.IsAssignableFrom(had), asked == had);
        }
    }
}
