using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Rules;
using Phobos.Framework.Space;

namespace Phobos.Radio.Services;

/// <summary>
/// A dish that is folded for launch and opens in orbit (Radio 0.183.0; docs/development/radio-orbit-gear.md, SG12 and SG13): how often it sticks, for how long, and what the
/// satellite works with until it opens. It always opens in the end.
/// </summary>
public class UnfoldingDish
{
    public float stuckChance = 0.1f;
    /// <summary>How many days a stuck dish takes to open.</summary>
    public FloatRange opensDays = new(3f, 15f);
    /// <summary>What stands in for the payload's own, until the dish opens.</summary>
    public ThingDef? transponder;
    public ThingDef? mailRadio;
    public int channels = 1;
}

/// <summary>
/// What a satellite item carries into orbit (Radio 0.106.0; docs/development/radio-orbit-and-satellites.md, slice 4): its repeater, its
/// kind of orbit, and how many conversations it carries at once, each a channel in and a channel out (Radio 0.139.0: the number was taken as single
/// channels before, so the first satellite, with one, carried nothing).
/// <para>Since Radio 0.388.0 its height and whether it is geostationary are its <see cref="kind"/>'s, a Def of D'thorga Framework's satellite kit
/// (SK6 in docs/development/satellite-kit.md), one kind for each satellite item since Radio 0.390.0; none: the communications satellite's.</para>
/// </summary>
public class PhobosSatellitePayload : PhobosSpacePayload
{
    public ThingDef? transponder;
    public int channels = 1;
    /// <summary>Whether it passes calls on (Radio 0.144.0): a mail satellite does not.</summary>
    public bool relaysCalls = true;
    /// <summary>The radio it takes mail up and gives it down by (Radio 0.144.0): its bands, power, antenna and <c>modems</c>; none: it carries no mail.</summary>
    public ThingDef? mailRadio;
    /// <summary>
    /// Its own fast downlink (Radio 0.410.0; docs/development/recon-satellites.md, RS7): a radio that only sends down, on a band for orbit alone,
    /// heard by a station with a receiver for it and a dish that works it. What it has aboard goes down by it where it carries more than the
    /// <see cref="mailRadio"/> would. None: everything goes by the mail radio.
    /// </summary>
    public ThingDef? downlinkRadio;
    /// <summary>How much mail its memory holds, in megabytes (1,000,000 bytes).</summary>
    public float memoryMegabytes;
    /// <summary>The dish it opens in orbit, which may stick at first (Radio 0.183.0); none: its antennas work from the start.</summary>
    public UnfoldingDish? dish;
    /// <summary>A radio telescope (Radio 0.185.0; docs/development/radio-hydrogen-line.md, HL16): it listens to the sky, and its <see cref="mailRadio"/> and memory serve what it hears, never mail.</summary>
    public SkyTelescope? telescope;
    /// <summary>Whether its mail radio and memory carry the colony's mail (Radio 0.398.0): a recon satellite's carry its own pictures instead
    /// (docs/development/recon-satellites.md, RS6 and RS7), as a telescope's carry what it hears.</summary>
    public bool carriesMail = true;

    /// <summary>Whether it passes data at all: mail, or a telescope's strips of the sky.</summary>
    public bool CarriesData => mailRadio != null && memoryMegabytes > 0f;
    public bool CarriesMail => CarriesData && telescope == null && carriesMail;
    /// <summary>Its kind (Radio 0.388.0; the field is the kit's since 0.389.0; one for each satellite item since 0.390.0): its own, or the communications satellite's.</summary>
    public override PhobosSpaceKindDef Kind => kind ?? RadioSatelliteDefOf.PhobosRadio_SpaceKindSatellite;
    public double MemoryBits => memoryMegabytes * 8e6;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (mailRadio != null && mailRadio.GetCompProperties<CompProperties_Radio>() == null) yield return $"mailRadio {mailRadio.defName} has no radio comp";
        if (mailRadio != null && memoryMegabytes <= 0f) yield return "a mailRadio needs memoryMegabytes";
        if (mailRadio == null && !relaysCalls) yield return "a satellite that neither passes calls on nor carries mail does nothing";
        if (telescope != null)
        {
            foreach (string error in telescope.ConfigErrors()) yield return error;
            if (mailRadio == null || telescope.StripBits > MemoryBits) yield return "a telescope needs a mailRadio to send by, and memoryMegabytes for one strip at least";
        }
        if (dish is { opensDays.min: <= 0f }) yield return "a dish that sticks needs opensDays above 0";
        if (dish != null && (relaysCalls && dish.transponder == null || mailRadio != null && dish.mailRadio == null))
            yield return "a dish that sticks needs the transponder and the mailRadio that work until it opens";
    }

    /// <summary>The payload of an item Def, or the first satellite's (an FM repeater in a low orbit) when it carries none.</summary>
    public static PhobosSatellitePayload Of(ThingDef? item) => item?.GetModExtension<PhobosSatellitePayload>() ?? Default;
    static readonly PhobosSatellitePayload Default = new();
}

