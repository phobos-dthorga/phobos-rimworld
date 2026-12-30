using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Buildings;
using Phobos.Framework.Effects;
using Phobos.Framework.Items;
using Phobos.Framework.Work;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Radio;

/// <summary>A radio: a hand-held (worn apparel) or a base station (a powered building).</summary>
public class CompProperties_Radio : CompProperties, IPhobosTallProps
{
    /// <summary>A station stands to its own aerial's height (Radio 0.618.0, HM411); a hand-held or a set in a vehicle stands nowhere.</summary>
    double IPhobosTallProps.TallMetres => isStation ? antennaHeightMetres : 0.0;

    public List<BandDef> bands = new();
    public ModeDef? mode;
    public float transmitPowerWatts = 5f;
    public float noiseFigureDb = 8f;
    /// <summary>The built-in antenna: a hand-held's rubber duck, or a station's whip when no coax is connected.</summary>
    public float antennaGainDbi;
    /// <summary>The built-in antenna's gain on bands where it differs from <see cref="antennaGainDbi"/> (Radio 0.113.0, whips per band): a
    /// short whip on HF is far weaker on the low bands than the high, as an antenna building's <c>gainByBand</c> says.</summary>
    public List<BandGain> gainByBand = new();

    /// <summary>The built-in antenna's gain on a band, in dBi: its own figure there, else <see cref="antennaGainDbi"/>.</summary>
    public float GainOn(BandDef band)
    {
        foreach (var entry in gainByBand) if (entry.band == band) return entry.gainDbi;
        return antennaGainDbi;
    }
    public float antennaHeightMetres = 1.5f;
    /// <summary>Where a station's own mast has its top, in cells from the middle of its picture (x east, z north, facing north): its red light from 30 m
    /// stands there (Radio 0.618.0, HM412). None by default.</summary>
    public Vector3? mastTop;
    /// <summary>Its built-in antenna lies flat (Radio 0.545.0): a listening post's long wire. Whips and masts stand upright.</summary>
    public bool antennaHorizontal;

    /// <summary>These figures with a town's own bands, modems, power and mast (Radio 0.199.0; <see cref="Services.TownRadios"/>): a copy, so the Def's own stay as they are.</summary>
    internal CompProperties_Radio For(List<BandDef> itsBands, List<ModeDef> itsModems, float watts, float mastMetres)
    {
        var copy = (CompProperties_Radio)MemberwiseClone();
        copy.bands = itsBands;
        copy.modems = itsModems;
        copy.transmitPowerWatts = watts;
        copy.antennaHeightMetres = mastMetres;
        return copy;
    }

