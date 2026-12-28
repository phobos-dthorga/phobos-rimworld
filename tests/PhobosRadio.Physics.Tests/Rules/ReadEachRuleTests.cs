using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>Reading many things of which one may be broken: it costs only itself, and it is told of.</summary>
public class ReadEachRuleTests
{
    static (List<(string Each, int Read)> Read, List<(string Each, Exception Fault)> Unreadable) Lengths(params string?[] words)
    {
        var unreadable = new List<(string, Exception)>();
        List<(string Each, int Read)> read = ReadEachRule.Of(words, static word => word!.Length, (word, fault) => unreadable.Add((word ?? "none", fault)))
            .Select(static each => (each.Each!, each.Read)).ToList();
        return (read, unreadable);
    }

    [Fact]
    public void EachIsReadInTheOrderGiven()
    {
        var (read, unreadable) = Lengths("steel", "corn");
        Assert.Equal(new[] { ("steel", 5), ("corn", 4) }, read);
        Assert.Empty(unreadable);
    }

    [Fact]
    public void OneThatThrowsIsLeftOutAndTheNextIsStillRead()
    {
        var (read, unreadable) = Lengths("steel", null, "corn");
        Assert.Equal(new[] { ("steel", 5), ("corn", 4) }, read);
        (string each, Exception fault) = Assert.Single(unreadable);
        Assert.Equal("none", each);
        Assert.IsType<NullReferenceException>(fault);
    }

    [Fact]
    public void EveryOneThatThrowsIsToldOf()
    {
        var (read, unreadable) = Lengths(null, null);
        Assert.Empty(read);
        Assert.Equal(2, unreadable.Count);
    }

    [Fact]
    public void AListThatCannotBeWalkedStillThrows()
    {
        static IEnumerable<string> Broken()
        {
            yield return "steel";
            throw new InvalidOperationException();
        }

        Assert.Throws<InvalidOperationException>(() => ReadEachRule.Of(Broken(), static word => word.Length, static (_, _) => { }));
    }
}
