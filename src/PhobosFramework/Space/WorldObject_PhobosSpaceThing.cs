using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Space;

/// <summary>
/// Something above the planet: a satellite, a station, a wreck (D'thorga Framework 0.596.0, the satellite kit's SK5; moved from the Radio, where
/// it was since Radio 0.101.0). A relay node owned by one is measured from its exact place, not its tile.
/// </summary>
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
/// The names a thing in orbit saves its orbit under (D'thorga Framework 0.596.0, SK5 and SK9 in docs/development/satellite-kit.md). The kit's own
/// are <see cref="Kit"/>; the Radio's satellite keeps the names its saves already hold, so a save from before loads as before.
/// </summary>
public sealed record SpaceSaveKeys(string U, string V, string Launched, string TurnFrom, string Battery, string Life)
{
    /// <summary>The kit's names, for anything new in orbit.</summary>
    public static readonly SpaceSaveKeys Kit = new("PhobosSpaceU", "PhobosSpaceV", "PhobosSpaceLaunched", "PhobosSpaceTurnFrom", "PhobosSpaceBattery", "PhobosSpaceLife");
}

/// <summary>
/// A thing in a real orbit (D'thorga Framework 0.596.0, the satellite kit's SK5 in docs/development/satellite-kit.md; moved out of the Radio's
/// satellite, which derives from it since Radio 0.387.0). It holds the orbit (the plane it was launched into, when, and when the planet began
/// turning under it), works its place out from the clock with <see cref="SatelliteOrbitRule"/> when asked, and stands on the surface tile beneath
/// it, walked to every <see cref="LookTicks"/>. It needs no Odyssey.
/// <para>A modder's own: derive from it, give <see cref="HeightMetres"/> and <see cref="LapTicks"/> (and <see cref="Geostationary"/> for one fixed
/// over the equator), and call <see cref="Launch"/> before adding it to the world. Work done each look goes in <see cref="Look"/>, or in a
/// part's (<see cref="WorldObjectComp_PhobosSpacePart"/>, Framework 0.613.0), which the base calls after its own.</para>
/// <para>It ages when its kind has <see cref="PhobosSpaceKindDef.wear"/> (Framework 0.601.0, the owner's card of 10 Dec 2026; the Radio's until then):
/// its battery wears each look, a worn one may die, and a dead one may come back in sunlight only. What a mod tells the player of it goes in
/// <see cref="OnDied"/>, <see cref="OnRevived"/> and <see cref="OnWornInShadow"/>; a mod's setting may stop it with <see cref="Ages"/>.</para>
/// <para>Cost: a modulo a tick; every look, a few multiplications and a short walk over neighbouring tiles, and while it ages a subtraction and,
/// worn or dead, one roll. Its place is never stepped tick by tick.</para>
/// </summary>
public abstract class WorldObject_PhobosSpaceThing : WorldObject, ISpaceNode
{
    /// <summary>How often it looks, in ticks: walks to the tile beneath it and runs <see cref="Look"/>.</summary>
    public const int LookTicks = 250;

    /// <summary>The orbit's two axes: the point overhead at launch, and a quarter turn on along the path (for a geostationary one, U is where it stands).</summary>
    protected Vector3 u, v;
    /// <summary>When it was launched, in absolute ticks.</summary>
    protected long launchedTick;
    /// <summary>When the planet began turning under its orbit, in absolute ticks: its launch, unless a mod's older saves say otherwise.</summary>
    protected long turnFromTick = -1;
    /// <summary>Its battery's health, 1 new.</summary>
    protected float battery = 1f;
    /// <summary>How its life goes.</summary>
    protected SpaceLife life = SpaceLife.Sound;
    readonly List<PlanetTile> scratch = new();
    /// <summary>Its parts that look (Framework 0.613.0), found at its first look; never saved.</summary>
    List<WorldObjectComp_PhobosSpacePart>? parts;
    /// <summary>The Def names of the parts fitted to its item before launch (Framework 0.617.0), kept as they were; saved.</summary>
    List<string> fitted = new();

    /// <summary>
    /// The Def names of the parts fitted to the item it was launched from (Framework 0.617.0): a launcher with <see cref="CompPhobosLauncher"/>
    /// notes them as the item is loaded (<see cref="IPhobosFittedParts"/>) and gives them to it at launch, so what a payload carries can be chosen
    /// on the ground. Its parts ask <see cref="Has"/>; none for one launched another way, or before the kit kept them. Names, not Defs, so the
    /// kit names nothing of the upgrades, and a part whose mod is removed is simply not had.
    /// </summary>
    public IReadOnlyList<string> Fitted => fitted;