    /// <summary>An antenna of its own for the sky, in dBi, with round waves (Radio 0.155.0): an aircraft's, on its back. None by default.</summary>
    public float? skyGainDbi;
    /// <summary>Its sky antenna is set up by hand and pointed (Radio 0.169.0, SG6: the satellite manpack), so it works only at rest; on the move its radio has
    /// its whip alone.</summary>
    public bool skyAtRest;
    public bool isStation;
    /// <summary>
    /// A software radio's station, whose Waterfall tab always shows (the radio terminal); any other station shows it only while the
    /// setting "Show the waterfall on the radio desk" is on (Radio 0.6.0; the owner, 24 Nov 2026: "as a setting, disabled by default").
    /// </summary>
    public bool waterfallBuiltIn;
    /// <summary>
    /// How many channels a station has, each as wide as the rules' channel width (25 kHz), shared by radios taking turns (Radio
    /// 0.7.0; the channel ledger). A hand-held needs none of its own.
    /// </summary>
    public int channels = 1;
    /// <summary>
    /// What this radio's use of a station's channels counts as in the ledger (Radio 0.8.0): the local voice net when it names
    /// none. A station serves every kind; the kind's mode sets the channels one use takes and the radios that share it.
    /// </summary>
    public ChannelKindDef? channelKind;
    /// <summary>
    /// Whether this radio may pass a call on between world tiles by itself (Radio 0.22.0). Read only through <c>RelayNodes.CanRelay</c>.
    /// False by default (the owner's card of 26 Nov 2026: a relay between tiles needs a repeater, a duplexer): a vehicle relays with the
    /// repeater kit fitted, which its source declares; a relay mast's radio is one.
    /// </summary>
    public bool relays;
    /// <summary>
    /// Whether the radio has a Morse key of its own (Radio 0.86.0; docs/development/radio-hf-upgrades.md, the owner's card of 30 Nov 2026):
    /// the HF manpack, as real military manpacks have a key socket. A station gets its key as an upgrade instead
    /// (<see cref="Services.RadioUpgrades.HasMorseKey"/> reads both).
    /// </summary>
    public bool morseKey;
    /// <summary>A data modem of its own (Radio 0.89.0): the HF manpack sends and decodes weak-signal digital with no upgrade, as real military
    /// manpacks carry one.</summary>
    public bool digitalModem;
    /// <summary>A clock of its own synced to about a second (Radio 0.89.0): the manpack's GPS, so its digital needs no beacon monitor.</summary>
    public bool timeSynced;
    /// <summary>Data modems built in (Radio 0.142.0; docs/development/radio-data-links.md, DL8), beside the basic one its mode gives: a settlement's, a
    /// mail satellite's. A station of the colony's gets its own as upgrades.</summary>
    public List<ModeDef> modems = new();
    /// <summary>It only passes calls on and has no modem (Radio 0.142.0): a relay mast's radio, a voice satellite's repeater.</summary>
    public bool relayOnly;
    /// <summary>Every mode on its bands (Radio 0.89.0): a software radio, the radio terminal, has single sideband without the all-mode transceiver.</summary>
    public bool allMode;
    /// <summary>How much of computers' whistles its operator is spared, in dB (Radio 0.158.0): a whistle stands on one frequency, and a software
    /// radio shows it and tunes beside it. 0 for a set with no picture of the band. Authored.</summary>
    public float whistleCutDb;
    /// <summary>The highest SWR its own tuner matches (Radio 0.97.0): the HF station's built-in tuner, 3:1 (common, unverified); 0 for a set
    /// with none, which pays every mismatch.</summary>
    public float tunerMaxSwr;
    /// <summary>
    /// The radio's own gentle squelch as it engages (Radio 0.30.0; the owner, 27 Nov 2026: "a gentle squelch sound for each the vehicles,
    /// pawns, and base-stations whenever they engage the radios"): a hand-held or a vehicle's radio as it comes into touch with a station
    /// (RadioNetSounds), a station as it comes into use (its rare tick). Each kind of radio names its own, as each is its own speaker;
    /// none plays nothing.
    /// </summary>
    public SoundDef? engageSound;

    public CompProperties_Radio() => compClass = typeof(CompRadio);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (var error in base.ConfigErrors(parentDef)) yield return error;
        if (bands.Count == 0) yield return $"{parentDef.defName}: CompProperties_Radio needs at least one band";
        if (mode == null) yield return $"{parentDef.defName}: CompProperties_Radio needs a mode";
        if (transmitPowerWatts <= 0) yield return $"{parentDef.defName}: transmitPowerWatts must be positive";
        if (skyAtRest && skyGainDbi == null) yield return $"{parentDef.defName}: skyAtRest says how skyGainDbi works, and there is none";
        foreach (ModeDef modem in modems)
            if (modem?.modem == null) yield return $"{parentDef.defName}: {modem?.defName ?? "a modem"} carries no data (it has no modem)";
    }
}

public class CompRadio : ThingComp, IPhobosTall
{
    private const int RareTicks = 250;
    private bool transmitting;

    /// <summary>The set's squelch and static while the station is in use (Radio 0.16.0, S102); nothing saved, worked out again after a load.</summary>
    private readonly Phobos.Framework.Sounds.SustainedSound squelch = new();

    /// <summary>A station in use: in touch with someone, so it sends for the mode's duty cycle (the lamp and needle, Radio 0.6.0).</summary>
    public bool Transmitting => transmitting;

    Thing IPhobosTall.TallThing => parent;
    double IPhobosTall.TallMetres => ((IPhobosTallProps)Props).TallMetres;

    public CompProperties_Radio Props => (CompProperties_Radio)props;
    public ModeDef Mode => Props.mode!;

    // Standing orders (Radio 0.73.0; docs/development/radio-life-on-the-air.md, RN5): a station's only, saved, changed only through
    // RadioStandingOrders. Answering neighbours starts on (low risk); asking a trader in starts off (moderate: goodwill, and an ambush).
    public bool orderAnswerNeighbours = true;
    public bool orderAskTrader;
    public int orderTraderSilver = RadioStandingOrders.DefaultTraderSilver;
    // Radio 0.76.0 (RN16, RN17): send help to a call for help, and pass a sighting on so those who do not fight take cover. Both start on.
    public bool orderSendHelp = true;
    public bool orderPassSightings = true;

