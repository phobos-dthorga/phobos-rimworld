using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class ListViewRuleTests
{
    sealed record Town(string Name, string Faction, int Goodwill, bool Ally, bool CodeBook);

    static readonly Town[] Towns =
    {
        new("Saltmarsh", "League", 40, true, true),
        new("Aldgate", "League", 40, true, false),
        new("Brindle", "Rovers", 10, false, true),
        new("Corrie", "Rovers", -5, false, false),
        new("Dunmore", "Crown", 75, true, false),
    };

    static readonly ListOrder<Town>[] Orders =
    {
        new("name", "Name", (a, b) => string.CompareOrdinal(a.Name, b.Name)),
        new("goodwill", "Goodwill", (a, b) => a.Goodwill.CompareTo(b.Goodwill), reversedFirst: true),
    };

    static List<ListFilter<Town>> Filters(Counter? counted = null) => new()
    {
        new("standing", "Standing", "ally", "Ally", town => { if (counted != null) counted.Calls++; return town.Ally; }),
        new("standing", "Standing", "neutral", "Neutral", town => !town.Ally),
        new("faction", "Faction", "League", "League", town => town.Faction == "League"),
        new("faction", "Faction", "Rovers", "Rovers", town => town.Faction == "Rovers"),
        new("book", "Code book", "has", "Has yours", town => town.CodeBook),
    };

    sealed class Counter { public int Calls; }

    static ListView<Town> View(ListChoice? choice = null, Counter? counted = null)
    {
        var view = new ListView<Town>(choice ?? new ListChoice(), Orders, (town, looked) => ListViewRule.Matches(looked, town.Name, town.Faction),
            (a, b) => string.CompareOrdinal(a.Name, b.Name));
        view.SetFilters(Filters(counted));
        return view;
    }

    static string Names(ListView<Town> view) => string.Join(" ", view.Shown.Select(town => town.Name));

    [Fact]
    public void ASearchWantsEveryWordSomewhere()
    {
        Assert.True(ListViewRule.Matches("", "Saltmarsh"));
        Assert.True(ListViewRule.Matches("salt roof", "Saltmarsh", null, "The Roof leaks."));
        Assert.True(ListViewRule.Matches("roof salt", "Saltmarsh", null, "The Roof leaks."));
        Assert.False(ListViewRule.Matches("salt goat", "Saltmarsh", "The roof leaks."));
    }

    [Fact]
    public void AListStartsInItsFirstOrderWithEverythingShown()
    {
        ListView<Town> view = View();
        Assert.True(view.Refresh(Towns, 1));
        Assert.Equal("Aldgate Brindle Corrie Dunmore Saltmarsh", Names(view));
        Assert.Equal(0, view.Hidden);
    }

    [Fact]
    public void AnOrderRunsBothWays()
    {
        var choice = new ListChoice();
        ListView<Town> view = View(choice);
        choice.SetOrder("name", turned: true);
        view.Refresh(Towns, 1);
        Assert.Equal("Saltmarsh Dunmore Corrie Brindle Aldgate", Names(view));
        // One that starts the other way round shows the most first, and the least when turned.
        choice.SetOrder("goodwill", turned: false);
        view.Refresh(Towns, 1);
        Assert.Equal("Dunmore Aldgate Saltmarsh Brindle Corrie", Names(view));
        choice.SetOrder("goodwill", turned: true);
        view.Refresh(Towns, 1);
        Assert.Equal("Corrie Brindle Aldgate Saltmarsh Dunmore", Names(view));
    }

    [Fact]
    public void EqualRowsKeepTheirFixedOrderWhicheverWayTheListRuns()
    {
        // Aldgate and Saltmarsh have the same goodwill: by name both times, so turning the list round never swaps them.
        var choice = new ListChoice();
        ListView<Town> view = View(choice);
        choice.SetOrder("goodwill", turned: false);
        view.Refresh(Towns, 1);
        Assert.True(Names(view).IndexOf("Aldgate", StringComparison.Ordinal) < Names(view).IndexOf("Saltmarsh", StringComparison.Ordinal));
        choice.SetOrder("goodwill", turned: true);
        view.Refresh(Towns, 1);
        Assert.True(Names(view).IndexOf("Aldgate", StringComparison.Ordinal) < Names(view).IndexOf("Saltmarsh", StringComparison.Ordinal));
    }

    [Fact]
    public void WithNoFixedOrderEqualRowsStayAsTheyWereGiven()
    {
        var view = new ListView<Town>(new ListChoice(), new[] { new ListOrder<Town>("ally", "Ally", (a, b) => b.Ally.CompareTo(a.Ally)) });
        view.Refresh(Towns, 1);
        Assert.Equal("Saltmarsh Aldgate Dunmore Brindle Corrie", Names(view));
    }

    [Fact]
    public void TheOrderRowsAreGivenInCanBeTurnedRound()
    {
        var choice = new ListChoice();
        var view = new ListView<Town>(choice, new[] { ListOrder<Town>.Given("listed", "As listed"), Orders[0] });
        view.Refresh(Towns, 1);
        Assert.Equal("Saltmarsh Aldgate Brindle Corrie Dunmore", Names(view));
        choice.SetOrder("listed", turned: true);
        view.Refresh(Towns, 1);
        Assert.Equal("Dunmore Corrie Brindle Aldgate Saltmarsh", Names(view));
    }

    [Fact]
    public void TheTwoSidesOfAQuestionShowOneSideOrAll()
    {
        var filters = new List<ListFilter<Town>>();
        ListViewRule.AddPair(filters, "book", "Code book", "Has yours", "Has none", town => town.CodeBook);
        var choice = new ListChoice();
        var view = new ListView<Town>(choice, Orders);
        view.SetFilters(filters);
        choice.Tick("book/yes", true);
        view.Refresh(Towns, 1);
        Assert.Equal("Brindle Saltmarsh", Names(view));
        choice.Tick("book/no", true);
        view.Refresh(Towns, 1);
        Assert.Equal(5, view.Shown.Count);
        choice.Tick("book/yes", false);
        view.Refresh(Towns, 1);
        Assert.Equal("Aldgate Corrie Dunmore", Names(view));
    }

    [Fact]
    public void TicksInOneGroupWiden()
    {
        var choice = new ListChoice();
        ListView<Town> view = View(choice);
        choice.Tick("faction/League", true);
        view.Refresh(Towns, 1);
        Assert.Equal("Aldgate Saltmarsh", Names(view));
        Assert.Equal(3, view.Hidden);
        choice.Tick("faction/Rovers", true);
        view.Refresh(Towns, 1);
        Assert.Equal("Aldgate Brindle Corrie Saltmarsh", Names(view));
        Assert.Equal(1, view.Hidden);
    }

    [Fact]
    public void GroupsNarrow()
    {
        var choice = new ListChoice();
        ListView<Town> view = View(choice);
        choice.Tick("standing/ally", true);
        choice.Tick("book/has", true);
        view.Refresh(Towns, 1);
        Assert.Equal("Saltmarsh", Names(view));
        // Allies or neutral, and holding the code book.
        choice.Tick("standing/neutral", true);
        view.Refresh(Towns, 1);
        Assert.Equal("Brindle Saltmarsh", Names(view));
    }

    [Fact]
    public void ATickForSomethingNoLongerOnOfferHidesNothing()
    {
        // A faction that is gone: its tick is still in the save, and no filter answers for it.
        var choice = new ListChoice();
        choice.Load("name", false, new[] { "faction/Gone" });
        ListView<Town> view = View(choice);
        view.Refresh(Towns, 1);
        Assert.Equal(5, view.Shown.Count);
        Assert.Equal(0, view.Hidden);
        Assert.Equal(1, choice.Prune("faction", Filters().Where(filter => filter.Group == "faction").Select(filter => filter.Id).ToList()));
        Assert.False(choice.Any);
    }

    [Fact]
    public void PruningOneGroupLeavesTheOthersAlone()
    {
        var choice = new ListChoice();
        choice.Tick("faction/Gone", true);
        choice.Tick("book/has", true);
        choice.Prune("faction", new List<string>());
        Assert.True(choice.IsTicked("book/has"));
        Assert.False(choice.IsTicked("faction/Gone"));
    }

    [Fact]
    public void TheSearchNarrowsWithoutCountingAsHidden()
    {
        ListView<Town> view = View();
        view.Refresh(Towns, 1, "rovers");
        Assert.Equal("Brindle Corrie", Names(view));
        Assert.Equal(0, view.Hidden);
    }

    [Fact]
    public void ARowAskedForIsShownWhateverIsTicked()
    {
        // A letter opened from an alert: there, with the filters left as the player set them.
        var choice = new ListChoice();
        ListView<Town> view = View(choice);
        choice.Tick("faction/League", true);
        view.Refresh(Towns, 1, "", town => town.Name == "Corrie");
        Assert.Equal("Aldgate Corrie Saltmarsh", Names(view));
        Assert.Equal(2, view.Hidden);
        Assert.True(choice.IsTicked("faction/League"));
        // A search still narrows it: the search box is there to see, and to empty.
        view.Refresh(Towns, 1, "salt", town => town.Name == "Corrie");
        Assert.Equal("Saltmarsh", Names(view));
    }

    [Fact]
    public void AnEmptyListIsNoTrouble()
    {
        ListView<Town> view = View();
        Assert.True(view.Refresh(Array.Empty<Town>(), 1));
        Assert.Empty(view.Shown);
    }

    [Fact]
    public void AnOrderThatIsGoneFallsBackToTheFirst()
    {
        var choice = new ListChoice();
        choice.Load("distance", true, null);
        ListView<Town> view = View(choice);
        Assert.Equal("name", view.Order.Key);
        view.Refresh(Towns, 1);
        Assert.Equal("Saltmarsh", view.Shown[0].Name);
    }

    // ---- Cost: counted, never timed ----

    [Fact]
    public void NothingIsWorkedOutAgainWhileNothingChanged()
    {
        var counted = new Counter();
        var choice = new ListChoice();
        ListView<Town> view = View(choice, counted);
        choice.Tick("standing/ally", true);
        Assert.True(view.Refresh(Towns, 7, "a"));
        int calls = counted.Calls;
        for (int frame = 0; frame < 600; frame++) Assert.False(view.Refresh(Towns, 7, "a"));
        Assert.Equal(1, view.TimesWorked);
        Assert.Equal(calls, counted.Calls);
    }

    [Fact]
    public void EachKindOfChangeWorksItOutOnce()
    {
        var choice = new ListChoice();
        ListView<Town> view = View(choice);
        view.Refresh(Towns, 1);
        Assert.True(view.Refresh(Towns, 2));            // the rows
        Assert.True(view.Refresh(Towns, 2, "salt"));    // the search
        choice.SetOrder("goodwill", false);
        Assert.True(view.Refresh(Towns, 2, "salt"));    // the order
        choice.Tick("book/has", true);
        Assert.True(view.Refresh(Towns, 2, "salt"));    // a tick
        view.SetFilters(Filters());
        Assert.True(view.Refresh(Towns, 2, "salt"));    // the filters on offer
        view.Stale();
        Assert.True(view.Refresh(Towns, 2, "salt"));    // on request
        Assert.False(view.Refresh(Towns, 2, "salt"));
        Assert.Equal(7, view.TimesWorked);
    }

    [Fact]
    public void AChoiceThatChangesNothingIsNoChange()
    {
        var choice = new ListChoice();
        int before = choice.Version;
        choice.SetOrder("", false);
        choice.Tick("book/has", false);
        choice.Clear();
        Assert.Equal(before, choice.Version);
        Assert.True(choice.Untouched);
    }

    [Fact]
    public void WithNothingTickedNoFilterIsAsked()
    {
        var counted = new Counter();
        ListView<Town> view = View(counted: counted);
        view.Refresh(Towns, 1);
        Assert.Equal(0, counted.Calls);
    }

    [Fact]
    public void ManyFiltersWithOneTickAskEachRowOneQuestion()
    {
        // Two hundred senders to tick, one ticked: each row is asked about that one only.
        int asked = 0;
        var filters = new List<ListFilter<Town>>();
        for (int i = 0; i < 200; i++)
        {
            string name = i == 137 ? "Rovers" : "Faction" + i;
            filters.Add(new ListFilter<Town>("faction", "Faction", name, name, town => { asked++; return town.Faction == name; }));
        }
        var choice = new ListChoice();
        var view = new ListView<Town>(choice, Orders);
        view.SetFilters(filters);
        choice.Tick("faction/Rovers", true);
        view.Refresh(Towns, 1);
        Assert.Equal(2, view.Shown.Count);
        Assert.Equal(Towns.Length, asked);
    }

    // ---- Many rows at once ----

    static readonly int[] Shown = { 10, 11, 12, 13, 14, 15 };

    [Fact]
    public void ShiftTicksEveryRowBetweenTwo()
    {
        var ticks = new ListTicks<int>();
        ticks.Set(11, true);
        ticks.Through(Shown, 14);
        Assert.Equal(new[] { 11, 12, 13, 14 }, ticks.All.OrderBy(id => id));
        // Upwards as well.
        ticks.Clear();
        ticks.Set(14, true);
        ticks.Through(Shown, 12);
        Assert.Equal(new[] { 12, 13, 14 }, ticks.All.OrderBy(id => id));
    }

    [Fact]
    public void ShiftWithNothingBeforeTicksOnlyThatRow()
    {
        var ticks = new ListTicks<int>();
        ticks.Through(Shown, 13);
        Assert.Equal(new[] { 13 }, ticks.All);
        ticks.Through(Shown, 99);
        Assert.Equal(1, ticks.Count);
    }

    [Fact]
    public void OneBoxTicksAllShownOrNone()
    {
        var ticks = new ListTicks<int>();
        Assert.False(ticks.AllOf(Shown));
        ticks.SetAll(Shown, true);
        Assert.True(ticks.AllOf(Shown));
        Assert.Equal(6, ticks.Count);
        ticks.SetAll(Shown, false);
        Assert.Equal(0, ticks.Count);
        Assert.False(ticks.AllOf(Array.Empty<int>()));
    }

    [Fact]
    public void ATickOnARowOutOfSightGoes()
    {
        // So nothing unseen is ever thrown out.
        var ticks = new ListTicks<int>();
        ticks.SetAll(Shown, true);
        Assert.Equal(4, ticks.KeepOnly(new[] { 10, 15 }));
        Assert.Equal(new[] { 10, 15 }, ticks.All.OrderBy(id => id));
        // And a run no longer starts from a row that went.
        ticks.Clear();
        ticks.Set(12, true);
        ticks.KeepOnly(new[] { 10, 11 });
        ticks.Through(Shown, 14);
        Assert.Equal(new[] { 14 }, ticks.All);
    }
}
