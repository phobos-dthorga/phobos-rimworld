using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

// D'thorga's nuclear strike's rules (Framework 0.757.0, moved with them from D'thorga Patches' InterRim Ballistic Missile tie-in; TB9d).

public class StrikeRuleTests
{
    [Fact]
    public void ZonesFollowTheRadii()
    {
        Assert.Equal(StrikeZone.Fireball, StrikeRule.Zone(0f, 25f, 110f));
        Assert.Equal(StrikeZone.Fireball, StrikeRule.Zone(25f, 25f, 110f));
        Assert.Equal(StrikeZone.Blast, StrikeRule.Zone(25.1f, 25f, 110f));
        Assert.Equal(StrikeZone.Thermal, StrikeRule.Zone(110.1f, 25f, 110f));
    }

    [Fact]
    public void TheFalloffIsRimatomicsCurve()
    {
        // 250 x -ln(d / 250): about 576 at 25 cells, 205 at 110, nothing at 250 and beyond.
        Assert.InRange(StrikeRule.Falloff(25f, 250f), 575f, 577f);
        Assert.InRange(StrikeRule.Falloff(110f, 250f), 204f, 206f);
        Assert.Equal(0f, StrikeRule.Falloff(250f, 250f));
        Assert.Equal(0f, StrikeRule.Falloff(400f, 250f));
        Assert.Equal(StrikeRule.Falloff(1f, 250f), StrikeRule.Falloff(0f, 250f));
    }

    [Fact]
    public void StrengthIsOneAtTheFireballAndFallsToNothing()
    {
        Assert.Equal(1f, StrikeRule.Strength(10f, 25f, 250f));
        Assert.Equal(1f, StrikeRule.Strength(25f, 25f, 250f), 3);
        Assert.InRange(StrikeRule.Strength(110f, 25f, 250f), 0.3f, 0.4f);
        Assert.Equal(0f, StrikeRule.Strength(250f, 25f, 250f));
    }

    [Fact]
    public void FiresAreFullInTheBlastAndFallToTheEdge()
    {
        Assert.Equal(0.08f, StrikeRule.FireChance(0.08f, 50f, 110f, 250f, 0.15f));
        Assert.Equal(0.08f * 0.15f, StrikeRule.FireChance(0.08f, 250f, 110f, 250f, 0.15f), 5);
        Assert.Equal(0.08f * 0.15f, StrikeRule.FireChance(0.08f, 400f, 110f, 250f, 0.15f), 5);
        float halfway = StrikeRule.FireChance(0.08f, 180f, 110f, 250f, 0.15f);
        Assert.True(halfway < 0.08f && halfway > 0.08f * 0.15f);
        Assert.Equal(0f, StrikeRule.FireChance(0f, 50f, 110f, 250f, 0.15f));
    }

    [Fact]
    public void BurnsSpreadOverSeveralHitsAndAreCapped()
    {
        Assert.Equal(0, StrikeRule.BurnHits(0f, 12f, 10));
        Assert.Equal(1, StrikeRule.BurnHits(10f, 12f, 10));
        Assert.Equal(3, StrikeRule.BurnHits(30f, 12f, 10));
        Assert.Equal(10, StrikeRule.BurnHits(500f, 12f, 10));
    }
}

public class ShelterRuleTests
{
    [Fact]
    public void AnyRockRoofSheltersUnderThinAndThickButNotUnderBuiltRoof()
    {
        Assert.True(ShelterRule.Sheltered(ShelterMode.AnyRockRoof, roofed: true, naturalRoof: true, thickRoof: false));
        Assert.True(ShelterRule.Sheltered(ShelterMode.AnyRockRoof, roofed: true, naturalRoof: true, thickRoof: true));
        Assert.False(ShelterRule.Sheltered(ShelterMode.AnyRockRoof, roofed: true, naturalRoof: false, thickRoof: false));
        Assert.False(ShelterRule.Sheltered(ShelterMode.AnyRockRoof, roofed: false, naturalRoof: false, thickRoof: false));
    }

    [Fact]
    public void ThickRockOnlyIsTheMissileModsOwnRule()
    {
        Assert.False(ShelterRule.Sheltered(ShelterMode.ThickRockOnly, true, true, false));
        Assert.True(ShelterRule.Sheltered(ShelterMode.ThickRockOnly, true, true, true));
        Assert.False(ShelterRule.Sheltered(ShelterMode.Nothing, true, true, true));
    }

    [Fact]
    public void AWarheadThatPenetratesThickRoofIgnoresEveryShelter()
    {
        Assert.Equal(ShelterMode.Nothing, ShelterRule.Effective(ShelterMode.AnyRockRoof, true));
        Assert.Equal(ShelterMode.AnyRockRoof, ShelterRule.Effective(ShelterMode.AnyRockRoof, false));
    }
}

public class HitRuleTests
{
    static ThingHit Hit(bool pawn = false, bool building = true, bool harms = true, bool hp = true, bool destroyable = true,
        int hitPoints = 300, float amount = 10000f, bool rubble = false, bool fragments = false) =>
        HitRule.Choose(pawn, building, harms, hp, destroyable, hitPoints, amount, rubble, fragments);

    [Fact]
    public void WhatTheDamageWouldDestroyVanishes()
    {
        Assert.Equal(ThingHit.Vanish, Hit());
        Assert.Equal(ThingHit.Vanish, Hit(building: false));
    }

    [Fact]
    public void PawnsAndWhatCannotBeDestroyedTakeTheDamage()
    {
        Assert.Equal(ThingHit.Damage, Hit(pawn: true));
        Assert.Equal(ThingHit.Damage, Hit(harms: false));
        Assert.Equal(ThingHit.Damage, Hit(hp: false));
        Assert.Equal(ThingHit.Damage, Hit(destroyable: false));
        Assert.Equal(ThingHit.Damage, Hit(hitPoints: 3000, amount: 2000f));
    }

    [Fact]
    public void RubbleAndLiveFragmentsChangeOnlyBuildings()
    {
        Assert.Equal(ThingHit.KillFinalize, Hit(rubble: true));
        Assert.Equal(ThingHit.Vanish, Hit(building: false, rubble: true));
        Assert.Equal(ThingHit.Damage, Hit(fragments: true));
        Assert.Equal(ThingHit.Damage, Hit(rubble: true, fragments: true));
        Assert.Equal(ThingHit.Vanish, Hit(building: false, fragments: true));
    }
}

public class StrikeShelterRuleTests
{
    [Fact]
    public void FlashBlindnessIsWorseAndLongerAtNight()
    {
        Assert.True(StrikeShelterRule.FlashChanceFactor(0f) > StrikeShelterRule.FlashChanceFactor(1f));
        Assert.True(StrikeShelterRule.FlashSeverity(0f) > 10 * StrikeShelterRule.FlashSeverity(1f));
    }
}
