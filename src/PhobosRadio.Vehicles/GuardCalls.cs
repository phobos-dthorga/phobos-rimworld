using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using RimWorld.Planet;
using Phobos.Radio.Services;
using Phobos.Radio.Work;
using Phobos.VehicleSystems;
using RimWorld;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// An air defence's call on guard to one of the player's aircraft (Radio 0.478.0; docs/development/radar-and-air-defence.md, RD35; the owner, 15 Dec 2026: "contact over
/// agreed, open frequencies, is made in an attempt and if that fails, only then are combat maneuvers attempted", and "someone with (a) radio (access), handheld or
/// otherwise, will need to do the challenge"). The site's town calls from its own radio kit, on a band with a guard frequency (the air band's 121.5 MHz, military UHF's
/// 243.0), by the one link sum each way, so distance, high ground and jamming decide it as they decide every contact. Somebody must answer: a colonist aboard able to
/// talk, on the aircraft's set or a hand-held that works a guard band; for a crewless aircraft, whoever keeps radio watch at home, or the station's subpersona operator,
/// through the aircraft's radio while its link home carries orders (as a remote pilot's voice is relayed through the aircraft in real life).
/// <para>Cost: nothing until a site sees one of the player's aircraft. Then one link sum per radio aboard that works a guard band, twice a contact: when the site first
/// sees it, and when it decides. Nothing is kept or saved.</para>
/// </summary>
public sealed class GuardCalls : IGuardChallengeSource
{
    static bool Guards(RadioEndpoint end) => end.Bands.Any(static band => band.guardMHz > 0f);

    static float FirstGuardMHz(RadioEndpoint end) => end.Bands.FirstOrDefault(static band => band.guardMHz > 0f)?.guardMHz ?? 0f;

    public GuardAnswer Challenge(AerialVehicleInFlight flight, VehiclePawn vehicle, SkySite site, bool enemy)
    {
        // A radar station on its own keeps no voice set of the town's (agent's default): only a town's site calls.
        if (site.Town is not { } town || SettlementRadios.EndOf(town) is not { } from || !Guards(from.End)) return GuardAnswer.None;
        float mhz = FirstGuardMHz(from.End);
        List<RelayNode> aboard = FlightRadio.VoiceEnds(flight).Where(node => Guards(node.End)).ToList();
        if (aboard.Count == 0) return new GuardAnswer(GuardReply.OutOfReach, MHz: mhz);
        RadioRulesDef rules = RadioRulesDef.Current;
        LinkEvaluation? best = null;
        foreach (RelayNode end in aboard)
            if (LinkBudgetService.EvaluateGuard(from, end, rules) is { } link && (best == null || link.MarginDb > best.MarginDb)) best = link;
        if (best != null) mhz = best.Band.guardMHz;
        if (best is not { InTouch: true })
        {
            bool jammed = best != null && (!double.IsNegativeInfinity(best.JammingAtADbm) || !double.IsNegativeInfinity(best.JammingAtBDbm));
            return new GuardAnswer(jammed ? GuardReply.Drowned : GuardReply.OutOfReach, MHz: mhz);
        }
        // Somebody aboard able to talk answers a friend, and keeps silent to an enemy.
        if (AwayCalls.Caller(AwayCalls.From(flight)) is { } aboardCaller)
            return new GuardAnswer(enemy ? GuardReply.KeptSilent : GuardReply.Answered, aboardCaller.LabelShort, mhz, Social(aboardCaller));
        if (FlightRadio.Crewless(vehicle) && HomeOf(flight) is { } home)
        {
            RadioWatchState watch = RadioWatch.Of(home);
            if (watch.FirstListener is { } listener) return new GuardAnswer(enemy ? GuardReply.KeptSilent : GuardReply.Answered, listener.LabelShort, mhz, Social(listener));
            if (watch.Operator is { } desk)
                return new GuardAnswer(enemy ? GuardReply.KeptSilent : GuardReply.Answered, "PhobosIff_Subpersona".Translate(desk.LabelShort.Named("STATION")).Resolve(), mhz);
        }
        return new GuardAnswer(GuardReply.Unanswered, MHz: mhz);
    }

