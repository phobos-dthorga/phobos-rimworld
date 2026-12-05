using System;
using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Where hidden senders are, as near as the colony's sharpest working telescope can say: each a ring on the world map with the sender somewhere inside. The ring stays put while the sender does,
/// so listening on gives nothing more away; only a sharper telescope draws a smaller one.
/// <para>Cost: with no telescope, or no world object of a listed kind, a count every 250 ticks. Otherwise one walk over the world's objects every 250 ticks, and for each sender a ring of 40 short
/// lines a frame while the world map is shown.</para>
/// </summary>
public static class TelescopeSenders
{
    const int Corners = 40;

    /// <summary>A ring: its middle on the ground, the points along it, and how far it reaches in tiles.</summary>
    sealed class Ring
    {
        public WorldObject sender = null!;
        public PlanetTile tile, middle;
        public int tiles;
        public Vector3[] points = Array.Empty<Vector3>();
    }

    static readonly List<Ring> rings = new();
    /// <summary>The senders the colony was told of, by their number in the world.</summary>
    static List<int> told = new();
    static Dictionary<WorldObjectDef, SkySenderDef>? kinds;
    static Material? line;

    /// <summary>How wide the patches are, in km, or 0 with none.</summary>
    static double AcrossKm => rings.Count == 0 ? 0 : WorldDistance.KmOfTiles(2 * rings[0].tiles);

