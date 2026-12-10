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

/// <summary>Something above the planet that carries radio: a relay node owned by one is measured from its exact place, not its tile.</summary>
public interface ISpaceNode
{
    /// <summary>The unit direction from the planet's centre to it now.</summary>
    Vector3 Direction { get; }
    /// <summary>Its height above the ground, in metres.</summary>
    double HeightMetres { get; }
    /// <summary>Whether it moves across the sky (a satellite in a low orbit), so its signal shifts by Doppler (Radio 0.106.0).</summary>
    bool Moves { get; }
}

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
/// height (0 for the rules' low orbit), whether it is geostationary (fixed over the equator), and how many conversations it carries at once, each
/// a channel in and a channel out (Radio 0.139.0: the number was taken as single channels before, so the first satellite, with one, carried nothing).
/// </summary>
public class PhobosSatellitePayload : DefModExtension
{
    public ThingDef? transponder;
    public float heightMetres;
    public bool geostationary;
    public int channels = 1;
    /// <summary>Whether it passes calls on (Radio 0.144.0): a mail satellite does not.</summary>
    public bool relaysCalls = true;
    /// <summary>The radio it takes mail up and gives it down by (Radio 0.144.0): its bands, power, antenna and <c>modems</c>; none: it carries no mail.</summary>
    public ThingDef? mailRadio;
    /// <summary>How much mail its memory holds, in megabytes (1,000,000 bytes).</summary>
    public float memoryMegabytes;
    /// <summary>The dish it opens in orbit, which may stick at first (Radio 0.183.0); none: its antennas work from the start.</summary>
    public UnfoldingDish? dish;
    /// <summary>A radio telescope (Radio 0.185.0; docs/development/radio-hydrogen-line.md, HL16): it listens to the sky, and its <see cref="mailRadio"/> and memory serve what it hears, never mail.</summary>
    public SkyTelescope? telescope;

    /// <summary>Whether it passes data at all: mail, or a telescope's strips of the sky.</summary>
    public bool CarriesData => mailRadio != null && memoryMegabytes > 0f;
    public bool CarriesMail => CarriesData && telescope == null;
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
/// <see cref="SatelliteOrbitRule"/> and the tile beneath it walked to every <see cref="LookTicks"/>. Cost: a modulo a tick; every
/// 250 ticks a few multiplications and a short walk over neighbouring tiles; its pass list only while it is selected.
/// </summary>
public class WorldObject_PhobosSatellite : WorldObject, ISpaceNode
{
    public const int LookTicks = 250;
    Vector3 u, v;
    long launchedTick;
    /// <summary>
    /// When the planet began turning under its orbit, in absolute ticks (Radio 0.235.0, SPL1 and SPL4): its launch; for one launched before that
    /// version, the moment the save was first loaded with it, so each stands where it was and its track moves from then.
    /// </summary>
    long turnFromTick = -1;
    string call = "";
    readonly List<PlanetTile> scratch = new();
    string? passCache;
    int passCacheTick = -99999;
    ThingDef? payloadDef;
    /// <summary>Its battery's health, 1 new (Radio 0.107.0, slice 5): it wears while the aging setting is on.</summary>
    float battery = 1f;
    SatelliteLife life = SatelliteLife.Sound;
    /// <summary>When its stuck dish opens, in absolute ticks (Radio 0.183.0, SG13); -1: it is open, or it has none to open.</summary>
    long dishOpensTick = -1;
    SkyListening? listening;

    /// <summary>What a telescope is at (Radio 0.185.0); saved only for one.</summary>
    public SkyListening Listening => listening ??= new SkyListening();

    public override void SpawnSetup()
    {
        base.SpawnSetup();
        if (Payload.telescope != null) SkySurvey.Flies();
    }

    /// <summary>How its life goes (Radio 0.107.0): sound, dead (its battery shorted), or back from the dead in sunlight only, as AO-7.</summary>
    public enum SatelliteLife { Sound, Dead, Revived }

