using Phobos.Framework.Work;
using System;
using System.Collections.Generic;
using System.Linq;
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

    /// <summary>Whether a station at home may carry the call for a colonist on a map of their own, whom only a vehicle's dual-band radio passes on
    /// (Radio 0.141.0; the owner's answer of 3 Dec 2026, "The home station carries calls afar too"): the vehicle's link home brings the
    /// colonist's voice to the station, which needs nothing else from them.</summary>
    public bool ThroughHome { get; init; }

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
/// as it (a shack's radios are wired together, as a real remote base is), and with the cross-band link fitted to it every other working
/// station on its map (Radio 0.141.0; the owner's answer of 3 Dec 2026, "Same room, or anywhere with a fitting"). Where no station on the map
/// serves the colonist but a vehicle's dual-band radio reaches home, the station it reaches there stands in for the serving one, for the
/// calls that may go that way (<see cref="CallNeeds.ThroughHome"/>).</para>
/// <para>Cost: asked when a call starts, a menu opens, or a call on the go is looked at (every 250 ticks): one look up of the serving station
/// and a look over the map's stations (a handful), comparing rooms. Allocates only the short list it returns.</para>
/// </summary>
public static class RadioRoutes
{
    /// <summary>Why this colonist cannot make the call from this desk now, or null: the checks every desk menu made by itself before.</summary>
    public static string? AtDesk(Pawn pawn, Thing desk, CallNeeds needs)
    {
        // Radio 0.467.0 (RMD2 to RMD8): a desktop on the data network is a desk too, its call carried by a station on its network.
        bool desktop = NetworkDesks.IsDesktop(desk);
        if (desktop && NetworkDesks.Refusal(desk) is { } off) return off;
        if (!desktop && !RadioFlare.Works(desk)) return "CannotUseNoPower".Translate();
        if (CallerRefusal(pawn, needs) is { } caller) return caller;
        if (needs.Carrier is { } carries && (desktop ? DesktopCarrierRefusal(desk, carries) : carries(desk)) is { } carrier) return carrier;
        if (!DeskSeats.CanSit(pawn, desk)) return "PhobosRadioCall_NoSeat".Translate();
        if (needs.TakesChannel && !RadioNet.For(desk.Map).DeskHasRoom(desk)) return "PhobosRadioCall_NoChannel".Translate();
        return null;
    }

    /// <summary>
    /// The one gate for a call on the go, the player's and the automatic calls' alike (Radio 0.135.0; the owner's card of 1 Dec 2026, "one
    /// gate for hand-held calls"): why this colonist cannot make the call on the go now, or null with the station that carries it
    /// (<paramref name="carrier"/>): for a call on the map, the station serving their radio; for a call afar, the first station that can
    /// carry it, among the serving station and those it passes calls to. Drafted (the guard net), in a lord's duty, or already on a call
    /// refuse it. A colonist in touch only through a cross-band vehicle (no station here serves them) makes a call on the map through the
    /// vehicle, with no station as its carrier, and a faction call or a broadcast through the station at home the vehicle reaches.
    /// </summary>
    public static string? OnTheGo(Pawn pawn, CallNeeds needs, out Thing? carrier) => OnTheGo(pawn, needs, out carrier, null);