    /// <summary>The Social level of whoever answers, for a bluff (RD36); -1 where it is wholly disabled.</summary>
    static int Social(Pawn pawn) => pawn.skills?.GetSkill(SkillDefOf.Social) is { TotallyDisabled: false } skill ? skill.Level : -1;

    /// <summary>The living sky's flights of the faction aloft within <see cref="NearTiles"/> of the tile, by each flight's own path (RD36).</summary>
    public bool FliesNear(Faction faction, PlanetTile tile)
    {
        if (GameComponent_PhobosSky.Current is not { } sky) return false;
        foreach (SkyFlight flight in sky.Flights)
            if (flight.faction == faction && flight.Aloft && WorldPlaces.SameLayer(flight.from, tile) && flight.Way.TilesFrom(tile, out _) <= NearTiles) return true;
        return false;
    }

    /// <summary>How near a faction's flight must be to make it the likeliest claim (authored, for the owner to revise).</summary>
    const double NearTiles = 10.0;

    /// <summary>The home a crewless flight's orders come from, while its link carries them.</summary>
    static Map? HomeOf(AerialVehicleInFlight flight) =>
        FlightRadio.Of(flight) is { CarriesOrders: true, HomeTile: >= 0 } reach ? Find.Maps.FirstOrDefault(map => (int)map.Tile == reach.HomeTile) : null;

    public bool Jamming(VehiclePawn vehicle) => RadioJammerPods.Works(vehicle);

    public void NobodyHome(AerialVehicleInFlight flight, VehiclePawn vehicle, SkySite site)
    {
        if (HomeOf(flight) is not { } home || RadioWatch.Of(home).Watchers.Count > 0) return;
        (Pawn? pawn, Thing? desk, string? none) = RadioDeskCall.Choose(home, RadioCallNeeds.FactionCall);
        if (pawn == null || desk == null)
        {
            Messages.Message("PhobosIff_NobodyToAnswer".Translate(site.Faction.Name.Named("FACTION"), vehicle.LabelShort.Named("VEHICLE"), (none ?? "").Named("WHY")).Resolve(),
                MessageTypeDefOf.CautionInput, historical: false);
            return;
        }
        RadioDeskCall.Send(pawn, desk, new GuardWatchErrand { faction = site.Faction, vehicle = vehicle.LabelShort });
    }
}

/// <summary>Someone called to the radio desk to answer a call on guard for a crewless aircraft (RD35): seated, they keep radio watch, so the site's next call finds them.</summary>
public class GuardWatchErrand : DeskErrand
{
    public Faction? faction;
    public string? vehicle;

    public override string? Run(Pawn pawn, Thing desk)
    {
        if (Seen.Wants("radio.desk-call", pawn, "guard-call")) Seen.Note("radio.desk-call", pawn, (faction?.Name ?? "?") + " for " + (vehicle ?? "?") + " from " + desk.LabelShort, "guard-call");
        Verse.AI.Job watch = JobMaker.MakeJob(RadioWatchDefOf.PhobosRadio_RadioWatch, desk);
        return pawn.jobs.TryTakeOrderedJob(watch, Verse.AI.JobTag.Misc) ? null : Interrupted(pawn);
    }

    public override string Going(Pawn pawn) =>
        "PhobosIff_GoingToDesk".Translate(pawn.LabelShort.Named("PAWN"), (faction?.Name ?? "?").Named("FACTION"), (vehicle ?? "?").Named("VEHICLE")).Resolve();

    public override string Interrupted(Pawn pawn) =>
        "PhobosIff_DeskInterrupted".Translate(pawn.LabelShort.Named("PAWN"), (vehicle ?? "?").Named("VEHICLE")).Resolve();

    public override void ExposeData()
    {
        Scribe_References.Look(ref faction, "PhobosRadio_GuardFaction");
        Scribe_Values.Look(ref vehicle, "PhobosRadio_GuardVehicle");
    }
}
