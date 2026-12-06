using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A satellite tried in the planner before it is built (slice 16 of the 6 Dec 2026 round; SPL8 in docs/development/satellite-planner.md): a
/// kind, a silo, a heading and a launch time. Its orbit is worked out by the same rules as a real one's (<see cref="SatelliteOrbitRule"/>,
/// <see cref="SatelliteSky.TrackFor"/>), from the silo's tile at the launch time, so its track and cover are what a launch then would give.
/// Never saved: it lives while the planner is open [A]; saved plans are SPL11.
/// </summary>
public sealed class TrialSatellite
{
    /// <summary>How far one press turns the heading, in degrees [authored].</summary>
    public const float HeadingStep = 15f;

    public ThingDef Kind { get; private set; }
    public Building Silo { get; private set; }
    public float HeadingDegrees { get; private set; }
    /// <summary>When it would launch, in absolute ticks.</summary>
    public long LaunchTick { get; private set; }
    /// <summary>Raised each time anything about it changes, so what was worked out from it is worked out again.</summary>
    public int Version { get; private set; }

    Vec3 u, v;
    readonly Dictionary<PlanetTile, SkyTrack?> tracks = new();

    public TrialSatellite(ThingDef kind, Building silo)
    {
        Kind = kind;
        Silo = silo;
        LaunchTick = Find.TickManager.TicksAbs;
        Plan();
    }

    public PhobosSatellitePayload Payload => PhobosSatellitePayload.Of(Kind);
    public bool Geostationary => Payload.geostationary;
    public double HeightMetres => Payload.heightMetres > 0f ? Payload.heightMetres : RadioRulesDef.Current.orbitHeightMetres;
    public PlanetTile SiloTile => Silo.Map?.Tile ?? PlanetTile.Invalid;

    public void SetKind(ThingDef kind) => Change(() => Kind = kind);
    public void SetSilo(Building silo) => Change(() => Silo = silo);
    public void Turn(float degrees) => Change(() => HeadingDegrees = ((HeadingDegrees + degrees) % 360f + 360f) % 360f);
    public void SetHeading(float degrees) => Change(() => HeadingDegrees = (degrees % 360f + 360f) % 360f);

    /// <summary>Moves the launch by whole hours, never before now.</summary>
    public void Shift(int hours) => Change(() => LaunchTick = System.Math.Max(Find.TickManager.TicksAbs, LaunchTick + (long)hours * GenDate.TicksPerHour));

    /// <summary>Hours from now to the launch, 0 once it is due.</summary>
    public float HoursAway => Mathf.Max(0f, (LaunchTick - Find.TickManager.TicksAbs) / (float)GenDate.TicksPerHour);

    void Change(System.Action change)
    {
        change();
        Plan();
    }

    void Plan()
    {
        tracks.Clear();
        Version++;
        if (!SiloTile.Valid) return;
        Vector3 over = Find.WorldGrid.GetTileCenter(SiloTile).normalized;
        (u, v) = SatelliteOrbitRule.Plane(WorldObject_PhobosSatellite.ToVec(over), HeadingDegrees * Mathf.Deg2Rad);
        // Geostationary: over the equator at the silo's longitude, as a real launch puts it.
        if (Geostationary) u = WorldObject_PhobosSatellite.ToVec(new Vector3(over.x, 0f, over.z).sqrMagnitude > 1e-6f ? new Vector3(over.x, 0f, over.z).normalized : Vector3.right);
    }

    /// <summary>Its clock at an absolute tick: ticks since its launch, below 0 before it.</summary>
    public double Clock(long ticksAbs) => ticksAbs - LaunchTick;

    /// <summary>Where it would stand at an absolute tick (at its launch point before the launch).</summary>
    public Vector3 DirectionAt(long ticksAbs)
    {
        if (Geostationary) return WorldObject_PhobosSatellite.ToUnity(u);
        long since = System.Math.Max(0L, ticksAbs - LaunchTick);
        double phase = SatelliteOrbitRule.Phase(since, Satellites.LapTicks);
        return WorldObject_PhobosSatellite.ToUnity(SatelliteOrbitRule.Direction(u, v, phase, SatelliteOrbitRule.TurnRadians(since, GenDate.TicksPerDay)));
    }

    /// <summary>Its way across a tile's sky, worked out once for each version.</summary>
    public SkyTrack? Track(PlanetTile tile)
    {
        if (!tile.Valid || !SiloTile.Valid || !Phobos.Framework.WorldMap.WorldPlaces.OnSurface(tile)) return null;
        if (tracks.TryGetValue(tile, out SkyTrack? track)) return track;
        return tracks[tile] = SatelliteSky.TrackFor(tile, Geostationary, WorldObject_PhobosSatellite.ToUnity(u), u, v, HeightMetres, 0.0, Satellites.LapTicks);
    }
}

/// <summary>A place the colony plans to need a satellite over (SPL6): a tile picked on the globe and what it will need. The player's own data, saved.</summary>
public sealed class PlannedPlace : IExposable
{
    public PlanetTile tile = PlanetTile.Invalid;
    public string label = "";
    public bool voice = true;
    public bool data;

    public void ExposeData()
    {
        Scribe_Values.Look(ref tile, "PhobosSatPlace_Tile", PlanetTile.Invalid);
        Scribe_Values.Look(ref label, "PhobosSatPlace_Label", "");
        Scribe_Values.Look(ref voice, "PhobosSatPlace_Voice", true);
        Scribe_Values.Look(ref data, "PhobosSatPlace_Data", false);
    }
}

/// <summary>
/// The satellite planner's saved plans (slice 16 of the 6 Dec 2026 round; SPL6): the places the player plans to need a satellite over. Safe to
/// add to a running save (the game makes it on load); removing the mod leaves only these entries behind, which the game drops.
/// </summary>
public sealed class WorldComponent_PhobosSatellitePlans : WorldComponent
{
    List<PlannedPlace> places = new();

    public WorldComponent_PhobosSatellitePlans(World world) : base(world) { }

    public static WorldComponent_PhobosSatellitePlans? Current => Find.World?.GetComponent<WorldComponent_PhobosSatellitePlans>();

    public IReadOnlyList<PlannedPlace> Places => places;

    public void Add(PlanetTile tile)
    {
        places.Add(new PlannedPlace { tile = tile, label = "PhobosSatPlan_PlannedLabel".Translate((places.Count + 1).Named("NUMBER")).Resolve() });
        if (Seen.Wants("radio.satellite-planned-place")) Seen.Note("radio.satellite-planned-place", null, "tile " + tile);
    }

    public void Remove(PlannedPlace place) => places.Remove(place);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref places, "PhobosSatPlan_Places", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) places ??= new List<PlannedPlace>();
    }
}

/// <summary>What the planner offers to try (SPL8): every kind of satellite there is, and the colony's silos.</summary>
public static class SatelliteChoices
{
    public static List<ThingDef> Kinds()
    {
        var kinds = new List<ThingDef> { RadioSatelliteDefOf.PhobosRadio_Satellite };
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            if (def.HasModExtension<PhobosSatellitePayload>() && !kinds.Contains(def)) kinds.Add(def);
        return kinds;
    }

    public static IEnumerable<Building> Silos() =>
        Find.Maps.Where(static map => map.IsPlayerHome).SelectMany(static map => map.listerBuildings.allBuildingsColonist)
            .Where(static building => building.TryGetComp<CompSatelliteSilo>() != null);
}
