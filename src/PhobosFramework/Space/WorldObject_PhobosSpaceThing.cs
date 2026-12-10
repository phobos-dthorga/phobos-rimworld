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
public sealed record SpaceSaveKeys(string U, string V, string Launched, string TurnFrom)
{
    /// <summary>The kit's names, for anything new in orbit.</summary>
    public static readonly SpaceSaveKeys Kit = new("PhobosSpaceU", "PhobosSpaceV", "PhobosSpaceLaunched", "PhobosSpaceTurnFrom");
}

/// <summary>
/// A thing in a real orbit (D'thorga Framework 0.596.0, the satellite kit's SK5 in docs/development/satellite-kit.md; moved out of the Radio's
/// satellite, which derives from it since Radio 0.387.0). It holds the orbit (the plane it was launched into, when, and when the planet began
/// turning under it), works its place out from the clock with <see cref="SatelliteOrbitRule"/> when asked, and stands on the surface tile beneath
/// it, walked to every <see cref="LookTicks"/>. It needs no Odyssey.
/// <para>A modder's own: derive from it, give <see cref="HeightMetres"/> and <see cref="LapTicks"/> (and <see cref="Geostationary"/> for one fixed
/// over the equator), and call <see cref="Launch"/> before adding it to the world. Work done each look goes in <see cref="Look"/>.</para>
/// <para>Cost: a modulo a tick; every look, a few multiplications and a short walk over neighbouring tiles. Its place is never stepped tick by tick.</para>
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
    readonly List<PlanetTile> scratch = new();

    /// <summary>The names its orbit is saved under. A mod whose saves already hold others overrides it with theirs.</summary>
    protected virtual SpaceSaveKeys SaveKeys => SpaceSaveKeys.Kit;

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
        Look();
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

    /// <summary>Work done once a look, before it walks to the tile beneath it. Nothing by default.</summary>
    protected virtual void Look() { }

    /// <summary>Saves its orbit under <see cref="SaveKeys"/>. A derived class saves what is its own after calling this.</summary>
    public override void ExposeData()
    {
        base.ExposeData();
        SpaceSaveKeys keys = SaveKeys;
        Scribe_Values.Look(ref u, keys.U);
        Scribe_Values.Look(ref v, keys.V);
        Scribe_Values.Look(ref launchedTick, keys.Launched);
        Scribe_Values.Look(ref turnFromTick, keys.TurnFrom, -1L);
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
