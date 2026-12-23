using System.Collections.Generic;
using Phobos.Framework.Rules;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class RoomLedgerRuleTests
{
    [Fact]
    public void AForcedCloseNamesEachThingItCouldNotKeepOnce()
    {
        // 2 was lifted and is held nowhere, 3 never left the map, 4 was both chosen and still stands there (LS6).
        Assert.Equal(new[] { 2, 4, 3 }, RoomLedgerRule.LostWithHost(new[] { 1, 2, 4 }, new HashSet<int> { 1 }, new[] { 3, 4 }));
        Assert.Empty(RoomLedgerRule.LostWithHost(new[] { 1, 2 }, new HashSet<int> { 1, 2 }, System.Array.Empty<int>()));
    }

    static LiftFacts Plain(bool broughtAlong = true) => new(IsMote: false, IsSkyfaller: false, BroughtAlong: broughtAlong, IsEthereal: false, IsBlueprintOrFrame: false, AtItsOwnCell: true);

    [Fact]
    public void AnOrdinaryThingIsLiftedAndOneNotBroughtAlongIsRefused()
    {
        Assert.Equal(LiftChoice.Lift, RoomLedgerRule.Choose(Plain()));
        Assert.Equal(LiftChoice.Refuse, RoomLedgerRule.Choose(Plain(broughtAlong: false)));
    }

    [Fact]
    public void MotesSkyfallersAndEtherealThingsGoWithTheMapButBlueprintsAndFramesAreLifted()
    {
        Assert.Equal(LiftChoice.Leave, RoomLedgerRule.Choose(Plain() with { IsMote = true }));
        Assert.Equal(LiftChoice.Leave, RoomLedgerRule.Choose(Plain() with { IsSkyfaller = true }));
        Assert.Equal(LiftChoice.Leave, RoomLedgerRule.Choose(Plain() with { IsEthereal = true }));
        Assert.Equal(LiftChoice.Lift, RoomLedgerRule.Choose(Plain() with { IsEthereal = true, IsBlueprintOrFrame = true }));
        // A mote is left even where its Def says nothing of gravships.
        Assert.Equal(LiftChoice.Leave, RoomLedgerRule.Choose(Plain(broughtAlong: false) with { IsMote = true }));
    }

    [Fact]
    public void AThingIsLiftedOnlyFromItsOwnCell()
    {
        Assert.Equal(LiftChoice.Leave, RoomLedgerRule.Choose(Plain() with { AtItsOwnCell = false }));
    }

    [Fact]
    public void ClosingWaitsForTheFirstReasonInOrderAndAbandoningForNothing()
    {
        Assert.Equal(CloseWait.None, RoomLedgerRule.Wait(new CloseFacts(0, 0, 0, 0, 0, 0)));
        Assert.Equal(CloseWait.Fire, RoomLedgerRule.Wait(new CloseFacts(1, 2, 1, 1, 1, 1)));
        Assert.Equal(CloseWait.Fight, RoomLedgerRule.Wait(new CloseFacts(0, 2, 1, 0, 0, 0)));
        Assert.Equal(CloseWait.MentalBreak, RoomLedgerRule.Wait(new CloseFacts(0, 0, 1, 1, 0, 0)));
        Assert.Equal(CloseWait.Operation, RoomLedgerRule.Wait(new CloseFacts(0, 0, 0, 1, 1, 0)));
        Assert.Equal(CloseWait.Birth, RoomLedgerRule.Wait(new CloseFacts(0, 0, 0, 0, 1, 1)));
        Assert.Equal(CloseWait.Unliftable, RoomLedgerRule.Wait(new CloseFacts(0, 0, 0, 0, 0, 3)));
        // A worsening condition holds a room open after a birth and before a thing that cannot be lifted (PE31).
        Assert.Equal(CloseWait.Worsening, RoomLedgerRule.Wait(new CloseFacts(0, 0, 0, 0, 0, 3, Worsening: 1)));
        Assert.Equal(CloseWait.Birth, RoomLedgerRule.Wait(new CloseFacts(0, 0, 0, 0, 1, 0, Worsening: 1)));
        Assert.Equal(CloseWait.None, RoomLedgerRule.Wait(new CloseFacts(5, 5, 5, 5, 5, 5), abandoning: true));
    }

    [Fact]
    public void APlanKeyIsStableAndChangesWithTheRows()
    {
        string[] plan = { "#####", "#B.B#", "##D##" };
        string key = RoomLedgerRule.PlanKey(plan);
        Assert.Equal(8, key.Length);
        Assert.Equal(key, RoomLedgerRule.PlanKey(new List<string>(plan)));
        Assert.NotEqual(key, RoomLedgerRule.PlanKey(new[] { "#####", "#B.L#", "##D##" }));
        // Rows are kept apart: two rows joined differently are another plan.
        Assert.NotEqual(RoomLedgerRule.PlanKey(new[] { "ab", "c" }), RoomLedgerRule.PlanKey(new[] { "a", "bc" }));
        Assert.Equal("", RoomLedgerRule.PlanKey(null));
        Assert.Equal("", RoomLedgerRule.PlanKey(new string[0]));
    }

    [Fact]
    public void ARoomOpensBareOnlyUnderThePlanItClosedUnder()
    {
        Assert.True(RoomLedgerRule.OpensBare("0a1b2c3d", "0a1b2c3d"));
        Assert.True(RoomLedgerRule.OpensBare("", ""));
        Assert.False(RoomLedgerRule.OpensBare("0a1b2c3d", "ffffffff"));
    }

    [Fact]
    public void NothingIsInNeitherPlaceOnlyWhenEverythingLiftedIsHeldAndNothingIsLeft()
    {
        Assert.True(RoomLedgerRule.NothingInNeither(new[] { 1, 2, 3 }, new HashSet<int> { 1, 2, 3 }, new int[0], out _, out _));
        Assert.False(RoomLedgerRule.NothingInNeither(new[] { 1, 2, 3 }, new HashSet<int> { 1, 3 }, new int[0], out List<int> missing, out _));
        Assert.Equal(new[] { 2 }, missing);
        Assert.False(RoomLedgerRule.NothingInNeither(new[] { 1 }, new HashSet<int> { 1 }, new[] { 9 }, out _, out List<int> stray));
        Assert.Equal(new[] { 9 }, stray);
    }

    [Fact]
    public void ThingsAreSetDownBuildingsFirstThenAttachmentsThenBedsAndItems()
    {
        int wall = RoomLedgerRule.SetDownOrder(false, false, false, 0);
        int lamp = RoomLedgerRule.SetDownOrder(false, true, false, 0);
        int bed = RoomLedgerRule.SetDownOrder(true, false, false, 0);
        int meal = RoomLedgerRule.SetDownOrder(false, false, true, 0);
        Assert.True(wall < lamp && lamp < bed && bed == meal);
    }

    [Fact]
    public void AVersionOneLedgerNeedsNoConversionAndOneWithNoVersionIsTakenAsTheFirst()
    {
        Assert.Empty(RoomLedgerRule.Convert(RoomLedgerRule.Version, out bool newer));
        Assert.False(newer);
        Assert.Empty(RoomLedgerRule.Convert(0, out newer));
        Assert.False(newer);
        Assert.Empty(RoomLedgerRule.Convert(RoomLedgerRule.Version + 1, out newer));
        Assert.True(newer);
    }

    [Fact]
    public void ACellsPlaceRoundTripsThroughOneNumber()
    {
        foreach ((int x, int z) in new[] { (0, 0), (22, 63), (324, 324), (4095, 7) })
            Assert.Equal((x, z), RoomLedgerRule.Unpack(RoomLedgerRule.Pack(x, z)));
    }
}