/// <summary>
/// A satellite of the player's, circling the planet as an FM repeater (Radio 0.101.0; docs/development/radio-orbit-and-satellites.md,
/// step 2). It stands on the surface tile beneath it, so it needs no Odyssey; its place is worked out from the clock by
/// <see cref="SatelliteOrbitRule"/> and the tile beneath it walked to every <see cref="WorldObject_PhobosSpaceThing.LookTicks"/>. Cost: a modulo a tick;
/// every 250 ticks a few multiplications and a short walk over neighbouring tiles; its pass list only while it is selected.
/// <para>Since Radio 0.387.0 its orbit, place and walk are D'thorga Framework's satellite kit's (<see cref="WorldObject_PhobosSpaceThing"/>, SK5), and
/// this class keeps what is radio. Its name, namespace and every saved name stay as they were, so saves load as before (SK9 in
/// docs/development/satellite-kit.md). When the planet began turning under its orbit (Radio 0.235.0, SPL1 and SPL4) is its launch; for one
/// launched before that version, the moment the save was first loaded with it, so each stands where it was and its track moves from then.</para>
/// </summary>
public class WorldObject_PhobosSatellite : WorldObject_PhobosSpaceThing
{
    /// <summary>The names its saves have always held for its orbit (Radio 0.101.0 and 0.235.0): never changed.</summary>
    static readonly SpaceSaveKeys SatelliteKeys = new("PhobosSatU", "PhobosSatV", "PhobosSatLaunched", "PhobosSatTurnFrom", "PhobosSatBattery", "PhobosSatLife");
    protected override SpaceSaveKeys SaveKeys => SatelliteKeys;

    string call = "";
    string? passCache;
    int passCacheTick = -99999;
    ThingDef? payloadDef;
    /// <summary>When its stuck dish opens, in absolute ticks (Radio 0.183.0, SG13); -1: it is open, or it has none to open.</summary>
    long dishOpensTick = -1;
    SkyListening? listening;

    /// <summary>What a telescope is at (Radio 0.185.0); saved only for one.</summary>
    public SkyListening Listening => listening ??= new SkyListening();

    [Unsaved] bool? recon;

    /// <summary>Whether it is a recon satellite: it carries a camera.</summary>
    public bool Recon => recon ??= GetComponent<Recon.WorldObjectComp_ReconCamera>() != null;

    /// <summary>What the player has chosen the world map to show (Radio 0.632.0).</summary>
    protected override bool ShownOnMap => SatelliteView.Shows(ours: true, Recon);

    public override Color ExpandingIconColor => Color.white;

    public override void SpawnSetup()
    {
        base.SpawnSetup();
        if (Payload.telescope != null) SkySurvey.Flies();
    }

    // Its battery, life, silence in the planet's shadow and ageing (Radio 0.107.0) are the satellite kit's since Radio 0.390.0 (the owner's card of
    // 10 Dec 2026), with the figures on its kind; it keeps its letters, its words and the setting that stops ageing.

    /// <summary>Whether it ages now: its kind wears, and the setting (on by default) lets satellites age.</summary>
    public override bool Ages => base.Ages && RadioMod.Settings.satellitesAge;

