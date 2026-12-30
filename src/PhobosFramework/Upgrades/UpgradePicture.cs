using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Upgrades;

/// <summary>
/// One picture a building shows while certain upgrades are fitted (D'thorga Framework 0.416.0; owner, 3 Dec 2026, of a tower offered on an antenna that
/// showed none: "The tower and any like it should resemble visually what the upgrades can offer and vice versa"). Data, on the building.
/// </summary>
public class PhobosUpgradeLook
{
    /// <summary>The upgrades that must all be fitted for it to show.</summary>
    public List<PhobosBuildingUpgradeDef> with = new();
    /// <summary>The upgrades that must not be fitted, where another look is for them.</summary>
    public List<PhobosBuildingUpgradeDef> without = new();
    [NoTranslate] public string texPath = "";
    /// <summary>Its size in cells, and its centre's place from the building's own.</summary>
    public Vector2 drawSize = Vector2.one;
    public Vector3 drawOffset;
    /// <summary>Its height over the building's picture; below 0 is under it.</summary>
    public float altitude = 0.02f;
    /// <summary>It takes the place of the building's own picture rather than being added to it.</summary>
    public bool replaces;
    /// <summary>It turns with the building, for one whose own picture does (0.468.0); else it lies as it was drawn whichever way the building faces.</summary>
    public bool turns;
    /// <summary>It has a picture drawn from the side (Framework 0.675.0), as the game's Graphic_Multi has: texPath_north facing north or south,
    /// texPath_east facing east, and the same mirrored facing west. It is drawn upright, never turned.</summary>
    public bool sides;

    [Unsaved] Material? material;
    [Unsaved] Material? sideMaterial;

    /// <summary>Made on first use, on the main thread: the front, for a look with sides.</summary>
    public Material Material => material ??= MaterialPool.MatFrom(sides ? texPath + "_north" : texPath, ShaderDatabase.Cutout);

    /// <summary>The picture for a facing, and whether it is mirrored.</summary>
    public (Material material, bool mirrored) For(Rot4 facing)
    {
        if (!sides || facing == Rot4.North || facing == Rot4.South) return (Material, false);
        sideMaterial ??= MaterialPool.MatFrom(texPath + "_east", ShaderDatabase.Cutout);
        return (sideMaterial, facing == Rot4.West);
    }

    public bool Shows(UpgradeView view) => with.All(view.Has) && !without.Any(view.Has);
}

/// <summary>What a building's upgrades look like on it (0.416.0): every look that shows is drawn into the map's mesh, so it costs nothing a frame, and the
/// upgrades' window draws the same ones before an upgrade is ordered.</summary>
public class PhobosUpgradeLooksExtension : DefModExtension
{
    public List<PhobosUpgradeLook> looks = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (PhobosUpgradeLook look in looks)
        {
            if (look.sides && look.turns) yield return "look " + look.texPath + " has sides and turns: a look with sides is drawn upright";
        }
        foreach (PhobosUpgradeLook look in looks)
        {
            if (look.with.Count == 0) yield return "PhobosUpgradeLooksExtension has a look with no upgrade in <with>";
            if (look.texPath.NullOrEmpty()) yield return "PhobosUpgradeLooksExtension has a look with no texPath";
        }
    }
}

/// <summary>A building's upgrades as they are, or as they would be with one more or one fewer: what a picture or a figure is asked by (0.416.0).</summary>
public readonly struct UpgradeView
{
    readonly CompPhobosBuildingUpgrades? comp;
    readonly PhobosBuildingUpgradeDef? extra, gone;

    UpgradeView(CompPhobosBuildingUpgrades? comp, PhobosBuildingUpgradeDef? extra, PhobosBuildingUpgradeDef? gone)
    {
        this.comp = comp;
        this.extra = extra;
        this.gone = gone;
    }

    /// <summary>The building as it stands.</summary>
    public static UpgradeView Now(Thing thing) => new(thing.TryGetComp<CompPhobosBuildingUpgrades>(), null, null);

    /// <summary>The building with this upgrade on it, whether or not it has it now.</summary>
    public static UpgradeView With(CompPhobosBuildingUpgrades comp, PhobosBuildingUpgradeDef def) => new(comp, def, null);

    /// <summary>The building without this upgrade.</summary>
    public static UpgradeView Without(CompPhobosBuildingUpgrades comp, PhobosBuildingUpgradeDef def) => new(comp, null, def);

    public bool Has(PhobosBuildingUpgradeDef def) => def != gone && (def == extra || comp?.Has(def) == true);

    /// <summary>What a figure reads: as the building's own comps read it, by the same rule.</summary>
    public float Figure(string name, float own)
    {
        if (comp == null) return own;
        if (extra == null && gone == null) return comp.Figure(name, own);
        List<float> set = new();
        foreach (PhobosBuildingUpgradeDef def in comp.Fitted) if (def != gone && def != extra) Add(def, name, set);
        if (extra != null) Add(extra, name, set);
        return set.Count == 0 ? own : BuildingUpgradeRule.Figure(set, own);
    }

    static void Add(PhobosBuildingUpgradeDef def, string name, List<float> set)
    {
        foreach (PhobosUpgradeFigure figure in def.figures) if (figure.name == name) set.Add(figure.value);
    }
}

/// <summary>One piece of a building's picture, in cells from the building's centre (x east, y north), as the upgrades' window draws it (0.416.0). One with no
/// texture is a wire or a cable: a line as long as its width. Each is turned anticlockwise by its angle.</summary>
public readonly record struct UpgradePiece(Texture? Texture, Vector2 Centre, Vector2 Size, float AngleDegrees, Color Colour)
{
    /// <summary>What of its texture it shows, in shares from the lower left; all of it where null (0.1015.0). Beside the constructor, never in it: a mod built against
    /// an older Framework calls the one with five.</summary>
    public Rect? Region { get; init; }
}

