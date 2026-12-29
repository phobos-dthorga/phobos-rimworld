using Phobos.Framework;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Space;

namespace Phobos.Radio.Services;

/// <summary>
/// Radio between the ground and orbit (Radio 0.100.0; docs/development/radio-orbit-and-satellites.md, step 1). A place on the planet's surface
/// and one on Odyssey's orbit are a straight line apart, the slant range of <see cref="SpaceSightRule"/>, open while the one in orbit stands the
/// rules' minimum elevation above the other's horizon. The path is free space: no ground, hills or horizon loss, and HF only above the
/// ionosphere's limit. An orbital place stands at the rules' orbit height over its tile, as the game keeps it; since Radio 0.261.0 a home of
/// the player's circles the planet instead while its setting is on (<see cref="OrbitalHomes"/>, OH6), and every rule here asks
/// <see cref="Centre"/> where a place is now.
/// </summary>
public static class SpacePath
{
    /// <summary>
    /// Whether two places could ever talk by radio (Radio 0.260.0; docs/development/radio-from-orbit.md, OH10): two on one layer, or one on
    /// the ground and one in orbit. Whether they can now is <see cref="InView(PlanetTile, PlanetTile)"/>'s to say.
    /// </summary>
    public static bool Pairs(PlanetTile a, PlanetTile b) => a.Valid && b.Valid
        && (WorldPlaces.SameLayer(a, b) || WorldPlaces.OnSurface(a) && InSpace(b) || InSpace(a) && WorldPlaces.OnSurface(b));

    /// <summary>
    /// The bearing from one place to another, in degrees clockwise from north, along the ground; a place in orbit is taken at the ground
    /// beneath it (OH10), which is where a beam on the ground points to meet it low in the sky.
    /// </summary>
    public static float Heading(PlanetTile from, PlanetTile to) => WorldPlaces.SameLayer(from, to) ? Find.WorldGrid.GetHeadingFromTo(from, to)
        : Find.WorldGrid.GetHeadingFromTo(Centre(from), Centre(to));

    /// <summary>
    /// The direction from the planet's centre to a place now (Radio 0.261.0, OH6): a circling home in orbit where its orbit has it, anything
    /// else over its tile.
    /// </summary>
    public static Vector3 Centre(PlanetTile tile) => OrbitalHomes.DirectionOf(tile) ?? Find.WorldGrid.GetTileCenter(tile).normalized;

    /// <summary>Whether a tile is in space (Odyssey's orbit).</summary>
    public static bool InSpace(PlanetTile tile) => SpaceTracks.InSpace(tile);

    /// <summary>The angle at the planet's centre between two tiles on any layers, in radians.</summary>
    public static double AngleRadians(PlanetTile a, PlanetTile b) =>
        Vector3.Angle(Centre(a), Centre(b)) * Mathf.Deg2Rad;

    /// <summary>
    /// The straight-line metres between a place on the ground and one in orbit, or null: not one of each, or the one in orbit lower than
    /// the minimum elevation.
    /// </summary>
    public static double? SlantMetres(PlanetTile a, PlanetTile b, RadioRulesDef rules) => SlantMetres(a, b, rules, out _);

    /// <summary>The same, with how high the one in orbit stands above the other's horizon, in radians (Radio 0.155.0).</summary>
    public static double? SlantMetres(PlanetTile a, PlanetTile b, RadioRulesDef rules, out double elevationRadians)
    {
        elevationRadians = double.NaN;
        if (!a.Valid || !b.Valid || InSpace(a) == InSpace(b)) return null;
        double angle = AngleRadians(a, b);
        double mask = rules.orbitMinElevationDegrees * Mathf.Deg2Rad;
        if (!SpaceSightRule.Reaches(angle, rules.orbitPlanetRadiusMetres, rules.orbitHeightMetres, mask)) return null;
        elevationRadians = SpaceSightRule.ElevationRadians(angle, rules.orbitPlanetRadiusMetres, rules.orbitHeightMetres);
        return SpaceSightRule.SlantMetres(angle, rules.orbitPlanetRadiusMetres, rules.orbitHeightMetres);
    }

    /// <summary>
    /// Metres between two places for a radio: along the ground on one layer, the slant between the ground and orbit, or infinity
    /// (another pairing of layers, or below the minimum elevation).
    /// </summary>
    public static double Metres(PlanetTile a, PlanetTile b, RadioRulesDef rules) =>
        WorldPlaces.SameLayer(a, b) ? WorldPlaces.TilesApart(a, b) * rules.metresPerWorldTile
            : SlantMetres(a, b, rules) ?? double.PositiveInfinity;

    /// <summary>
    /// World tiles between two places as the ground lies, for a search by distance (who is near enough to call): on one layer the game's own
    /// measure; between the ground and orbit, the ground between one and the point beneath the other; infinity otherwise. Whether a link
    /// then stands is the link budget's to say.
    /// </summary>
    public static float GroundTilesApart(PlanetTile a, PlanetTile b, RadioRulesDef rules)
    {
        if (WorldPlaces.SameLayer(a, b)) return WorldPlaces.TilesApart(a, b);
        if (!a.Valid || !b.Valid || InSpace(a) == InSpace(b)) return float.PositiveInfinity;
        // The angle at the centre counted in the surface's own tiles, as the game counts its distances.
        return WorldPlaces.TilesOfAngle((float)AngleRadians(a, b));
    }

