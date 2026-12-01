using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace Phobos.Radio.Services;

/// <summary>
/// What a radio call asks of whatever carries it (Radio 0.135.0; docs/development/radio-on-the-go.md, the owner's question of 1 Dec 2026:
/// "make stations/relays some kind of genericized object so that [...] it is just inherently designed in the code"). A call declares its
/// needs once; <see cref="RadioRoutes"/> answers for a desk and for a hand-held alike, so the two can never disagree.
/// </summary>
public sealed class CallNeeds
{
    /// <summary>What the station carrying the call must have, as the reason it cannot (in the game's words), or null when it can.</summary>
    public Func<Thing, string?>? Carrier { get; init; }

    /// <summary>What the caller must be or have beyond talking and hearing, as the reason they cannot, or null.</summary>
    public Func<Pawn, string?>? Caller { get; init; }

    /// <summary>Whether the call goes beyond the map through a station (its carrier), which must be able to carry it.</summary>
    public bool Afar { get; init; }

    /// <summary>Whether the call takes a channel of its own on its carrier, as it does at a desk (a faction call, a broadcast): the net counts
    /// it, and a carrier with none free cannot carry it.</summary>
    public bool TakesChannel { get; init; }

    /// <summary>Whether it needs close attention, splitting the caller's attention from their own work while it lasts (the owner's card).</summary>
    public bool Close { get; init; }

    /// <summary>Whether the call is spoken, so the caller must be able to talk and hear; weak-signal digital and pictures are typed and
    /// watched, and need neither (as the orbit bounce and picture menus always had it).</summary>
    public bool Voice { get; init; } = true;

    /// <summary>Whether the slow-scan camera kit must be at hand (the owner's word: the kit is what lets a hand-held send pictures).</summary>
    public bool Picture { get; init; }
}

/// <summary>
/// One route for every call (Radio 0.135.0; docs/development/radio-on-the-go.md, section 1): how a colonist gets a call to what it needs now,
/// at a desk or on the go, or why not. Any station is a carrier by what it has, never by what it is: a new kind of station or relay that
/// declares its bands and modes carries calls with no new code here, and a new kind of call that declares its <see cref="CallNeeds"/> is
/// open to desks and hand-helds alike.
/// <para>On the go, the carriers are the station serving the colonist's radio on a channel, then the other working stations in the same room
/// as it (a shack's radios are wired together, as a real remote base is: the agent's rule, for the owner to revise in config/decisions.json).
/// </para>
/// <para>Cost: asked when a call starts, a menu opens, or a call on the go is looked at (every 250 ticks): one look up of the serving station
/// and a look over the map's stations (a handful), comparing rooms. Allocates only the short list it returns.</para>
/// </summary>
public static class RadioRoutes
{
    /// <summary>Why this colonist cannot make the call from this desk now, or null: the checks every desk menu made by itself before.</summary>
    public static string? AtDesk(Pawn pawn, Thing desk, CallNeeds needs)
    {
        if (!RadioFlare.Works(desk)) return "CannotUseNoPower".Translate();
        if (CallerRefusal(pawn, needs) is { } caller) return caller;
        if (needs.Carrier?.Invoke(desk) is { } carrier) return carrier;
        if (!RadioSeats.CanSit(pawn, desk)) return "PhobosRadioCall_NoSeat".Translate();
        if (needs.TakesChannel && !RadioNet.For(desk.Map).DeskHasRoom(desk)) return "PhobosRadioCall_NoChannel".Translate();
        return null;
    }

    /// <summary>
    /// The one gate for a call on the go, the player's and the automatic calls' alike (Radio 0.135.0; the owner's card of 1 Dec 2026, "one
    /// gate for hand-held calls"): why this colonist cannot make the call on the go now, or null with the station that carries it
    /// (<paramref name="carrier"/>): for a call on the map, the station serving their radio; for a call afar, the first station that can
    /// carry it, among the serving station and those in its room. Drafted (the guard net), in a lord's duty, or already on a call refuse it.
    /// A colonist in touch only through a cross-band vehicle (no station here serves them) makes a call on the map through the vehicle,
    /// with no station as its carrier, but no call afar: no station here can carry it (the agent's choice, for the owner to revise).
    /// </summary>
    public static string? OnTheGo(Pawn pawn, CallNeeds needs, out Thing? carrier)
    {
        carrier = null;
        if (!pawn.Spawned || pawn.Map is not { } map) return "PhobosRadioGo_NotInTouch".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        if (CannotTalkNow(pawn, needs.Voice) is { } now) return now;
        if (CallerRefusal(pawn, needs) is { } caller) return caller;
        if (pawn.Drafted) return "PhobosRadioGo_Drafted".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        if (pawn.GetLord() != null) return "PhobosRadioGo_InDuty".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        if (RadioUsers.OnACall(pawn)) return "PhobosRadioGo_AlreadyOnCall".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        if (needs.Picture && !HasCameraKit(pawn)) return "PhobosRadioGo_NoCameraKit".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        var net = RadioNet.For(map);
        if (net.IsBusy(pawn)) return "PhobosRadioCall_NoChannel".Translate().Resolve();
        if (!RadioAdvice.InTouch(pawn)) return "PhobosRadioGo_NotInTouch".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        if (net.ServedBy(pawn) is not { } serving)
            return needs.Afar ? "PhobosRadioGo_NoStationHere".Translate(pawn.LabelShort.Named("PAWN")).Resolve() : null;
        if (!needs.Afar)
        {
            carrier = serving;
            return null;
        }
        string? first = null;
        foreach (Thing candidate in Carriers(serving))
        {
            string? why = needs.Carrier?.Invoke(candidate);
            if (why == null && needs.TakesChannel && !net.DeskHasRoom(candidate)) why = "PhobosRadioCall_NoChannel".Translate();
            if (why == null)
            {
                carrier = candidate;
                return null;
            }
            first ??= why;
        }
        return "PhobosRadioGo_NoCarrier".Translate(serving.LabelShort.Named("STATION"), (first ?? "CannotUseNoPower".Translate().Resolve()).Named("WHY")).Resolve();
    }

