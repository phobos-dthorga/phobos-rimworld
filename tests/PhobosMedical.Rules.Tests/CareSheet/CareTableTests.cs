using System.Linq;
using Phobos.Medical.Care.Rules;
using Phobos.Triage.Rules;
using Xunit;

namespace Phobos.Medical.Rules.Tests.CareSheet;

/// <summary>The care sheet's table, who decides for a person, and what somebody only staying is given (SV160 to SV165).</summary>
public class CareTableTests
{
    static readonly string[] Standings = { "Colonist", "Staying", "Slave", "Prisoner", "Guest" };
    static readonly string[] Orders = { "Operations", "NewParts", "BestPart", "Stack" };
    static readonly int[] Answers = { 4, 4, 4, 2 };

    /// <summary>A setting of its own for each cell, within what the order knows.</summary>
    static int Setting(string standing, string order)
    {
        int o = System.Array.IndexOf(Orders, order);
        return (System.Array.IndexOf(Standings, standing) * 3 + o + 1) % Answers[o];
    }

    static int[] All(CareTable table) =>
        Standings.SelectMany(s => Orders.Select((o, i) => table.CellOf(s, o, Answers[i], Setting(s, o)))).ToArray();

    static CareTable Kept()
    {
        var table = new CareTable();
        table.Keep(Standings, Orders, Setting);
        return table;
    }

    [Fact]
    public void EveryAnswerIsTheSameBeforeAndAfterTheColonyKeepsItsOwn()
    {
        var table = new CareTable();
        int[] before = All(table);
        table.Keep(Standings, Orders, Setting);
        Assert.True(table.Own);
        Assert.Equal(Standings.Length * Orders.Length, table.Cells.Count);
        Assert.Equal(before, All(table));
        Assert.Equal(Standings.SelectMany(s => Orders.Select(o => Setting(s, o))), All(table));
    }

    [Fact]
    public void AChangeTouchesOneCellAndTheSettingsNoLongerMatter()
    {
        CareTable table = Kept();
        int[] before = All(table);
        int other = (Setting("Slave", "NewParts") + 1) % 4;
        table.Set("Slave", "NewParts", other);
        int[] after = All(table);
        Assert.Equal(1, before.Zip(after).Count(pair => pair.First != pair.Second));
        Assert.Equal(other, table.CellOf("Slave", "NewParts", 4, start: 3 - other));
        // Kept once: asking again changes nothing.
        table.Keep(Standings, Orders, (_, _) => 0);
        Assert.Equal(after, All(table));
    }

    [Fact]
    public void AnOrderNewerThanTheCopyAndANumberItDoesNotKnowGoByTheSettings()
    {
        CareTable table = Kept();
        Assert.Equal(1, table.CellOf("Guest", "Prevention", 2, start: 1));
        table.Set("Guest", "Operations", 9);
        Assert.Equal(2, table.CellOf("Guest", "Operations", 4, start: 2));
        table.Set("Guest", "Operations", -3);
        Assert.Equal(2, table.CellOf("Guest", "Operations", 4, start: 2));
    }

    [Theory]
    [InlineData(3, 1, 0, 3, CareSource.Own)]
    [InlineData(0, 1, 2, 0, CareSource.Own)]
    [InlineData(CareAnswerRule.Unset, 1, 0, 1, CareSource.Group)]
    [InlineData(CareAnswerRule.Unset, 0, 2, 0, CareSource.Group)]
    [InlineData(CareAnswerRule.Unset, CareAnswerRule.Unset, 2, 2, CareSource.Standing)]
    public void ThePersonDecidesThenTheirGroupThenTheirStanding(int own, int group, int standing, int answer, CareSource from) =>
        Assert.Equal((answer, from), CareAnswerRule.Decide(own, group, standing));

    [Fact]
    public void AnUnknownNumberIsNoAnswerAndNeverTheLast()
    {
        Assert.Equal(CareAnswerRule.Unset, CareAnswerRule.Known(4, 4));
        Assert.Equal(CareAnswerRule.Unset, CareAnswerRule.Known(-1, 4));
        Assert.Equal(3, CareAnswerRule.Known(3, 4));
        Assert.Equal(0, CareAnswerRule.Known(0, 4));
    }

