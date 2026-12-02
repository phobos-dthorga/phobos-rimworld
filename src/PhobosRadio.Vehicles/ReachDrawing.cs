using System.Collections.Generic;
using System.Linq;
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
    static Material? hopMaterial, weakMaterial;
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
                    IReadOnlyList<RelayNode> ends = ConvoyReachSource.ConvoyEnds(convoy);
                    if (ends.Count == 0) break;
                    Ring(convoy.Tile, ends.MaxBy(end => end.End.AntennaHeightMetres)!);
                    // Asks the convoy's reach as its line does (kept, so no new search most frames), then draws the chain it found.
                    _ = ConvoyRadio.Of(convoy);
                    if (chains.TryGetValue(convoy, out var hops) && hops is { Count: > 0 })
                    {
                        double weakest = hops.Min(h => h.MarginDb);
                        foreach (var hop in hops)
                            Arc(Find.WorldGrid.GetTileCenter(hop.From), Find.WorldGrid.GetTileCenter(hop.To), hop.MarginDb <= weakest ? WeakMaterial : HopMaterial,
                                hop.MarginDb <= weakest ? 1.2f : 0.8f);
                    }
                    break;
            }
        }
    }

    /// <summary>A ring at the radio horizon between this end and a home station's mast on level ground, in world tiles.</summary>
    static void Ring(PlanetTile tile, RelayNode end)
    {
        double metres = Propagation.RadioHorizonMetres(end.End.AntennaHeightMetres + end.SiteMetres, HomeMastMetres);
        int tiles = Mathf.Clamp(Mathf.RoundToInt((float)(metres / RadioRulesDef.Current.metresPerWorldTile)), 1, 200);
        GenDraw.DrawWorldRadiusRing(tile, tiles);
    }

    /// <summary>A line along the globe's surface: the radio's shared arc (Radio 0.54.0).</summary>
    static void Arc(Vector3 a, Vector3 b, Material material, float width) => Phobos.Radio.UI.WorldArcs.Arc(a, b, material, width);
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
