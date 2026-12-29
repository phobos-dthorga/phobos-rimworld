using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>What counts as news from a recon picture, and when it is told (Radio 0.591.0; docs/development/signals-intelligence.md, SI56 to SI58).</summary>
public class ReconNewsRuleTests
{
    const double Machine = ReconRule.ByMachine;

    static readonly ReconThing Town = new(ReconSeenKind.Town, "Ashford", "Blue Union");
    static readonly ReconThing Camp = new(ReconSeenKind.Camp, "bandit camp", "Red Hand");
    static readonly ReconThing Traders = new(ReconSeenKind.Convoy, "traders", "Blue Union", Mover: 7);

    /// <summary>A place as each sense knows it, read as the game does: what was known before, what is known after, and the change between.</summary>
    sealed class Place
    {
        public readonly Dictionary<ReconSense, List<ReconThing>> Known = new();

        public List<ReconThing> All => ReconNewsRule.Union(Known.Values);

        public ReconChange Read(ReconSense sense, double sharp, ReconThing[] found, ReconThing[]? held = null, ReconSense[]? newer = null, double needs = Machine)
        {
            List<ReconThing> before = All;
            if (!Known.ContainsKey(sense)) Known[sense] = new List<ReconThing>();
            ReconNewsRule.Read(Known.Select(one => new ReconKnowing(one.Key, one.Value, newer?.Contains(one.Key) == true)).ToList(), sense, found, held ?? found,
                sense == ReconSense.Signals ? new List<(ReconSense, double)>() : new List<(ReconSense, double)> { (sense, sharp) }, needs);
            return ReconNewsRule.Between(before, All);
        }
    }

    [Fact]
    public void A_first_look_is_all_new_and_the_same_again_is_no_news()
    {
        var place = new Place();
        Assert.Equal(new[] { Town, Camp }, place.Read(ReconSense.Light, 1, new[] { Town, Camp }).Added);
        Assert.False(place.Read(ReconSense.Light, 1, new[] { Town, Camp }).Any);
    }

    [Fact]
    public void A_picture_too_coarse_to_show_a_thing_never_calls_it_gone_nor_the_next_one_new()
    {
        var place = new Place();
        place.Read(ReconSense.Light, 1, new[] { Town, Camp });
        // A quick look shows the town and not the camp, which is there all the same or not: it cannot tell.
        Assert.False(place.Read(ReconSense.Light, ReconRule.QuickShare, new[] { Town }, held: new[] { Town, Camp }).Any);
        Assert.False(place.Read(ReconSense.Light, ReconRule.QuickShare, new[] { Town }, held: new[] { Town }).Any);
        // The whole picture after it finds the camp again: nothing new.
        Assert.False(place.Read(ReconSense.Light, 1, new[] { Town, Camp }).Any);
    }

    [Fact]
    public void A_picture_that_would_have_shown_a_thing_and_does_not_says_it_is_gone_once()
    {
        var place = new Place();
        place.Read(ReconSense.Light, 1, new[] { Town, Camp });
        place.Read(ReconSense.Heat, 1, new[] { Town, Camp });
        ReconChange change = place.Read(ReconSense.Light, 1, new[] { Town });
        Assert.Equal(new[] { Camp }, change.Gone);
        Assert.Empty(change.Added);
        // Every sense knows it is gone, so the next heat picture has nothing to add.
        Assert.False(place.Read(ReconSense.Heat, 1, new[] { Town }).Any);
    }

    [Fact]
    public void What_one_sense_has_found_is_no_news_from_another()
    {
        var place = new Place();
        place.Read(ReconSense.Light, 1, new[] { Town, Camp });
        Assert.False(place.Read(ReconSense.Heat, 1, new[] { Town, Camp }).Any);
        // Radar hardly shows a camp of tents: it says nothing of it either way.
        Assert.False(place.Read(ReconSense.Radar, 0.5, new[] { Town }).Any);
        Assert.False(place.Read(ReconSense.Signals, 0, new[] { Town }).Any);
    }