    /// <summary>What it carries; a satellite from before Radio 0.106.0 is the first kind, an FM repeater.</summary>
    public PhobosSatellitePayload Payload => PhobosSatellitePayload.Of(payloadDef);
    public ThingDef? PayloadDef => payloadDef;

    /// <summary>Whether its big dish has stuck and is not open yet (Radio 0.183.0, SG13).</summary>
    public bool DishStuck => dishOpensTick >= 0 && Payload.dish != null;
    /// <summary>The repeater that works now: its own, or what stands in while its dish is stuck.</summary>
    public ThingDef Transponder => (DishStuck ? Payload.dish!.transponder : Payload.transponder) ?? RadioSatelliteDefOf.PhobosRadio_SatelliteTransponder;
    /// <summary>The radio that carries its mail now, or null for none.</summary>
    public ThingDef? MailRadio => DishStuck && Payload.mailRadio != null ? Payload.dish!.mailRadio : Payload.mailRadio;
    /// <summary>Its fast downlink now (Radio 0.410.0, RS7), or null: none while a big dish it opens is stuck.</summary>
    public ThingDef? DownlinkRadio => DishStuck ? null : Payload.downlinkRadio;
    /// <summary>Its kind: its payload's (Radio 0.388.0).</summary>
    public override PhobosSpaceKindDef Kind => Payload.Kind;

    public string Call => call;
    public override string Label => call.NullOrEmpty() ? base.Label : call;
    public override double HeightMetres => Kind.heightMetres > 0f ? Kind.heightMetres : RadioRulesDef.Current.orbitHeightMetres;
    public override int LapTicks => Satellites.LapTicks;
    /// <summary>The radio rules' sky (Radio 0.394.0): the satellite kit works its way across each place's sky by it (SK10).</summary>
    public override SpaceSky? Sky => SatelliteSky.Sky;

    /// <summary>What it carries and its call sign, set before the kit launches it (Radio 0.389.0, SK8): the payload decides its kind of orbit.</summary>
    internal void Prepare(string callSign, ThingDef? payload)
    {
        payloadDef = payload;
        call = callSign;
    }

    public override Vector3 DrawPos => Direction * Find.WorldGrid.Surface.Radius * (1f + RadioRulesDef.Current.satelliteDrawLift * (Geostationary ? 2.5f : 1f));

    /// <summary>Once a look, after the kit ages it and before it walks it to the tile beneath it: the turning letter and its dish.</summary>
    protected override void Look()
    {
        if (Satellites.TurningLetterOwed) Satellites.SendTurningLetter();
        if (DishStuck && (Find.TickManager.TicksAbs >= dishOpensTick || !RadioMod.Settings.satellitesAge)) OpenDish();
    }

    /// <summary>Its battery has shorted (Radio 0.107.0): a letter says so.</summary>
    protected override void OnDied()
    {
        Find.LetterStack.ReceiveLetter("PhobosRadioSat_DiedLabel".Translate(Label.Named("CALL")), "PhobosRadioSat_Died".Translate(Label.Named("CALL")),
            LetterDefOf.NegativeEvent, new GlobalTargetInfo(this));
        if (Seen.Wants("radio.satellite-age", null, "dead")) Seen.Note("radio.satellite-age", null, Label, "dead");
    }

    /// <summary>It is back from the dead, in sunlight only (Radio 0.107.0): a letter says so.</summary>
    protected override void OnRevived()
    {
        Find.LetterStack.ReceiveLetter("PhobosRadioSat_RevivedLabel".Translate(Label.Named("CALL")), "PhobosRadioSat_Revived".Translate(Label.Named("CALL")),
            LetterDefOf.PositiveEvent, new GlobalTargetInfo(this));
        if (Seen.Wants("radio.satellite-age", null, "revived")) Seen.Note("radio.satellite-age", null, Label, "revived");
    }

    protected override void OnWornInShadow()
    {
        if (Seen.Wants("radio.satellite-age", null, "worn")) Seen.Note("radio.satellite-age", null, Label + ", battery " + battery.ToStringPercent(), "worn");
    }