    /// <summary>Whether it is silent now: dead; or, back from the dead or with a worn battery, in the planet's shadow (a geostationary
    /// satellite is taken to be always in sunlight, a simplification: real ones pass through the shadow a few weeks a year).</summary>
    public bool Silent => life == SatelliteLife.Dead
        || ((life == SatelliteLife.Revived || battery < RadioRulesDef.Current.satelliteWornBattery) && InShadow);

    /// <summary>Whether its battery has failed and nothing is heard from it (Radio 0.144.0): what its memory held is gone.</summary>
    public bool Dead => life == SatelliteLife.Dead;

    /// <summary>Its battery's health, 1 new (Radio 0.238.0, for the planner's fleet view).</summary>
    public float Battery => battery;

    /// <summary>How its life goes (Radio 0.238.0, for the planner's fleet view).</summary>
    public SatelliteLife Life => life;

    bool InShadow => !Geostationary && Tile.Valid
        && GenCelestial.CelestialSunGlow(Tile, Find.TickManager.TicksAbs) < RadioRulesDef.Current.satelliteShadowGlow;

    /// <summary>What it carries; a satellite from before Radio 0.106.0 is the first kind, an FM repeater.</summary>
    public PhobosSatellitePayload Payload => PhobosSatellitePayload.Of(payloadDef);
    public ThingDef? PayloadDef => payloadDef;

    /// <summary>Whether its big dish has stuck and is not open yet (Radio 0.183.0, SG13).</summary>
    public bool DishStuck => dishOpensTick >= 0 && Payload.dish != null;
    /// <summary>The repeater that works now: its own, or what stands in while its dish is stuck.</summary>
    public ThingDef Transponder => (DishStuck ? Payload.dish!.transponder : Payload.transponder) ?? RadioSatelliteDefOf.PhobosRadio_SatelliteTransponder;
    /// <summary>The radio that carries its mail now, or null for none.</summary>
    public ThingDef? MailRadio => DishStuck && Payload.mailRadio != null ? Payload.dish!.mailRadio : Payload.mailRadio;
    public bool Geostationary => Payload.geostationary;
    public bool Moves => !Geostationary;

    public string Call => call;
    public override string Label => call.NullOrEmpty() ? base.Label : call;
    public double HeightMetres => Payload.heightMetres > 0f ? Payload.heightMetres : RadioRulesDef.Current.orbitHeightMetres;

    public Vector3 Direction
    {
        get
        {
            // Radio 0.106.0: a geostationary satellite stays over the same point of the equator.
            if (Geostationary) return u;
            return DirectionAt(Find.TickManager.TicksAbs);
        }
    }

    /// <summary>Where a circling satellite stands at a moment, in absolute ticks, over the turning ground (Radio 0.235.0).</summary>
    public Vector3 DirectionAt(long ticksAbs)
    {
        double phase = SatelliteOrbitRule.Phase(ticksAbs - launchedTick, Satellites.LapTicks);
        Vec3 d = SatelliteOrbitRule.Direction(ToVec(u), ToVec(v), phase, SatelliteOrbitRule.TurnRadians(ticksAbs - turnFromTick, GenDate.TicksPerDay));
        return new Vector3((float)d.X, (float)d.Y, (float)d.Z);
    }

    /// <summary>Sets its orbit: straight over the launch tile now, heading the given way; a geostationary one over the equator
    /// <paramref name="slotDegrees"/> east of the silo's longitude (Radio 0.240.0, SPL13; 0 over the silo's own, as before).</summary>
    public void Launch(PlanetTile from, float headingRadians, string callSign, ThingDef? payload = null, float slotDegrees = 0f)
    {
        payloadDef = payload;
        Vector3 over = Find.WorldGrid.GetTileCenter(from).normalized;
        var (pu, pv) = SatelliteOrbitRule.Plane(ToVec(over), headingRadians);
        u = ToUnity(pu);
        v = ToUnity(pv);
        // Geostationary: over the equator at the silo's longitude (straight over the silo's meridian).
        if (Geostationary) u = GeoSlot(over, slotDegrees);
        launchedTick = Find.TickManager.TicksAbs;
        turnFromTick = launchedTick;
        call = callSign;
        Tile = from;
    }