    // Radio 0.610.0 (SI6): what its intercept desk is set to listen for, changed only through ListeningDesks.
    private readonly Traffic.ListeningPlan listening = new();

    /// <summary>What its intercept desk is set to listen for (<see cref="Traffic.ListeningDesks"/>).</summary>
    internal Traffic.ListeningPlan Listening => listening;

    // Radio 0.334.0 (RD17): what other factions' direction finders have on a station of ours.
    private readonly EmitterHunt hunt = new();

    /// <summary>What other factions' direction finders have on this station (RD17; <see cref="JammerHunters"/>).</summary>
    internal EmitterHunt Hunt => hunt;

    public override void PostExposeData()
    {
        base.PostExposeData();
        if (!Props.isStation) return;
        hunt.Expose("PhobosRadioHuntTrail", "PhobosRadioHunter", "PhobosRadioHuntTold", "PhobosRadioHuntFixedUntil");
        listening.Expose();
        Scribe_Values.Look(ref orderAnswerNeighbours, "PhobosRadio_OrderAnswerNeighbours", true);
        Scribe_Values.Look(ref orderAskTrader, "PhobosRadio_OrderAskTrader");
        Scribe_Values.Look(ref orderTraderSilver, "PhobosRadio_OrderTraderSilver", RadioStandingOrders.DefaultTraderSilver);
        Scribe_Values.Look(ref orderSendHelp, "PhobosRadio_OrderSendHelp", true);
        Scribe_Values.Look(ref orderPassSightings, "PhobosRadio_OrderPassSightings", true);
        // Radio 0.130.0 (RE10): until when a tune-up holds, and who did it.
        Scribe_Values.Look(ref tunedUntil, "PhobosRadio_TunedUntil", -1);
        Scribe_Values.Look(ref tunedBy, "PhobosRadio_TunedBy");
        // Radio 0.248.0 (JAM8): where its nets sit in their bands, once the player moves them; -1 is the seeded place.
        Scribe_Values.Look(ref netPlace, "PhobosRadio_NetPlace", -1);
    }

    /// <summary>Radio 0.248.0 (JAM8): the place its nets sit at across their bands, set by <see cref="BandPlaces"/>; -1 for its seeded place.</summary>
    public int netPlace = -1;

    /// <summary>Radio 0.130.0 (RE10): until when a colonist's tune-up holds (ticks), and their name.</summary>
    public int tunedUntil = -1;
    public string? tunedBy;

    /// <summary>Whether a tune-up holds now.</summary>
    public bool Tuned => Props.isStation && Find.TickManager != null && tunedUntil > Find.TickManager.TicksGame;

    /// <summary>A colonist has tuned this station up (Radio 0.130.0, RE10): it gains a little for the rules' days.</summary>
    public void TuneUp(Pawn by)
    {
        tunedUntil = Find.TickManager.TicksGame + (int)(RadioRulesDef.Current.tuneDays * GenDate.TicksPerDay);
        tunedBy = by.LabelShort;
        if (parent.Spawned) Services.RadioNet.For(parent.Map).MarkDirty();
    }

    private readonly List<BandDef> bands = new();
    /// <summary>Whether <see cref="bands"/> holds the answer: a cache, not saved, worked out again after any comp signal (an upgrade fitted or
    /// taken off) and at a spawn (Radio 0.580.0: the list was filled again at every read).</summary>
    private bool bandsKept;

    /// <summary>
    /// The bands this set works through an antenna on its coax: its own, and any its fitted upgrades add (Radio 0.49.0: the aviation
    /// transceiver). Its built-in antenna works its own Def's bands, and a receive-only band's whip (<see cref="BuiltInBands"/>). Read when the net works its links out.
    /// </summary>
    public List<BandDef> Bands
    {
        get
        {
            if (!bandsKept)
            {
                RadioUpgrades.BandsOf(parent, Props.bands, bands);
                bandsKept = true;
            }
            if (bands.Count > Props.bands.Count && Seen.Wants("radio.aviation-bands", parent, "station") && AddsSendingBand(bands))
                Seen.Note("radio.aviation-bands", parent, bands.Count + " bands", "station");
            if (bands.Count > Props.bands.Count && RadioUpgrades.AnyHearsOnlyBand && Seen.Wants("radio.mf-receiver", parent) && AddsHearingBand(bands))
                Seen.Note("radio.mf-receiver", parent, bands.Count + " bands, the receive-only ones through an antenna on its coax: "
                    + string.Join(", ", bands.Where(band => band.upgradeHearsOnly && !Props.bands.Contains(band)).Select(static band => band.label)),
                    values: new[] { new KeyValuePair<string, double>("ownStillThere", Props.bands.Count(bands.Contains) == Props.bands.Count ? 1 : 0) });
            return bands;
        }
    }