    /// <summary>Its dish sticks as it opens: it works as an ordinary satellite until it is free, and a letter says so (Radio 0.183.0, SG13). False: it has none that could.</summary>
    internal bool StickDish()
    {
        if (Payload.dish is not { } dish || DishStuck) return false;
        dishOpensTick = Find.TickManager.TicksAbs + Mathf.RoundToInt(dish.opensDays.RandomInRange * GenDate.TicksPerDay);
        Find.LetterStack.ReceiveLetter("PhobosRadioSat_DishStuckLabel".Translate(Label.Named("CALL")), "PhobosRadioSat_DishStuck".Translate(Label.Named("CALL"),
            Mathf.CeilToInt(dish.opensDays.max).Named("DAYS")), LetterDefOf.NeutralEvent, new GlobalTargetInfo(this));
        if (Seen.Wants("radio.satellite-dish", null, "stuck"))
            Seen.Note("radio.satellite-dish", null, Label, "stuck", new[] { new KeyValuePair<string, double>("days", (dishOpensTick - Find.TickManager.TicksAbs) / (double)GenDate.TicksPerDay) });
        return true;
    }

    /// <summary>Its stuck dish comes free. Nobody hears of it from a satellite whose battery has failed.</summary>
    internal void OpenDish()
    {
        if (!DishStuck) return;
        dishOpensTick = -1;
        if (Dead) return;
        Find.LetterStack.ReceiveLetter("PhobosRadioSat_DishOpenLabel".Translate(Label.Named("CALL")), "PhobosRadioSat_DishOpen".Translate(Label.Named("CALL")),
            LetterDefOf.PositiveEvent, new GlobalTargetInfo(this));
        if (Seen.Wants("radio.satellite-dish", null, "opened")) Seen.Note("radio.satellite-dish", null, Label, "opened");
    }

    /// <summary>The channels its conversations take, in and out.</summary>
    public int RelayChannels => (DishStuck ? Payload.dish!.channels : Payload.channels) * RelayLedger.PerUse;

    /// <summary>Its relay node: a repeater at its exact place, its transponder the hop's far end; none while it is silent.</summary>
    public RelayNode? Node() => Silent || !Payload.relaysCalls ? null :
        SettlementRadios.EndFor(Transponder) is { } end
            ? new RelayNode(end, Tile, Label, this, Repeater: true, Channels: RelayChannels, Airborne: true, Moving: Moves)
            : null;

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        // Radio 0.103.0: every satellite's passes in one window.
        yield return UI.Window_SatellitePasses.Button();
        // Radio 0.238.0 (SPL5): the planner.
        yield return UI.Window_LaunchControl.Button();
        // Radio 0.185.0: the map a telescope makes.
        if (Payload.telescope != null) yield return UI.Window_SkyMap.Button();
        // Radio 0.139.0 (RV5): the radio's button, to the home it hears best.
        if (Payload.relaysCalls) yield return SatelliteUsers.Button(this);
    }

    public override string GetInspectString()
    {
        var text = new StringBuilder(base.GetInspectString());
        int now = Find.TickManager.TicksGame;
        if (passCache == null || now - passCacheTick >= LookTicks)
        {
            passCache = Satellites.PassText(this);
            passCacheTick = now;
        }
        if (text.Length > 0) text.AppendLine();
        if (payloadDef != null) text.AppendLine(payloadDef.LabelCap);
        text.AppendLine(LifeText());
        if (DishStuck && !Dead) text.AppendLine("PhobosRadioSat_DishWaits".Translate().Resolve());
        // Radio 0.139.0 (RV5): who it hears, and the calls through it.
        if (!Silent && Payload.relaysCalls) text.AppendLine(SatelliteUsers.Text(this));
        // Radio 0.144.0: what its memory holds, for one that carries mail.
        if (Payload.CarriesMail) text.AppendLine(SatelliteMail.MemoryText(this));
        // Radio 0.185.0: what a telescope listens to, and when that comes down.
        if (Payload.telescope != null) text.AppendLine(SkySurvey.InspectText(this));
        text.Append(passCache);
        return text.ToString();
    }

    public override void ExposeData()
    {
        // The kit saves its orbit first, under this class's own names (SaveKeys), in the order it always has.
        base.ExposeData();
        // Radio 0.235.0 (SPL4): one from before the planet turned starts turning now, where it stands; a letter says so once.
        if (Scribe.mode == LoadSaveMode.PostLoadInit && turnFromTick < 0)
        {
            turnFromTick = Find.TickManager.TicksAbs;
            if (!Geostationary) Satellites.TurningLetterOwed = true;
        }
        Scribe_Values.Look(ref call, "PhobosSatCall", "");
        Scribe_Defs.Look(ref payloadDef, "PhobosSatPayload");
        Scribe_Values.Look(ref dishOpensTick, "PhobosSatDishOpens", -1L);
        if (Payload.telescope != null) Scribe_Deep.Look(ref listening, "PhobosSatListening");
    }

    /// <summary>Its life and battery in words, for its inspect text.</summary>
    /// <summary>Its life in a line: sound, worn, dead or revived, with its battery; the inspect pane and the planner's fleet view.</summary>
    internal string LifeText()
    {
        string line = life switch
        {
            SpaceLife.Dead => "PhobosRadioSat_LifeDead".Translate().Resolve(),
            SpaceLife.Revived => "PhobosRadioSat_LifeRevived".Translate().Resolve(),
            _ when Worn => "PhobosRadioSat_LifeWorn".Translate(battery.ToStringPercent().Named("BATTERY")).Resolve(),
            _ => "PhobosRadioSat_LifeSound".Translate(battery.ToStringPercent().Named("BATTERY")).Resolve(),
        };
        return Silent ? line + " " + "PhobosRadioSat_SilentNow".Translate().Resolve() : line;
    }

}

