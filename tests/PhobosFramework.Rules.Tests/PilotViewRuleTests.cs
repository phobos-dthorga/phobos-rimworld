using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

/// <summary>The pilot's view of slice f35-s5.4 (JS16 in docs/development/vehicle-f35b-signature-sensors.md).</summary>
public class PilotViewRuleTests
{
    static PilotViewState Whole => new() { needed = true, fitted = true, works = true, heatWarning = true, camera = true, pilot = true };

    [Fact]
    public void With_everything_working_she_sees_all_round_and_attacks_by_night()
    {
        Assert.Equal(PilotViewWhy.None, PilotViewRule.AllRound(Whole));
        Assert.Equal(PilotViewWhy.None, PilotViewRule.NightRun(Whole, dark: true));
    }

    [Fact]
    public void Without_a_display_neither()
    {
        PilotViewState bare = Whole;
        (bare.fitted, bare.works) = (false, false);
        Assert.Equal(PilotViewWhy.NoDisplay, PilotViewRule.AllRound(bare));
        Assert.Equal(PilotViewWhy.NoDisplay, PilotViewRule.NightRun(bare, dark: true));
        Assert.Equal(PilotViewWhy.None, PilotViewRule.NightRun(bare, dark: false));
    }

    [Fact]
    public void A_display_that_is_out_says_so_and_not_that_none_is_fitted()
    {
        PilotViewState dead = Whole;
        dead.works = false;
        Assert.Equal(PilotViewWhy.DisplayOut, PilotViewRule.AllRound(dead));
        Assert.Equal(PilotViewWhy.DisplayOut, PilotViewRule.NightRun(dead, dark: true));
    }

    [Fact]
    public void An_aircraft_not_made_for_a_display_attacks_by_night_as_it_always_did() =>
        Assert.Equal(PilotViewWhy.None, PilotViewRule.NightRun(new PilotViewState { pilot = true }, dark: true));

    [Fact]
    public void The_camera_is_picture_enough_for_a_run_but_does_not_look_all_round()
    {
        PilotViewState camera = Whole;
        camera.heatWarning = false;
        Assert.Equal(PilotViewWhy.NoPicture, PilotViewRule.AllRound(camera));
        Assert.Equal(PilotViewWhy.None, PilotViewRule.NightRun(camera, dark: true));
        camera.camera = false;
        Assert.Equal(PilotViewWhy.NoPicture, PilotViewRule.NightRun(camera, dark: true));
    }

    [Fact]
    public void Nobody_looking_uncovers_nothing()
    {
        PilotViewState empty = Whole;
        empty.pilot = false;
        Assert.Equal(PilotViewWhy.Nobody, PilotViewRule.AllRound(empty));
    }

    [Theory]
    [InlineData(1.0, 45.0)]
    [InlineData(1.4, 45.0)]
    [InlineData(0.5, 22.5)]
    [InlineData(0.0, 11.25)]
    public void Fog_shortens_the_view_and_never_ends_it(double air, double cells) => Assert.Equal(cells, PilotViewRule.ReachCells(45, air), 6);
}
