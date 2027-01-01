using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class PersonTableRuleTests
{
    const int Ana = 10, Ben = 20, Shell = 30, Shell2 = 40;

    [Fact]
    public void WhileNobodyHasMovedEveryBodyIsItsOwn()
    {
        var table = new PersonTable();
        Assert.True(table.Empty);
        Assert.Equal(Ana, table.Of(Ana));
        Assert.Equal(Ana, table.BodyOf(Ana));
        Assert.False(table.LeftBehind(Ana));
        Assert.Equal("Human10", table.TextOf(Ana, "Human10"));
    }

    [Fact]
    public void AMovedPersonKeepsTheirNumberAndTheirFirstText()
    {
        var table = new PersonTable();
        // The shell's own number was a person's as far as the table knows, so that number is told it has no body.
        Assert.Equal(Shell, table.Move(Ana, Shell, "Human10", "Body" + Shell));
        Assert.Equal(Ana, table.Of(Shell));
        Assert.Equal(Shell, table.BodyOf(Ana));
        Assert.True(table.LeftBehind(Ana));
        Assert.False(table.LeftBehind(Shell));
        table.Move(Ana, Shell2, "Human30", "Body" + Shell2);
        Assert.Equal(Ana, table.Of(Shell2));
        Assert.Equal("Human10", table.TextOf(Ana, "Human40"));
        Assert.True(table.LeftBehind(Shell));
    }

    [Fact]
    public void AnOldShellStillSaysWhoLeftIt()
    {
        var table = new PersonTable();
        table.Move(Ana, Shell, "Human10", "Body" + Shell);
        table.Move(Ana, Shell2, "Human10", "Body" + Shell2);
        Assert.Equal(Ana, table.Of(Ana));
        Assert.Equal(Ana, table.Of(Shell));
    }

    [Fact]
    public void WhoeverLivedThereIsDisplacedAndCanLiveAgain()
    {
        var table = new PersonTable();
        Assert.Equal(Ben, table.Move(Ana, Ben, "Human10", "Body" + Ben));
        Assert.Equal(PersonTable.Nobody, table.BodyOf(Ben));
        Assert.Equal(Ana, table.Of(Ben));
        Assert.Equal("Body20", table.TextOf(Ben, "?"));
        // Ben's mind is put in Ana's old body: she left it, so nobody is displaced.
        Assert.Equal(PersonTable.Nobody, table.Move(Ben, Ana, "Human20", "Body" + Ana));
        Assert.Equal(Ben, table.Of(Ana));
        Assert.Equal(Ana, table.Of(Ben));
        Assert.False(table.LeftBehind(Ana));
        Assert.False(table.LeftBehind(Ben));
    }

    [Fact]
    public void HomeAgainLeavesNoEntryForTheirOwnBody()
    {
        var table = new PersonTable();
        table.Move(Ana, Shell, "Human10", "Body" + Shell);
        Assert.Equal(PersonTable.Nobody, table.Move(Ana, Ana, "Human10", "Body" + Ana));
        Assert.Equal(Ana, table.BodyOf(Ana));
        Assert.DoesNotContain(Ana, table.Settled.Keys);
        Assert.False(table.LeftBehind(Ana));
        Assert.True(table.LeftBehind(Shell));
    }

    [Fact]
    public void MovingToWhereTheyAreIsNothing()
    {
        var table = new PersonTable();
        Assert.Equal(PersonTable.Nobody, table.Move(Ana, Ana, "Human10", "Body" + Ana));
        Assert.True(table.Empty);
        table.Move(Ana, Shell, "Human10", "Body" + Shell);
        int before = table.Settled.Count + table.Bodies.Count;
        Assert.Equal(PersonTable.Nobody, table.Move(Ana, Shell, "Human10", "Body" + Shell));
        Assert.Equal(before, table.Settled.Count + table.Bodies.Count);
    }

    [Fact]
    public void BorrowingLiesOverTheTopAndTakesNobodysPlace()
    {
        var table = new PersonTable();
        Assert.True(table.Borrow(Ana, Ben, "Human10"));
        Assert.Equal(Ana, table.Of(Ben));
        Assert.Equal(Ben, table.SettledOf(Ben));
        Assert.Equal(Ben, table.BodyOf(Ben));
        Assert.False(table.LeftBehind(Ben));
        Assert.Equal(Ana, table.BodyOf(Ana));
        Assert.False(table.Borrow(Ana, Ben, "Human10"));
        Assert.True(table.GiveBack(Ben));
        Assert.Equal(Ben, table.Of(Ben));
        Assert.True(table.Empty);
    }

    [Fact]
    public void SomebodyWhoNeverMovedHasTheirOwnTextInAFarBody()
    {
        var table = new PersonTable();
        table.Borrow(Ana, Ben, "Human10");
        Assert.Equal("Human10", table.TextOf(table.Of(Ben), "Human20"));
        Assert.Equal("Human20", table.TextOf(table.SettledOf(Ben), "Human20"));
        table.GiveBack(Ben);
        Assert.Equal("Human20", table.TextOf(table.Of(Ben), "Human20"));
        Assert.Equal("Human10", table.TextOf(table.Of(Ana), "Human10"));
    }

    [Fact]
    public void EndingABorrowNeverLosesWhereTheBorrowerLives()
    {
        var table = new PersonTable();
        table.Move(Ana, Shell, "Human10", "Body" + Shell);
        table.Borrow(Ana, Shell2, "Human10");
        Assert.False(table.Borrow(Ana, Shell, "Human10"));
        table.GiveBack(Shell);
        table.GiveBack(Shell2);
        Assert.Equal(Ana, table.Of(Shell));
        Assert.Equal(Shell2, table.Of(Shell2));
    }

    [Fact]
    public void MendDropsWhatSaysNothingAndWhatContradicts()
    {
        var table = new PersonTable();
        table.Settled[Ana] = Ana;
        table.Settled[Shell] = Ben;
        table.Bodies[Ben] = Shell;
        table.Bodies[Ana] = Shell;
        Assert.Equal(2, table.Mend());
        Assert.Equal(PersonTable.Nobody, table.BodyOf(Ana));
        Assert.Equal(Shell, table.BodyOf(Ben));
        Assert.Equal(0, table.Mend());
    }

    [Fact]
    public void NoTwoPeopleEverHaveOneBody()
    {
        var table = new PersonTable();
        var dice = new System.Random(1);
        int[] all = { Ana, Ben, Shell, Shell2 };
        for (int i = 0; i < 2000; i++)
        {
            table.Move(all[dice.Next(4)], all[dice.Next(4)], "x", "y");
            int[] bodies = all.Select(table.BodyOf).Where(static body => body != PersonTable.Nobody).ToArray();
            Assert.Equal(bodies.Length, bodies.Distinct().Count());
            foreach (int person in all)
                if (table.BodyOf(person) != PersonTable.Nobody) Assert.Equal(person, table.SettledOf(table.BodyOf(person)));
        }
    }

    [Fact]
    public void WhoeverLeavesABodyThatLivesOnHasNoneAndCanBePutInAnother()
    {
        var table = new PersonTable();
        Assert.True(table.Leave(Ana, "Human10"));
        Assert.True(table.LeftBehind(Ana));
        Assert.Equal(PersonTable.Nobody, table.BodyOf(Ana));
        // Nobody is there any more, so nobody leaves it again, and nobody is displaced by the next to live in it.
        Assert.False(table.Leave(Ana, "Human10"));
        Assert.Equal(PersonTable.Nobody, table.Move(Ben, Ana, "Human20", "Human10"));
        table.Move(Ana, Shell, "?", "Body" + Shell);
        Assert.Equal(Ana, table.Of(Shell));
        Assert.Equal("Human10", table.TextOf(Ana, "?"));
        Assert.Equal(Ben, table.Of(Ana));
    }

    [Fact]
    public void WhoeverLeavesABodyNotTheirFirstIsTheOneWithout()
    {
        var table = new PersonTable();
        table.Move(Ana, Shell, "Human10", "Body" + Shell);
        Assert.True(table.Leave(Shell, "Body" + Shell));
        Assert.Equal(PersonTable.Nobody, table.BodyOf(Ana));
        Assert.Equal("Human10", table.TextOf(Ana, "?"));
        Assert.Equal(0, table.Mend());
    }

    [Theory]
    [InlineData(true, true, PersonState.Living)]
    [InlineData(true, false, PersonState.Living)]
    [InlineData(false, true, PersonState.Kept)]
    [InlineData(false, false, PersonState.Gone)]
    public void ThreeStates(bool living, bool held, PersonState expected) => Assert.Equal(expected, PersonTable.State(living, held));
}