/// <summary>Every satellite of the player's offers its relay (Radio 0.101.0).</summary>
public sealed class SatelliteRelaySource : IRelaySource
{
    public IEnumerable<RelayNode> Nodes()
    {
        if (Find.WorldObjects == null) yield break;
        foreach (WorldObject_PhobosSatellite satellite in Satellites.InOrbit())
            if (satellite.Node() is { } node) yield return node;
    }
}

[DefOf]
public static class RadioSatelliteDefOf
{
    public static ThingDef PhobosRadio_SatelliteTransponder = null!;
    public static WorldObjectDef PhobosRadio_SatelliteInOrbit = null!;
    public static ThingDef PhobosRadio_RocketLeaving = null!;
    public static ThingDef PhobosRadio_Satellite = null!;
    public static PhobosSpaceKindDef PhobosRadio_SpaceKindSatellite = null!;
    public static PhobosSpaceKindDef PhobosRadio_SpaceKindMail = null!;
    public static PhobosSpaceKindDef PhobosRadio_SpaceKindTelescope = null!;
    public static PhobosSpaceKindDef PhobosRadio_SpaceKindGeo = null!;
    public static PhobosSpaceKindDef PhobosRadio_SpaceKindRecon = null!;
    public static ResearchProjectDef PhobosRadio_Satellites = null!;
    static RadioSatelliteDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioSatelliteDefOf));
}

/// <summary>What launched a satellite, for the line each launch writes to the log (LC6b in docs/development/launch-control.md).</summary>
public enum LaunchedBy { Other, Plan, SiloButton }

/// <summary>Launching satellites and saying when they pass (Radio 0.101.0). The silo's button calls <see cref="Launch"/>; nothing else.</summary>
public static class Satellites
{
    /// <summary>Every satellite of the player's, working or not.</summary>
    public static IEnumerable<WorldObject_PhobosSatellite> InOrbit()
    {
        foreach (WorldObject thing in Find.WorldObjects.AllWorldObjects)
            if (thing is WorldObject_PhobosSatellite satellite) yield return satellite;
    }

    static readonly Phobos.Framework.Persistence.TickCache<bool, List<BandDef>> handheldBands = new(WorldObject_PhobosSatellite.LookTicks, 1);