    /// <summary>
    /// Whether two places could talk by radio at all (Radio 0.249.0; docs/development/radio-from-orbit.md, OH1): on one layer of the world, yes;
    /// between the ground and orbit, while the place in orbit stands the rules' minimum elevation above the other's horizon (inside its footprint);
    /// across any other pair of layers, no. Whether a link then stands is the link budget's to say. Every search for the towns or homes a place
    /// could reach asks this, never <see cref="WorldPlaces.SameLayer"/>, so a home in orbit finds the ground beneath it.
    /// <para>Cost: across layers, a dot product of the two tile centres against the footprint's cosine, which is kept until the rules change.</para>
    /// </summary>
    public static bool InView(PlanetTile a, PlanetTile b, RadioRulesDef rules)
    {
        if (WorldPlaces.SameLayer(a, b)) return true;
        if (!a.Valid || !b.Valid || InSpace(a) == InSpace(b)) return false;
        return Vector3.Dot(Centre(a), Centre(b)) >= FootprintCosine(rules);
    }

    /// <summary>The same, by the rules in play.</summary>
    public static bool InView(PlanetTile a, PlanetTile b) => InView(a, b, RadioRulesDef.Current);

    /// <summary>World tiles between two places as the ground lies, by the rules in play: <see cref="GroundTilesApart"/>, for a list put nearest first.</summary>
    public static float Apart(PlanetTile a, PlanetTile b) => GroundTilesApart(a, b, RadioRulesDef.Current);

    static (float Radius, float Height, float Mask, double Cosine) footprint = (float.NaN, float.NaN, float.NaN, 1.0);

    static double FootprintCosine(RadioRulesDef rules)
    {
        if (footprint.Radius != rules.orbitPlanetRadiusMetres || footprint.Height != rules.orbitHeightMetres || footprint.Mask != rules.orbitMinElevationDegrees)
            footprint = (rules.orbitPlanetRadiusMetres, rules.orbitHeightMetres, rules.orbitMinElevationDegrees,
                System.Math.Cos(SpaceSightRule.FootprintAngleRadians(rules.orbitPlanetRadiusMetres, rules.orbitHeightMetres, rules.orbitMinElevationDegrees * Mathf.Deg2Rad)));
        return footprint.Cosine;
    }

    /// <summary>
    /// The straight-line metres between two relay nodes when either is above the planet (Radio 0.101.0): a satellite by its exact place,
    /// an orbital home at the rules' orbit height. Ground to space needs the minimum elevation; space to space (a crosslink, step 3) needs
    /// the line between them clear of the planet and its dense air. Null when neither is above the planet, no line stands, or an end stands nowhere on the
    /// world (<see cref="RelayNode.Placed"/>).
    /// </summary>
    public static double? NodeMetres(RelayNode a, RelayNode b, RadioRulesDef rules) => NodeMetres(a, b, rules, out _);

    /// <summary>
    /// The same, with how high the one above stands, seen from the end on the ground (Radio 0.105.0 for a satellite's Doppler shift; since 0.155.0 for
    /// anything up there, as antennas hear by height): NaN with both ends up (between satellites the shift is left out [simplification]).
    /// </summary>
    public static double? NodeMetres(RelayNode a, RelayNode b, RadioRulesDef rules, out double elevationRadians)
    {
        elevationRadians = double.NaN;
        if (!a.Placed || !b.Placed) return null;
        bool aUp = Above(a, rules, out Vector3 da, out double ha), bUp = Above(b, rules, out Vector3 db, out double hb);
        if (!aUp && !bUp) return null;
        double r = rules.orbitPlanetRadiusMetres;
        double angle = Vector3.Angle(da, db) * Mathf.Deg2Rad;
        if (aUp && bUp) return SatelliteOrbitRule.CrosslinkMetres(angle, r + ha, r + hb, r + rules.crosslinkGrazingMetres);
        double h = aUp ? ha : hb;
        if (!SpaceSightRule.Reaches(angle, r, h, rules.orbitMinElevationDegrees * Mathf.Deg2Rad)) return null;
        elevationRadians = SpaceSightRule.ElevationRadians(angle, r, h);
        return SpaceSightRule.SlantMetres(angle, r, h);
    }

    /// <summary>
    /// A hop with an end in space laid out from the side, as <see cref="NodeMetres(RelayNode, RelayNode, RadioRulesDef)"/> and
    /// <see cref="SlantMetres"/> measure it (Radio 0.151.1), whether or not a line stands. Null for a hop along one layer of the world, with neither
    /// end in space, and with an end that stands nowhere on the world (<see cref="RelayNode.Placed"/>).
    /// </summary>
    public static SkySideView? SideView(RelayNode a, RelayNode b, RadioRulesDef rules)
    {
        if (!a.Placed || !b.Placed || !HasSpaceNode(a, b) && WorldPlaces.SameLayer(a.Tile, b.Tile)) return null;
        bool aUp = Above(a, rules, out Vector3 da, out double ha), bUp = Above(b, rules, out Vector3 db, out double hb);
        return aUp || bUp ? new SkySideView(Vector3.Angle(da, db) * Mathf.Deg2Rad, rules.orbitPlanetRadiusMetres, ha, hb) : null;
    }

