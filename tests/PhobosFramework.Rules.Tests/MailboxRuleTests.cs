using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class MailboxRuleTests
{
    static MailKept Kept(long at, MailGrade grade = MailGrade.Routine, bool read = true, bool pinned = false) => new(grade, read, pinned, at);

    [Fact]
    public void EachGradeTellsAsTheOwnerChose()
    {
        // The owner, 4 Dec 2026: pop-ups for urgent mail, letters for important, and for anything else an alert and a lamp.
        Assert.Equal(MailTelling.PopUp, MailboxRule.Telling(MailGrade.Flash, null));
        Assert.Equal(MailTelling.PopUp, MailboxRule.Telling(MailGrade.Immediate, null));
        Assert.Equal(MailTelling.Letter, MailboxRule.Telling(MailGrade.Priority, null));
        Assert.Equal(MailTelling.Lamp, MailboxRule.Telling(MailGrade.Routine, null));
        // Only the most urgent may stop the clock.
        Assert.Equal(new[] { MailGrade.Flash }, System.Enum.GetValues<MailGrade>().Where(MailboxRule.MayPause));
    }

    [Fact]
    public void ThePlayersChoiceForASenderWins()
    {
        foreach (MailGrade grade in System.Enum.GetValues<MailGrade>())
            foreach (MailTelling telling in System.Enum.GetValues<MailTelling>())
                Assert.Equal(telling, MailboxRule.Telling(grade, telling));
    }

    [Fact]
    public void AQuietFolderTellsNobodyUnlessTheMessageIsLoud()
    {
        foreach (MailGrade grade in System.Enum.GetValues<MailGrade>())
        {
            // In a quiet folder it only waits there, whatever its grade and whatever the player chose for its sender.
            Assert.Equal(MailTelling.InboxOnly, MailboxRule.Telling(grade, null, quiet: true, loud: false));
            Assert.Equal(MailTelling.InboxOnly, MailboxRule.Telling(grade, MailTelling.PopUp, quiet: true, loud: false));
            // Loud, it tells as any other would.
            Assert.Equal(MailboxRule.Telling(grade, null), MailboxRule.Telling(grade, null, quiet: true, loud: true));
            Assert.Equal(MailTelling.Letter, MailboxRule.Telling(grade, MailTelling.Letter, quiet: true, loud: true));
            // A folder that is not quiet changes nothing.
            Assert.Equal(MailboxRule.Telling(grade, null), MailboxRule.Telling(grade, null, quiet: false, loud: false));
            // A sender whose mail is not kept stays not kept, in any folder and however loud.
            Assert.Equal(MailTelling.Off, MailboxRule.Telling(grade, MailTelling.Off, quiet: true, loud: true));
            Assert.Equal(MailTelling.Off, MailboxRule.Telling(grade, MailTelling.Off, quiet: true, loud: false));
        }
    }

    [Fact]
    public void ReadMailOfAQuietFolderGoesBeforeAllOtherMail()
    {
        var kept = new List<MailKept>
        {
            Kept(0), Kept(5) with { Quiet = true }, Kept(3, MailGrade.Priority) with { Quiet = true }, Kept(1, read: false) with { Quiet = true }, Kept(2, pinned: true) with { Quiet = true },
        };
        // A quiet one first, though a routine letter of the inbox is far older; and of the quiet ones the routine before the more urgent, as for all mail.
        Assert.Equal(new[] { 1 }, MailboxRule.ToLetGo(kept, 5));
        Assert.Equal(new[] { 1, 2, 0 }, MailboxRule.ToLetGo(kept, 3));
        // Unread or pinned, it stays like any other.
        Assert.Equal(new[] { 1, 2, 0 }, MailboxRule.ToLetGo(kept, 1));
    }

    [Fact]
    public void AStrangersLetterIsOnlyEverRoutine()
    {
        Assert.Equal(MailGrade.Routine, MailboxRule.GradeOf(MailGrade.Flash, known: false));
        Assert.Equal(MailGrade.Flash, MailboxRule.GradeOf(MailGrade.Flash, known: true));
    }

    [Fact]
    public void NothingGoesWhileThereIsRoom()
    {
        var kept = Enumerable.Range(0, 9).Select(i => Kept(i)).ToList();
        Assert.Empty(MailboxRule.ToLetGo(kept, 10));
        kept.Add(Kept(9));
        Assert.Equal(new[] { 0 }, MailboxRule.ToLetGo(kept, 10));
    }

    [Fact]
    public void TheOldestReadRoutineOnesGoFirstAndThenAnyRead()
    {
        var kept = new List<MailKept>
        {
            Kept(1, MailGrade.Flash), Kept(5), Kept(3), Kept(0, read: false), Kept(2, pinned: true), Kept(4, MailGrade.Priority),
        };
        Assert.Equal(new[] { 2 }, MailboxRule.ToLetGo(kept, 6));
        // A smaller limit chosen later lets several go at once: both routine ones, then the oldest of the others.
        Assert.Equal(new[] { 2, 1, 0, 5 }, MailboxRule.ToLetGo(kept, 3));
        // What is unread or pinned stays, however small the limit.
        Assert.Equal(new[] { 2, 1, 0, 5 }, MailboxRule.ToLetGo(kept, 1));
    }

    [Fact]
    public void AFullBoxTurnsAwayOnlyRoutineMail()
    {
        Assert.True(MailboxRule.Takes(MailGrade.Routine, 999, 1000));
        Assert.False(MailboxRule.Takes(MailGrade.Routine, 1000, 1000));
        Assert.True(MailboxRule.Takes(MailGrade.Priority, 1000, 1000));
        Assert.True(MailboxRule.Takes(MailGrade.Flash, 5000, 1000));
    }

    [Fact]
    public void OfManyCopiesOneStays()
    {
        static MailCopy Copy(string same, bool read = false, bool pinned = false) => new(same, read, pinned);
        Assert.Empty(MailboxRule.Copies(new[] { Copy("a"), Copy("b"), Copy("c", read: true) }));
        // The first, where none is read; the one that is read, where one is; and what is never taken for a copy stays, however many there are.
        Assert.Equal(new[] { 2, 3, 4 }, MailboxRule.Copies(new[] { Copy("a"), Copy("b", read: true), Copy("a"), Copy("b"), Copy("a"), Copy(""), Copy("") }));
        Assert.Equal(new[] { 0, 2 }, MailboxRule.Copies(new[] { Copy("a"), Copy("a", read: true), Copy("a", read: true) }));
        // A pin is a promise, even on two of the same.
        Assert.Equal(new[] { 0, 1 }, MailboxRule.Copies(new[] { Copy("a", read: true), Copy("a"), Copy("a", pinned: true), Copy("a", pinned: true) }));
    }

    [Fact]
    public void TheLimitIsOneOfItsOwnChoices() => Assert.Contains(MailboxRule.DefaultMost, MailboxRule.MostChoices);

    [Fact]
    public void AHigherGradeGoesAheadAndEqualsWaitTheirTurn()
    {
        var waiting = new List<MailGrade> { MailGrade.Flash, MailGrade.Priority, MailGrade.Routine, MailGrade.Routine };
        Assert.Equal(1, MailboxRule.PlaceOf(waiting, MailGrade.Flash));
        Assert.Equal(1, MailboxRule.PlaceOf(waiting, MailGrade.Immediate));
        Assert.Equal(2, MailboxRule.PlaceOf(waiting, MailGrade.Priority));
        Assert.Equal(4, MailboxRule.PlaceOf(waiting, MailGrade.Routine));
        Assert.Equal(0, MailboxRule.PlaceOf(new List<MailGrade>(), MailGrade.Routine));
    }

    // ---- Only the last few of two people's letters stay (Framework 0.470.0) ----

    [Fact]
    public void TheOldestGo_AndAPinnedOneNeitherGoesNorCounts()
    {
        Assert.Empty(MailboxRule.BeforeTheLast(new[] { false, false }, 2));
        Assert.Equal(new[] { 1, 0 }, MailboxRule.BeforeTheLast(new[] { false, false, false, false }, 2));
        Assert.Equal(new[] { 2 }, MailboxRule.BeforeTheLast(new[] { true, true, false, false, false }, 2));
        Assert.Empty(MailboxRule.BeforeTheLast(new[] { true, true, true }, 0));
        Assert.Empty(MailboxRule.BeforeTheLast(System.Array.Empty<bool>(), 20));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 2)]
    public void ThreeSentRecordsWeighAsOneLetter(int sent, int weight) => Assert.Equal(weight, MailboxRule.SentWeight(sent));

    [Fact]
    public void SentRecordsGoBeforeAnyLetter()
    {
        Assert.Equal(0, MailboxRule.SentToLetGo(30, 990, 1000));
        Assert.Equal(3, MailboxRule.SentToLetGo(33, 990, 1000));
        Assert.Equal(12, MailboxRule.SentToLetGo(12, 1000, 1000));
        Assert.Equal(0, MailboxRule.SentToLetGo(0, 1200, 1000));
    }
}