/// <summary>A building, or a comp on one, that draws itself from pieces and can say what it would look like with other upgrades (0.416.0).</summary>
public interface IPhobosUpgradePicture
{
    /// <summary>Adds its pieces, back to front. A building returns true when they are the whole of it, so its own picture is not drawn too.</summary>
    bool AddPieces(UpgradeView view, List<UpgradePiece> pieces);
}

/// <summary>A comp that can say what an upgrade would do to this very building, in the player's words (0.416.0), or null.</summary>
public interface IPhobosUpgradeNote
{
    string? UpgradeNote(PhobosBuildingUpgradeDef def, UpgradeView without, UpgradeView with);
}

/// <summary>The picture of a building with a set of upgrades, worked out for the window (0.416.0).</summary>
public static class UpgradePicture
{
    /// <summary>Its pieces, back to front: its own (or the game's picture of it), then the looks that show, then what its comps draw.</summary>
    public static List<UpgradePiece> Of(ThingWithComps building, UpgradeView view)
    {
        List<UpgradePiece> pieces = new(), above = new();
        bool own = building is IPhobosUpgradePicture self && self.AddPieces(view, pieces);
        own |= building.TryGetComp<CompPhobosPictureLayout>()?.AddPieces(view, pieces) == true;
        if (building.def.GetModExtension<PhobosUpgradeLooksExtension>()?.looks is { } looks)
        {
            foreach (PhobosUpgradeLook look in looks)
            {
                if (!look.Shows(view)) continue;
                own |= look.replaces;
                (look.altitude < 0f ? pieces : above).Add(new UpgradePiece(look.Material.mainTexture, new Vector2(look.drawOffset.x, look.drawOffset.z), look.drawSize, 0f, Color.white));
            }
        }
        if (!own && building.def.graphicData is { } data && building.Graphic?.MatAt(building.Rotation, building)?.mainTexture is { } texture)
        {
            Vector3 offset = data.DrawOffsetForRot(building.Rotation);
            pieces.Add(new UpgradePiece(texture, new Vector2(offset.x, offset.z), data.drawSize, 0f, Color.white));
        }
        if (building.TryGetComp<CompPhobosBuildingUpgrades>() is { } upgrades)
        {
            foreach (PhobosBuildingUpgradeDef def in upgrades.Available)
            {
                if (def.overlay == null || !view.Has(def) || !def.OverlayShownWith(view.Has) || def.OverlayGraphic?.MatAt(building.Rotation, building)?.mainTexture is not { } over) continue;
                Vector3 offset = def.overlay.DrawOffsetForRot(building.Rotation);
                above.Add(new UpgradePiece(over, new Vector2(offset.x, offset.z), def.overlay.drawSize, 0f, Color.white));
            }
        }
        pieces.AddRange(above);
        foreach (ThingComp comp in building.AllComps) if (comp is IPhobosUpgradePicture drawn) drawn.AddPieces(view, pieces);
        return pieces;
    }

    /// <summary>The box round the pieces, in cells.</summary>
    public static Rect Bounds(List<UpgradePiece> pieces)
    {
        if (pieces.Count == 0) return new Rect(0f, 0f, 1f, 1f);
        float left = float.MaxValue, right = float.MinValue, low = float.MaxValue, high = float.MinValue;
        foreach (UpgradePiece piece in pieces)
        {
            float turn = piece.AngleDegrees * Mathf.Deg2Rad, cos = Mathf.Abs(Mathf.Cos(turn)), sin = Mathf.Abs(Mathf.Sin(turn));
            float w = (piece.Size.x * cos + piece.Size.y * sin) / 2f, h = (piece.Size.x * sin + piece.Size.y * cos) / 2f;
            left = Math.Min(left, piece.Centre.x - w);
            right = Math.Max(right, piece.Centre.x + w);
            low = Math.Min(low, piece.Centre.y - h);
            high = Math.Max(high, piece.Centre.y + h);
        }
        return Rect.MinMaxRect(left, low, right, high);
    }

    /// <summary>Draws the pieces in a rect at so many pixels a cell, the box's middle on the rect's. A line is never thinner than a pixel and a half.</summary>
    public static void Draw(Rect into, List<UpgradePiece> pieces, Rect bounds, float pixelsACell)
    {
        Vector2 Place(Vector2 cells) => new(into.center.x + (cells.x - bounds.center.x) * pixelsACell, into.center.y - (cells.y - bounds.center.y) * pixelsACell);
        foreach (UpgradePiece piece in pieces)
        {
            if (piece.Texture == null)
            {
                float turn = piece.AngleDegrees * Mathf.Deg2Rad;
                Vector2 along = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (piece.Size.x / 2f);
                Widgets.DrawLine(Place(piece.Centre - along), Place(piece.Centre + along), piece.Colour, Mathf.Max(1.5f, piece.Size.y * pixelsACell));
                continue;
            }
            // The window turns a picture clockwise by its angle, as the map does.
            Widgets.DrawTextureFitted(new Rect(0f, 0f, piece.Size.x * pixelsACell, piece.Size.y * pixelsACell) { center = Place(piece.Centre) }, piece.Texture, 1f, piece.Size,
                piece.Region ?? new Rect(0f, 0f, 1f, 1f), -piece.AngleDegrees);
        }
    }
}