    /// <summary>
    /// The station carrying a call on the map that the gate (<see cref="OnTheGo"/>) already let through: the station serving the colonist's
    /// radio, or none when they are in touch through a cross-band vehicle. For a call admitted earlier: advice going live once both ends
    /// agree, or a call saved mid-way by an older version carrying on.
    /// </summary>
    public static Thing? LocalCarrier(Pawn pawn) => pawn.Map is { } map ? RadioNet.For(map).ServedBy(pawn) : null;

    /// <summary>Whether a call on the go through <paramref name="carrier"/> still has its route: the caller in touch, the carrier working and still
    /// reached (the serving station, or one in its room), and still able to carry it.</summary>
    public static string? StillHolds(Pawn pawn, Thing? carrier, CallNeeds needs)
    {
        if (!pawn.Spawned || pawn.Map is not { } map) return "PhobosRadioGo_NotInTouch".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        if (CannotTalkNow(pawn, needs.Voice) is { } now) return now;
        if (!RadioAdvice.InTouch(pawn)) return "PhobosRadioGo_NotInTouch".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        if (!needs.Afar) return null;
        if (carrier is not { Spawned: true } || carrier.Map != map || !RadioFlare.Works(carrier)) return "CannotUseNoPower".Translate();
        if (RadioNet.For(map).ServedBy(pawn) is not { } serving || !SameShack(serving, carrier))
            return "PhobosRadioGo_NotInTouch".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        if (needs.Picture && !HasCameraKit(pawn)) return "PhobosRadioGo_NoCameraKit".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        return needs.Carrier?.Invoke(carrier);
    }

    /// <summary>The stations a radio served by <paramref name="serving"/> can pass a call into: that station first, then every other working
    /// station in its room. Stations standing outdoors pass calls only through themselves.</summary>
    public static List<Thing> Carriers(Thing serving)
    {
        var found = new List<Thing>();
        if (IsCarrier(serving)) found.Add(serving);
        if (serving.Map is not { } map || ShackOf(serving) is not { } room) return found;
        foreach (CompRadio station in RadioNet.For(map).Stations)
        {
            Thing other = station.parent;
            if (other != serving && IsCarrier(other) && ShackOf(other) == room) found.Add(other);
        }
        return found;
    }

    /// <summary>Whether two stations are wired together: the same station, or two in the same room indoors.</summary>
    public static bool SameShack(Thing serving, Thing carrier) =>
        serving == carrier || (ShackOf(serving) is { } room && ShackOf(carrier) == room);

    /// <summary>Why this colonist cannot use the radio at all now (asleep, downed, in a mental state; for a spoken call, unable to talk or
    /// hear), or null: <see cref="RadioUsers"/>' rule, with its reason.</summary>
    public static string? CannotTalkNow(Pawn pawn, bool voice = true)
    {
        if (!RadioUsers.Able(pawn, talk: false, hear: false)) return "PhobosRadioGo_CannotNow".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        if (voice && !RadioUsers.Able(pawn)) return "PhobosRadioCall_CannotTalk".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        return null;
    }

    /// <summary>Whether the slow-scan camera kit is at hand: in the colonist's pack, in their hands, or close by them, as for advice.</summary>
    public static bool HasCameraKit(Pawn pawn) =>
        CameraKit is { } kit && (pawn.carryTracker?.CarriedThing?.def == kit || RadioAdvice.HasAid(pawn, kit));

    private static ThingDef? cameraKit;
    private static ThingDef? CameraKit => cameraKit ??= DefDatabase<ThingDef>.GetNamedSilentFail("PhobosRadio_SSTVKit");

    private static string? CallerRefusal(Pawn pawn, CallNeeds needs)
    {
        if (needs.Voice && !RadioUsers.Talks(pawn)) return "PhobosRadioCall_CannotTalk".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        return needs.Caller?.Invoke(pawn);
    }

    private static bool IsCarrier(Thing thing) =>
        thing.Spawned && thing.TryGetComp<CompRadio>() is { Props.isStation: true } && RadioFlare.Works(thing);

    private static Room? ShackOf(Thing station) => station.GetRoom() is { PsychologicallyOutdoors: false } room ? room : null;
}
