using System;
using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>Where a call to another faction is made from, for the seen-in-play notes.</summary>
public enum CallFrom { Road, Air, Aboard, Beside }

/// <summary>
/// A place somebody calls other factions from with a vehicle's radios (Radio 0.139.0): the convoy on the road, the aircraft in the air, the vehicle
/// standing on a map (<see cref="ParkedRadio"/>).
/// </summary>
/// <param name="From">What kind of place.</param>
/// <param name="Origin">What the searches keep their answers under: the convoy, or the aircraft over this tile, since it moves on.</param>
/// <param name="Tile">The world tile it is on or over.</param>
/// <param name="Look">Where a message points.</param>
/// <param name="Ends">Every radio it can call from.</param>
/// <param name="People">Who is there.</param>
public sealed record CallSite(CallFrom From, object Origin, PlanetTile Tile, GlobalTargetInfo Look, Func<List<RelayNode>> Ends, IEnumerable<Pawn> People)
{
    /// <summary>The player's home it stands on, or null away from one: from home, hostile factions are called too, as from a desk.</summary>
    public Map? Home { get; init; }
}

/// <summary>
/// Calls to other factions away from a station's desk, through vehicles' radios (Radio 0.92.0 for a convoy; docs/development/radio-vehicle-hf.md, slice 2;
/// the owner's card of 30 Nov 2026: "Yes, and to other factions"; an aircraft in flight since Radio 0.139.0, docs/development/radio-everywhere.md):
/// the VHF radio, through any relay, and the HF set, to a settlement of a faction that talks on the radio. The call is the colony's own
/// (<see cref="RadioCallDialog"/>): a check-in, the logbook and a QSL card, and a trader or help sent to the colony nearest the caller.
/// <para>Cost: nothing runs on its own. The button costs a look over the people there while they are selected; the search runs when the
/// button is pressed, one search a faction over every end, each answer kept as the doctors' search keeps it (the rules' factionReachKeepTicks).</para>
/// </summary>
public static class AwayCalls
{
    /// <summary>A convoy: its vehicles' voice radios (or a hand-held), on a Datum's mast when one is up, then every HF set in it that can be worked.</summary>
    public static CallSite From(Caravan convoy) => new(CallFrom.Road, convoy, convoy.Tile, convoy, () => Ends(convoy), convoy.PawnsListForReading);

    /// <summary>An aircraft in flight: every radio aboard that can be worked.</summary>
    public static CallSite From(AerialVehicleInFlight flight)
    {
        PlanetTile tile = FlightRadio.PlaceOf(flight, flight.Vehicle).Tile;
        return new CallSite(CallFrom.Air, (flight.Vehicle, tile), tile, flight, () => FlightRadio.Ends(flight), flight.Vehicle.AllPawnsAboard);
    }

    /// <summary>Every end a convoy can call from.</summary>
    public static List<RelayNode> Ends(Caravan convoy)
    {
        List<RelayNode> ends = ConvoyReachSource.ConvoyEnds(convoy, ConvoyRadio.Mast(convoy));
        ends.AddRange(VehicleHf.ConvoyNodes(convoy));
        return ends;
    }

    /// <summary>Who makes the call: the person there able to talk whose Social skill is highest and not disabled, or null.</summary>
    public static Pawn? Caller(CallSite site)
    {
        Pawn? best = null;
        int bestLevel = -1;
        foreach (Pawn pawn in site.People)
        {
            if (!VehicleHf.Able(pawn) || pawn.skills?.GetSkill(SkillDefOf.Social) is not { TotallyDisabled: false } social) continue;
            if (social.Level <= bestLevel) continue;
            best = pawn;
            bestLevel = social.Level;
        }
        return best;
    }

    /// <summary>Why nobody can be called from here now, or null: nobody able to talk, or no radio that works.</summary>
    public static string? Refusal(CallSite site)
    {
        if (Caller(site) == null) return "PhobosRadioConvoyCall_NobodyAble".Translate().Resolve();
        return site.Ends().Count == 0 ? "PhobosRadioConvoyCall_NoRadio".Translate().Resolve() : null;
    }

    /// <summary>The settlement each faction that talks has in reach of these radios now, one a faction: by voice, or (Radio 0.95.0) where no voice
    /// reaches and a set has a modem, by weak-signal digital, for requests and a check-in only.</summary>
    public static List<FactionDoctorLink> InReach(CallSite site)
    {
        var links = new List<FactionDoctorLink>();
        List<RelayNode> ends = site.Ends();
        if (ends.Count == 0) return links;
        bool practised = RadioMorse.Practised(Caller(site));
        foreach (Faction faction in Find.FactionManager.AllFactionsVisibleInViewOrder)
            if (LinkTo(site, faction, practised, () => ends) is { } link) links.Add(link);
        return links;
    }

