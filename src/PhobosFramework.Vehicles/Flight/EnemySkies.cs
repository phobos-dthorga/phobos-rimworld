using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Incidents;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using SmashTools.Targeting;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A site an aircraft has come within reach of, saved with the flight so that a reload is no second chance for either.</summary>
public sealed class SkyContact : IExposable
{
    public int site;
    /// <summary>When it may fire again; 0 until it has fired.</summary>
    public int again;

    public const int NotPicked = -1, NoClaim = -2;

    /// <summary>The faction a bluff claims to this site (RD36), by its load ID: <see cref="NotPicked"/> until a bluff is first made, <see cref="NoClaim"/> where none fits.</summary>
    public int claim = NotPicked;

    /// <summary>Whether this site has seen through a bluff already, so the faction claimed hears of it once a contact.</summary>
    public bool caught;

    /// <summary>Whether the player has been told this site believed a bluff, or let the aircraft pass unnamed: once a contact (fault-read of
    /// 16 Dec 2026, G15), as the site asks again every two hours while the aircraft stays near.</summary>
    public bool believedTold, letPassTold;

    public void ExposeData()
    {
        Scribe_Values.Look(ref site, "site");
        Scribe_Values.Look(ref again, "again");
        Scribe_Values.Look(ref claim, "claim", NotPicked);
        Scribe_Values.Look(ref caught, "caught");
        Scribe_Values.Look(ref believedTold, "believedTold");
        Scribe_Values.Look(ref letPassTold, "letPassTold");
    }
}

/// <summary>
/// The other factions' air defences and the player's own aircraft (Framework 0.460.0; docs/development/faction-dispatches.md, FD24; docs/development/radar-and-air-defence.md, RD14; the owner's card of
/// 5 Dec 2026: "Yes, own setting, off"). A site that sees the aircraft is heard by its warning receiver, fires as it passes nearest, and again after a while if it stays. Flares, a jammer, a pod and
/// flying low all count, and a hit does what any missile in flight does (<see cref="AirCombat.Intercepted"/>).
/// <para>Cost: nothing with the setting off. Else, for each aircraft of the player's in the air, one sum for each site once a second, and the fuller sum only for the few near by.</para>
/// </summary>
public static class EnemySkies
{
    public const int LookTicks = 60;

    /// <summary>How long a site takes to fire again at an aircraft that stays (authored).</summary>
    const int ReloadTicks = 2 * GenDate.TicksPerHour;

    /// <summary>The share of its reach within which a site fires at once, though the aircraft still comes nearer (authored): it may be about to land there.</summary>
    const double Inside = 0.6;

    public static bool On => FrameworkMod.Settings.aircraftShotAt;

    /// <summary>
    /// Whether a site that is no enemy may fire at the aircraft by mistake: the setting is on, and somebody can call on guard, so the mistake it models (a call that
    /// goes unheard or unanswered) can happen. With no guard source registered (D'thorga Signals and Society not installed) nobody can call, every aircraft would go
    /// unnamed and a friend's town would fire at one coming in to land every reload; so it holds its fire (the owner's card of 16 Dec 2026, friendly-fire-no-radio:
    /// "Hold fire when no radio is installed"; fault-read G8).
    /// </summary>
    public static bool MistakesPossible => FrameworkMod.Settings.friendlyFire && GuardChallenge.Offered;

    /// <summary>What the aircraft is to a radar where it flies now.</summary>
    public static SkyTraveller Traveller(VehiclePawn vehicle)
    {
        // UA10: a radar sees the height over the ground beneath, not a leg's height over the sea.
        PlanetTile under = VehicleDevices.FlightOf(vehicle) is { } flight ? FlightPlace.TileUnder(flight) : PlanetTile.Invalid;
        double metres = AirCombat.MetresOverGround(vehicle, under);
        return new SkyTraveller(vehicle.Faction, (float)metres, AircraftSignature.SquareMetres(vehicle), AirCombat.HitChanceFactor(vehicle),
            Transponder.AnswersEveryone(vehicle));
    }

