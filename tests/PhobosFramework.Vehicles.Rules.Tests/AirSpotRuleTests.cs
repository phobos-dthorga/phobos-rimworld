using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace PhobosFramework.Vehicles.Rules.Tests;

/// <summary>An aircraft that marks a target for the guns (docs/development/potemkinvillager-updates-2026-12-29.md, "PV5 as a behaviour").</summary>
public class AirSpotRuleTests
{
    static SpotReady Ready() => new()
    {
        airborne = true, nightSight = true, aboard = true, free = true, guns = true, link = SpotLink.InTouch,
    };

    static SpotPlace Near() => new() { cells = 60, glow = 1 };

    [Fact]
    public void An_aircraft_with_a_sight_a_free_hand_and_a_link_may_mark() => Assert.Equal(SpotWhy.None, AirSpotRule.Ready(Ready()));

    [Fact]
    public void Each_thing_she_lacks_is_said_by_itself()
    {
        SpotReady state = Ready();
        state.airborne = false;
        Assert.Equal(SpotWhy.OnTheGround, AirSpotRule.Ready(state));
        state = Ready();
        state.nightSight = false;
        Assert.Equal(SpotWhy.SightOut, AirSpotRule.Ready(state));
        state = Ready();
        state.aboard = state.free = false;
        Assert.Equal(SpotWhy.NobodyAboard, AirSpotRule.Ready(state));
        state = Ready();
        state.free = false;
        Assert.Equal(SpotWhy.HandsFull, AirSpotRule.Ready(state));
        state = Ready();
        state.guns = false;
        Assert.Equal(SpotWhy.NoGuns, AirSpotRule.Ready(state));
    }

    [Theory]
    [InlineData(SpotLink.NoRadio, SpotWhy.NoRadio)]
    [InlineData(SpotLink.Jammed, SpotWhy.Jammed)]
    [InlineData(SpotLink.OutOfTouch, SpotWhy.OutOfTouch)]
    [InlineData(SpotLink.Faint, SpotWhy.None)]
    [InlineData(SpotLink.InTouch, SpotWhy.None)]
    public void No_mark_without_a_link_to_the_guns(SpotLink link, SpotWhy why)
    {
        SpotReady state = Ready();
        state.link = link;
        Assert.Equal(why, AirSpotRule.Ready(state));
    }

    [Fact]
    public void The_guns_are_asked_after_her_own_so_the_radio_is_worked_out_only_for_one_that_could_mark()
    {
        SpotReady state = Ready();
        (state.guns, state.link, state.free) = (false, SpotLink.NoRadio, false);
        Assert.Equal(SpotWhy.HandsFull, AirSpotRule.Ready(state));
    }

    [Fact]
    public void The_sharpest_sight_that_sees_the_place_is_used()
    {
        SpotReady state = Ready();
        state.weaponSight = state.camera = true;
        SpotPlace place = Near();
        place.cameraReach = 80;
        Assert.Equal(SpotSight.Camera, AirSpotRule.Sees(state, place).Sight);
        place.cameraElsewhere = true;
        Assert.Equal(SpotSight.NightSight, AirSpotRule.Sees(state, place).Sight);
        state.nightSight = false;
        Assert.Equal(SpotSight.WeaponSight, AirSpotRule.Sees(state, place).Sight);
    }

    [Fact]
    public void In_the_dark_a_weapon_sight_sees_nothing_and_a_night_sight_sees_as_by_day()
    {
        SpotReady state = Ready();
        SpotPlace place = Near();
        place.glow = 0.1;
        Assert.Equal((SpotSight.NightSight, SpotWhy.None), AirSpotRule.Sees(state, place));
        (state.nightSight, state.weaponSight) = (false, true);
        Assert.Equal((SpotSight.None, SpotWhy.Dark), AirSpotRule.Sees(state, place));
        place.glow = AirSpotRule.LeastGlow;
        Assert.Equal((SpotSight.WeaponSight, SpotWhy.None), AirSpotRule.Sees(state, place));
    }

    [Fact]
    public void A_roof_smoke_and_thick_weather_hide_a_place_from_every_sight()
    {
        SpotReady state = Ready();
        state.camera = state.weaponSight = true;
        SpotPlace place = Near();
        place.cameraReach = 200;
        place.roof = true;
        Assert.Equal((SpotSight.None, SpotWhy.UnderRoof), AirSpotRule.Sees(state, place));
        (place.roof, place.smoke) = (false, true);
        Assert.Equal((SpotSight.None, SpotWhy.Smoke), AirSpotRule.Sees(state, place));
        (place.smoke, place.weather) = (false, true);
        Assert.Equal((SpotSight.None, SpotWhy.Weather), AirSpotRule.Sees(state, place));
    }

    [Fact]
    public void Too_far_is_said_only_where_flying_closer_is_what_it_takes()
    {
        SpotReady state = Ready();
        SpotPlace place = Near();
        place.cells = AirSpotRule.SightCells + 1;
        Assert.Equal((SpotSight.None, SpotWhy.TooFar), AirSpotRule.Sees(state, place));
        // A camera that reaches it, but is kept on another place, is only to be turned back.
        (state.camera, place.cameraReach, place.cameraElsewhere) = (true, 150, true);
        Assert.Equal((SpotSight.None, SpotWhy.CameraElsewhere), AirSpotRule.Sees(state, place));
        place.cameraElsewhere = false;
        Assert.Equal((SpotSight.Camera, SpotWhy.None), AirSpotRule.Sees(state, place));
    }

    [Theory]
    // A passenger or an observer is free; a lone pilot is not, a co-pilot beyond what flying needs is; a gunner is until the gun has a target.
    [InlineData(2, false, 0, false, 2)]
    [InlineData(1, true, 1, false, 0)]
    [InlineData(2, true, 1, false, 1)]
    [InlineData(2, true, 2, false, 0)]
    [InlineData(1, true, 2, false, 0)]
    [InlineData(1, false, 0, true, 0)]
    [InlineData(2, true, 1, true, 0)]
    public void Who_is_free_for_the_sight(int able, bool flies, int needed, bool firing, int free) => Assert.Equal(free, AirSpotRule.Free(able, flies, needed, firing));

    [Fact]
    public void A_mark_stands_once_the_sight_is_laid_and_is_laid_anew_before_it_goes_out()
    {
        Assert.False(AirSpotRule.Due(AirSpotRule.LaySeconds - 0.1, false, 0));
        Assert.True(AirSpotRule.Due(AirSpotRule.LaySeconds, false, 0));
        Assert.False(AirSpotRule.Due(60, true, AirSpotRule.RenewSeconds - 1));
        Assert.True(AirSpotRule.Due(60, true, AirSpotRule.RenewSeconds));
        // Combat Extended's mark lasts 30 seconds; a look is made once a second.
        Assert.True(AirSpotRule.RenewSeconds + 1 < 30);
    }

    [Fact]
    public void A_mounted_sight_is_sharper_than_binoculars_and_a_camera_sharpest()
    {
        const double binoculars = 1.6;
        Assert.True(AirSpotRule.Sharpness(SpotSight.WeaponSight) > binoculars);
        Assert.True(AirSpotRule.Sharpness(SpotSight.Camera) > AirSpotRule.Sharpness(SpotSight.NightSight));
        Assert.Equal(0, AirSpotRule.Sharpness(SpotSight.None));
        Assert.True(AirSpotRule.SeesHeat(SpotSight.Camera) && AirSpotRule.SeesHeat(SpotSight.NightSight) && !AirSpotRule.SeesHeat(SpotSight.WeaponSight));
    }
}