    /// <summary>
    /// The same, where the call chooses which of the stations able to carry it takes it (Radio 0.250.1, MC11): <paramref name="choose"/> is given
    /// the station serving the colonist and every carrier able to take the call, in order, and names one (a faction call: the one its line goes
    /// out from); the first when it names none of them.
    /// </summary>
    public static string? OnTheGo(Pawn pawn, CallNeeds needs, out Thing? carrier, System.Func<Thing, List<Thing>, Thing?>? choose)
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
        Thing? serving = net.ServedBy(pawn);
        if (!needs.Afar)
        {
            carrier = serving;
            return null;
        }
        if (serving == null && needs.ThroughHome) serving = RemoteReach.StationOf(pawn);
        if (serving == null) return "PhobosRadioGo_NoStationHere".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        string? first = null;
        List<Thing>? able = null;
        foreach (Thing candidate in Carriers(serving))
        {
            string? why = WhyCannotCarry(candidate, needs);
            if (why == null)
            {
                if (choose == null)
                {
                    carrier = candidate;
                    return null;
                }
                (able ??= new List<Thing>()).Add(candidate);
                continue;
            }
            first ??= why;
        }
        if (able != null)
        {
            carrier = choose!(serving, able) is { } chosen && able.Contains(chosen) ? chosen : able[0];
            return null;
        }
        // Radio 0.141.0: another station elsewhere on its map could, so the fitting that would pass the call to it is named.
        string key = Linked(serving) ? "PhobosRadioGo_NoCarrierLinked"
            : RadioNet.For(serving.Map).Stations.Any(other => IsCarrier(other.parent) && WhyCannotCarry(other.parent, needs) == null)
                ? "PhobosRadioGo_NoCarrierNeedsLink" : "PhobosRadioGo_NoCarrier";
        return key.Translate(serving.LabelShort.Named("STATION"), (first ?? "CannotUseNoPower".Translate().Resolve()).Named("WHY")).Resolve();
    }

    /// <summary>Why this station cannot carry the call now, or null: what it lacks, or a channel of its own for it.</summary>
    private static string? WhyCannotCarry(Thing station, CallNeeds needs) => needs.Carrier?.Invoke(station)
        ?? (needs.TakesChannel && !RadioNet.For(station.Map).DeskHasRoom(station) ? "PhobosRadioCall_NoChannel".Translate().Resolve() : null);

    /// <summary>
    /// The map whose stations a colonist's call afar goes out from (Radio 0.141.0): their own, or the colony a vehicle's dual-band radio reaches
    /// for them where no station on their map serves them. What the call menu looks for factions from.
    /// </summary>
    public static Map? CallMap(Pawn pawn) =>
        pawn.Map is not { } map ? null : RadioNet.For(map).ServedBy(pawn) == null && RemoteReach.StationOf(pawn) is { } home ? home.Map : map;

    /// <summary>
    /// The station carrying a call on the map that the gate (<see cref="OnTheGo"/>) already let through: the station serving the colonist's
    /// radio, or none when they are in touch through a cross-band vehicle. For a call admitted earlier: advice going live once both ends
    /// agree, or a call saved mid-way by an older version carrying on.
    /// </summary>
    public static Thing? LocalCarrier(Pawn pawn) => pawn.Map is { } map ? RadioNet.For(map).ServedBy(pawn) : null;

    /// <summary>Whether a call on the go through <paramref name="carrier"/> still has its route: the caller in touch, the carrier working and still
    /// reached (the serving station, or one it passes calls to; through a vehicle, any station of the colony it still reaches), and still able
    /// to carry it.</summary>
    public static string? StillHolds(Pawn pawn, Thing? carrier, CallNeeds needs)
    {
        if (!pawn.Spawned || pawn.Map is not { } map) return "PhobosRadioGo_NotInTouch".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        if (CannotTalkNow(pawn, needs.Voice) is { } now) return now;
        if (!RadioAdvice.InTouch(pawn)) return "PhobosRadioGo_NotInTouch".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        if (!needs.Afar) return null;
        if (carrier is not { Spawned: true } || !RadioFlare.Works(carrier)) return "CannotUseNoPower".Translate();
        if (!(RadioNet.For(map).ServedBy(pawn) is { } serving ? PassesTo(serving, carrier)
              : needs.ThroughHome && RemoteReach.StationOf(pawn) is { } home && home.Map == carrier.Map))
            return "PhobosRadioGo_NotInTouch".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        if (needs.Picture && !HasCameraKit(pawn)) return "PhobosRadioGo_NoCameraKit".Translate(pawn.LabelShort.Named("PAWN")).Resolve();
        return needs.Carrier?.Invoke(carrier);
    }

    /// <summary>Why none of a desktop's stations can carry the call (the first's reason), or null when one can.</summary>
    private static string? DesktopCarrierRefusal(Thing desktop, Func<Thing, string?> carries)
    {
        string? first = null;
        foreach (Thing station in NetworkDesks.Carriers(desktop))
        {
            if (carries(station) is not { } why) return null;
            first ??= why;
        }
        return first;
    }

    /// <summary>The stations a radio served by <paramref name="serving"/> can pass a call into: that station first, then every other working
    /// station in its room, then, with the cross-band link, every other on its map. Without the link, a station standing outdoors passes calls
    /// only through itself.</summary>
    public static List<Thing> Carriers(Thing serving)
    {
        // Radio 0.467.0: a desktop's call goes out through the stations on its data network, and those they pass calls to.
        if (NetworkDesks.IsDesktop(serving)) return NetworkDesks.Carriers(serving);
        var found = new List<Thing>();
        if (IsCarrier(serving)) found.Add(serving);
        if (serving.Map is not { } map) return found;
        Room? room = ShackOf(serving);
        bool linked = Linked(serving);
        if (room == null && !linked) return found;
        int afterRoom = found.Count;
        foreach (CompRadio station in RadioNet.For(map).Stations)
        {
            Thing other = station.parent;
            if (other == serving || !IsCarrier(other)) continue;
            if (room != null && ShackOf(other) == room) found.Insert(afterRoom++, other);
            else if (linked) found.Add(other);
        }
        return found;
    }

    /// <summary>Whether a station passes a call to another: the same station, two in the same room indoors, or, with the cross-band link fitted to
    /// the first, any two on one map.</summary>
    public static bool PassesTo(Thing serving, Thing carrier) =>
        serving == carrier || (ShackOf(serving) is { } room && ShackOf(carrier) == room) || (serving.Map == carrier.Map && Linked(serving));

    /// <summary>
    /// Why a call from <paramref name="from"/> (the desk, or the station serving a hand-held) cannot go out through <paramref name="station"/>, the
    /// only one whose antennas reach (Radio 0.250.1, MC11): what that station lacks now where the call could pass to it, else the fitting or the
    /// room that would let it.
    /// </summary>
    public static string NotThrough(Thing from, Thing station, CallNeeds needs) =>
        PassesTo(from, station) && WhyCannotCarry(station, needs) is { } why
            ? "PhobosRadioCall_WhyOnlyBusy".Translate(station.LabelShort.Named("STATION"), why.Named("WHY")).Resolve()
            : "PhobosRadioCall_WhyOnlyThere".Translate(station.LabelShort.Named("STATION"), from.LabelShort.Named("FROM")).Resolve();

    /// <summary>Whether this station has the cross-band link fitted (Radio 0.141.0).</summary>
    private static bool Linked(Thing station) => RadioUpgrades.Figure(station, RadioUpgrades.CrossBandLink, 0f) >= 1f;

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
