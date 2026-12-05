using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// The world map kit's one selected-mark object (GAT2 in docs/development/frameworks-to-gather-2026-12-06.md): it stands where the selected
/// mark is, so the game's own info pane, inspect text and buttons work for a thing with no world object of its own (a radar contact, an ally's
/// flight, help on its way). It follows its mark by key while selected and goes once nothing selects it.
/// <para><b>Never saved</b>: its Def has <c>saved</c> false, and the game's world-object saving leaves such an object out of the save and puts
/// it back after (<c>WorldObjectsHolder.ExposeData</c>). It draws nothing itself: the kit draws the mark, and the game its selection brackets.</para>
/// </summary>
public class WorldObject_PhobosKitMark : WorldObject
{
    private KitGlobeMark? mark;

    /// <summary>The mark it stands for now.</summary>
    public KitGlobeMark? Mark => mark;

    /// <summary>Moves it to its mark's place this frame.</summary>
    internal void Follow(KitGlobeMark next)
    {
        mark = next;
        if (next.Tile.Valid && next.Tile != Tile) Tile = next.Tile;
    }

    public override Vector3 DrawPos => mark?.At ?? base.DrawPos;

    public override string Label => mark?.Label ?? base.Label;

    public override string GetInspectString() => mark?.Selection?.Inspect() ?? string.Empty;

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (mark?.Selection is not { } selection) yield break;
        foreach (Gizmo gizmo in selection.Gizmos()) yield return gizmo;
    }

    /// <summary>The kit draws the mark itself.</summary>
    public override void Draw() { }
}

/// <summary>The kit's own Defs.</summary>
[DefOf]
public static class KitDefOf
{
    /// <summary>The selected-mark object's Def: never saved.</summary>
    public static WorldObjectDef PhobosKitSelectedMark = null!;

    static KitDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(KitDefOf));
}