    /// <summary>Whether this part was fitted before launch.</summary>
    public bool Has(Def def) => def != null && fitted.Contains(def.defName);

    /// <summary>Sets the parts fitted before launch, by Def name: called by the launcher before <see cref="Launch"/>, or by a mod launching it
    /// another way.</summary>
    public void Fit(IEnumerable<string> defNames)
    {
        fitted = new List<string>();
        foreach (string name in defNames)
            if (!name.NullOrEmpty() && !fitted.Contains(name)) fitted.Add(name);
    }

    /// <summary>Whether it is the player's (Framework 0.630.0): it has no faction, as every satellite before others' had, or the player's.</summary>
    public bool Ours => Faction == null || Faction.IsPlayer;
    /// <summary>Whether the player knows of it (Framework 0.630.0): what is not known is drawn on no globe. Always, unless a mod's own says
    /// otherwise (another faction's, found only by radar).</summary>
    public virtual bool KnownToPlayer => true;

    // ===== On the world map (Framework 0.1057.0) =====

    /// <summary>The name its picture's number is saved under. A mod whose saves already hold another overrides it.</summary>
    protected virtual string MapLookSaveKey => "PhobosSpaceMapLook";

    /// <summary>Which of its kind's pictures it wears; -1: not chosen yet. Saved, so one that wore a picture keeps it.</summary>
    int look = -1;

    /// <summary>Whether the world map shows it now: what the player does not know of is never shown. A mod whose view can be narrowed overrides it.</summary>
    protected virtual bool ShownOnMap => KnownToPlayer;

    /// <summary>Whether it is drawn and can be clicked: shown, or selected, so what a list picks out is always seen.</summary>
    bool OnMapNow => ShownOnMap || KnownToPlayer && Find.WorldSelector.IsSelected(this);

    /// <summary>Its picture on the world map: its kind's, else its Def's.</summary>
    public Texture2D MapIcon => Kind is { } kind ? kind.MapIcon(look) : base.ExpandingIcon;

    public override bool SelectableNow => OnMapNow && base.SelectableNow;
    public override Texture2D ExpandingIcon => OnMapNow ? MapIcon : BaseContent.ClearTex;

    public override void Draw()
    {
        if (OnMapNow) base.Draw();
    }

    /// <summary>Chooses its picture where its kind has several: the one fewest of its kind in orbit wear, so they come in turn.</summary>
    public override void SpawnSetup()
    {
        base.SpawnSetup();
        if (look >= 0 || Kind is not { mapIcons: { Count: > 1 } pictures } kind) return;
        var worn = new int[pictures.Count];
        foreach (WorldObject other in Find.WorldObjects.AllWorldObjects)
            if (other != this && other is WorldObject_PhobosSpaceThing { look: >= 0 } up && up.Kind == kind) worn[up.look % worn.Length]++;
        look = 0;
        for (int i = 1; i < worn.Length; i++)
            if (worn[i] < worn[look]) look = i;
    }

    /// <summary>The names its orbit is saved under. A mod whose saves already hold others overrides it with theirs.</summary>
    protected virtual SpaceSaveKeys SaveKeys => SpaceSaveKeys.Kit;

    /// <summary>The name the parts fitted before launch are saved under (Framework 0.617.0; kept out of <see cref="SpaceSaveKeys"/>, whose shape
    /// is promised). A mod whose saves already hold another overrides it.</summary>
    protected virtual string FittedSaveKey => "PhobosSpaceFitted";

    /// <summary>Its height above the ground, in metres.</summary>
    public abstract double HeightMetres { get; }

    /// <summary>One lap round the planet, in ticks, for a circling one. Changing it moves it along its path at once.</summary>
    public abstract int LapTicks { get; }

    /// <summary>Its kind (SK6, Framework 0.597.0): its orbit's figures and what it carries. None: a derived class gives them itself.</summary>
    public virtual PhobosSpaceKindDef? Kind => null;

    /// <summary>Whether it stays over one point of the equator (geostationary): its kind's word; with none, it circles.</summary>
    public virtual bool Geostationary => Kind?.geostationary ?? false;

