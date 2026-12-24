using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// Radio reach drawn on the world map (Radio 0.37.0; the owner's word of 27 Nov 2026, "1, 2, 3, and 4"): with a convoy of the player's
/// selected, a ring for how far its radio reaches a home station's mast on level ground, and its chain home, hop by hop, the weakest hop
/// in amber. Since Radio 0.42.0 the ring of a colony, a relay mast or a relay post is the radio's core's (WorldComponent_PhobosWorldCover).
/// Presentation only.
/// <para>Cost: nothing unless the world map shows such a thing selected; then, each frame, a ring and up to three arcs. The chain is the one
/// the convoy's own reach check last found (kept a tenth of a game hour, as that check is): drawing never searches and never takes a channel.</para>
/// </summary>
public static class ReachDrawing
{
    /// <summary>The far end the ring measures to: a home station's mast on level ground (authored: the mast antenna's height).</summary>
    const float HomeMastMetres = 10f;

    static readonly Dictionary<object, List<(PlanetTile From, PlanetTile To, double MarginDb)>?> chains = new();
    static Material? hopMaterial, weakMaterial, ringMaterial;
    static Material? trailMaterial;
    static Material TrailMaterial => trailMaterial ??= MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, new Color(0.55f, 0.78f, 1f, 0.6f), 3588);
    static Material RingMaterial => ringMaterial ??= MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, new Color(1f, 1f, 1f, 0.35f), 3589);
    static Material HopMaterial => hopMaterial ??= MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, new Color(0.45f, 0.9f, 0.55f, 0.75f), 3590);
    static Material WeakMaterial => weakMaterial ??= MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, new Color(1f, 0.7f, 0.25f, 0.9f), 3591);

    /// <summary>The chain a reach check found for a caller away from home (a convoy, or the aircraft in flight), or null when it found none. Called by
    /// that check only.</summary>
    internal static void Keep(object caller, List<(PlanetTile From, PlanetTile To, double MarginDb)>? hops)
    {
        if (chains.Count > 64) chains.Clear();
        chains[caller] = hops;
    }

    /// <summary>Draws what is selected on the world map now.</summary>
    public static void Draw()
    {
        if (!WorldRendererUtility.WorldSelected) return;
        foreach (WorldObject selected in Find.WorldSelector.SelectedObjects)
        {
            switch (selected)
            {
                // Radio 0.44.0: a caravan on foot too, by its hand-held.
                case Caravan convoy when convoy.Faction == Faction.OfPlayer:
                    Trail(convoy);
                    IReadOnlyList<RelayNode> ends = ConvoyReachSource.ConvoyEnds(convoy);
                    if (ends.Count == 0) break;
                    Ring(convoy.Tile, ends.MaxBy(end => end.End.AntennaHeightMetres)!);
                    // Asks the convoy's reach as its line does (kept, so no new search most frames), then draws the chain it found.
                    _ = ConvoyRadio.Of(convoy);
                    Hops(convoy, null);
                    break;
                // Radio 0.139.0: an aircraft in flight, its hops from where it is.
                case AerialVehicleInFlight { Vehicle: { } vehicle } flight when FlightRadio.HasRadio(flight):
                    Trail(flight);
                    _ = FlightRadio.Of(flight);
                    if (FlightRadio.VoiceEnds(flight) is { Count: > 0 } aloft) FlightRing(flight, aloft[0]);
                    Hops(vehicle, flight.DrawPos);
                    break;
            }
        }
    }

    /// <summary>
    /// Where home has heard it from, place by place (Radio 0.189.0; docs/development/radio-mail.md, ML15). At most the
    /// rules' own number of short lines a frame, for what is selected only.
    /// </summary>
    static void Trail(WorldObject selected)
    {
        if (LastHeard.Of(selected) is not { places: { Count: > 0 } places } track) return;
        for (int i = 1; i < places.Count; i++)
            if (places[i - 1].tile.Layer == places[i].tile.Layer) Arc(Find.WorldGrid.GetTileCenter(places[i - 1].tile), Find.WorldGrid.GetTileCenter(places[i].tile), TrailMaterial, 0.6f);
        // Test row 1299: it has gone on since home last heard it, and the trail stops where it was heard.
        if (selected.Tile != places[places.Count - 1].tile && places[places.Count - 1].tile.Layer == selected.Tile.Layer && Seen.Wants("radio.trail-stops", track.lead))
            Seen.Note("radio.trail-stops", track.lead, track.name, null, new[] { new KeyValuePair<string, double>("tilesPast", WorldPlaces.TilesApart(places[places.Count - 1].tile, selected.Tile)) });
        if (Seen.Wants("radio.trail-drawn", track.lead) && places.Count > 1) Seen.Note("radio.trail-drawn", track.lead, track.name + ", " + places.Count + " places");
    }

    /// <summary>The kept chain of a caller, its weakest hop in amber; the first from <paramref name="from"/> when the caller is between tiles.</summary>
    static void Hops(object caller, Vector3? from)
    {
        if (!chains.TryGetValue(caller, out var hops) || hops is not { Count: > 0 }) return;
        double weakest = hops.Min(h => h.MarginDb);
        for (int i = 0; i < hops.Count; i++)
        {
            bool weak = hops[i].MarginDb <= weakest;
            Vector3 start = i == 0 && from is { } exact ? exact.normalized * Find.WorldGrid.Surface.Radius : Find.WorldGrid.GetTileCenter(hops[i].From);
            Arc(start, Find.WorldGrid.GetTileCenter(hops[i].To), weak ? WeakMaterial : HopMaterial, weak ? 1.2f : 0.8f);
        }
    }

    /// <summary>The horizon ring of an aircraft in flight (Radio 0.139.0), drawn as a circle: the game's own ring would flood every tile inside.</summary>
    static void FlightRing(AerialVehicleInFlight flight, RelayNode end)
    {
        double metres = Propagation.RadioHorizonMetres(end.End.AntennaHeightMetres + end.SiteMetres, HomeMastMetres);
        float tilesPerRadian = WorldPlaces.TilesOfAngle(1f);
        float degrees = (float)(metres / RadioRulesDef.Current.metresPerWorldTile) / tilesPerRadian * Mathf.Rad2Deg;
        KitGlobe.Ring(flight.DrawPos, degrees, Find.WorldGrid.Surface.Radius, RingMaterial, 0.6f);
    }

    /// <summary>A ring at the radio horizon between this end and a home station's mast on level ground, in world tiles.</summary>
    static void Ring(PlanetTile tile, RelayNode end)
    {
        double metres = Propagation.RadioHorizonMetres(end.End.AntennaHeightMetres + end.SiteMetres, HomeMastMetres);
        int tiles = Mathf.Clamp(Mathf.RoundToInt((float)(metres / RadioRulesDef.Current.metresPerWorldTile)), 1, 200);
        KitGlobe.TileRing(tile, tiles);
    }

    /// <summary>A line along the globe's surface: the radio's shared arc (Radio 0.54.0).</summary>
    static void Arc(Vector3 a, Vector3 b, Material material, float width) => KitGlobe.Arc(a, b, material, width);
}

/// <summary>Draws radio reach on the world map each frame it is shown (Radio 0.37.0). Saves nothing.</summary>
public sealed class WorldComponent_PhobosReachDrawing : WorldComponent
{
    public WorldComponent_PhobosReachDrawing(World world) : base(world) { }

    public override void WorldComponentUpdate()
    {
        if (Seen.Wants("radio.reach-drawn", null) && WorldRendererUtility.WorldSelected && Find.WorldSelector.SelectedObjects.Count > 0)
            Seen.Note("radio.reach-drawn", null, Find.WorldSelector.SelectedObjects[0].LabelCap);
        ReachDrawing.Draw();
    }
}