    /// <summary>
    /// Looks at what the aircraft has flown over since the last look. <paramref name="clearedBy"/> is the side whose town it took off from, which
    /// knows the flight (Framework 0.704.0), or null.
    /// </summary>
    public static void Look(AerialVehicleInFlight flight, VehiclePawn vehicle, PlanetTile from, List<SkyContact> contacts, Faction? clearedBy = null)
    {
        if (WorldComponent_PhobosSkies.Current is not { } skies || FlightPlace.TileUnder(flight) is not { Valid: true } here || !WorldPlaces.SameLayer(from, here)) return;
        int now = Find.TickManager.TicksGame;
        var stretch = new SkyWay(Traveller(vehicle), from, here);
        foreach (SkySite site in skies.Sites.ToList())
        {
            if (site.Def.missileTiles <= 0f || site.Faction.IsPlayer) continue;
            bool enemy = site.Faction.HostileTo(Faction.OfPlayer);
            if (!enemy && !MistakesPossible) continue;
            double tiles = stretch.TilesFrom(site.Tile, out double share);
            // Slice 34 of the 6 Dec 2026 round (FDP14): a transponder answering everyone tells a site that is no enemy whose it is.
            // Framework 0.704.0: so do its own flight lists, for a side whose town the aircraft left, or an ally or client state of the colony's.
            bool inReach = tiles <= site.Def.missileTiles;
            bool listed = !enemy && inReach && !stretch.Traveller.AnswersEveryone && (site.Faction == clearedBy || FlightLists.KeepsColonys(site.Faction));
            if (IffRule.KnownFriend(enemy, stretch.Traveller.AnswersEveryone, listed))
            {
                if (inReach && stretch.Traveller.AnswersEveryone && Seen.Wants("aircraft.transponder-spared", vehicle)) Seen.Note("aircraft.transponder-spared", vehicle, site.Says);
                if (listed && Seen.Wants("aircraft.flight-listed", vehicle, site.Faction == clearedBy ? "departed" : "kept"))
                    Seen.Note("aircraft.flight-listed", vehicle, site.Says, site.Faction == clearedBy ? "departed" : "kept");
                continue;
            }
            SkyContact? met = contacts.Find(c => c.site == site.Key);
            if (tiles > site.Def.missileTiles)
            {
                if (met is { again: 0 }) contacts.Remove(met);
                continue;
            }
            // Slice 11 of the 6 Dec 2026 round (RMV9): a faction that heard the aircraft's radar lately is warned of it too.
            bool warned = skies.Warned(site.Faction, stretch, share) || skies.HeardLately(site.Faction, vehicle);
            double reach = site.Def.missileTiles * (warned ? 1.0 : SkyRule.UnwarnedReach);
            if (tiles > reach) continue;
            if (!SkySight.Sees(site.Tile, site.Def.radarTiles, stretch.TileAt(share), tiles, stretch.Traveller))
            {
                AimedJamming.Hid(vehicle, site, stretch.TileAt(share), tiles, stretch.Traveller);
                continue;
            }
            if (stretch.Traveller.AnswersEveryone && tiles > SkyRule.SeesTiles(site.Def.radarTiles, stretch.Traveller.Metres, stretch.Traveller.SquareMetres)
                && Seen.Wants("aircraft.transponder-found", vehicle))
                Seen.Note("aircraft.transponder-found", vehicle, site.Says + ", " + tiles.ToString("0.0") + " tiles off");
            if (met == null)
            {
                contacts.Add(met = new SkyContact { site = site.Key });
                if (enemy && AirCombat.Works(vehicle, AirCombat.WarningQuantity))
                {
                    AirCombat.Heard(flight, AirCombat.Warning.Tracked, site.Place);
                    skies.Learn(site, "heard", say: true);
                    // UA6: with nobody aboard, it turns round the fire it now knows of, where it can.
                    ThreatRoutes.Tracked(flight, vehicle);
                }
                // RD35 (Framework 0.691.0): the site calls on guard as soon as it sees the aircraft, so a crew hears it before any shot, and somebody at home
                // can be called to the desk for a crewless one before the site decides.
                GuardAnswer first = GuardChallenge.Make(flight, vehicle, site, enemy);
                // RD36: with the switch on, a crew that would keep silent to an enemy answers as another faction's aircraft, where one fits.
                Called(flight, vehicle, site, enemy, first, enemy && GuardBluff.Tries(vehicle, first) ? GuardBluff.ClaimFor(met, site, here) : null);
            }
            bool closing = tiles <= reach * Inside;
            bool nearest = share < 0.999 || closing;
            if (!nearest || now < met.again) continue;
            met.again = now + ReloadTicks;
            // RD35: as it decides, it asks again, and fires only at an enemy it can name or at what it cannot name that looks hostile; no roll of the dice.
            GuardAnswer answer = GuardChallenge.Make(flight, vehicle, site, enemy);
            // Framework 0.704.0: to the call, "coming in close" means getting nearer too; an aircraft climbing away from the town it left, or holding, is not
            // (closing above still says when a site fires at once).
            bool comesClose = IffRule.ComesClose(WorldPlaces.TilesApart(from, site.Tile), WorldPlaces.TilesApart(here, site.Tile), reach * Inside);
            // An enemy whose town the aircraft has just left saw it there, and knows it as well as by its radar.
            bool knownToEnemy = enemy && (skies.HeardLately(site.Faction, vehicle) || site.Faction == clearedBy);
            var look = new IffLook(stretch.Traveller.AnswersEveryone, knownToEnemy, answer.Reply, Jamming(vehicle), Armed(vehicle), comesClose);
            IffVerdict verdict = IffRule.Judge(enemy, look);
            string? why;
            // RD36: a bluff is believed or seen through by the Social bar; seen through, the site fires as at an enemy it has named, even where silence might have passed.
            if (enemy && GuardBluff.Tries(vehicle, answer) && GuardBluff.ClaimFor(met, site, here) is { } claim)
            {
                BluffLook bluff = GuardBluff.Look(site, answer, look);
                if (IffRule.Believes(bluff))
                {
                    GuardBluff.Believed(flight, vehicle, site, met, claim, answer, bluff);
                    continue;
                }
                why = GuardBluff.CaughtOut(flight, vehicle, site, met, claim, answer, bluff, look);
            }
            else
            {
                if (!IffRule.Fires(enemy, look))
                {
                    Held(vehicle, site, met, verdict, look);
                    continue;
                }
                why = verdict == IffVerdict.UnknownThreat ? Why(look) : null;
            }
            float story = StoryMercy.Share();
            double chance = SkyRule.Chance(site.Def.hitChance, tiles, reach, warned) * story;
            // Where the storyteller lets nothing happen, nobody fires.
            if (chance <= 0.0) continue;
            Fire(flight, vehicle, site, (float)Math.Min(1.0, chance * stretch.Traveller.ChanceFactor), enemy, why);
            if (flight.Destroyed || !flight.Flying) return;
        }
    }