    private bool AddsSendingBand(List<BandDef> all)
    {
        foreach (var band in all) if (!band.upgradeHearsOnly && !Props.bands.Contains(band)) return true;
        return false;
    }

    private bool AddsHearingBand(List<BandDef> all)
    {
        foreach (var band in all) if (band.upgradeHearsOnly && !Props.bands.Contains(band)) return true;
        return false;
    }

    /// <summary>
    /// The bands its built-in antenna works: its own Def's, and any receive-only band an upgrade adds that brings a small aerial of its own in the
    /// case (an upgrade setting <see cref="RadioUpgrades.ReceiveAerialGainDbi"/> on the set itself; the MF receiver had a ferrite rod until Radio
    /// 0.466.0, and now hears through the MF whip on a mast). The Def's own list when there is none.
    /// </summary>
    public List<BandDef> BuiltInBands
    {
        get
        {
            if (!RadioUpgrades.AnyHearsOnlyBand || parent.DefComp<Phobos.Framework.Upgrades.CompPhobosBuildingUpgrades>() == null
                || float.IsNaN(RadioUpgrades.Figure(parent, RadioUpgrades.ReceiveAerialGainDbi, float.NaN))) return Props.bands;
            List<BandDef>? withAerial = null;
            foreach (var band in Bands)
            {
                if (!band.upgradeHearsOnly || Props.bands.Contains(band)) continue;
                // A list of its own, as an end keeps the list it was given.
                withAerial ??= new List<BandDef>(Props.bands);
                withAerial.Add(band);
            }
            return withAerial ?? Props.bands;
        }
    }

    /// <summary>The kind this radio's use counts as in the channel ledger (Radio 0.8.0).</summary>
    public ChannelKindDef Kind => Props.channelKind ?? ChannelKindDef.LocalVoice;

    /// <summary>The pawn wearing this hand-held, or null for a station or an unworn radio.</summary>
    public Pawn? Wearer => (parent as Apparel)?.Wearer;

    /// <summary>
    /// Who the radio goes with: the wearer of a hand-held, the pawn a radio is built into (a vehicle; Radio 0.10.0), or the pawn
    /// carrying a hand-held in their inventory (Radio 0.67.0); null for a station or a radio lying about.
    /// </summary>
    public Pawn? Holder => Props.isStation ? null : HolderOf(parent);

    /// <summary>
    /// The pawn a radio thing goes with, as the net's links name it: a hand-held's wearer, the vehicle a radio is built into, or the
    /// pawn carrying a hand-held in their inventory (Radio 0.67.0; the net counts only the one carried radio a colonist uses).
    /// </summary>
    public static Pawn? HolderOf(Thing radio) => (radio as Apparel)?.Wearer ?? radio as Pawn ?? PawnGear.CarrierOf(radio);

    /// <summary>The extra draw while the station is in use: transmitter input power times the duty cycle.</summary>
    public float TransmitDrawWatts => Props.transmitPowerWatts / Mode.transmitEfficiency * Mode.dutyCycle;

    /// <summary>The most a station ever draws, in watts (Radio 0.186.0): what it stands by on, and what sending takes.</summary>
    public float MostDrawWatts => (parent.TryGetComp<CompPowerTrader>()?.props is CompProperties_Power own ? own.PowerConsumption : 0f) + TransmitDrawWatts + FittedWatts;

    /// <summary>What is fitted to it, and at its antennas, draws all the time, in watts (Radio 0.194.0): looked at on its rare tick.</summary>
    float FittedWatts { get; set; }

    public float WasteHeatWatts => (Props.transmitPowerWatts / Mode.transmitEfficiency - Props.transmitPowerWatts) * Mode.dutyCycle;

