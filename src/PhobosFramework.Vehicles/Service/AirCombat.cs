using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Phobos.Framework;
using Phobos.Framework.Defs;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Air combat, game side (Framework 0.119.0; owner, 13 and 17 Nov 2026; docs/development/air-defence-tie-ins.md, AD2, AD3 and AD7;
/// docs/development/vehicle-avionics.md, A12, A14 and A16). The one place that decides what another mod's air defence does to our aircraft
/// and what their avionics do about it. It names no other mod's types: the tie-in that does (PhobosFramework.Vehicles.Dmse, loaded only with
/// The Dead Man's Switch - Expedition) reads and calls these. Every faction's aircraft; nothing here is saved except through the vehicle
/// itself (its parts' health and its dispensers' magazine, CompPhobosDispensers, since Framework 0.180.0).
/// </summary>
public static class AirCombat
{
    internal const float WorkingFrom = 0.6f;
    public const string WarningQuantity = "warningReceiver";
    public const string CountermeasuresQuantity = "countermeasures";
    public const string OxygenQuantity = "crewOxygen";
    // Aircraft service-life upgrades (avionics A3, A4, A10, A11): the capabilities a kit can add, and the instruments.
    public const string AttitudeQuantity = "attitude";
    public const string AutopilotQuantity = "autopilot";
    public const string SightQuantity = "sight";
    public const string SightFullQuantity = "sightFull";
    public const string NightSightQuantity = "nightSight";
    public const string RadarQuantity = "radar";

    static PhobosAirCombatRulesDef Rules => PhobosRulesDef.Current<PhobosAirCombatRulesDef>();

    // ---- Capabilities ----

    /// <summary>The vehicle's systems, spawned or not (an aircraft in flight on the world map is not spawned).</summary>
    public static CompPhobosVehicleSystems? Systems(VehiclePawn? vehicle) =>
        CompPhobosVehicleSystems.Anywhere(vehicle);

    /// <summary>
    /// Whether the vehicle's radar sees a target this many cells away (Framework 0.386.0; docs/development/radar-and-air-defence.md, RD5; the
    /// owner's cards of 28 and 29 Nov 2026): it works as <see cref="Works"/> says, except that inside a hostile jam field it still sees a target
    /// within its burn-through range (<see cref="BurnThroughRule"/>, the field's radius calibrated on this radar as the reference), where
    /// before it saw nothing. A radar jammed for this target says so once, as before.
    /// </summary>
    public static bool RadarSeesAt(VehiclePawn vehicle, float targetCells)
    {
        if (Systems(vehicle) is not { Usable: true } comp) return false;
        _ = comp.States;
        if (!comp.TryGetQuantity(RadarQuantity, out float value) || value < WorkingFrom) return false;
        // Slice 11 of the 6 Dec 2026 round (RMV8): a carried radar on standby sees nothing.
        if (CarriedRadars.OnStandby(vehicle)) return false;
        // Framework 0.943.0 (JS17): another aircraft's radar jams this one alone.
        if (AimedJamming.ThroughCells(vehicle) is { } through && targetCells > through) return false;
        if (JamFields.Covering(vehicle) is not { } field) return true;
        float dx = vehicle.DrawPos.x - field.centre.x, dz = vehicle.DrawPos.z - field.centre.z;
        double jammer = Math.Sqrt(dx * dx + dz * dz);
        if (BurnThroughRule.SeesThrough(targetCells, jammer, field.jamRadius))
        {
            if (Seen.Wants("vehicles.radar-burn-through", vehicle))
                Seen.Note("vehicles.radar-burn-through", vehicle, targetCells.ToString("0") + " cells, " + BurnThroughRule.Range(jammer, field.jamRadius).ToString("0") + " through the jamming");
            return true;
        }
        JamFields.Jams(vehicle, RadarQuantity);
        return false;
    }

    /// <summary>Whether one of the avionics capabilities works now: carried, its part sound enough and powered.</summary>
    public static bool Works(VehiclePawn? vehicle, string quantity) => Works(vehicle, quantity, true);

    /// <summary>
    /// Whether the warning receiver hears a radar or a launcher this thing stands for (slice 26 of the 6 Dec 2026 round; FDP6): as
    /// <see cref="Works"/>, except that inside a hostile jamming field on the same map it still hears one within its one-way burn-through
    /// range (<see cref="BurnThroughRule.HeardRange"/>, the rules' <c>warningReceiverBurnThrough</c> times the jammer's distance), where before
    /// it heard nothing. Without a thing on the same map, as <see cref="Works"/>.
    /// </summary>
    public static bool WarningHears(VehiclePawn vehicle, Thing? from)
    {
        if (from is not { Spawned: true } || !vehicle.Spawned || from.Map != vehicle.Map || JamFields.Covering(vehicle) is not { } field)
            return Works(vehicle, WarningQuantity);
        if (!Works(vehicle, WarningQuantity, false)) return false;
        float dx = vehicle.DrawPos.x - field.centre.x, dz = vehicle.DrawPos.z - field.centre.z;
        double jammer = Math.Sqrt(dx * dx + dz * dz);
        double radar = (from.DrawPos - vehicle.DrawPos).MagnitudeHorizontal();
        if (BurnThroughRule.HeardThrough(radar, jammer, field.jamRadius, Rules.warningReceiverBurnThrough))
        {
            if (Seen.Wants("vehicles.warning-burn-through", vehicle))
                Seen.Note("vehicles.warning-burn-through", vehicle, radar.ToString("0") + " cells, heard within " +
                    BurnThroughRule.HeardRange(jammer, field.jamRadius, Rules.warningReceiverBurnThrough).ToString("0"), null,
                    new[] { new KeyValuePair<string, double>("cells", radar), new KeyValuePair<string, double>("jammerCells", jammer) });
            return true;
        }
        JamFields.Jams(vehicle, WarningQuantity);
        return false;
    }

    /// <summary>
    /// Whether the radar system itself works, jamming and standby aside: what a built-in radar needs to transmit (Framework 0.548.1). Being
    /// jammed blinds a radar but does not stop it sending, and standby is decided from this, so neither may be asked here: asking them made
    /// "transmitting" ask the map's emitters, which ask "transmitting" again, a loop that overflowed the stack on loading a save.
    /// </summary>
    /// <param name="buildSystems">False for a reader that runs inside the emitter list (Framework 0.552.0): building the systems there asks the radio net,
    /// which asks the emitter list again. Unbuilt, the set counts as not working until the vehicle's first tick builds them.</param>
    internal static bool RadarSetWorks(VehiclePawn vehicle, bool buildSystems = true)
    {
        if (Systems(vehicle) is not { Usable: true } comp) return false;
        if (!buildSystems && !comp.StatesBuilt) return false;
        _ = comp.States;
        return comp.TryGetQuantity(RadarQuantity, out float value) && value >= WorkingFrom;
    }

    static bool Works(VehiclePawn? vehicle, string quantity, bool jamming)
    {
        if (Systems(vehicle) is not { Usable: true } comp) return false;
        // Framework 0.316.0: dispensers that come with an upgrade work only once it is fitted.
        if (quantity == CountermeasuresQuantity && !CarriesCountermeasures(vehicle)) return false;
        // Inside a hostile jamming field, a radar and a warning receiver are blinded (Framework 0.225.0, JamFields).
        if (jamming && JamFields.Jams(vehicle!, quantity)) return false;
        // Slice 11 of the 6 Dec 2026 round (RMV8): a carried radar on standby sees nothing.
        if (quantity == RadarQuantity && CarriedRadars.OnStandby(vehicle!)) return false;
        if (quantity == RadarQuantity && jamming && AimedJamming.ThroughCells(vehicle!) != null) return false;
        // Built first if nothing has looked yet (Framework 0.120.5, fault-read A6): another faction's systems are made on first look, so its
        // receiver read as broken, and its dodge was cut, until it was hit or the player selected it.
        _ = comp.States;
        return comp.TryGetQuantity(quantity, out float value) && value >= WorkingFrom;
    }

    static PhobosVehicleSystemDef? avionicsDef;

    /// <summary>Whether the aircraft carries a capability by its avionics figure, its loadout's fit or a fitted kit (aircraft service-life
    /// upgrades), whatever its state.</summary>
    public static bool CarriesFigure(VehiclePawn? vehicle, string parameter)
    {
        if (Systems(vehicle) is not { Usable: true } comp) return false;
        avionicsDef ??= DefDatabase<PhobosVehicleSystemDef>.GetNamedSilentFail("PhobosVehicleSystem_Avionics");
        return avionicsDef != null && comp.ContextOf(avionicsDef)?.Parameter(parameter) >= 0.5f;
    }

    /// <summary>Whether the aircraft carries the capability at all (whatever its state).</summary>
    public static bool Carries(VehiclePawn? vehicle, Func<AvionicsFit, bool> capability) =>
        Systems(vehicle)?.Props.loadout?.avionics is { } fit && capability(fit);

    /// <summary>
    /// Whether this aircraft carries chaff and flare dispensers (Framework 0.316.0): its loadout's, and, where they come only with an upgrade
    /// node (<see cref="AvionicsFit.countermeasuresByUpgrade"/>), that node fitted.
    /// </summary>
    public static bool CarriesCountermeasures(VehiclePawn? vehicle) =>
        Systems(vehicle)?.Props.loadout?.avionics is { countermeasures: true } fit
        && (!fit.countermeasuresByUpgrade || vehicle!.GetStatValue(AircraftUpgradeDefOf.Phobos_Countermeasures) > 0f);

    /// <summary>How the aircraft looks to an air defence: its loadout's figures, or the rules' defaults.</summary>
    public static AirTrackSpec Track(VehiclePawn? vehicle) => Systems(vehicle)?.Props.loadout?.avionics?.airTrack ?? DefaultTrack;

    static readonly AirTrackSpec DefaultTrack = new();

    /// <summary>Whether an aircraft that cruises high must fly low now, its oxygen out (A14).</summary>
    public static bool FliesLow(VehiclePawn? vehicle) =>
        Carries(vehicle, fit => fit.cruisesHigh) && !Works(vehicle, OxygenQuantity);

    /// <summary>The height an air defence sees the aircraft cruise at, metres: the leg's own where the cruising height between tiles governs it
    /// (Framework 0.141.0), so what it burns and what a radar sees agree; else its track's figure, low without oxygen (A14).</summary>
    public static double TrackCruiseMetres(VehiclePawn? vehicle, AirTrackSpec spec, out bool low)
    {
        if (GlideMetres(vehicle) is { } gliding)
        {
            low = false;
            return gliding;
        }
        if (CruiseHeight.Current(vehicle) is { } leg)
        {
            low = false;
            return leg.HeightMetres;
        }
        low = FliesLow(vehicle);
        return spec.cruiseMetres;
    }

    /// <summary>
    /// The height it flies over the ground of a tile, metres (UA10, Framework 0.569.0): where the cruising height between tiles governs it, the
    /// leg's height less that tile's ground, since a leg's height is over the sea; else its track's own figure, which is over the ground already,
    /// low without oxygen; gliding with no engine, the height it still has (Framework 0.979.0). One place for every reader: enemy radars, our radars, the flight's radios and its jammer pods. Before it, the
    /// enemy's radars took the leg's height over the sea as height over the ground, and the others took a track's figure less the ground.
    /// </summary>
    public static double MetresOverGround(VehiclePawn? vehicle, PlanetTile tile)
    {
        if (GlideMetres(vehicle) is { } gliding) return Math.Max(0.0, gliding - Phobos.Framework.WorldMap.TileAir.ElevationMetres(tile));
        if (CruiseHeight.Current(vehicle) is { } leg) return Math.Max(0.0, leg.HeightMetres - Phobos.Framework.WorldMap.TileAir.ElevationMetres(tile));
        AirTrackSpec spec = Track(vehicle);
        if (CruiseHeight.FollowsTerrain(vehicle)) return Math.Min(spec.lowCruiseMetres, CruiseRule.TerrainFollowingMetres);
        return FliesLow(vehicle) ? spec.lowCruiseMetres : spec.cruiseMetres;
    }

    /// <summary>The height over the sea of one gliding between places, metres, or null.</summary>
    static double? GlideMetres(VehiclePawn? vehicle) =>
        vehicle?.ParentHolder is AerialVehicleInFlight flight && WorldGlide.Of(flight) is { } glide ? glide.MetresNow(flight) : null;

    // ---- Countermeasures (A16) ----

    /// <summary>The dispensers' magazine (Framework 0.180.0), settled at its first look: a save's cargo cartridges moved in, another faction's
    /// aircraft stocked. Null where the aircraft carries no dispensers.</summary>
    public static CompPhobosDispensers? Magazine(VehiclePawn? vehicle)
    {
        CompPhobosDispensers? magazine = vehicle?.GetComp<CompPhobosDispensers>();
        // An aircraft loaded in flight has not spawned yet: it settles here, so a save's cargo cartridges still answer this leg's shots.
        magazine?.Settle();
        // Framework 0.480.0 (ACM16): with the author's own suite fitted the magazine is not offered, and what it held goes back to the cargo.
        magazine?.ReturnSurplus();
        return magazine;
    }

    /// <summary>Countermeasure cartridges loaded in the dispensers' magazine (Framework 0.180.0; the aircraft's cargo before).</summary>
    /// Framework 0.480.0 (ACM16): where Potemkin Villager's own suite is fitted, his flares are the one stock, and this is his count.
    public static int Cartridges(VehiclePawn? vehicle) => AuthorFlares.Fitted(vehicle) ? AuthorFlares.Count(vehicle) : Magazine(vehicle)?.Held ?? 0;

    /// <summary>Whether the dispensers would fire a salvo now: they work and a salvo's cartridges are aboard.</summary>
    public static bool CanDispense(VehiclePawn? vehicle) =>
        Works(vehicle, CountermeasuresQuantity) && Cartridges(vehicle) >= SalvoCartridges(vehicle);

    /// <summary>Whether this aircraft's salvo is the long programme (its avionics say so).</summary>
    public static bool LongProgramme(VehiclePawn? vehicle) =>
        vehicle != null && (vehicle.GetComp<CompPhobosDispensers>()?.Props.longProgramme == true || Rules.longProgrammeVehicles.Contains(vehicle.def.defName));

    /// <summary>The cartridges one salvo of this aircraft's programme uses (Framework 0.479.0): one cartridge, one flare or chaff bundle.</summary>
    public static int SalvoCartridges(VehiclePawn? vehicle) =>
        AuthorFlares.Fitted(vehicle) ? AuthorFlares.PerSalvo(vehicle)
        : Math.Max(1, LongProgramme(vehicle) ? Rules.longProgrammeCartridges : Rules.shortProgrammeCartridges);

    /// <summary>How long this aircraft's programme takes to release, seconds.</summary>
    public static float SalvoProgrammeSeconds(VehiclePawn? vehicle) =>
        Math.Max(0f, LongProgramme(vehicle) ? Rules.longProgrammeSeconds : Rules.shortProgrammeSeconds);

    /// <summary>How many of a salvo's cartridges are flares, the rest chaff.</summary>
    public static int SalvoFlares(VehiclePawn? vehicle) =>
        AuthorFlares.Fitted(vehicle) ? SalvoCartridges(vehicle) : FlareRule.Flares(SalvoCartridges(vehicle), Rules.programmeFlareShare);

    /// <summary>Fires one salvo: takes its cartridges from the magazine. False, and nothing taken, when it cannot.</summary>
    public static bool SpendSalvo(VehiclePawn vehicle)
    {
        if (!CanDispense(vehicle)) return false;
        bool his = AuthorFlares.Fitted(vehicle);
        if (his)
        {
            // Framework 0.480.0 (ACM16): his flares are the one stock; on the world map (he has no side there) a salvo is his salvo.
            if (!AuthorFlares.Spend(vehicle)) return false;
            RememberSalvo(vehicle);
            if (Seen.Wants("aircraft.author-flares-spent", vehicle)) Seen.Note("aircraft.author-flares-spent", vehicle, AuthorFlares.Count(vehicle) + " left");
            if (!vehicle.Spawned) VehicleMotionFx.WorldSalvo(vehicle);
            return true;
        }
        if (Magazine(vehicle) is not { } magazine || !magazine.Spend(SalvoCartridges(vehicle))) return false;
        RememberSalvo(vehicle);
        Seen.Note("aircraft.countermeasures-salvo", vehicle);
        // Framework 0.326.0: fired over a map, the salvo is seen, flares and chaff. Framework 0.479.0 (ACM8): over the world map, a brief
        // flash on the aircraft's world icon.
        if (vehicle.Spawned) VehicleMotionFx.Salvo(vehicle);
        else VehicleMotionFx.WorldSalvo(vehicle);
        return true;
    }

    /// <summary>
    /// Whether a fitted infrared jammer works now (Framework 0.150.0; the Osprey's upgrade): it is cued by the missile warning receiver, so it
    /// works while that does, and it never runs out of anything. It acts on infrared missiles only, so it cuts the chance to hit, not a radar's
    /// lock-on time. Since Framework 0.1010.0 it needs its load's power too: before, it worked on with its power cut or its battery flat.
    /// </summary>
    public static bool JammerWorks(VehiclePawn? vehicle) =>
        vehicle != null && vehicle.GetStatValue(AircraftUpgradeDefOf.Phobos_InfraredJammer) > 0f && Works(vehicle, WarningQuantity)
        && Systems(vehicle) is { } comp && comp.LoadPowers(InfraredJammerLoad);

    /// <summary>The load an aircraft's loadout names for its infrared jammer.</summary>
    const string InfraredJammerLoad = "infraredJammer";

    /// <summary>The factor countermeasures put on an air defence's chance to hit this aircraft on the world map: dispensers with cartridges,
    /// or a working infrared jammer, which needs none.</summary>
    public static float HitChanceFactor(VehiclePawn vehicle)
    {
        PhobosAirCombatRulesDef rules = Rules;
        bool jammer = JammerWorks(vehicle);
        if (jammer) Seen.Note("aircraft.jammer-cover", vehicle);
        // Framework 0.482.0 (ACM13): the dispensers no longer stand here as a factor for as long as cartridges last; each missile launched
        // has its own lure roll by the salvo fired at it (WorldLureFactor, LureRule). The infrared jammer, which needs no cartridges, keeps it.
        float factor = jammer ? (float)AirCombatRule.HitChanceFactor(true, true, Works(vehicle, WarningQuantity), rules.hitChanceFactorCued, rules.hitChanceFactorLate) : 1f;
        // A radar jammer, a pod or her own, deceives the defence's radar as well (Framework 0.226.0).
        return EcmPod.Works(vehicle) ? factor * rules.ecmPodHitChanceFactor : factor;
    }

    // ---- Luring (Framework 0.482.0; slice 12 of the 6 Dec 2026 round, ACM9 to ACM13) ----

    sealed class SalvoMemory
    {
        public int tick = -999999;
        public int flares;
        public int chaff;
        public bool cued;
    }

    static readonly ConditionalWeakTable<VehiclePawn, SalvoMemory> lastSalvo = new();

    /// <summary>Remembers what the salvo just fired held, and whether the warning receiver cued it, for the lure rolls that meet it.</summary>
    static void RememberSalvo(VehiclePawn vehicle)
    {
        SalvoMemory memory = lastSalvo.GetOrCreateValue(vehicle);
        int cartridges = SalvoCartridges(vehicle), flares = SalvoFlares(vehicle);
        memory.tick = Find.TickManager.TicksGame;
        memory.flares = flares;
        memory.chaff = Math.Max(0, cartridges - flares);
        memory.cued = AircraftSensors.Warned(vehicle, Works(vehicle, WarningQuantity), "salvo");
    }

    /// <summary>The chance the last salvo, fired within <paramref name="withinTicks"/>, lures a guided weapon of this seeker (LureRule).</summary>
    public static double LureChance(VehiclePawn vehicle, SeekerKind seeker, int withinTicks)
    {
        if (!lastSalvo.TryGetValue(vehicle, out SalvoMemory? memory) || Find.TickManager.TicksGame - memory.tick > withinTicks) return 0.0;
        PhobosAirCombatRulesDef rules = Rules;
        // Framework 0.931.0 (JS6): an open afterburner outshines her flares. Framework 0.1000.0 (GP1): shields over her exhausts help them.
        bool byHeat = seeker == SeekerKind.Heat;
        double heat = byHeat ? AircraftSignature.EngineHeat(vehicle) : 1.0, hidden = byHeat ? AircraftSignature.HeatHidden(vehicle) : 0.0;
        double Chance(double hides) =>
            LureRule.Chance(seeker, memory.flares, memory.chaff, memory.cued, rules.lurePerFlare, rules.lurePerChaff, rules.lureLateFactor, heat, hides);
        double chance = Chance(hidden);
        if (hidden > 0.0 && Seen.Wants("aircraft.heat-hidden", vehicle))
            Seen.Note("aircraft.heat-hidden", vehicle, values: new List<KeyValuePair<string, double>>
            {
                new("hidden", hidden), new("flares", memory.flares), new("chance", chance), new("without", Chance(0.0)),
            });
        if (heat > SignatureRule.FlareOutshines && Seen.Wants("aircraft.flares-outshone", vehicle))
            Seen.Note("aircraft.flares-outshone", vehicle, values: new List<KeyValuePair<string, double>> { new("heat", heat), new("flares", memory.flares), new("chance", chance) });
        return chance;
    }

    /// <summary>The chance the last salvo's flares, fired within <paramref name="withinTicks"/>, draw an unguided rocket (ACM12).</summary>
    public static double RocketLureChance(VehiclePawn vehicle, int withinTicks) =>
        lastSalvo.TryGetValue(vehicle, out SalvoMemory? memory) && Find.TickManager.TicksGame - memory.tick <= withinTicks
            ? LureRule.RocketChance(memory.flares, Rules.rocketLurePerFlare) : 0.0;

    /// <summary>On the world map (ACM13): the chance a missile of this seeker, launched at the aircraft, is lured by the salvo fired at its launch.</summary>
    public static double WorldLureChance(VehiclePawn vehicle, SeekerKind seeker) => LureChance(vehicle, seeker, Rules.worldLureTicks);

    /// <summary>The same as a factor on a hit chance, for another mod's air defence that multiplies factors (The Dead Man's Switch's).</summary>
    public static float WorldLureFactor(VehiclePawn vehicle, SeekerKind seeker) => (float)LureRule.HitFactor(WorldLureChance(vehicle, seeker));

    /// <summary>Whether this aircraft fires a salvo by itself when shot at on a map (ACM9): the player's by its switch, off to start; any other
    /// faction's always.</summary>
    public static bool AutoDispenses(VehiclePawn vehicle) =>
        vehicle.Faction != Faction.OfPlayer || vehicle.GetComp<CompPhobosDispensers>() is { Automatic: true };

    /// <summary>A shot was launched at the aircraft on a map: with automatic dispensing, a salvo goes, unless one is already in the air.</summary>
    public static void AutoSalvo(VehiclePawn vehicle)
    {
        if (!AutoDispenses(vehicle) || !HasMapSalvo(vehicle) || MapSalvoRefusal(vehicle, true) != null) return;
        MapSalvo(vehicle, true);
        if (Seen.Wants("aircraft.auto-salvo", vehicle)) Seen.Note("aircraft.auto-salvo", vehicle, Cartridges(vehicle) + " left");
    }

    /// <summary>The factor chaff puts on the time a fire-control radar needs to lock on to this aircraft.</summary>
    public static float LockTimeFactor(VehiclePawn vehicle)
    {
        PhobosAirCombatRulesDef rules = Rules;
        float factor = (float)AirCombatRule.LockTimeFactor(Works(vehicle, CountermeasuresQuantity), Cartridges(vehicle) >= SalvoCartridges(vehicle),
            Works(vehicle, WarningQuantity), rules.lockTimeFactorCued);
        // A radar jammer, a pod or her own, makes the lock take longer (Framework 0.226.0).
        return EcmPod.Works(vehicle) ? factor * rules.ecmPodLockTimeFactor : factor;
    }

    // ---- The warning receiver (AD2) ----

    public enum Warning
    {
        Tracked,
        LockedOn,
        Launched,
    }

    static readonly ConditionalWeakTable<VehiclePawn, Dictionary<Warning, int>> lastWarned = new();

    /// <summary>
    /// Tells the player what the warning receiver heard, if the aircraft is theirs and the receiver works; a warning of one kind is not
    /// repeated within the rules' hours. On a launch the crew fires chaff and flares (spent here, once per shot), and the message says so.
    /// </summary>
    public static void Heard(AerialVehicleInFlight flight, Warning warning, string site)
    {
        VehiclePawn? vehicle = flight?.Vehicle;
        if (vehicle == null) return;
        bool launched = warning == Warning.Launched;
        // Framework 0.939.0 (JS10): a launch is seen by its flare too, by an aircraft with a heat warning or a launch warner, whatever deafens its receiver.
        bool receiver = Works(vehicle, WarningQuantity) || launched && AircraftSensors.Warned(vehicle, false, "world");
        // Fired on the receiver's cue, or late, by eye, without it: either way a shot is answered while cartridges last.
        bool fired = launched && SpendSalvo(vehicle);
        // Spent without a receiver, the player still hears of it (Framework 0.120.5, fault-read A13): the cartridges went silently.
        if (fired && !receiver && vehicle.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosAirCombat_FiredByEye".Translate(vehicle.LabelShort.Named("VEHICLE")), new GlobalTargetInfo(flight), MessageTypeDefOf.NegativeEvent);
        }
        if (vehicle.Faction != Faction.OfPlayer || !receiver) return;
        // UA9: a crewless aircraft tracked by a hostile radar goes quiet by itself.
        if (warning != Warning.Launched) EmissionControl.Tracked(flight!, vehicle);
        // Framework 0.502.0 (ACM7): a launch is heard as the receiver's tone too.
        if (launched) LaunchWarning.OnWorld(vehicle);
        // Framework 0.138.0: the warning is the note's case, so tracking, lock-on and launch are each noted once a session.
        if (Seen.On) Seen.Note("aircraft.warning-receiver", vehicle, warning.ToString(), warning.ToString());
        Dictionary<Warning, int> last = lastWarned.GetOrCreateValue(vehicle);
        int now = Find.TickManager.TicksGame;
        int cooldown = (int)(Rules.warningCooldownHours * GenDate.TicksPerHour);
        if (!launched && last.TryGetValue(warning, out int tick) && now - tick < cooldown) return;
        last[warning] = now;
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE");
        NamedArgument where = site.Named("SITE");
        string text = warning switch
        {
            Warning.Tracked => "PhobosAirCombat_WarnTracked".Translate(who, where),
            Warning.LockedOn => "PhobosAirCombat_WarnLockedOn".Translate(who, where),
            _ when fired => "PhobosAirCombat_WarnLaunchedFired".Translate(who, where),
            _ when CarriesCountermeasures(vehicle) => "PhobosAirCombat_WarnLaunchedNoCartridges".Translate(who, where),
            _ => "PhobosAirCombat_WarnLaunched".Translate(who, where),
        };
        MessageTypeDef type = warning == Warning.Tracked ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.ThreatBig;
        Messages.Message(text, new GlobalTargetInfo(flight), type, historical: false);
    }

    // ---- A hit in flight (AD3) ----

    /// <summary>
    /// An interceptor hit an aircraft in flight on the world map: the damage is shared out over its hit areas, as any hit is (people in
    /// seats there can be hurt too). The aircraft flies on, damaged, unless it can no longer fly: its controls below the launch floor, every
    /// engine out or its airframe failed. Then it comes down at a crash site (owner, 17 Nov 2026: "down only if unflyable"); since Framework
    /// 0.979.0 the player's own, with only its engines gone, glides down instead (<see cref="WorldGlide"/>). Its crew may be short of breath if its oxygen failed at height (the player's setting).
    /// </summary>
    public static void Intercepted(AerialVehicleInFlight flight, Faction? by)
    {
        VehiclePawn? vehicle = flight?.Vehicle;
        if (vehicle == null || flight!.Destroyed || WorldGlide.Lost(flight)) return;
        PhobosAirCombatRulesDef rules = Rules;
        CompPhobosVehicleSystems? comp = Systems(vehicle);
        bool oxygenBefore = Works(vehicle, OxygenQuantity);
        bool high = Carries(vehicle, fit => fit.cruisesHigh) && oxygenBefore;

        (int hits, double each) = AirCombatRule.SplitDamage(rules.interceptDamage, rules.interceptHits);
        DamageDef damage = rules.interceptDamageDef ?? DamageDefOf.Bomb;
        // Framework 0.120.5 (fault-read A2): under Combat Extended the penetration is on its scale (MPa for a blast), as armour-worthy as its
        // own blasts of the same damage (CombatExtendedRules, as cook-off does). The Def's figure is on the game's scale, and against CE's
        // armour every hit was deflected: the Harrier could never be brought down there.
        float penetration = OptionalMods.IsActive(OptionalMods.CombatExtended)
            ? CombatExtendedRules.BlastPenetrationForDamage(UnityEngine.Mathf.RoundToInt((float)each), true)
            : rules.interceptArmourPenetration;
        IntVec2 size = vehicle.VehicleDef.Size;
        for (int i = 0; i < hits; i++)
        {
            var cell = new IntVec2(Rand.RangeInclusive(-(size.x - 1) / 2, size.x / 2), Rand.RangeInclusive(-(size.z - 1) / 2, size.z / 2));
            vehicle.statHandler.TakeDamage(new DamageInfo(damage, (float)each, penetration), cell);
        }
        comp?.UpdateNow(evenIfNoTimePassed: true);
        Seen.Note("aircraft.hit-in-flight", vehicle, by?.Name);

        if (high && !Works(vehicle, OxygenQuantity)) Hypoxia(vehicle);

        float control = vehicle.GetStatValue(VehicleStatDefOf.FlightControl);
        (int working, int engines) = comp?.Powertrain?.Engines() ?? (1, 1);
        bool airframeFailed = vehicle.GetStatValue(VehicleStatDefOf.BodyIntegrity) < rules.airframeFailsBelow;
        bool staysUp = AirCombatRule.StaysUp(control, working, engines, airframeFailed);
        NamedArgument who = vehicle.LabelShort.Named("VEHICLE");
        NamedArgument whom = (by?.Name ?? "PhobosAirCombat_Unknown".Translate().Resolve()).Named("FACTION");
        if (staysUp)
        {
            if (vehicle.Faction == Faction.OfPlayer)
            {
                Messages.Message("PhobosAirCombat_HitFliesOn".Translate(who, whom), new GlobalTargetInfo(flight), MessageTypeDefOf.NegativeEvent);
            }
            return;
        }
        if (WorldGlide.On && comp != null && vehicle.Faction == Faction.OfPlayer && control >= AirCombatRule.LeastFlightControl && !airframeFailed)
        {
            // Framework 0.979.0 (AM1): it still answers and holds together, so it glides; hit again on the way down, it glides on.
            if (WorldGlide.Of(flight) == null) WorldGlide.Begin(flight, comp, EngineStop.Wrecked, by);
            else Messages.Message("PhobosAirCombat_HitGlidesOn".Translate(who, whom), new GlobalTargetInfo(flight), MessageTypeDefOf.NegativeEvent);
            return;
        }
        string why = airframeFailed ? "PhobosAirCombat_DownAirframe".Translate(whom).Resolve()
            : working <= 0 && engines > 0 ? "PhobosAirCombat_DownEngines".Translate(whom).Resolve()
            : "PhobosAirCombat_DownControls".Translate(whom).Resolve();
        Seen.Note("aircraft.shot-down", vehicle, why);
        // Vehicle Framework's own crash: a site with the wreck and its crew, as when an aircraft runs out of fuel. At the end of the tick, since the
        // flight's own tick goes on after a shot found in it, with no aircraft left in it (Framework 0.979.0).
        WorldGlide.Lose(flight, why);
    }

    /// <summary>The crew's oxygen failed at height (A14): each person aboard is short of breath for a while, if the player chose it.</summary>
    static void Hypoxia(VehiclePawn vehicle)
    {
        PhobosAirCombatRulesDef rules = Rules;
        if (!VehicleSystemsMod.Settings.altitudeHypoxia || rules.hypoxiaHediff == null) return;
        int count = 0;
        foreach (Pawn pawn in vehicle.AllPawnsAboard)
        {
            if (pawn.Dead || pawn.health == null || !pawn.RaceProps.IsFlesh) continue;
            Hediff hediff = pawn.health.GetOrAddHediff(rules.hypoxiaHediff);
            hediff.Severity = UnityEngine.Mathf.Max(hediff.Severity, rules.hypoxiaSeverity);
            count++;
        }
        if (count == 0) return;
        if (Seen.Wants("aircraft.altitude-hypoxia", vehicle)) Seen.Note("aircraft.altitude-hypoxia", vehicle, count.ToString());
        if (vehicle.Faction == Faction.OfPlayer)
        {
            Messages.Message("PhobosAirCombat_Hypoxia".Translate(vehicle.LabelShort.Named("VEHICLE")), MessageTypeDefOf.NegativeHealthEvent);
        }
    }

    // ---- Evasion on a map (A12 and the Harrier's salvo) ----

    static readonly ConditionalWeakTable<VehiclePawn, StrongBox<int>> salvoUntil = new();

    static readonly List<Func<VehiclePawn, bool>> mapSalvoVehicles = new();

    /// <summary>A tie-in names the vehicles whose dodge chance a salvo on a map adds to (the Harrier's, through D'thorga Patches): only they get
    /// the button, since a salvo does nothing where no dodge chance exists.</summary>
    public static void RegisterMapSalvo(Func<VehiclePawn, bool> vehicles)
    {
        if (vehicles != null && !mapSalvoVehicles.Contains(vehicles)) mapSalvoVehicles.Add(vehicles);
    }

    /// <summary>Whether this vehicle gets the salvo button: it carries dispensers of ours. Since Framework 0.482.0 (ACM15) every such aircraft
    /// does, as a salvo lures what comes for it; before, only one whose dodge a salvo added to.</summary>
    public static bool HasMapSalvo(VehiclePawn vehicle)
    {
        // Framework 0.480.0 (ACM16): his own button is the aircraft's one.
        if (AuthorFlares.Fitted(vehicle)) return false;
        return CarriesCountermeasures(vehicle);
    }

    /// <summary>Whether a salvo fired on a map still covers the aircraft.</summary>
    public static bool SalvoActive(VehiclePawn vehicle) =>
        salvoUntil.TryGetValue(vehicle, out StrongBox<int>? until) && Find.TickManager.TicksGame < until.Value;


    /// <summary>How long a salvo fired from the map covers the aircraft, in ticks (Framework 0.482.0, ACM12): while its flares are in the air,
    /// its programme and then a flare's burn.</summary>
    public static int SalvoTicks(VehiclePawn vehicle) =>
        Math.Max(1, (int)Math.Round((SalvoProgrammeSeconds(vehicle) + PhobosRulesDef.Current<PhobosVehicleFxRulesDef>().flareSeconds) * GenTicks.TicksPerRealSecond));

    /// <summary>The same in seconds at normal speed, for its button's text.</summary>
    public static int SalvoSeconds(VehiclePawn vehicle) => Math.Max(1, (int)Math.Round(SalvoTicks(vehicle) / (double)GenTicks.TicksPerRealSecond));

    /// <summary>The cartridges' own picture, for the salvo button; if it cannot be found, our switch icon, never the game's red cross.</summary>
    public static UnityEngine.Texture2D CartridgeIcon =>
        KitIcons.Or(Rules.cartridgeDef?.uiIcon, SystemIcons.Switch);

    /// <summary>The salvo button's action: fires, and says what it did or why it could not.</summary>
    public static void MapSalvoNow(VehiclePawn vehicle, bool airborne)
    {
        if (MapSalvo(vehicle, airborne) is { } refusal)
        {
            Messages.Message(refusal, vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Messages.Message("PhobosAirCombat_SalvoFired".Translate(vehicle.LabelShort.Named("VEHICLE"), Cartridges(vehicle).Named("LEFT")), vehicle,
            MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>Fires a salvo on a map: a few seconds' extra dodge. Why it cannot, as a translated reason, or null when it fired.</summary>
    public static string? MapSalvo(VehiclePawn vehicle, bool airborne)
    {
        if (MapSalvoRefusal(vehicle, airborne) is { } refusal) return refusal;
        SpendSalvo(vehicle);
        salvoUntil.GetOrCreateValue(vehicle).Value = Find.TickManager.TicksGame + SalvoTicks(vehicle);
        Seen.Note("aircraft.map-salvo", vehicle);
        return null;
    }

    /// <summary>Why a salvo cannot be fired on a map now, or null.</summary>
    public static string? MapSalvoRefusal(VehiclePawn vehicle, bool airborne)
    {
        if (!airborne) return "PhobosAirCombat_SalvoNotAirborne".Translate(vehicle.LabelShort.Named("VEHICLE"));
        if (!Works(vehicle, CountermeasuresQuantity)) return "PhobosAirCombat_SalvoDispensersOut".Translate(vehicle.LabelShort.Named("VEHICLE"));
        if (Cartridges(vehicle) < SalvoCartridges(vehicle)) return "PhobosAirCombat_SalvoNoCartridges".Translate(vehicle.LabelShort.Named("VEHICLE"));
        if (SalvoActive(vehicle)) return "PhobosAirCombat_SalvoAlready".Translate(vehicle.LabelShort.Named("VEHICLE"));
        return null;
    }

    /// <summary>
    /// An aircraft's chance to dodge a shot on a map (A12 with the salvo): its author's figure, scaled by how well its controls answer and by
    /// its warning receiver, plus a salvo's bonus while it lasts. A vehicle without our systems keeps its author's figure.
    /// </summary>
    public static float Evasion(VehiclePawn vehicle, float authorsChance) => Evasion(vehicle, authorsChance, null);

    /// <summary>The same, for a shot from <paramref name="launcher"/>: inside a jamming field, its warning receiver still hears one close
    /// enough (slice 26 of the 6 Dec 2026 round, FDP6; <see cref="WarningHears"/>).</summary>
    public static float Evasion(VehiclePawn vehicle, float authorsChance, Thing? launcher)
    {
        if (authorsChance <= 0f || Systems(vehicle) is not { Usable: true }) return authorsChance;
        PhobosAirCombatRulesDef rules = Rules;
        bool carriesWarning = Carries(vehicle, fit => fit.warning);
        bool warning = !carriesWarning || AircraftSensors.Warned(vehicle, WarningHears(vehicle, launcher), "dodge");
        float control = vehicle.GetStatValue(VehicleStatDefOf.FlightControl);
        float bonus = SalvoActive(vehicle) ? rules.mapSalvoEvasionBonus : 0f;
        float chance = (float)AirCombatRule.Evasion(authorsChance, control, warning, rules.noWarningEvasionFactor, bonus, Math.Max(rules.evasionCap, authorsChance));
        chance *= LopsidedThrust(vehicle);
        if (chance < authorsChance && Seen.Wants("aircraft.evasion-reduced", vehicle)) Seen.Note("aircraft.evasion-reduced", vehicle, chance.ToString("0.00"));
        return chance;
    }

    /// <summary>
    /// What lopsided thrust leaves of a twin jet's dodge (Framework 0.247.0, per-engine realism step 2): its loadout's yaw figure against the
    /// difference between its engines' outputs. 1 for anything but a twin with a figure, or with the setting off.
    /// </summary>
    public static float LopsidedThrust(VehiclePawn vehicle)
    {
        if (!VehicleSystemsMod.Settings.lopsidedThrust || Systems(vehicle) is not { Usable: true } comp) return 1f;
        if (comp.Props.loadout is not { engineOutYaw: > 0f } loadout || comp.Powertrain is not { } train) return 1f;
        // Framework 0.254.0: any number of engines, by where each sits (a four-engined aircraft by wing).
        float factor = (float)AirCombatRule.LopsidedThrust(loadout.engineOutYaw, train.ThrustAsymmetry());
        if (factor < 1f && Seen.Wants("aircraft.lopsided-thrust", vehicle))
        {
            Seen.Note("aircraft.lopsided-thrust", vehicle, null, null, new[] { new KeyValuePair<string, double>("factor", factor) });
        }
        return factor;
    }
}

/// <summary>
/// Reasons another mod's state may refuse an aircraft's take-off (Framework 0.119.0; AD7: an air defence on alert closes its airspace). A tie-in
/// registers a check; the launch check every launch path and the launch button ask reads them after our own systems'. A check that throws is
/// dropped for the session, with one error.
/// </summary>
public static class LaunchChecks
{
    static readonly List<Func<VehiclePawn, string?>> checks = new();

    public static void Register(Func<VehiclePawn, string?> check)
    {
        if (check != null && !checks.Contains(check)) checks.Add(check);
    }

    /// <summary>The first registered refusal for this aircraft, or null.</summary>
    public static string? Refusal(VehiclePawn vehicle)
    {
        for (int i = 0; i < checks.Count; i++)
        {
            try
            {
                if (checks[i](vehicle) is { } refusal) return refusal;
            }
            catch (Exception error)
            {
                VehicleSystemsMod.Logger.Error("a launch check failed and is switched off until the game restarts: " + error);
                checks.RemoveAt(i--);
            }
        }
        return null;
    }
}

/// <summary>The Dead Man's Switch - Expedition, whose air defence our tie-in assembly joins (Framework 0.119.0).</summary>
public static class DmseTieIn
{
    public const string PackageId = "Aoba.DeadManSwitch.Expedition";
}