    /// <summary>Whether it moves across the sky.</summary>
    public bool Moves => !Geostationary;

    /// <summary>How it wears: its kind's; none, it never ages.</summary>
    public PhobosSpaceWear? Wear => Kind?.wear;

    /// <summary>Whether it ages now: its kind wears. A mod whose setting can stop ageing overrides it.</summary>
    public virtual bool Ages => Wear != null;

    /// <summary>Its battery's health, 1 new.</summary>
    public float Battery => battery;

    /// <summary>How its life goes.</summary>
    public SpaceLife Life => life;

    /// <summary>Whether its battery has failed and nothing is heard from it.</summary>
    public bool Dead => life == SpaceLife.Dead;

    /// <summary>Whether its battery is worn below its kind's share.</summary>
    public bool Worn => Wear is { } wear && battery < wear.wornBattery;

    /// <summary>Days until its battery is worn: 0 when it is, infinite when it does not wear.</summary>
    public double WornInDays => Wear is { } wear ? SatelliteLifeRule.DaysUntilWorn(battery, wear.wornBattery, wear.batteryWearPerDay) : double.PositiveInfinity;

    /// <summary>Whether the ground beneath it is in the planet's shadow (a geostationary one is taken to be always in sunlight, a simplification:
    /// real ones pass through the shadow a few weeks a year). Never, for one whose kind does not wear.</summary>
    public bool InShadow => !Geostationary && Tile.Valid && Wear is { } wear
        && GenCelestial.CelestialSunGlow(Tile, Find.TickManager.TicksAbs) < wear.shadowGlow;

    /// <summary>Whether it is silent now: dead; or, back from the dead or worn, in the planet's shadow.</summary>
    public bool Silent => life == SpaceLife.Dead || ((life == SpaceLife.Revived || Worn) && InShadow);

    /// <summary>The unit direction from the planet's centre to it now.</summary>
    public Vector3 Direction => Geostationary ? u : DirectionAt(Find.TickManager.TicksAbs);

    /// <summary>Where a circling one stands at a moment, in absolute ticks, over the turning ground (Radio 0.235.0).</summary>
    public Vector3 DirectionAt(long ticksAbs)
    {
        double phase = SatelliteOrbitRule.Phase(ticksAbs - launchedTick, LapTicks);
        Vec3 d = SatelliteOrbitRule.Direction(ToVec(u), ToVec(v), phase, SatelliteOrbitRule.TurnRadians(ticksAbs - turnFromTick, GenDate.TicksPerDay));
        return new Vector3((float)d.X, (float)d.Y, (float)d.Z);
    }

    /// <summary>The orbit's axes, as the rules read them.</summary>
    public Vec3 U => ToVec(u);
    public Vec3 V => ToVec(v);
    /// <summary>When it was launched, in absolute ticks.</summary>
    public long LaunchedTick => launchedTick;
    /// <summary>When the planet began turning under it, as its own clock counts (ticks since its launch).</summary>
    public double TurnFrom => turnFromTick - launchedTick;
    /// <summary>Its orbit as <see cref="SpaceTracks"/> reads it: asked only when a way across a sky is first worked out.</summary>
    public SpaceOrbit Orbit => new(Geostationary, Direction, U, V, HeightMetres, TurnFrom);

    /// <summary>The figures its mod works a sky out by (Framework 0.605.0, SK10): none, and nothing works out its way across a sky, so it shows on
    /// the planner's globe but in no cover or launch window. The Radio's satellite gives the radio rules'.</summary>
    public virtual SpaceSky? Sky => null;

    /// <summary>Its clock now: ticks since its launch.</summary>
    public double Clock => Find.TickManager.TicksAbs - launchedTick;

    /// <summary>Its kept way across a tile's sky, by its <see cref="Sky"/> (Framework 0.605.0, SK10); null when it never stands high enough there,
    /// or has no sky.</summary>
    public SkyTrack? TrackOver(PlanetTile tile) => Sky is { } sky ? SpaceTracks.Kept(this, tile, LapTicks, sky, static one => one.Orbit) : null;