    /// <summary>The bands on which a satellite with a great dish hears a radio held in the hand (Radio 0.183.0, SG12): those of every such satellite that works now, its
    /// dish open. Empty with none, which is nearly always. Whether one stands over a place, the link budget says. Kept 250 ticks.</summary>
    public static List<BandDef> HandheldBands => handheldBands.Get(true, static _ =>
    {
        var bands = new List<BandDef>();
        foreach (WorldObject_PhobosSatellite satellite in InOrbit())
            if (satellite is { Payload: { dish: not null, relaysCalls: true }, DishStuck: false, Silent: false } && satellite.Transponder.GetCompProperties<CompProperties_Radio>() is { } radio)
                bands.AddRange(radio.bands.Where(band => !bands.Contains(band)));
        return bands;
    });

    /// <summary>Whether satellites from before the planet turned were loaded, and the letter that says so is still to come (Radio 0.235.0, SPL4).</summary>
    internal static bool TurningLetterOwed;

    /// <summary>Tells once that tracks now drift, after a save with satellites from before Radio 0.235.0 is loaded.</summary>
    internal static void SendTurningLetter()
    {
        TurningLetterOwed = false;
        Find.LetterStack.ReceiveLetter("PhobosRadioSat_TurningLabel".Translate(), "PhobosRadioSat_Turning".Translate(), LetterDefOf.NeutralEvent);
        Seen.Note("radio.satellite-turning", null);
    }

    /// <summary>The lap presets the settings offer, in in-game minutes: a real low orbit, then longer laps for play (Radio 0.102.0).</summary>
    public static readonly int[] LapPresetMinutes = { 90, 180, 360, 720 };

    /// <summary>One lap round the planet now, in ticks, from the setting. Changing it moves every satellite along its path at once.</summary>
    public static int LapTicks => Mathf.Max(1, RadioMod.Settings.satelliteLapMinutes) * GenDate.TicksPerHour / 60;

    /// <summary>Why this silo cannot launch now, or null: the kit's launcher part asks, in the silo's words (Radio 0.389.0, SK8).</summary>
    public static string? LaunchRefusal(Building silo) => silo.GetComp<CompSatelliteSilo>()?.Refusal();

    /// <summary>The next satellite's call sign: one more than the number in orbit, or the next after it that no satellite in orbit has (Radio 0.390.0),
    /// so two never share a name even when one has left orbit. Built and compared as call signs, never read back for a number.</summary>
    static string NextCall()
    {
        List<string> calls = InOrbit().Select(sat => sat.Call).ToList();
        var used = new HashSet<string>(calls);
        for (int number = calls.Count + 1; ; number++)
        {
            string call = "PhobosRadioSat_CallSign".Translate(number.Named("NUMBER")).Resolve();
            if (!used.Contains(call)) return call;
        }
    }

    /// <summary>A new satellite over a place, heading a random way unless the planner chose one (Radio 0.240.0, SPL12), with the next call sign;
    /// put up by the satellite kit's launch call since Radio 0.389.0 (SK8).</summary>
    internal static WorldObject_PhobosSatellite PutInOrbit(PlanetTile from, ThingDef payload, float? headingRadians = null, float slotDegrees = 0f)
    {
        string call = NextCall();
        return Orbit.Launch<WorldObject_PhobosSatellite>(PhobosSatellitePayload.Of(payload).Kind, from, headingRadians ?? Rand.Range(0f, 2f * Mathf.PI),
            slotDegrees, prepare: sat => sat.Prepare(call, payload));
    }

    /// <summary>
    /// A satellite fired from a boat's launch tube (Signals and Society 0.516.0, Framework 0.766.0; docs/development/strategic-submarine-tubes.md,
    /// TB19), set as the Framework's <see cref="Phobos.Framework.Launch.OrbitLoads.PutUp"/>: it goes up over where she is as a silo's does, with the
    /// next call sign, heading a random way as a silo's does when no plan chose one, and its own letter. False, and nothing made, for an item that
    /// is no satellite.
    /// </summary>
    public static bool LaunchFromTube(ThingDef payload, PlanetTile from, string by) => FromTube(payload, from, by, null, 0f);

    /// <summary>The same for a planned launch (Signals and Society 0.537.0; LC13a in docs/development/launch-control.md), set as
    /// <see cref="Phobos.Framework.Launch.OrbitLoads.PutUpAimed"/>: on the heading planned, or into its geostationary slot.</summary>
    public static bool LaunchFromTubeAimed(ThingDef payload, PlanetTile from, string by, float headingRadians, float slotDegrees) =>
        FromTube(payload, from, by, headingRadians, slotDegrees);