    public static void Clear()
    {
        rings.Clear();
        told = new List<int>();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref told, "PhobosTelescopeSendersTold", LookMode.Value);
        if (Scribe.mode is LoadSaveMode.LoadingVars or LoadSaveMode.PostLoadInit) told ??= new List<int>();
    }

    static Dictionary<WorldObjectDef, SkySenderDef> Kinds()
    {
        if (kinds != null) return kinds;
        kinds = new Dictionary<WorldObjectDef, SkySenderDef>();
        foreach (SkySenderDef sender in DefDatabase<SkySenderDef>.AllDefsListForReading)
            foreach (string name in sender.worldObjects)
                if (DefDatabase<WorldObjectDef>.GetNamedSilentFail(name) is { } def) kinds[def] = sender;
        return kinds;
    }

    /// <summary>Every 250 ticks: what is heard now, and from where.</summary>
    internal static void Look()
    {
        if (Telescopes.All.Count == 0 || Kinds().Count == 0)
        {
            rings.Clear();
            return;
        }
        ITelescope? sharpest = null;
        foreach (ITelescope telescope in Telescopes.All)
            if (telescope.Stopped == null && (sharpest == null || telescope.Figures.litMetres > sharpest.Figures.litMetres)) sharpest = telescope;
        rings.RemoveAll(ring => sharpest == null || !ring.sender.Spawned);
        if (sharpest == null) return;
        int tiles = TelescopeRule.PatchTiles(sharpest.Figures.litMetres), fresh = 0, moved = 0;
        SkySenderDef? kind = null;
        PlanetTile at = PlanetTile.Invalid;
        foreach (WorldObject sender in Find.WorldObjects.AllWorldObjects)
        {
            if (!Kinds().TryGetValue(sender.def, out SkySenderDef? of) || !WorldPlaces.OnSurface(sender.Tile)) continue;
            Ring? ring = rings.Find(one => one.sender == sender);
            if (ring != null && ring.tile == sender.Tile && ring.tiles == tiles) continue;
            bool elsewhere = ring != null && ring.tile != sender.Tile;
            if (ring == null) rings.Add(ring = new Ring { sender = sender });
            Place(ring, tiles);
            if (!told.Contains(sender.ID))
            {
                told.Add(sender.ID);
                fresh++;
            }
            else if (elsewhere) moved++;
            else continue;
            (kind, at) = (of, ring.middle);
        }
        if (kind == null) return;
        if (fresh > 0)
            Find.LetterStack.ReceiveLetter(kind.letterLabel, kind.letterText.Formatted(sharpest.TelescopeLabel.Named("TELESCOPE"), fresh.Named("COUNT"), WorldDistance.Text(AcrossKm).Named("KM")),
                LetterDefOf.NeutralEvent, new GlobalTargetInfo(at));
        else if (!kind.movedMessage.NullOrEmpty())
            Messages.Message(kind.movedMessage.Formatted(sharpest.TelescopeLabel.Named("TELESCOPE")), new GlobalTargetInfo(at), MessageTypeDefOf.NeutralEvent, historical: false);
        string how = fresh > 0 ? "heard" : "moved";
        if (Seen.Wants("radio.telescope-sender", null, how))
            Seen.Note("radio.telescope-sender", null, fresh + " new, " + moved + " moved", how, new[] { new KeyValuePair<string, double>("tiles", tiles) });
    }

    /// <summary>Puts a ring round a sender, its middle anywhere from which the sender is still inside: the same middle every time for the same sender, place and telescope.</summary>
    static void Place(Ring ring, int tiles)
    {
        PlanetTile tile = ring.sender.Tile;
        (ring.tile, ring.tiles) = (tile, tiles);
        Vector3 there = Find.WorldGrid.GetTileCenter(tile);
        float size = tile.Layer.AverageTileSize, high = there.magnitude;
        (Vector3 side, Vector3 ahead) = Across(there.normalized);
        var dice = new SkyDice(Gen.HashCombineInt(Gen.HashCombineInt(SkySurvey.GalaxySeed, ring.sender.ID), tile.tileId), 7300 + tiles);
        float way = (float)dice.Between(0, 2 * Math.PI), off = (float)Math.Sqrt(dice.Between(0, 1)) * 0.8f * tiles * size;
        Vector3 middle = there + (side * Mathf.Cos(way) + ahead * Mathf.Sin(way)) * off;
        ring.middle = Nearest(tile, middle);
        Vector3 up = middle.normalized;
        (side, ahead) = Across(up);
        ring.points = new Vector3[Corners];
        for (int i = 0; i < Corners; i++)
        {
            float turn = i * 2f * Mathf.PI / Corners;
            ring.points[i] = (up * high + (side * Mathf.Cos(turn) + ahead * Mathf.Sin(turn)) * (tiles * size)).normalized * (high * 1.0008f);
        }
    }

    /// <summary>Two directions along the ground, at right angles.</summary>
    static (Vector3 Side, Vector3 Ahead) Across(Vector3 up)
    {
        Vector3 side = Vector3.Cross(up, Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
        return (side, Vector3.Cross(up, side));
    }

    static readonly List<PlanetTile> beside = new();

    /// <summary>The tile nearest a point, from one not far off: always on to the nearest of its neighbours.</summary>
    static PlanetTile Nearest(PlanetTile from, Vector3 point)
    {
        for (int steps = 0; steps < 60; steps++)
        {
            PlanetTile best = from;
            float least = (Find.WorldGrid.GetTileCenter(from) - point).sqrMagnitude;
            Find.WorldGrid.GetTileNeighbors(from, beside);
            foreach (PlanetTile next in beside)
            {
                float far = (Find.WorldGrid.GetTileCenter(next) - point).sqrMagnitude;
                if (far < least) (best, least) = (next, far);
            }
            if (best == from) break;
            from = best;
        }
        return from;
    }

    /// <summary>Each frame: the rings, while the world map is shown.</summary>
    internal static void DrawRings()
    {
        if (rings.Count == 0 || !WorldRendererUtility.WorldSelected) return;
        // 3590: as the game draws its own lines there. Any lower, and the planet is painted over them.
        line ??= MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, new Color(0.55f, 0.95f, 0.95f, 0.75f), 3590);
        foreach (Ring ring in rings)
            for (int i = 0; i < ring.points.Length; i++)
                KitGlobe.Segment(ring.points[i], ring.points[(i + 1) % ring.points.Length], line, 0.6f);
    }

    /// <summary>For a telescope's own text, or null.</summary>
    internal static string? Text(ITelescope telescope) => rings.Count == 0 || telescope.Stopped != null ? null
        : "PhobosRadioTelescope_Senders".Translate(rings.Count.Named("COUNT"), WorldDistance.Text(AcrossKm).Named("KM")).Resolve();
}