    public override Vector3 DrawPos => Direction * Find.WorldGrid.Surface.Radius * (1f + RadioRulesDef.Current.satelliteDrawLift * (Geostationary ? 2.5f : 1f));

    protected override void Tick()
    {
        base.Tick();
        if ((Find.TickManager.TicksGame + ID) % LookTicks != 0) return;
        if (Satellites.TurningLetterOwed) Satellites.SendTurningLetter();
        if (RadioMod.Settings.satellitesAge) Age();
        if (DishStuck && (Find.TickManager.TicksAbs >= dishOpensTick || !RadioMod.Settings.satellitesAge)) OpenDish();
        // Walk to the surface tile beneath it: a few degrees each look, so a short walk.
        Vector3 target = Direction * Find.WorldGrid.Surface.Radius;
        PlanetTile here = Tile;
        for (int step = 0; step < 400; step++)
        {
            PlanetTile next = TileAir.StepToward(Find.WorldGrid, here, target, scratch);
            if (next == here) break;
            here = next;
        }
        if (here != Tile) Tile = here;
    }

    /// <summary>
    /// Ages it once a look (Radio 0.107.0; the setting, on by default): the battery wears over about a game year; a worn satellite may
    /// one day go dead (its battery shorts), and a dead one may, rarely, come back working in sunlight only, as AO-7 did in 2002 after
    /// 21 years. Cost: a subtraction and, while worn or dead, one roll a look.
    /// </summary>
    void Age()
    {
        var rules = RadioRulesDef.Current;
        battery = Mathf.Max(0f, battery - rules.satelliteBatteryWearPerDay * LookTicks / GenDate.TicksPerDay);
        if (life == SatelliteLife.Sound && battery < rules.satelliteWornBattery
            && Rand.MTBEventOccurs(rules.satelliteDeathMeanDays, GenDate.TicksPerDay, LookTicks))
        {
            life = SatelliteLife.Dead;
            Find.LetterStack.ReceiveLetter("PhobosRadioSat_DiedLabel".Translate(Label.Named("CALL")), "PhobosRadioSat_Died".Translate(Label.Named("CALL")),
                LetterDefOf.NegativeEvent, new GlobalTargetInfo(this));
            if (Seen.Wants("radio.satellite-age", null, "dead")) Seen.Note("radio.satellite-age", null, Label, "dead");
        }
        else if (life == SatelliteLife.Dead && Rand.MTBEventOccurs(rules.satelliteReviveMeanDays, GenDate.TicksPerDay, LookTicks))
        {
            life = SatelliteLife.Revived;
            Find.LetterStack.ReceiveLetter("PhobosRadioSat_RevivedLabel".Translate(Label.Named("CALL")), "PhobosRadioSat_Revived".Translate(Label.Named("CALL")),
                LetterDefOf.PositiveEvent, new GlobalTargetInfo(this));
            if (Seen.Wants("radio.satellite-age", null, "revived")) Seen.Note("radio.satellite-age", null, Label, "revived");
        }
        else if (life == SatelliteLife.Sound && battery < rules.satelliteWornBattery && InShadow && Seen.Wants("radio.satellite-age", null, "worn"))
            Seen.Note("radio.satellite-age", null, Label + ", battery " + battery.ToStringPercent(), "worn");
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
        yield return UI.Window_SatellitePlanner.Button();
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
        base.ExposeData();
        Scribe_Values.Look(ref u, "PhobosSatU");
        Scribe_Values.Look(ref v, "PhobosSatV");
        Scribe_Values.Look(ref launchedTick, "PhobosSatLaunched");
        Scribe_Values.Look(ref turnFromTick, "PhobosSatTurnFrom", -1L);
        // Radio 0.235.0 (SPL4): one from before the planet turned starts turning now, where it stands; a letter says so once.
        if (Scribe.mode == LoadSaveMode.PostLoadInit && turnFromTick < 0)
        {
            turnFromTick = Find.TickManager.TicksAbs;
            if (!Geostationary) Satellites.TurningLetterOwed = true;
        }
        Scribe_Values.Look(ref call, "PhobosSatCall", "");
        Scribe_Defs.Look(ref payloadDef, "PhobosSatPayload");
        Scribe_Values.Look(ref battery, "PhobosSatBattery", 1f);
        Scribe_Values.Look(ref life, "PhobosSatLife", SatelliteLife.Sound);
        Scribe_Values.Look(ref dishOpensTick, "PhobosSatDishOpens", -1L);
        if (Payload.telescope != null) Scribe_Deep.Look(ref listening, "PhobosSatListening");
    }