    /// <summary>The line to one faction from here now, or null.</summary>
    public static FactionDoctorLink? LinkTo(CallSite site, Faction faction) => LinkTo(site, faction, RadioMorse.Practised(Caller(site)), site.Ends);

    static FactionDoctorLink? LinkTo(CallSite site, Faction faction, bool practised, Func<IReadOnlyList<RelayNode>> ends)
    {
        if (faction.IsPlayer) return null;
        // Radio 0.137.0: by Morse where a set has a key and the caller is practised.
        if (FactionDoctors.Talks(faction))
            return FactionDoctors.ReachToTalk(site.Origin, site.Tile, ends, faction, practised ? ReachBy.MorseThenDigital : ReachBy.Digital);
        return site.Home != null && RadioParley.Answers(faction)
            ? FactionDoctors.ReachToParley(site.Origin, site.Tile, ends, faction, practised ? ReachBy.MorseThenDigital : ReachBy.Voice)
            : null;
    }

    /// <summary>Opens the call to this faction's settlement, by whoever there calls best; says why when it cannot.</summary>
    public static void Call(CallSite site, FactionDoctorLink link)
    {
        if (Refusal(site) is { } refused || Caller(site) is not { } caller)
        {
            Messages.Message(Refusal(site) ?? "PhobosRadioConvoyCall_NobodyAble".Translate().Resolve(), new LookTargets(site.Look), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Note(site, link);
        RadioCallDialog.Open(caller, link.Faction, link);
    }

    internal static void Note(CallSite site, FactionDoctorLink link)
    {
        string how = RadioDigital.IsDigital(link.Mode) ? "digital" : link.Band?.path == BandPath.Hf ? "hf" : "vhf";
        string what = link.Faction.Name + ", " + link.Settlement.LabelCap;
        if (site.From == CallFrom.Road)
        {
            if (Seen.Wants("radio.convoy-call", null, how)) Seen.Note("radio.convoy-call", null, what, how);
        }
        else if (site.From is CallFrom.Aboard or CallFrom.Beside)
        {
            string where = site.From == CallFrom.Aboard ? "aboard" : "beside";
            if (Seen.Wants("radio.parked-call", null, where)) Seen.Note("radio.parked-call", null, what + ", " + how, where);
            if (link.Faction.HostileTo(Faction.OfPlayer) && Seen.Wants("radio.parked-parley")) Seen.Note("radio.parked-parley", null, what + ", " + how);
        }
        else if (Seen.Wants("radio.flight-call", null, how))
            Seen.Note("radio.flight-call", null, what + ", " + WorldPlaces.TilesApart(site.Tile, link.Settlement.Tile).ToString("0") + " tiles", how);
    }

    /// <summary>The button: a menu of the factions in reach, each opening its call. Presentation only.</summary>
    public static Gizmo Button(CallSite site)
    {
        var button = new Command_Action
        {
            defaultLabel = "PhobosRadioConvoyCall_Label".Translate(),
            defaultDesc = "PhobosRadioConvoyCall_Desc".Translate(),
            // Our own picture (the owner's pick, 30 Nov 2026); the signal icon if it is ever missing, never the red X.
            icon = ContentFinder<Texture2D>.Get("Phobos/Radio/UI/CallFaction", reportFailure: false) ?? RadioTextures.Signal,
            action = () => Find.WindowStack.Add(new FloatMenu(Menu(site, link => Call(site, link)))),
        };
        if (Refusal(site) is { } refused) button.Disable(refused);
        return button;
    }

    /// <summary>A line for each faction in reach from here, each doing <paramref name="choose"/>.</summary>
    internal static List<FloatMenuOption> Menu(CallSite site, Action<FactionDoctorLink> choose)
    {
        var options = new List<FloatMenuOption>();
        foreach (FactionDoctorLink link in InReach(site))
        {
            FactionDoctorLink chosen = link;
            options.Add(new FloatMenuOption(FactionCallText.Call(link, site.Tile), () => choose(chosen)));
        }
        if (options.Count == 0) options.Add(new FloatMenuOption("PhobosRadioCall_MenuNone".Translate(), null));
        return options;
    }
}
