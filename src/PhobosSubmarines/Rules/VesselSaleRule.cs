using System;

namespace Phobos.Submarines.Rules;

/// <summary>Why a faction that keeps a vessel will or will not sell one now; the first that holds, the worst first.</summary>
public enum SellerStanding
{
    /// <summary>It sells.</summary>
    Ready,
    /// <summary>At war with the buyer.</summary>
    Enemies,
    /// <summary>Neither an ally nor at the goodwill that counts as close.</summary>
    NotClose,
    /// <summary>Its own vessel is sold, lost or taken, and it builds another first.</summary>
    Building,
    /// <summary>Its vessel lies at no town, or at one whose water leads to no sea.</summary>
    NoWayOut,
}

/// <summary>How a hull's quiet compares with most of her class, for the words a buyer is told before signing.</summary>
public enum VesselGrade
{
    Louder,
    AsMost,
    Quieter,
    MuchQuieter,
}

/// <summary>Why the people chosen cannot take a bought vessel over, or <see cref="None"/>.</summary>
public enum HandoverRefusal
{
    None,
    /// <summary>Fewer are chosen than it takes to sail her.</summary>
    TooFew,
    /// <summary>More are chosen than she has places for.</summary>
    TooMany,
    /// <summary>Animals, prisoners or vehicles would be left with nobody in charge of them.</summary>
    NobodyLeftInCharge,
}

/// <summary>Where a boat handed over at the quay of an open town stands now.</summary>
public enum QuayStanding
{
    /// <summary>Still on that town's map, the buyer's.</summary>
    There,
    /// <summary>She sailed, was destroyed or is somebody else's: the sale has nothing more to do with her.</summary>
    Ended,
    /// <summary>The map closed with her still at the quay: she waits at the town, as any boat bought from afar.</summary>
    LeftBehind,
}

/// <summary>
/// Buying a vessel whole from a faction that keeps one (D'thorga Submarines 0.42.0; docs/development/strategic-submarine-order.md, slice sub-so-s1): who
/// sells, what her maker's grade is called, what a treaty that limits launchers makes of her, and who may take her over. Game-free: goodwill, counts and
/// decibels as numbers. Never saved. Every threshold is authored [A].
/// </summary>
public static class VesselSaleRule
{
    /// <summary>Decibels of quiet from which a hull is called quieter than most, and much quieter; below the first with its sign turned, louder [A].</summary>
    public const double QuieterFrom = 1.5, MuchQuieterFrom = 4;

    /// <summary>Whether a faction is close enough to sell (SO1): an ally, or at the goodwill that counts as close without an alliance.</summary>
    public static bool Close(bool ally, int goodwill, int closeGoodwill) => ally || goodwill >= closeGoodwill;

    /// <summary>The goodwill a faction still lacks to be close; 0 once it is.</summary>
    public static int GoodwillLacking(bool ally, int goodwill, int closeGoodwill) => Close(ally, goodwill, closeGoodwill) ? 0 : closeGoodwill - goodwill;

    /// <summary>
    /// How a faction that keeps, or kept, a vessel of the kind stands as a seller (SO1, SO23). What the buyer cannot mend comes before what they can: a
    /// war before goodwill, and goodwill before the wait for another hull, so the row says the first thing to put right.
    /// </summary>
    public static SellerStanding Standing(bool enemies, bool ally, int goodwill, int closeGoodwill, bool hasOneAtHome, bool canSailFromThere)
    {
        if (enemies) return SellerStanding.Enemies;
        if (!Close(ally, goodwill, closeGoodwill)) return SellerStanding.NotClose;
        if (!hasOneAtHome) return SellerStanding.Building;
        return canSailFromThere ? SellerStanding.Ready : SellerStanding.NoWayOut;
    }

    /// <summary>The days until a faction that builds another has one again, never below 0.</summary>
    public static double DaysUntilRebuilt(long endedAt, long now, long buildTicks, int ticksPerDay) =>
        endedAt < 0 || ticksPerDay <= 0 ? 0 : Math.Max(0, endedAt + Math.Max(0, buildTicks) - now) / (double)ticksPerDay;

    /// <summary>What her maker's grade is called (SO2): by her yard's decibels of quiet against her class, positive quieter.</summary>
    public static VesselGrade Grade(double quietDecibels) =>
        quietDecibels >= MuchQuieterFrom ? VesselGrade.MuchQuieter
        : quietDecibels >= QuieterFrom ? VesselGrade.Quieter
        : quietDecibels <= -QuieterFrom ? VesselGrade.Louder
        : VesselGrade.AsMost;

    /// <summary>
    /// How many launchers over a treaty's number the buyer would hold with her (SO22): what they hold that counts, and hers unless her maker seals them.
    /// 0 where the number is kept. The sale is never refused for it.
    /// </summary>
    public static int OverLimit(int held, int hers, bool sealedAtTheYard, int limit) =>
        Math.Max(0, Math.Max(0, held) + (sealedAtTheYard ? 0 : Math.Max(0, hers)) - Math.Max(0, limit));

    /// <summary>
    /// How a boat handed over at the quay of an open town stands (the owner's card so-sold-on-a-map): the sale looks after her until she leaves that map, so
    /// that a map closed with nobody aboard her never costs the buyer what was paid.
    /// </summary>
    /// <param name="destroyed">She is no more.</param>
    /// <param name="ours">She is still the buyer's.</param>
    /// <param name="onTownMap">She stands on the map of the town she was bought at.</param>
    /// <param name="somewhere">Something else holds her: another map, a convoy, a flight.</param>
    public static QuayStanding AtQuay(bool destroyed, bool ours, bool onTownMap, bool somewhere) =>
        destroyed || !ours ? QuayStanding.Ended : onTownMap ? QuayStanding.There : somewhere ? QuayStanding.Ended : QuayStanding.LeftBehind;

    /// <summary>
    /// Whether the people chosen may take her over (SO15): enough of them able to sail her, and no more than she seats; and what stays is not left to itself.
    /// </summary>
    /// <param name="able">People chosen who can sail her.</param>
    /// <param name="chosen">Everybody chosen to go aboard.</param>
    /// <param name="toOperate">How many it takes to sail her.</param>
    /// <param name="seats">Every place aboard.</param>
    /// <param name="inChargeLeft">People who stay and can lead a caravan.</param>
    /// <param name="othersLeft">Whatever else stays: animals, prisoners, people who cannot lead, vehicles. Whoever drives a vehicle that stays is never chosen,
    /// so no vehicle is left without its driver.</param>
    public static HandoverRefusal Handover(int able, int chosen, int toOperate, int seats, int inChargeLeft, int othersLeft)
    {
        if (able < Math.Max(1, toOperate)) return HandoverRefusal.TooFew;
        if (chosen > seats) return HandoverRefusal.TooMany;
        return inChargeLeft <= 0 && othersLeft > 0 ? HandoverRefusal.NobodyLeftInCharge : HandoverRefusal.None;
    }
}