    static bool FromTube(ThingDef payload, PlanetTile from, string by, float? headingRadians, float slotDegrees)
    {
        if (payload.GetModExtension<PhobosSatellitePayload>() == null || PhobosSatellitePayload.Of(payload).Kind == null) return false;
        WorldObject_PhobosSatellite sat = PutInOrbit(from, payload, headingRadians, slotDegrees);
        RadioMod.Logger.Info($"Satellite launch: {payload.defName} as {sat.Label}, from a launch tube of {by} over tile {from}, "
            + (headingRadians is { } heading ? $"by a plan, heading {heading * Mathf.Rad2Deg:0} degrees." : "heading a random way."));
        Find.LetterStack.ReceiveLetter("PhobosRadioSat_LaunchedLabel".Translate(sat.Label.Named("CALL")),
            "PhobosRadioSat_TubeLaunched".Translate(sat.Label.Named("CALL"), by.Named("BOAT")), LetterDefOf.PositiveEvent, new GlobalTargetInfo(sat));
        return true;
    }

    /// <summary>Launches the loaded satellite: it is spent from the silo and circles the planet over it, heading a random way, or the way a
    /// planned launch chose (Radio 0.240.0, SPL11 and SPL12), into its geostationary slot (SPL13).</summary>
    public static void Launch(Building silo, float? headingRadians = null, float slotDegrees = 0f, LaunchedBy by = LaunchedBy.Other)
    {
        if (LaunchRefusal(silo) is { } why)
        {
            Messages.Message(why, silo, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        TryLaunch(silo, headingRadians, slotDegrees, by);
    }

    /// <summary>The launch itself; false, and nothing said, when the silo cannot (a planned launch says why in its own words).</summary>
    internal static bool TryLaunch(Building silo, float? headingRadians, float slotDegrees, LaunchedBy by)
    {
        // Radio 0.106.0: the kind of satellite the silo was loaded with; since Radio 0.389.0 the satellite kit's launcher part spends it, puts it
        // in orbit and raises the rocket (Radio 0.104.0) with its smoke (SK8).
        string call = NextCall();
        ThingDef payload = RadioSatelliteDefOf.PhobosRadio_Satellite;
        CompSatelliteSilo launcher = silo.GetComp<CompSatelliteSilo>();
        // Read before the launch, which empties the silo.
        string parts = launcher.LoadedFitted.Count > 0 ? string.Join(", ", launcher.LoadedFitted) : "none";
        bool noted = launcher.LoadNoted;
        WorldObject_PhobosSatellite? launched = launcher.Launch<WorldObject_PhobosSatellite>(headingRadians ?? Rand.Range(0f, 2f * Mathf.PI),
            slotDegrees, (one, item) => { payload = item; one.Prepare(call, item); });
        if (launched is not { } sat) return false;
        // LC6b (the owner's card lc-s1-launch-line, "Always"): one line a launch, so a wrong satellite can be traced to its silo and its cause.
        RadioMod.Logger.Info($"Satellite launch: {payload.defName} as {sat.Label}, parts {parts}, from {SiloLines.NameAndPlace(silo)}, "
            + (noted ? "its load noted as it went in" : "its load never noted, so read as the silo's default") + ", launched "
            + by switch { LaunchedBy.Plan => "by a plan", LaunchedBy.SiloButton => "by the silo's button", _ => "by something else" } + ".");
        // Radio 0.442.0: the rocket's telemetry is listened for by the home's stations as it climbs away.
        if (silo.Map is { } home) LaunchTelemetry.Start(home, sat.Label);
        string text = (sat.GetComponent<Recon.WorldObjectComp_ReconCamera>() != null ? "PhobosRadioRecon_Launched" : sat.Payload.telescope != null ? "PhobosRadioSky_Launched" : sat.Payload.dish != null ? "PhobosRadioSat_LaunchedDish" : sat.Geostationary ? "PhobosRadioSat_LaunchedGeo" : "PhobosRadioSat_Launched")
            .Translate(sat.Label.Named("CALL")).Resolve();
        // Radio 0.402.0 (RS2 to RS4): what was fitted to it before launch.
        if (sat.GetComponent<Recon.WorldObjectComp_ReconCamera>() is { Working.Count: > 1 } camera)
        {
            text += "\n\n" + "PhobosRadioRecon_LaunchedCarries".Translate(camera.Working.Select(one => one.Label).ToCommaList(useAnd: true).Named("PAYLOADS")).Resolve();
            if (Seen.Wants("radio.recon-payloads", silo)) Seen.Note("radio.recon-payloads", silo, sat.Label + ": " + string.Join(", ", camera.Working.Select(one => one.sense)));
        }
        Find.LetterStack.ReceiveLetter("PhobosRadioSat_LaunchedLabel".Translate(sat.Label.Named("CALL")), text, LetterDefOf.PositiveEvent, new GlobalTargetInfo(sat));
        if (Seen.Wants("radio.satellite-launch", silo)) Seen.Note("radio.satellite-launch", silo, sat.Label);
        // Radio 0.183.0 (SG13): a big dish sticks now and then, while satellites age.
        if (RadioMod.Settings.satellitesAge && sat.Payload.dish is { } dish && Rand.Chance(dish.stuckChance)) sat.StickDish();
        string kind = sat.GetComponent<Recon.WorldObjectComp_ReconCamera>() != null ? "recon" : sat.Payload.telescope != null ? "telescope" : sat.Payload.dish != null ? "bigDish" : sat.Geostationary ? "geostationary" : !sat.Payload.relaysCalls ? "mail" : sat.Payload.channels > 1 ? "linear" : "fm";
        if (kind != "fm" && Seen.Wants("radio.satellite-kind", silo, kind)) Seen.Note("radio.satellite-kind", silo, sat.Label + ", " + payload.label, kind);
        return true;
    }

    /// <summary>When the satellite next stands over each of the player's homes, on the ground or in orbit (Radio 0.258.0), in words.</summary>
    public static string PassText(WorldObject_PhobosSatellite sat)
    {
        var rules = RadioRulesDef.Current;
        double mask = rules.orbitMinElevationDegrees * Mathf.Deg2Rad, clock = SatelliteSky.Clock(sat);
        var lines = new List<string>();
        foreach (Map map in Find.Maps)
        {
            if (!SatelliteSky.HomeUnder(map)) continue;
            Vector3 c = Find.WorldGrid.GetTileCenter(map.Tile).normalized;
            NamedArgument here = map.Parent.LabelCap.Named("HOME");
            if (sat.Geostationary)
            {
                double angle = Vector3.Angle(c, sat.Direction) * Mathf.Deg2Rad;
                bool seen = SpacePath.InSpace(map.Tile) ? SatelliteSky.Track(sat, map.Tile) != null : SpaceSightRule.Reaches(angle, rules.orbitPlanetRadiusMetres, sat.HeightMetres, mask);
                lines.Add((seen ? "PhobosRadioSat_PassAlways" : "PhobosRadioSat_PassNeverLow")
                    .Translate(here).Resolve());
                continue;
            }
            // Radio 0.235.0: from the day's passes kept for this place, which differ now the planet turns.
            NamedArgument home = map.Parent.LabelCap.Named("HOME");
            if (SatelliteSky.Track(sat, map.Tile) is not { } track)
            {
                lines.Add("PhobosRadioSat_PassNever".Translate(home).Resolve());
                continue;
            }
            (double rises, double sets) = track.PassAt(clock);
            lines.Add(rises <= clock ? "PhobosRadioSat_PassNow".Translate(home, ((int)(sets - clock)).ToStringTicksToPeriod().Named("LEFT")).Resolve()
                : "PhobosRadioSat_PassNext".Translate(home, ((int)(rises - clock)).ToStringTicksToPeriod().Named("IN"),
                    ((int)(sets - rises)).ToStringTicksToPeriod().Named("FOR")).Resolve());
        }
        return lines.Count == 0 ? "PhobosRadioSat_NoHomes".Translate().Resolve() : string.Join("\n", lines);
    }
}