    // ---- Identification before firing (RD35, Framework 0.691.0) ----

    /// <summary>Whether the aircraft is jamming: its radar-deceiving pod, its own radar turned on another (JS17), or its radio jammer (the radio's to say).</summary>
    static bool Jamming(VehiclePawn vehicle) => EcmPod.Works(vehicle) || AimedJamming.Sends(vehicle) || GuardChallenge.RadioJamming(vehicle);

    /// <summary>Whether it carries a turret (agent's default: any turret counts, smoke dischargers too, as a site sees a mount and not what is in it).</summary>
    static bool Armed(VehiclePawn vehicle) => vehicle.CompVehicleTurrets?.Turrets is { Count: > 0 };

    /// <summary>Says what came of the first call on guard, where the crew or the player could know of it, and asks for somebody at home for a crewless aircraft.</summary>
    static void Called(AerialVehicleInFlight flight, VehiclePawn vehicle, SkySite site, bool enemy, GuardAnswer answer, Faction? claim = null)
    {
        if (Seen.Wants("aircraft.guard-call", vehicle, answer.Reply.ToString()))
            Seen.Note("aircraft.guard-call", vehicle, site.Says + ", " + answer.MHz.ToString("0.0") + " MHz" + (answer.Who != null ? ", " + answer.Who : ""), answer.Reply.ToString());
        bool bluffing = enemy && GuardBluff.Tries(vehicle, answer);
        string? key = answer.Reply switch
        {
            GuardReply.KeptSilent when bluffing && claim != null => "PhobosIff_Bluffed",
            GuardReply.KeptSilent when bluffing => "PhobosIff_BluffNoClaim",
            GuardReply.Answered => "PhobosIff_Answered",
            GuardReply.KeptSilent => "PhobosIff_KeptSilent",
            GuardReply.Unanswered => "PhobosIff_Unanswered",
            GuardReply.Drowned => "PhobosIff_Drowned",
            _ => null,
        };
        if (key != null && vehicle.Faction == Faction.OfPlayer)
            Messages.Message(key.Translate(site.Faction.Name.Named("FACTION"), site.Place.Named("PLACE"), vehicle.LabelShort.Named("VEHICLE"), answer.MHz.ToString("0.0").Named("MHZ"),
                (answer.Who ?? "").Named("WHO"), (claim?.Name ?? "").Named("CLAIM")).Resolve(), new GlobalTargetInfo(flight), answer.Reply == GuardReply.Answered ? MessageTypeDefOf.NeutralEvent : MessageTypeDefOf.CautionInput, historical: false);
        if (!enemy && answer.Reply == GuardReply.Unanswered && !RemoteControl.CrewDrives(vehicle)) GuardChallenge.NobodyHome(flight, vehicle, site);
    }