    /// <summary>
    /// Sets its orbit: straight over the launch tile now, heading the given way (radians from north towards east); a geostationary one over the
    /// equator <paramref name="slotDegrees"/> east of the launch tile's longitude (Radio 0.240.0, SPL13). Whatever decides <see cref="Geostationary"/>
    /// must be set first.
    /// </summary>
    public void Launch(PlanetTile from, float headingRadians, float slotDegrees = 0f)
    {
        Vector3 over = Find.WorldGrid.GetTileCenter(from).normalized;
        var (pu, pv) = SatelliteOrbitRule.Plane(ToVec(over), headingRadians);
        u = ToUnity(pu);
        v = ToUnity(pv);
        // Geostationary: over the equator at the launch tile's longitude (straight over its meridian).
        if (Geostationary) u = GeoSlot(over, slotDegrees);
        launchedTick = Find.TickManager.TicksAbs;
        turnFromTick = launchedTick;
        Tile = from;
    }

    protected override void Tick()
    {
        base.Tick();
        if ((Find.TickManager.TicksGame + ID) % LookTicks != 0) return;
        if (Ages) Age();
        Look();
        parts ??= WorldObjectComp_PhobosSpacePart.Of(this);
        for (int i = 0; i < parts.Count; i++) parts[i].Look();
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

    /// <summary>Work done once a look, after it ages and before it walks to the tile beneath it. Nothing by default.</summary>
    protected virtual void Look() { }

    /// <summary>Ages it once a look (Radio 0.107.0; the kit's since Framework 0.601.0): the battery wears; a worn one may one day go dead (its battery
    /// shorts), and a dead one may, rarely, come back working in sunlight only, as AO-7 did in 2002 after 21 years.</summary>
    void Age()
    {
        PhobosSpaceWear wear = Wear!;
        battery = Mathf.Max(0f, battery - wear.batteryWearPerDay * LookTicks / GenDate.TicksPerDay);
        if (life == SpaceLife.Sound && battery < wear.wornBattery && Rand.MTBEventOccurs(wear.deathMeanDays, GenDate.TicksPerDay, LookTicks))
        {
            life = SpaceLife.Dead;
            OnDied();
        }
        else if (life == SpaceLife.Dead && wear.reviveMeanDays > 0f && Rand.MTBEventOccurs(wear.reviveMeanDays, GenDate.TicksPerDay, LookTicks))
        {
            life = SpaceLife.Revived;
            OnRevived();
        }
        else if (life == SpaceLife.Sound && battery < wear.wornBattery && InShadow) OnWornInShadow();
    }

    /// <summary>Its battery has just shorted, and it is dead. A mod's letter goes here; nothing by default.</summary>
    protected virtual void OnDied() { }

    /// <summary>It has just come back from the dead, working in sunlight only. Nothing by default.</summary>
    protected virtual void OnRevived() { }

    /// <summary>A look found it sound but worn, in the planet's shadow (and so silent). Nothing by default; keep it cheap.</summary>
    protected virtual void OnWornInShadow() { }

    /// <summary>Saves its orbit under <see cref="SaveKeys"/>. A derived class saves what is its own after calling this.</summary>
    public override void ExposeData()
    {
        base.ExposeData();
        SpaceSaveKeys keys = SaveKeys;
        Scribe_Values.Look(ref u, keys.U);
        Scribe_Values.Look(ref v, keys.V);
        Scribe_Values.Look(ref launchedTick, keys.Launched);
        Scribe_Values.Look(ref turnFromTick, keys.TurnFrom, -1L);
        Scribe_Values.Look(ref battery, keys.Battery, 1f);
        Scribe_Values.Look(ref life, keys.Life, SpaceLife.Sound);
        Scribe_Collections.Look(ref fitted, FittedSaveKey, LookMode.Value);
        Scribe_Values.Look(ref look, MapLookSaveKey, -1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) fitted ??= new List<string>();
    }

    /// <summary>Where a geostationary one stands: over the equator at a place's longitude, turned <paramref name="slotDegrees"/> east (SPL13).</summary>
    public static Vector3 GeoSlot(Vector3 over, float slotDegrees)
    {
        Vector3 under = new Vector3(over.x, 0f, over.z).sqrMagnitude > 1e-6f ? new Vector3(over.x, 0f, over.z).normalized : Vector3.right;
        return slotDegrees == 0f ? under : ToUnity(SatelliteOrbitRule.Turn(ToVec(under), slotDegrees * Mathf.Deg2Rad));
    }

    public static Vec3 ToVec(Vector3 a) => new(a.x, a.y, a.z);
    public static Vector3 ToUnity(Vec3 a) => new((float)a.X, (float)a.Y, (float)a.Z);
}