    /// <summary>Whether a node is above the planet, with its direction from the centre and its height.</summary>
    static bool Above(RelayNode node, RadioRulesDef rules, out Vector3 direction, out double heightMetres)
    {
        if (node.Owner is ISpaceNode space)
        {
            direction = space.Direction;
            heightMetres = space.HeightMetres;
            return true;
        }
        direction = Centre(node.Tile);
        bool up = InSpace(node.Tile);
        heightMetres = up ? rules.orbitHeightMetres : 0;
        return up;
    }

    /// <summary>Whether either node is a satellite, so the hop is measured by <see cref="NodeMetres"/>.</summary>
    public static bool HasSpaceNode(RelayNode a, RelayNode b) => a.Owner is ISpaceNode || b.Owner is ISpaceNode;

    /// <summary>
    /// Whether a band could ever get through the ionosphere between the ground and orbit, at some hour: everything above HF, and HF from the
    /// quietest sky's critical frequency up (Radio 0.251.0). Whether it does now is <see cref="CrossesNow"/>'s to say.
    /// </summary>
    public static bool Crosses(BandDef band, RadioRulesDef rules) => band.path != BandPath.Hf || band.centreMHz >= IonosphereRule.LeastCriticalMHz;

    /// <summary>
    /// Whether a band gets through the ionosphere on a hop now (Radio 0.251.0; docs/development/radio-from-orbit.md, OH4): everything above HF;
    /// HF only above the F2 layer's critical frequency where the path pierces it, raised by the secant of the angle it meets the layer at
    /// (<see cref="IonosphereRule"/>), at each end on the ground. A bounce pierces near each station (<paramref name="bounce"/>
    /// [simplification]). With no ground elevation known, or no HF tables, the rules' fixed limit, as before.
    /// <para>Cost: HF bands only, a slerp and a kept look-up (<see cref="HfService.CriticalMHz"/>) for each end on the ground.</para>
    /// </summary>
    public static bool CrossesNow(BandDef band, PlanetTile? tileA, PlanetTile? tileB, SkyHop? sky, bool bounce, RadioRulesDef rules)
    {
        if (band.path != BandPath.Hf) return true;
        if (sky is not { AnyOnGround: true } hop) return band.centreMHz >= rules.orbitIonosphereMHz;
        // Radio 0.258.0: an end on the ground with no tile (a satellite's link worked out as if overhead) takes the fixed limit, as before
        // 0.251.0; that version let every HF band through there.
        double limit = 0;
        bool live = false;
        if (!double.IsNaN(hop.ElevationARadians))
            (limit, live) = tileA is { } a ? (LimitMHz(a, bounce ? null : tileB, hop.ElevationARadians, rules), true) : (rules.orbitIonosphereMHz, live);
        if (!double.IsNaN(hop.ElevationBRadians))
            (limit, live) = tileB is { } b ? (System.Math.Max(limit, LimitMHz(b, bounce ? null : tileA, hop.ElevationBRadians, rules)), true)
                : (System.Math.Max(limit, rules.orbitIonosphereMHz), live);
        bool passes = band.centreMHz >= limit;
        string variant = passes ? "pass" : "shut";
        if (live && Seen.Wants("radio.orbit-ionosphere", null, variant))
            Seen.Note("radio.orbit-ionosphere", null, band.label, variant, new[]
            {
                new System.Collections.Generic.KeyValuePair<string, double>("bandMHz", band.centreMHz),
                new System.Collections.Generic.KeyValuePair<string, double>("limitMHz", limit),
            });
        return passes;
    }

    /// <summary>
    /// The lowest frequency that passes the layer from a station on the ground toward something this high in its sky, in MHz: the critical
    /// frequency where the path pierces the layer, toward <paramref name="toward"/> (over the station itself without it), times the secant.
    /// </summary>
    public static double LimitMHz(PlanetTile ground, PlanetTile? toward, double elevationRadians, RadioRulesDef rules)
    {
        double radius = rules.orbitPlanetRadiusMetres;
        Vector3 from = Find.WorldGrid.GetTileCenter(ground).normalized, at = from;
        if (toward is { Valid: true } far)
        {
            Vector3 there = Centre(far);
            float whole = Vector3.Angle(from, there) * Mathf.Deg2Rad;
            if (whole > 1e-4f)
                at = Vector3.Slerp(from, there, Mathf.Clamp01((float)(IonosphereRule.PierceAngleRadians(elevationRadians, radius, IonosphereRule.LayerHeightMetres) / whole)));
        }
        return HfService.CriticalMHz(at) is { } critical
            ? IonosphereRule.CrossingMHz(critical, elevationRadians, radius, IonosphereRule.LayerHeightMetres)
            : rules.orbitIonosphereMHz;
    }
}