    public override void CompTickRare()
    {
        if (!Props.isStation || !parent.Spawned) return;
        // Radio 0.618.0 (HM412): red lights on a mast of its own, whether it works or not, as on a radar's.
        if (Props.mastTop is { } top) BuildingFx.ObstructionLights(parent, Props.antennaHeightMetres, TallThings.InPicture(parent, top));
        var net = RadioNet.For(parent.Map);
        var powerComp = parent.TryGetComp<CompPowerTrader>();
        var power = Services.RadioFlare.PowerOf(parent);
        var inUse = powerComp != null && power != Services.StationPower.None && net.InTouchCount(parent) > 0;
        if (inUse != transmitting)
        {
            transmitting = inUse;
            // Its squelch once as it comes into use (Radio 0.30.0), never on going quiet; S102's loop then carries on while it is in use.
            if (inUse && Props.engageSound != null)
            {
                Props.engageSound.PlayOneShot(new TargetInfo(parent.Position, parent.Map));
                Seen.Note("radio.engage-squelch", parent, null, "station");
            }
        }
        if (powerComp != null)
        {
            var basePower = ((CompProperties_Power)powerComp.props).PowerConsumption;
            FittedWatts = Services.RadioUpgrades.Figure(parent, Services.RadioUpgrades.ExtraWatts, 0f) + Services.FeedlineService.CoaxWatts(this);
            var draw = basePower + (inUse ? TransmitDrawWatts : 0f) + FittedWatts;
            // Radio 0.87.0 (docs/development/radio-hf-upgrades.md): its standby battery carries that draw while the grid is down, and its
            // charger adds to the draw while the grid is up. Written only when it changes.
            var battery = Phobos.Framework.Power.CompPhobosStandbyBattery.For(parent);
            battery?.Step(RareTicks / (float)GenDate.TicksPerHour, power == Services.StationPower.None ? 0f : draw, power == Services.StationPower.Battery,
                powerComp.PowerOn, RadioMod.Settings.stationBatteriesWear, RadioMod.Settings.stationBatteriesFreeze);
            // Radio 0.186.0: a radioisotope cell carries its share of the draw with the grid up too. A station that is off asks for what it would draw.
            var output = -(battery == null ? draw : powerComp.PowerOn ? battery.GridWatts : System.Math.Max(0f, draw - battery.SteadyWatts));
            if (output != powerComp.PowerOutput) powerComp.PowerOutput = output;
        }
        // Started or ended only when the state changes; Set returns at once while it already matches.
        squelch.Set(RadioSoundDefOf.PhobosRadio_StationSquelch, transmitting, parent);
        if (transmitting)
        {
            // Radio 0.110.0 (slice G): a strong signal spoils a television close to an antenna.
            Services.RadioTvi.Spoil(this);
            GenTemperature.PushHeat(parent, WasteHeatWatts * RadioRulesDef.Current.heatPerWattSecond * RareTicks / 60f);
        }
    }

