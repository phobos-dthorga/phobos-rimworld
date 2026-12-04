using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Frenemies (Radio 0.226.0; docs/development/radio-care-mail.md, CL40).</summary>
public class FrenemyRuleTests
{
    static readonly Regard Both = new(25, 25), Nothing = new(0, 0), Friend = new(45, 0), Foe = new(0, 45);

    [Fact]
    public void ItTakesMuchGoodAndMuchBad_FromBothOfThem()
    {
        Assert.True(FrenemyRule.Fits(Both, Both, 30f, 40f));
        foreach (Regard other in new[] { Nothing, Friend, Foe, new Regard(9, 20), new Regard(20, 9) })
        {
            Assert.False(FrenemyRule.Fits(Both, other, 30f, 40f));
            Assert.False(FrenemyRule.Fits(other, Both, 30f, 40f));
        }
        Assert.True(FrenemyRule.Mixed(new Regard(10, 10)));
    }

    [Fact]
    public void WhoeverThinksFarWorseThanWellIsNoTease() => Assert.False(FrenemyRule.Mixed(new Regard(20, 50)));

    [Fact]
    public void TheYoungAreOnlyTeasedByTheYoung()
    {
        Assert.False(FrenemyRule.Fits(Both, Both, 12f, 40f));
        Assert.False(FrenemyRule.Fits(Both, Both, 40f, 12f));
        Assert.True(FrenemyRule.Fits(Both, Both, 12f, 14f));
    }

    static FrenemyNote[] Many(FrenemyNote? before, Regard regard, int social) =>
        Enumerable.Range(0, 100).SelectMany(i => Enumerable.Range(0, 100).Select(j => FrenemyRule.Note(before, regard, social, i / 100.0, j / 100.0))).ToArray();

    [Fact]
    public void WhoeverWasSavedNeverSaysThankYou_AndNobodyComplainsForNothing()
    {
        Assert.All(Many(FrenemyNote.Grumble, Both, 5), static note => Assert.Equal(FrenemyNote.Thanks, note));
        Assert.DoesNotContain(FrenemyNote.Grumble, Many(FrenemyNote.Barb, Both, 5));
        Assert.DoesNotContain(FrenemyNote.Thanks, Many(null, Both, 5));
    }

    [Fact]
    public void AQuickTongueMakesBothLaughMoreOften()
    {
        int dull = Many(null, Both, 0).Count(static note => note == FrenemyNote.Good), quick = Many(null, Both, 20).Count(static note => note == FrenemyNote.Good);
        Assert.True(quick > 3 * dull);
        Assert.Contains(FrenemyNote.Barb, Many(null, Both, 20));
    }

    [Fact]
    public void TheMoreGoodTheyThink_TheMoreOftenTheyAreKind()
    {
        int little = Many(null, new Regard(10, 35), 5).Count(static note => note == FrenemyNote.Kind), much = Many(null, new Regard(35, 10), 5).Count(static note => note == FrenemyNote.Kind);
        Assert.True(much > 2 * little);
        Assert.True(little > 0);
    }

    [Fact]
    public void NothingBecomesOfThemBeforeSixNotes() => Assert.Equal(FrenemyEnd.GoesOn, FrenemyRule.After(5, Friend, Friend));

    [Fact]
    public void BothMustHaveComeToIt()
    {
        Assert.Equal(FrenemyEnd.Friends, FrenemyRule.After(6, Friend, new Regard(12, 5)));
        Assert.Equal(FrenemyEnd.Friends, FrenemyRule.After(6, new Regard(60, 20), Friend));
        Assert.Equal(FrenemyEnd.Enemies, FrenemyRule.After(6, Foe, Foe));
        Assert.Equal(FrenemyEnd.GoesOn, FrenemyRule.After(60, Both, Both));
        Assert.Equal(FrenemyEnd.GoesOn, FrenemyRule.After(60, Friend, Foe));
        Assert.Equal(FrenemyEnd.GoesOn, FrenemyRule.After(60, Nothing, Nothing));
    }
}