    /// <summary>Its life and battery in words, for its inspect text.</summary>
    /// <summary>Its life in a line: sound, worn, dead or revived, with its battery; the inspect pane and the planner's fleet view.</summary>
    internal string LifeText()
    {
        string line = life switch
        {
            SatelliteLife.Dead => "PhobosRadioSat_LifeDead".Translate().Resolve(),
            SatelliteLife.Revived => "PhobosRadioSat_LifeRevived".Translate().Resolve(),
            _ when battery < RadioRulesDef.Current.satelliteWornBattery => "PhobosRadioSat_LifeWorn".Translate(battery.ToStringPercent().Named("BATTERY")).Resolve(),
            _ => "PhobosRadioSat_LifeSound".Translate(battery.ToStringPercent().Named("BATTERY")).Resolve(),
        };
        return Silent ? line + " " + "PhobosRadioSat_SilentNow".Translate().Resolve() : line;
    }

    internal Vec3 U => ToVec(u);
    internal Vec3 V => ToVec(v);
    internal long LaunchedTick => launchedTick;
    /// <summary>When the planet began turning under it, as its own clock counts (ticks since its launch).</summary>
    internal double TurnFrom => turnFromTick - launchedTick;
    /// <summary>Its orbit as the satellite kit reads it (Framework 0.593.0, SK4): asked only when a way across a sky is first worked out.</summary>
    internal SpaceOrbit Orbit => new(Geostationary, Direction, U, V, HeightMetres, TurnFrom);
    /// <summary>Where a geostationary satellite stands: over the equator at the silo's longitude, turned <paramref name="slotDegrees"/> east (SPL13).</summary>
    internal static Vector3 GeoSlot(Vector3 over, float slotDegrees)
    {
        Vector3 under = new Vector3(over.x, 0f, over.z).sqrMagnitude > 1e-6f ? new Vector3(over.x, 0f, over.z).normalized : Vector3.right;
        return slotDegrees == 0f ? under : ToUnity(SatelliteOrbitRule.Turn(ToVec(under), slotDegrees * Mathf.Deg2Rad));
    }

