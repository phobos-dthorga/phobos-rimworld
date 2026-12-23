using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The marks that tell one kind from another (LC76 in docs/development/launch-control.md). The kinds we ship are held to it by
/// tests/test_kind_marks.py, which reads their Defs.</summary>
public class KindMarkRuleTests
{
    static List<KindMarkFace> Settle(params KindMarkWish[] wishes) => KindMarkRule.Settle(wishes);

    [Theory]
    [InlineData("M", "W")]
    [InlineData("N", "Z")]
    [InlineData("O", "Q")]
    [InlineData("I", "L")]
    [InlineData("P", "B")]
    [InlineData("m", "W")]
    [InlineData("K", "k")]
    public void LettersThatMirrorOrLookAlikeAreConfusable(string one, string other)
    {
        Assert.True(KindMarkRule.Confusable(one, other));
        Assert.True(KindMarkRule.Confusable(other, one));
    }

    [Theory]
    [InlineData("C", "L")]
    [InlineData("M", "T")]
    [InlineData("", "")]
    [InlineData("", "A")]
    public void OtherLettersAreNot(string one, string other) => Assert.False(KindMarkRule.Confusable(one, other));

    [Fact]
    public void WhatAKindAsksForIsKept()
    {
        var faces = Settle(new KindMarkWish("mail satellite", KindShape.Square, true, "t"), new KindMarkWish("other", KindShape.Hexagon, false, "S"));
        Assert.Equal(new KindMarkFace(KindShape.Square, true, "T"), faces[0]);
        Assert.Equal(new KindMarkFace(KindShape.Hexagon, false, "S"), faces[1]);
    }

    [Fact]
    public void AKindThatAsksForNothingTakesWhatIsFree()
    {
        // The later kind asked for the round shape and the M, so the first may take neither.
        var faces = Settle(new KindMarkWish("weather mirror"), new KindMarkWish("mail", KindShape.Round, false, "M"));
        Assert.Equal(KindShape.Square, faces[0].Shape);
        Assert.Equal("E", faces[0].Letter);
        Assert.Equal(new KindMarkFace(KindShape.Round, false, "M"), faces[1]);
    }

    [Fact]
    public void TwoThatAskForOneMarkAreToldApartByShape()
    {
        var faces = Settle(new KindMarkWish("one", KindShape.Round, false, "C"), new KindMarkWish("two", KindShape.Round, false, "C"));
        Assert.Equal(new KindMarkFace(KindShape.Round, false, "C"), faces[0]);
        Assert.Equal("C", faces[1].Letter);
        Assert.NotEqual((faces[0].Shape, faces[0].Bar), (faces[1].Shape, faces[1].Bar));
    }

    [Fact]
    public void TenKindsWithNoWishesHaveTenOutlinesAndNoTwoLettersAlike()
    {
        var faces = KindMarkRule.Settle(Enumerable.Range(0, 10).Select(static i => new KindMarkWish("satellite " + i)).ToList());
        Assert.Equal(10, faces.Select(static face => (face.Shape, face.Bar)).Distinct().Count());
        for (int i = 0; i < faces.Count; i++)
            for (int j = 0; j < i; j++) Assert.False(KindMarkRule.Confusable(faces[i].Letter, faces[j].Letter), faces[i] + " and " + faces[j]);
    }

    [Fact]
    public void WithNoLetterLeftAKindHasAShapeAlone()
    {
        var faces = KindMarkRule.Settle(Enumerable.Range(0, 40).Select(static i => new KindMarkWish("kind")).ToList());
        Assert.Equal(40, faces.Count);
        Assert.Equal("", faces[39].Letter);
    }

    [Fact]
    public void ANameInAnotherScriptGivesALetterOfItsOwn() => Assert.Equal("С", Settle(new KindMarkWish("спутник"))[0].Letter);

    [Fact]
    public void EachShapeIsFullAtItsMiddleAndEmptyAtItsCorners()
    {
        foreach (KindShape shape in Enum.GetValues<KindShape>())
            foreach (bool bar in new[] { false, true })
            {
                Assert.True(KindMarkRule.Outside(shape, bar, 0.5, KindMarkRule.LetterMiddle(shape, bar)) < -0.1, shape + " " + bar);
                Assert.True(KindMarkRule.Outside(shape, bar, 0.0, 0.0) > 0.0, shape + " " + bar);
            }
    }

    [Fact]
    public void TheBarStandsApartUnderItsShape()
    {
        foreach (KindShape shape in Enum.GetValues<KindShape>())
        {
            Assert.True(KindMarkRule.Outside(shape, true, 0.5, 0.92) < 0.0, shape.ToString());
            Assert.True(KindMarkRule.Outside(shape, false, 0.1, 0.99) > 0.0, shape.ToString());
        }
    }
}