    /// <summary>
    /// A site that held its fire, noted once a contact; a message only where it could not name the aircraft and let it pass, so the player knows how near
    /// it came: once a contact too (G15), as the site asks again every two hours while the aircraft stays near.
    /// </summary>
    static void Held(VehiclePawn vehicle, SkySite site, SkyContact met, IffVerdict verdict, IffLook look)
    {
        string variant = verdict == IffVerdict.Identified ? "identified" : "unknown";
        if (Seen.Wants("aircraft.iff-held", vehicle, variant)) Seen.Note("aircraft.iff-held", vehicle, site.Says + ", " + look.Reply, variant);
        if (verdict == IffVerdict.UnknownHarmless && vehicle.Faction == Faction.OfPlayer && !met.letPassTold && (met.letPassTold = true))
            Messages.Message("PhobosIff_LetPass".Translate(site.Faction.Name.Named("FACTION"), site.Place.Named("PLACE"), vehicle.LabelShort.Named("VEHICLE")).Resolve(), MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Why a site that could not name the aircraft took it for hostile, as a whole sentence for the message.</summary>
    static string Why(IffLook look)
    {
        string unnamed = look.Reply switch
        {
            GuardReply.Unanswered => "PhobosIff_WhyUnanswered",
            GuardReply.KeptSilent => "PhobosIff_WhyKeptSilent",
            GuardReply.Drowned => "PhobosIff_WhyDrowned",
            GuardReply.OutOfReach => "PhobosIff_WhyOutOfReach",
            _ => "PhobosIff_WhyNoCall",
        };
        string cue = look.Jamming ? "PhobosIff_CueJamming" : look.Closing ? "PhobosIff_CueClosing" : "PhobosIff_CueArmed";
        return "PhobosIff_WhyFired".Translate(unnamed.Translate().Named("UNNAMED"), cue.Translate().Named("CUE")).Resolve();
    }

    static void Fire(AerialVehicleInFlight flight, VehiclePawn vehicle, SkySite site, float chance, bool enemy, string? why = null)
    {
        AirCombat.Heard(flight, AirCombat.Warning.Launched, site.Place);
        WorldComponent_PhobosSkies.Current?.Learn(site, "fired");
        // Framework 0.482.0 (ACM13): the salvo fired at the launch has its roll against the missile's seeker, by the one rule (LureRule).
        double lure = AirCombat.WorldLureChance(vehicle, site.Def.seeker);
        if (lure > 0.0 && Rand.Chance((float)lure))
        {
            if (Seen.Wants("aircraft.world-lured", vehicle)) Seen.Note("aircraft.world-lured", vehicle, site.Says, site.Def.seeker.ToString());
            if (vehicle.Faction == Faction.OfPlayer)
                Messages.Message("PhobosEnemySky_Lured".Translate(vehicle.LabelShort.Named("VEHICLE"), site.Says.Named("SITE")).Resolve(), new GlobalTargetInfo(flight), MessageTypeDefOf.PositiveEvent);
            return;
        }
        bool hit = Rand.Chance(chance);
        string says = site.Says + ": " + SkyRule.Percent(chance) + "%";
        Seen.Note("aircraft.enemy-sky", vehicle, says, hit ? "hit" : "missed");
        // RD35: a site that could not name it says why it took it for hostile; a friend's shot was still a mistake.
        Messages.Message((hit ? "PhobosEnemySky_Hit" : "PhobosEnemySky_Missed").Translate(vehicle.LabelShort.Named("VEHICLE"), site.Says.Named("SITE")).Resolve()
            + (why != null ? " " + why : "") + (enemy ? "" : " " + "PhobosDispatch_LostByMistake".Translate().Resolve()), new GlobalTargetInfo(flight), hit ? MessageTypeDefOf.ThreatBig : MessageTypeDefOf.NegativeEvent);
        if (!hit) return;
        StoryMercy.Note();
        AirCombat.Intercepted(flight, site.Faction);
    }

    /// <summary>For trying it: the nearest site with missiles fires at each of the player's aircraft in flight, and hits. Returns how many.</summary>
    internal static int DevFire()
    {
        int fired = 0;
        foreach (AerialVehicleInFlight flight in Find.WorldObjects.AllWorldObjects.OfType<AerialVehicleInFlight>().ToList())
        {
            if (!flight.Flying || flight.Vehicle is not { } vehicle || vehicle.Faction != Faction.OfPlayer || FlightPlace.TileUnder(flight) is not { Valid: true } here) continue;
            SkySite? site = WorldComponent_PhobosSkies.Current?.Sites.Where(static s => s.Def.missileTiles > 0f).OrderBy(s => WorldPlaces.TilesApart(s.Tile, here)).FirstOrDefault();
            if (site == null) continue;
            Fire(flight, vehicle, site, 1f, site.Faction.HostileTo(Faction.OfPlayer));
            fired++;
        }
        return fired;
    }

    // ---- The question before a launch ----

    static VehiclePawn? cleared;
    static PlanetTile clearedFor;
    static int clearedTick = -1;

    /// <summary>
    /// The chance that sites the player knows of hit the aircraft on its way through these stops, and those sites, worst first (UA5 took it out
    /// of <see cref="Confirm"/> so a crewless round asks it before leaving). 0 with the setting off or a stop with no tile.
    /// </summary>
    public static double KnownRisk(VehiclePawn vehicle, PlanetTile from, IEnumerable<PlanetTile> stops, List<SkyThreat> threats)
    {
        threats.Clear();
        if (!On || WorldComponent_PhobosSkies.Current == null) return 0.0;
        float share = StoryMercy.Share();
        SkyTraveller traveller = Traveller(vehicle);
        PlanetTile at = from;
        foreach (PlanetTile stop in stops)
        {
            if (!stop.Valid) return 0.0;
            foreach (SkyThreat threat in Skies.Along(new SkyWay(traveller, at, stop), share))
                if (threat.Site is { Known: true } site && !threat.Mistake && !threats.Any(t => t.Site!.Key == site.Key && t.Chance >= threat.Chance))
                {
                    threats.RemoveAll(t => t.Site!.Key == site.Key);
                    threats.Add(threat);
                }
            at = stop;
        }
        threats.Sort(static (a, b) => b.Chance.CompareTo(a.Chance));
        return Skies.Chance(threats);
    }

    /// <summary>The known sites as the box and a crewless round's wait list them, one a line.</summary>
    public static string ThreatLines(List<SkyThreat> threats) =>
        threats.Select(static t => "PhobosDispatch_WayThreat".Translate(t.Says.Named("SITE"), SkyRule.Percent(t.Chance).Named("CHANCE")).Resolve()).ToLineList("  - ");

    static readonly List<SkyThreat> asked = new();

    /// <summary>
    /// Asks before an aircraft goes where sites the player knows of may fire at it. True when it may go now; otherwise a yes sends it. With
    /// nobody aboard there is nobody to ask (UA5): it goes, its round having weighed the threat by its policy before it left. For one leg with a
    /// clearly safer way round that its fuel allows, the box offers that too (UA6), sending it through the turn.
    /// </summary>
    internal static bool Confirm(VehiclePawn? vehicle, PlanetTile from, TargetData<GlobalTargetInfo> targets, Action<TargetData<GlobalTargetInfo>> relaunch)
    {
        if (!On || vehicle?.Faction != Faction.OfPlayer || targets.targets is not { Count: > 0 } stops || WorldComponent_PhobosSkies.Current == null) return true;
        if (!RemoteControl.CrewDrives(vehicle))
        {
            if (Seen.Wants("aircraft.unattended-launch", vehicle)) Seen.Note("aircraft.unattended-launch", vehicle, "no box asked");
            return true;
        }
        PlanetTile last = stops[stops.Count - 1].Tile;
        if (cleared == vehicle && clearedFor == last && Find.TickManager.TicksGame - clearedTick < GenTicks.TickRareInterval) return true;
        List<SkyThreat> threats = asked;
        double chance = KnownRisk(vehicle, from, stops.Select(static s => s.Tile), threats);
        if (chance < Skies.WorthSaying) return true;
        if (Seen.Wants("aircraft.enemy-sky-asked", vehicle)) Seen.Note("aircraft.enemy-sky-asked", vehicle, SkyRule.Percent(chance) + "%");
        string lines = ThreatLines(threats);
        void Go(TargetData<GlobalTargetInfo> way)
        {
            cleared = vehicle;
            clearedFor = last;
            clearedTick = Find.TickManager.TicksGame;
            relaunch(way);
        }
        Dialog_MessageBox box = Dialog_MessageBox.CreateConfirmation("PhobosEnemySky_Confirm".Translate(vehicle.LabelShort.Named("VEHICLE"), lines.Named("THREATS"),
            SkyRule.Percent(chance).Named("CHANCE")).Resolve(), () => Go(targets));
        if (stops.Count == 1 && ThreatRoutes.Find(vehicle, from, last) is { } detour && ThreatRoutes.FuelFor(vehicle, WorldPlaces.TilesApart(from, last), detour))
        {
            var round = new TargetData<GlobalTargetInfo>();
            foreach (PlanetTile tile in ThreatRoutes.Through(detour.Turn, last)) round.targets.Add(new GlobalTargetInfo(tile));
            box.buttonCText = "PhobosThreatRoute_GoRound".Translate(SkyRule.Percent(detour.Round).Named("CHANCE")).Resolve();
            box.buttonCAction = () =>
            {
                if (Seen.Wants("aircraft.threat-round", vehicle, "asked"))
                    Seen.Note("aircraft.threat-round", vehicle, variant: "asked", values: new List<KeyValuePair<string, double>> { new("straight", detour.Straight), new("round", detour.Round) });
                Go(round);
            };
        }
        Find.WindowStack.Add(box);
        return false;
    }
}

/// <summary>Asked before a take-off from a map (recorded reason for skipping the launch: it waits for the player's answer, and a yes launches again).</summary>
[HarmonyPatch(typeof(CompVehicleLauncher), nameof(CompVehicleLauncher.Launch))]
public static class EnemySkiesFromMap
{
    public static bool Prefix(CompVehicleLauncher __instance, TargetData<GlobalTargetInfo> targetData, IArrivalAction arrivalAction) =>
        !__instance.Vehicle.Spawned || EnemySkies.Confirm(__instance.Vehicle, __instance.Vehicle.Map.Tile, targetData, way => __instance.Launch(way, arrivalAction));
}

/// <summary>The same when one already in flight is sent somewhere new.</summary>
[HarmonyPatch(typeof(AerialVehicleInFlight), nameof(AerialVehicleInFlight.Launch))]
public static class EnemySkiesInFlight
{
    public static bool Prefix(AerialVehicleInFlight __instance, TargetData<GlobalTargetInfo> targetData, IArrivalAction arrivalAction) =>
        __instance.Faction != Faction.OfPlayer
        || EnemySkies.Confirm(__instance.Vehicle, FlightPlace.TileUnder(__instance) is { Valid: true } here ? here : __instance.Tile, targetData, way => __instance.Launch(way, arrivalAction));
}

/// <summary>The same for a take-off from a convoy on the road.</summary>
[HarmonyPatch(typeof(VehicleCaravan), nameof(VehicleCaravan.Launch))]
public static class EnemySkiesFromCaravan
{
    public static bool Prefix(VehicleCaravan __instance, TargetData<GlobalTargetInfo> targetData, IArrivalAction arrivalAction) =>
        EnemySkies.Confirm(__instance.VehiclesListForReading.FirstOrDefault(static v => v.CompVehicleLauncher != null), __instance.Tile, targetData, way => __instance.Launch(way, arrivalAction));
}