    internal static Vec3 ToVec(Vector3 a) => new(a.x, a.y, a.z);
    internal static Vector3 ToUnity(Vec3 a) => new((float)a.X, (float)a.Y, (float)a.Z);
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
    public static ResearchProjectDef PhobosRadio_Satellites = null!;
    static RadioSatelliteDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioSatelliteDefOf));
}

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

    /// <summary>Why this silo cannot launch now, or null.</summary>
    public static string? LaunchRefusal(Building silo)
    {
        if (silo.Map is not { } map) return "PhobosRadioSat_NoMap".Translate().Resolve();
        if (!WorldPlaces.OnSurface(map.Tile)) return "PhobosRadioSat_NotOnGround".Translate().Resolve();
        if (silo.TryGetComp<CompRefuelable>() is not { } load || load.Fuel < 1f) return "PhobosRadioSat_NotLoaded".Translate().Resolve();
        if (silo.TryGetComp<CompPowerTrader>() is { PowerOn: false }) return "PhobosRadioSat_NoPower".Translate().Resolve();
        if (silo.OccupiedRect().Cells.Any(c => c.Roofed(map))) return "PhobosRadioSat_Roofed".Translate().Resolve();
        return null;
    }

    /// <summary>A new satellite over a place, heading a random way unless the planner chose one (Radio 0.240.0, SPL12), with the next call sign.</summary>
    internal static WorldObject_PhobosSatellite PutInOrbit(PlanetTile from, ThingDef payload, float? headingRadians = null, float slotDegrees = 0f)
    {
        int number = InOrbit().Count() + 1;
        var sat = (WorldObject_PhobosSatellite)WorldObjectMaker.MakeWorldObject(RadioSatelliteDefOf.PhobosRadio_SatelliteInOrbit);
        sat.Launch(from, headingRadians ?? Rand.Range(0f, 2f * Mathf.PI), "PhobosRadioSat_CallSign".Translate(number.Named("NUMBER")).Resolve(), payload, slotDegrees);
        Find.WorldObjects.Add(sat);
        return sat;
    }

    /// <summary>Launches the loaded satellite: it is spent from the silo and circles the planet over it, heading a random way, or the way a
    /// planned launch chose (Radio 0.240.0, SPL11 and SPL12), into its geostationary slot (SPL13).</summary>
    public static void Launch(Building silo, float? headingRadians = null, float slotDegrees = 0f)
    {
        if (LaunchRefusal(silo) is { } why)
        {
            Messages.Message(why, silo, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Map map = silo.Map;
        silo.GetComp<CompRefuelable>().ConsumeFuel(1f);
        // Radio 0.106.0: the kind of satellite the silo was loaded with.
        ThingDef payload = silo.GetComp<CompSatelliteSilo>()?.TakeLoaded() ?? RadioSatelliteDefOf.PhobosRadio_Satellite;
        WorldObject_PhobosSatellite sat = PutInOrbit(map.Tile, payload, headingRadians, slotDegrees);
        // Radio 0.104.0: the rocket rises out of the silo, straight up.
        SkyfallerMaker.SpawnSkyfaller(RadioSatelliteDefOf.PhobosRadio_RocketLeaving, silo.Position, map);
        for (int i = 0; i < 12; i++) FleckMaker.ThrowSmoke(silo.TrueCenter() + new Vector3(Rand.Range(-1.5f, 1.5f), 0f, Rand.Range(-1.5f, 1.5f)), map, 2.5f);
        FleckMaker.ThrowLightningGlow(silo.TrueCenter(), map, 3f);
        Find.LetterStack.ReceiveLetter("PhobosRadioSat_LaunchedLabel".Translate(sat.Label.Named("CALL")),
            (sat.Payload.telescope != null ? "PhobosRadioSky_Launched" : sat.Payload.dish != null ? "PhobosRadioSat_LaunchedDish" : sat.Geostationary ? "PhobosRadioSat_LaunchedGeo" : "PhobosRadioSat_Launched")
                .Translate(sat.Label.Named("CALL")), LetterDefOf.PositiveEvent, new GlobalTargetInfo(sat));
        if (Seen.Wants("radio.satellite-launch", silo)) Seen.Note("radio.satellite-launch", silo, sat.Label);
        // Radio 0.183.0 (SG13): a big dish sticks now and then, while satellites age.
        if (RadioMod.Settings.satellitesAge && sat.Payload.dish is { } dish && Rand.Chance(dish.stuckChance)) sat.StickDish();
        string kind = sat.Payload.telescope != null ? "telescope" : sat.Payload.dish != null ? "bigDish" : sat.Geostationary ? "geostationary" : !sat.Payload.relaysCalls ? "mail" : sat.Payload.channels > 1 ? "linear" : "fm";
        if (kind != "fm" && Seen.Wants("radio.satellite-kind", silo, kind)) Seen.Note("radio.satellite-kind", silo, sat.Label + ", " + payload.label, kind);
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