    [Theory]
    [InlineData(36, 12, 24)]
    [InlineData(12, 12, 0)]
    [InlineData(0, 5, 0)]
    [InlineData(4, 0, 4)]
    [InlineData(4, -2, 4)]
    public void ShortOfIsWhoWaitsLessWhatIsFree(int waits, int free, int shortOf) => Assert.Equal(shortOf, CareAnswerRule.ShortOf(waits, free));

    [Fact]
    public void ANewGroupIsServedFirstAndMovesOnePlaceAtATime()
    {
        CareTable table = Kept();
        CareGroup doctors = table.Add("Doctors"), fighters = table.Add("Fighters");
        Assert.Equal(0, table.PlaceOf(fighters));
        Assert.Equal(1, table.PlaceOf(doctors));
        Assert.False(table.Move(fighters, -1));
        Assert.True(table.Move(fighters, 1));
        Assert.Equal(0, table.PlaceOf(doctors));
        Assert.False(table.Move(fighters, 1));
    }

    [Fact]
    public void AGroupSaysNothingUntilAnAnswerIsSetAndAgainWhenItIsTakenAway()
    {
        CareGroup group = Kept().Add("Fighters");
        Assert.Equal(CareAnswerRule.Unset, CareTable.CellOf(group, "Stack", 2));
        CareTable.Set(group, "Stack", 0);
        Assert.Equal(0, CareTable.CellOf(group, "Stack", 2));
        CareTable.Set(group, "Stack", CareAnswerRule.Unset);
        Assert.Equal(CareAnswerRule.Unset, CareTable.CellOf(group, "Stack", 2));
        Assert.Empty(group.Answers);
        Assert.Equal(CareAnswerRule.Unset, CareTable.CellOf(null, "Stack", 2));
    }

    [Fact]
    public void TakingBackBringsEverythingAgainButNeverGivesANumberTwice()
    {
        CareTable table = Kept();
        CareGroup first = table.Add("Fighters");
        CareTable.Set(first, "Stack", 1);
        CareTable before = table.Copy();
        table.Groups.Remove(first);
        table.Set("Colonist", "Operations", 0);
        CareGroup second = table.Add("Doctors");
        Assert.NotEqual(first.Number, second.Number);
        table.PutBack(before);
        Assert.Equal("Fighters", Assert.Single(table.Groups).Name);
        Assert.Equal(1, CareTable.CellOf(table.Group(first.Number), "Stack", 2));
        Assert.Equal(Setting("Colonist", "Operations"), table.CellOf("Colonist", "Operations", 4, 0));
        Assert.Null(table.Group(second.Number));
        Assert.True(table.Add("Miners").Number > second.Number);
    }

    [Fact]
    public void TakingBackTheFirstChangeGivesTheColonyBackToTheSettings()
    {
        var table = new CareTable();
        CareTable before = table.Copy();
        table.Keep(Standings, Orders, Setting);
        table.Set("Colonist", "Stack", 1);
        table.PutBack(before);
        Assert.False(table.Own);
        Assert.Equal(0, table.CellOf("Colonist", "Stack", 2, start: 0));
    }

    // The owner's card of 31 Dec 2026: "Missing parts as colonists, the rest as guests".
    [Theory]
    [InlineData(PartsStep.Upgrades, PartsStep.Off, PartsStep.Missing)]
    [InlineData(PartsStep.Failing, PartsStep.Missing, PartsStep.Missing)]
    [InlineData(PartsStep.Off, PartsStep.Off, PartsStep.Off)]
    [InlineData(PartsStep.Missing, PartsStep.Failing, PartsStep.Failing)]
    [InlineData(PartsStep.Off, PartsStep.Upgrades, PartsStep.Upgrades)]
    public void SomebodyStayingHasALostPartReplacedAsAColonistAndIsCuredAsAGuest(PartsStep colonist, PartsStep guest, PartsStep staying) =>
        Assert.Equal(staying, CareStayingRule.StepFor(colonist, guest));

    [Fact]
    public void TheirGradeIsTheColonistsUntilGuestsAreGivenCures()
    {
        Assert.Equal(PartGrade.Bionic, CareStayingRule.GradeFor(PartGrade.Bionic, PartsStep.Off, PartGrade.Makeshift));
        Assert.Equal(PartGrade.Bionic, CareStayingRule.GradeFor(PartGrade.Bionic, PartsStep.Missing, PartGrade.Makeshift));
        Assert.Equal(PartGrade.Makeshift, CareStayingRule.GradeFor(PartGrade.Bionic, PartsStep.Failing, PartGrade.Makeshift));
    }
}
