using Phobos.Framework.Rules;
using Phobos.Industry.Rules;
using Xunit;

namespace Phobos.Industry.Rules.Tests;

/// <summary>The dredger of a pit (docs/development/world/open-cut.md, HM376 to HM378).</summary>
public class PitDredgeRuleTests
{
    static readonly PitFigures F = new() { field = "coal" };
    static readonly PitDredge Whole = new(6, 10, 1);

    static PitHands Hands(double others, PitDredge dredge, params PitCrew[] crews) => PitRule.Hands(crews, others, F, dredge);

    [Fact]
    public void Six_people_dig_six_tonnes_a_day_with_it()
    {
        PitHands hands = Hands(6, Whole);
        Assert.Equal(60, hands.All, 6);
        Assert.Equal(6000, PitRule.Dig(hands.All, 1, 40000, 1e6, F), 3);
        Assert.Equal(54, hands.Dredged, 6);
    }

    [Fact]
    public void More_than_its_crew_dig_by_hand_beside_it_and_fewer_give_less() =>
        Assert.Equal((66.0, 30.0), (Hands(12, Whole).All, Hands(3, Whole).All));

    [Fact]
    public void Without_power_or_teeth_everybody_digs_by_hand()
    {
        Assert.Equal(new PitHands(6, 0), Hands(6, new PitDredge(6, 10, 0)));
        Assert.Equal(new PitHands(6, 0), Hands(6, default));
        Assert.Equal(33, Hands(6, new PitDredge(6, 10, 0.5)).All, 6);
    }

    [Fact]
    public void Nobody_digs_with_two_machines_at_once()
    {
        // Eight people and an excavator that doubles eight: six are aboard the dredger, so the excavator has two.
        Assert.Equal(6 * 10 + 2 * 2, Hands(0, Whole, new PitCrew(8, 2)).All, 6);
        Assert.Equal(16, Hands(0, default, new PitCrew(8, 2)).All, 6);
    }

    [Fact]
    public void Deeper_coal_makes_three_times_the_field_and_what_was_dug_stays_dug()
    {
        Assert.Equal(3_000_000, PitDredgeRule.Deeper(1_000_000, 3, 0, 1_000_000), 3);
        // A field an earlier pit took 400 t of: this pit found 600 t, and has 2,600 t in all with the dredger.
        Assert.Equal(2_600_000, PitDredgeRule.Deeper(1_000_000, 3, 400_000, 600_000), 3);
        // Never less than before.
        Assert.Equal(5_000, PitDredgeRule.Deeper(1_000, 3, 0, 5_000), 3);
    }

    [Theory]
    [InlineData(720_000)]
    [InlineData(1_800_000)]
    public void A_field_lasts_from_about_six_years_to_fifteen(double field) =>
        Assert.InRange(PitDredgeRule.Deeper(field, 3, 0, field) / 6000.0 / 60.0, 5.9, 15.1);

    [Fact]
    public void Its_teeth_blunt_by_what_goes_through_them()
    {
        Assert.Equal(5400, PitDredgeRule.Through(6000, 54, 60), 6);
        Assert.Equal(0, PitDredgeRule.Through(6000, 0, 0));
        Assert.Equal(0.4, PitDredgeRule.Teeth(360_000, 600_000), 6);
        Assert.Equal(0, PitDredgeRule.Teeth(700_000, 600_000));
        Assert.Equal((1.0, 0.75, 0.5, 0.0), (ToolWearRule.WorkFactor(0.6), ToolWearRule.WorkFactor(0.4), ToolWearRule.WorkFactor(0.1), ToolWearRule.WorkFactor(0)));
    }

    [Fact]
    public void The_pits_own_station_runs_it_and_the_gas_works()
    {
        PitCurrent current = PitGasRule.Current(24000, 20000 + 4000);
        Assert.Equal((24000.0, 0.0, 0.0), (current.Own, current.FromLines, current.ForLines));
    }
}
