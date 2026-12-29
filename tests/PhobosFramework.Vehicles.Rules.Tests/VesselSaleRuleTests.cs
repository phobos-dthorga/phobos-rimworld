using Phobos.Submarines.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>Buying a vessel whole: who sells, her grade in words, a treaty's count and who may take her over (slice sub-so-s1).</summary>
public class VesselSaleRuleTests
{
    const int CloseAt = 75;

    [Theory]
    [InlineData(true, 0, true)]
    [InlineData(false, 75, true)]
    [InlineData(false, 100, true)]
    [InlineData(false, 74, false)]
    [InlineData(false, -80, false)]
    public void AnAllyOrSeventyFiveGoodwillIsClose(bool ally, int goodwill, bool close) => Assert.Equal(close, VesselSaleRule.Close(ally, goodwill, CloseAt));

    [Theory]
    [InlineData(false, 74, 1)]
    [InlineData(false, 0, 75)]
    [InlineData(false, 75, 0)]
    [InlineData(true, -20, 0)]
    public void TheGoodwillLackingIsWhatIsLeftToTheLine(bool ally, int goodwill, int lacking) =>
        Assert.Equal(lacking, VesselSaleRule.GoodwillLacking(ally, goodwill, CloseAt));

    [Fact]
    public void ACloseFriendWithOneAtASeaTownIsReady() =>
        Assert.Equal(SellerStanding.Ready, VesselSaleRule.Standing(enemies: false, ally: true, 0, CloseAt, hasOneAtHome: true, canSailFromThere: true));

    [Fact]
    public void WarComesBeforeEverythingElse() =>
        Assert.Equal(SellerStanding.Enemies, VesselSaleRule.Standing(enemies: true, ally: false, -100, CloseAt, hasOneAtHome: false, canSailFromThere: false));

    [Fact]
    public void GoodwillComesBeforeTheWaitForAnotherHull() =>
        Assert.Equal(SellerStanding.NotClose, VesselSaleRule.Standing(false, false, 40, CloseAt, hasOneAtHome: false, canSailFromThere: false));

    [Fact]
    public void OneSoldLostOrTakenMeansItBuildsAnotherFirst() =>
        Assert.Equal(SellerStanding.Building, VesselSaleRule.Standing(false, true, 0, CloseAt, hasOneAtHome: false, canSailFromThere: true));

    [Fact]
    public void OneAtALakeTownCannotBeSailedAway() =>
        Assert.Equal(SellerStanding.NoWayOut, VesselSaleRule.Standing(false, false, 90, CloseAt, hasOneAtHome: true, canSailFromThere: false));

    [Theory]
    [InlineData(0, 60000, 7200000, 119)]
    [InlineData(0, 7200000, 7200000, 0)]
    [InlineData(0, 9000000, 7200000, 0)]
    [InlineData(-1, 100, 7200000, 0)]
    public void DaysUntilAnotherIsBuiltNeverGoBelowNone(long endedAt, long now, long buildTicks, double days) =>
        Assert.Equal(days, VesselSaleRule.DaysUntilRebuilt(endedAt, now, buildTicks, 60000), 6);

    [Theory]
    [InlineData(7.0, VesselGrade.MuchQuieter)]
    [InlineData(4.0, VesselGrade.MuchQuieter)]
    [InlineData(2.0, VesselGrade.Quieter)]
    [InlineData(1.5, VesselGrade.Quieter)]
    [InlineData(1.4, VesselGrade.AsMost)]
    [InlineData(0.0, VesselGrade.AsMost)]
    [InlineData(-1.4, VesselGrade.AsMost)]
    [InlineData(-1.5, VesselGrade.Louder)]
    [InlineData(-3.0, VesselGrade.Louder)]
    public void HerGradeIsNamedByHerDecibelsOfQuiet(double quiet, VesselGrade grade) => Assert.Equal(grade, VesselSaleRule.Grade(quiet));

    [Theory]
    [InlineData(0, 8, false, 8, 0)]
    [InlineData(4, 8, false, 8, 4)]
    [InlineData(4, 8, true, 8, 0)]
    [InlineData(10, 8, true, 8, 2)]
    [InlineData(0, 8, false, 0, 8)]
    public void OverATreatyIsWhatIsHeldAndHersUnlessSealed(int held, int hers, bool sealedAtTheYard, int limit, int over) =>
        Assert.Equal(over, VesselSaleRule.OverLimit(held, hers, sealedAtTheYard, limit));

    [Theory]
    [InlineData(false, true, true, true, QuayStanding.There)]
    [InlineData(false, true, false, true, QuayStanding.Ended)]
    [InlineData(false, true, false, false, QuayStanding.LeftBehind)]
    [InlineData(true, true, false, false, QuayStanding.Ended)]
    [InlineData(false, false, true, true, QuayStanding.Ended)]
    public void ABoatBoughtAtTheQuayIsLookedAfterUntilSheLeavesThatMap(bool destroyed, bool ours, bool onTownMap, bool somewhere, QuayStanding stands) =>
        Assert.Equal(stands, VesselSaleRule.AtQuay(destroyed, ours, onTownMap, somewhere));

    [Fact]
    public void OneColonistMayTakeHerOverAlone() =>
        Assert.Equal(HandoverRefusal.None, VesselSaleRule.Handover(able: 1, chosen: 1, toOperate: 1, seats: 9, inChargeLeft: 0, othersLeft: 0));

    [Fact]
    public void NobodyAbleToSailHerIsTooFew() =>
        Assert.Equal(HandoverRefusal.TooFew, VesselSaleRule.Handover(able: 0, chosen: 2, toOperate: 1, seats: 9, inChargeLeft: 3, othersLeft: 0));

    [Fact]
    public void AHullThatNeedsNobodyStillWantsOneAboard() =>
        Assert.Equal(HandoverRefusal.TooFew, VesselSaleRule.Handover(able: 0, chosen: 0, toOperate: 0, seats: 9, inChargeLeft: 3, othersLeft: 0));

    [Fact]
    public void MoreThanSheSeatsIsTooMany() =>
        Assert.Equal(HandoverRefusal.TooMany, VesselSaleRule.Handover(able: 10, chosen: 10, toOperate: 1, seats: 9, inChargeLeft: 1, othersLeft: 0));

    [Fact]
    public void AnimalsAndVehiclesAreNotLeftToThemselves() =>
        Assert.Equal(HandoverRefusal.NobodyLeftInCharge, VesselSaleRule.Handover(able: 2, chosen: 2, toOperate: 1, seats: 9, inChargeLeft: 0, othersLeft: 3));

    [Fact]
    public void WithSomebodyLeftInChargeTheRestGoOn() =>
        Assert.Equal(HandoverRefusal.None, VesselSaleRule.Handover(able: 2, chosen: 2, toOperate: 1, seats: 9, inChargeLeft: 1, othersLeft: 3));
}