    [Fact]
    public void An_older_picture_never_calls_gone_what_a_newer_one_knows()
    {
        var place = new Place();
        place.Read(ReconSense.Heat, 1, new[] { Town, Camp });
        Assert.False(place.Read(ReconSense.Light, 1, new[] { Town }, newer: new[] { ReconSense.Heat }).Any);
        Assert.Equal(new[] { Camp }, place.Read(ReconSense.Light, 1, new[] { Town }).Gone);
    }

    [Fact]
    public void A_station_no_longer_heard_is_gone_only_where_no_picture_ever_showed_it()
    {
        var place = new Place();
        place.Read(ReconSense.Signals, 0, new[] { Town, Camp });
        place.Read(ReconSense.Light, 1, new[] { Town, Camp });
        // Known by its picture: it has only fallen silent.
        Assert.False(place.Read(ReconSense.Signals, 0, new[] { Town }).Any);
        var heard = new Place();
        heard.Read(ReconSense.Signals, 0, new[] { Town, Camp });
        Assert.Equal(new[] { Camp }, heard.Read(ReconSense.Signals, 0, new[] { Town }).Gone);
    }

    [Fact]
    public void Pictures_read_together_show_what_neither_would_alone()
    {
        var pictures = new[] { (ReconSense.Light, 0.2), (ReconSense.Heat, 0.2) };
        Assert.False(ReconNewsRule.WouldShow(Camp, pictures.Take(1), Machine));
        Assert.True(ReconNewsRule.WouldShow(Camp, pictures, Machine));
        // A signals log alone shows nothing at all.
        Assert.False(ReconNewsRule.WouldShow(Town, new List<(ReconSense, double)>(), Machine));
    }

    [Fact]
    public void A_thing_on_the_move_is_told_by_its_number_whatever_it_is_called()
    {
        Assert.True(Traders.Same(Traders with { Name = "traders (3)" }));
        Assert.False(Traders.Same(Traders with { Mover = 8 }));
        // Without a number, as in an older save, by its name.
        Assert.True(Traders.Same(Traders with { Mover = 0 }));
    }

    [Fact]
    public void A_siege_or_hard_times_are_news_when_they_come_and_when_they_end()
    {
        var place = new Place();
        ReconThing besieged = Town with { Siege = ReconState.Yes }, free = Town with { Siege = ReconState.No };
        place.Read(ReconSense.Light, 0.25, new[] { Town });
        // First shown to be at peace: no news.
        Assert.False(place.Read(ReconSense.Light, 1, new[] { free }).Any);
        Assert.Single(place.Read(ReconSense.Light, 1, new[] { besieged }).States);
        // Too coarse to say: what was known stays known, and every sense knows it.
        Assert.False(place.Read(ReconSense.Light, 0.25, new[] { Town }).Any);
        Assert.False(place.Read(ReconSense.Heat, 1, new[] { besieged }).Any);
        Assert.Single(place.Read(ReconSense.Heat, 1, new[] { free }).States);
        Assert.False(place.Read(ReconSense.Light, 1, new[] { free }).Any);
        Assert.True(ReconNewsRule.Turned(ReconState.Unknown, ReconState.Yes));
        Assert.False(ReconNewsRule.Turned(ReconState.Yes, ReconState.Unknown));
    }

    [Fact]
    public void What_came_and_went_between_two_reports_is_not_told()
    {
        var place = new Place();
        place.Read(ReconSense.Light, 1, new[] { Town });
        List<ReconThing> told = place.All;
        place.Read(ReconSense.Light, 1, new[] { Town, Camp });
        Assert.True(ReconNewsRule.Between(told, place.All).Any);
        place.Read(ReconSense.Light, 1, new[] { Town });
        Assert.False(ReconNewsRule.Between(told, place.All).Any);
    }

    [Fact]
    public void News_waits_for_the_last_picture_and_never_longer_than_six_hours()
    {
        Assert.True(ReconNewsRule.Due(0, reading: false));
        Assert.False(ReconNewsRule.Due(5.9, reading: true));
        Assert.True(ReconNewsRule.Due(ReconNewsRule.HeldHours, reading: true));
    }
}