    /// <summary>
    /// A station joins its map's list as it spawns (Radio 0.480.1; the owner's recording of 15 Dec 2026), so finding a map's stations reads that
    /// list instead of every building the colony owns. Buildings only, as that walk was; whose station it is, is asked when the list is read, as a
    /// station can change hands.
    /// </summary>
    public static IReadOnlyList<CompRadio> StationsOn(Map? map) => Phobos.Framework.Environment.MapRegistry<CompRadio>.On(map);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        bandsKept = false;
        if (Props.isStation && parent is Building)
        {
            Phobos.Framework.Environment.MapRegistry<CompRadio>.Add(parent.Map, this);
            TallThings.Join(this);
        }
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        squelch.End();
        if (Props.isStation)
        {
            Phobos.Framework.Environment.MapRegistry<CompRadio>.Remove(map, this);
            TallThings.Leave(this, map);
            // Radio 0.590.2: and the net gathers its stations again before it is next asked, or for up to a second it still names one that has left.
            Services.RadioNet.For(map)?.MarkDirty();
        }
        base.PostDeSpawn(map, mode);
    }

    /// <summary>Destroyed, not only taken down: a fix on it goes with it (Radio 0.485.0), as it did when the comp held it.</summary>
    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        hunt.Gone(parent);
    }

    public override IEnumerable<Gizmo> CompGetWornGizmosExtra()
    {
        var wearer = Wearer;
        if (wearer == null || !RadioNet.Counts(wearer)) yield break;    // the same test the net uses, or the gizmo would say there is no station
        var net = RadioNet.For(wearer.Map);
        net.TryGetBest(wearer, out var link);
        yield return SignalGizmo.ForHandheld(this, link);
        // Radio 0.135.0: every call this hand-held can make while its wearer works, through the stations it reaches.
        if (wearer.IsColonistPlayerControlled && PawnHandhelds.First(wearer) == this) yield return Phobos.Radio.UI.HandheldCalls.Button(wearer);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (!parent.Spawned || parent.Faction != Faction.OfPlayer) yield break;
        var net = RadioNet.For(parent.Map);
        if (Props.isStation)
        {
            yield return SignalGizmo.ForStation(this, net);
            // Radio 0.254.0 (MC8): the station's calls in one window.
            yield return Phobos.Radio.UI.Window_RadioCalls.Button(this);
            // Radio 0.252.0 (MC15): in order of use: what is on the air for a few hours, then mail and the windows, then the bands and the scope,
            // then standing orders.
            // Radio 0.70.0: try a rare station on the air at once, from an HF station; since Radio 0.230.0 (MC1, MC15) first while it lasts, with its
            // time left, as the colonists' way to keep calling it is on the menus.
            if (RareStations.OnAir is { } rare && Bands.Any(b => b.path == BandPath.Hf))
                yield return new Command_Action
                {
                    defaultLabel = "PhobosRadioRare_Call".Translate(rare.Call.Named("CALL"), rare.TicksLeft.ToStringTicksToPeriod().Named("TIME")),
                    defaultDesc = "PhobosRadioRare_CallDesc".Translate(rare.Call.Named("CALL")),
                    icon = Phobos.Radio.UI.RadioTextures.CallRareStation,
                    action = () => RareStations.Work(this),
                };
            // Radio 0.144.0: mail by satellite, once one can be had; Radio 0.153.0: and data between homes; Radio 0.175.0: and by data radio; Radio 0.184.0: and while there is any to read.
            // Radio 0.248.1: before there is any way to send mail, greyed out, saying what would give one (phobos-modkit rules/designs.md, "What is possible stays in view").
            Command_Action mail = Phobos.Radio.UI.Window_RadioMail.Button(parent.Map);
            if (!Services.RadioMail.Offered) mail.Disable("PhobosRadioMail_NotYet".Translate().Resolve());
            yield return mail;
            // Radio 0.168.0: before there is any mail, research can still be shared with a town in reach by road.
            if (!Services.SatelliteMail.Offered && Services.JointJourneys.TownInReach(parent.Map)) yield return Phobos.Radio.UI.Window_JointResearch.Button(parent.Map);
            // Radio 0.185.0: the map of the sky, once a telescope is up.
            Command_Action sky = Phobos.Radio.UI.Window_SkyMap.Button();
            if (!SkySurvey.Offered) sky.Disable("PhobosRadioSky_NotYet".Translate().Resolve());
            yield return sky;
            // Radio 0.193.0: what the huge telescopes found, also when none stands any more.
            Command_Action telescopes = Phobos.Radio.UI.Window_Telescope.Button();
            if (!Telescopes.Offered) telescopes.Disable("PhobosRadioTelescope_NotYet".Translate().Resolve());
            yield return telescopes;
            // Radio 0.248.0 (JAM8): where its nets sit in their bands, so a spot jammer can miss them.
            yield return BandPlaces.Button(this);
            // Radio 0.483.0 (AZ1, AZ8): the home's air defence zone, greyed with the reason where this station works no guard band.
            yield return Phobos.Radio.UI.Window_PhobosAirZone.Button(this);
            // Radio 0.192.0 (RU23): a passive radar's scope.
            if (PassiveRadar.ScopeButton(this) is { } scope) yield return scope;
            // Radio 0.610.0 (SI6): what others are heard to say, and what the intercept desk listens for; greyed with the way to have one until it is fitted.
            yield return Phobos.Radio.UI.Window_PhobosInterceptDesk.Button(this);
            // Radio 0.73.0 (RN5): what the colonist listening may do unasked. Its own icon since the owner's pick of 30 Nov 2026.
            yield return new Command_Action
            {
                defaultLabel = "PhobosRadioOrders_Button".Translate(),
                defaultDesc = "PhobosRadioOrders_ButtonDesc".Translate(),
                icon = Phobos.Radio.UI.RadioTextures.StandingOrders,
                action = () => Find.WindowStack.Add(new Phobos.Radio.UI.Dialog_PhobosStandingOrders(this)),
            };
            // Radio 0.300.0 (PU3): unplug this station's antennas, or every station's, before a nuclear strike.
            foreach (Gizmo gizmo in RadioPulse.Gizmos(this)) yield return gizmo;
            yield break;
        }
        // A radio built into a vehicle (Radio 0.10.0): its bars, while the net counts it (a tie-in may say it is not fitted).
        if (parent is Pawn carrier && net.Carries(carrier))
        {
            net.TryGetBest(carrier, out var link);
            yield return SignalGizmo.ForHandheld(this, link);
        }
    }

    /// <summary>An upgrade fitted to a station or taken off: the net and the picture work it in at once (Radio 0.4.0).</summary>
    public override void ReceiveCompSignal(string signal)
    {
        bandsKept = false;
        if (Props.isStation) RadioUpgrades.Notice(parent, signal);
    }

    /// <summary>A station's right-click options for a colonist (Radio 0.53.0): calling another faction on the radio.</summary>
    public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
    {
        foreach (FloatMenuOption option in base.CompFloatMenuOptions(selPawn)) yield return option;
        if (!Props.isStation || !parent.Spawned || parent.Faction != Faction.OfPlayer) yield break;
        // Radio 0.252.0 (MC7): the same short lines as a colonist's Radio calls, and what only a desk does under "At the desk...".
        foreach (FloatMenuOption option in Phobos.Radio.UI.CallMenus.ForStation(this, selPawn)) yield return option;
    }

    /// <summary>While a station is selected, the map shows its coverage (Radio 0.2.0); the picture's own service does the work.</summary>
    public override void PostDrawExtraSelectionOverlays()
    {
        if (!Props.isStation || !parent.Spawned || parent.Faction != Faction.OfPlayer) return;
        RadioCoverage.For(parent.Map).Show(parent);
        UI.RadioCoaxView.Draw(parent);
    }

    public override string CompInspectStringExtra()
    {
        if (!Props.isStation || !parent.Spawned) return string.Empty;
        var net = RadioNet.For(parent.Map);
        var sb = new StringBuilder();
        // Radio 0.132.0 (EM4): bounces open off objects in orbit, from this station.
        if (System.Linq.Enumerable.ToList(RadioEme.From(parent)) is { Count: > 0 } bounces)
            sb.AppendLine((bounces[0].ByValley is { } valley
                ? "PhobosRadioTelescope_BounceInspect".Translate(bounces.Count.Named("COUNT"), bounces[0].Reflector.Label.Named("OBJECT"), valley.LabelCap.Named("VALLEY"))
                : "PhobosRadioEme_Inspect".Translate(bounces.Count.Named("COUNT"), bounces[0].Reflector.Label.Named("OBJECT"))).Resolve());
        // Radio 0.455.0 (MS3): meteor-scatter paths open from this station, and how long the best takes.
        if (System.Linq.Enumerable.FirstOrDefault(RadioMeteorScatter.From(parent)) is { } meteor)
            sb.AppendLine("PhobosRadioMeteor_Inspect".Translate(System.Linq.Enumerable.Count(RadioMeteorScatter.From(parent)).Named("COUNT"),
                meteor.Minutes.ToString("0").Named("MINUTES")).Resolve());
        // Radio 0.130.0 (RE10): a tune-up holding.
        if (Tuned)
            sb.AppendLine("PhobosRadioTinker_Inspect".Translate((tunedBy ?? "?").Named("NAME"), RadioRulesDef.Current.tuneGainDb.ToString("0.#").Named("DB"),
                (tunedUntil - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME")).Resolve());
        // Radio 0.334.0 (RD17): who has a bearing or a fix on it.
        if (JammerHunters.InspectLine(hunt, parent, jammer: false) is { } hunted) sb.AppendLine(hunted);
        var powerComp = parent.TryGetComp<CompPowerTrader>();
        // Radio 0.300.0 (PU1, PU3): tripped by a nuclear pulse, or unplugged: what it waits for, in place of power.
        if (Services.RadioPulse.InspectLine(parent) is { } offAir)
        {
            sb.Append(offAir);
        }
        else if (powerComp != null && !Services.RadioFlare.Works(parent))
        {
            sb.Append("PhobosRadio_StationWaitingPower".Translate());
        }
        // Radio 0.89.0: RF in the radio room locking up its digital interface's computer, and what cures it.
        else if (Services.RadioUpgrades.Figure(parent, Services.RadioDigital.DigitalModes, 0f) >= 1f && Services.RadioDigital.RfInShack(parent))
        {
            // Append, not AppendLine, like its siblings: the line after them adds the break (an empty line in the pane otherwise).
            sb.Append("PhobosRadio_StationRfInShack".Translate());
        }
        else
        {
            var pairs = net.PairsFor(parent);
            sb.Append(pairs.Count == 0
                ? "PhobosRadio_StationNoRadios".Translate()
                : "PhobosRadio_StationInTouch".Translate(net.InTouchCount(parent).Named("INTOUCH"), pairs.Count.Named("TOTAL")));
        }
        sb.AppendLine();
        sb.Append(net.AntennaLine(parent));
        sb.AppendLine();
        sb.Append(LinkText.ChannelsLine(net.ChannelsOf(parent)));
        // Radio 0.144.0: this home's mail by satellite, and the one thing it waits for.
        if (Services.SatelliteMail.StationText(parent.Map) is { } mail)
        {
            sb.AppendLine();
            sb.Append(mail);
        }
        // Radio 0.558.0 (WL29): a telephone cable comes in here and cannot be used, and why.
        if (Services.CableWays.StationText(parent.Map) is { } cable)
        {
            sb.AppendLine();
            sb.Append(cable);
        }
        // Radio 0.182.0 (SG14): the ships it hears overhead, and how long they stay.
        if (OrbitShips.InspectLine(parent) is { } ships)
        {
            sb.AppendLine();
            sb.Append(ships);
        }
        // Radio 0.186.0 (RU20): the bands it hears on two antennas.
        if (RadioDiversity.InspectLine(this) is { } twice)
        {
            sb.AppendLine();
            sb.Append(twice);
        }
        // Radio 0.192.0 (RU23): how far it follows things by others' broadcasts.
        if (PassiveRadar.InspectLine(this) is { } passive)
        {
            sb.AppendLine();
            sb.Append(passive);
        }
        // Radio 0.194.0: data for hours on end, which would cook a real set. Nothing comes of it but tea.
        if (DataChannels.KettleOn(parent))
        {
            sb.AppendLine();
            sb.Append("PhobosRadio_KettleOn".Translate());
            if (Seen.Wants("radio.kettle", parent)) Seen.Note("radio.kettle", parent);
        }
        // Radio 0.97.0: the SWR meter, for a set with a tuner of its own (the HF station).
        if (Services.RadioTuner.MeterText(this) is { } meter)
        {
            sb.AppendLine();
            sb.Append(meter);
        }
        // Radio 0.63.0 (RN1): who is talking on the air through this station now, as the talk pass started it.
        if (RadioAir.Live)
        {
            var talking = new List<string>();
            // Radio 0.76.0: a practised colonist by their callsign too (RN10); an urgent call or a sighting has nobody answering.
            foreach (var over in RadioAir.On(parent))
                talking.Add(over.Urgent
                    ? "PhobosRadioUrgent_OnAir".Translate(RadioOperators.Name(over.Starter).Named("FIRST")).Resolve()
                    : "PhobosRadioTalk_OnAirPair".Translate(RadioOperators.Name(over.Starter).Named("FIRST"), over.OtherLabel.Named("SECOND")).Resolve());
            if (talking.Count > 0)
            {
                sb.AppendLine();
                sb.Append("PhobosRadioTalk_OnAir".Translate(string.Join(", ", talking).Named("TALKING")));
            }
        }
        // Radio 0.73.0 (RN4): who is listening for calls, or that nobody is and calls will be missed.
        if (Services.RadioFlare.Works(parent))
        {
            sb.AppendLine();
            sb.Append(RadioWatch.InspectLine(parent.Map));
            // Radio 0.609.0: what it overheard today, and the logs nobody has read.
            if (Traffic.Intercepts.InspectLine(parent.Map) is { } heard) sb.Append('\n').Append(heard);
        }
        // Radio 0.51.0: a seat something stands on (a station built before it had seats), which nobody can use.
        int blocked = DeskSeats.BlockedSeats(parent);
        if (blocked > 0)
        {
            sb.AppendLine();
            sb.Append((blocked >= DeskSeats.SeatsOf(parent).Count ? "PhobosRadio_SeatsAllBlocked" : "PhobosRadio_SeatBlocked").Translate());
        }
        // Vehicles it serves, and who works it to drive them (Radio 0.12.0).
        var vehicles = net.VehiclesOn(parent);
        if (vehicles > 0)
        {
            sb.AppendLine();
            sb.Append(net.OperatorAt(parent) is { } operatorPawn
                ? "PhobosRadio_StationOperator".Translate(vehicles.Named("COUNT"), operatorPawn.LabelShort.Named("OPERATOR"),
                    RadioRulesDef.Current.vehiclesPerOperator.Named("MAX"))
                : "PhobosRadio_StationNoOperator".Translate(vehicles.Named("COUNT")));
        }
        var coverage = RadioCoverage.For(parent.Map).InspectLine(parent);
        if (coverage != null)
        {
            sb.AppendLine();
            sb.Append(coverage);
        }
        return sb.ToString();
    }

    public override string TransformLabel(string label) => label;
}
