using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Effects;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

// A building's picture as a layout of parts (Framework 0.1015.0; HM82 to HM86 of docs/development/machines-and-chemistry/huge-pictures.md, slice hm-s15.3;
// the owner's go of 30 Dec 2026). A gargantuan unit is far past the size one picture can be drawn at in full detail, so it is laid out from small parts, each
// drawn once and used as often as it stands there. The model is the wire antennas' DipolePiece, with the layout in XML instead of code.
//
// It is printed into the map's mesh with the building, so it costs nothing a frame: all its parts are on one sheet, which is one material, so the whole unit is
// one piece of the mesh of the one map section its own cell is in, however many parts it has. The guide for other authors: docs/modding/picture-layouts.md.
namespace Phobos.Framework.Upgrades;

/// <summary>One part of a building's picture: a name for the layout to call it by, and where it lies on the sheet.</summary>
public class PhobosPicturePart
{
    [NoTranslate] public string name = "";
    /// <summary>Its place on the sheet in pixels, as a paint program shows it: left, top, width, height, from the upper left corner.</summary>
    public Rect region;
    /// <summary>Its size on the map in cells, for every piece that gives none of its own.</summary>
    public Vector2 size;
}

/// <summary>One line of the layout: a part, where it stands, and when.</summary>
public class PhobosPicturePiece
{
    [NoTranslate] public string part = "";
    /// <summary>Its centre in cells from the building's: east, north.</summary>
    public Vector2 at;
    /// <summary>Its size in cells; left out, the part's own.</summary>
    public Vector2 size;
    /// <summary>Its turn in degrees, anticlockwise.</summary>
    public float angle;
    /// <summary>A higher one is drawn over a lower; equal ones, as they are written.</summary>
    public int order;
    /// <summary>How many of it stand in a row, each <see cref="step"/> cells on from the last (east, north).</summary>
    public int count = 1;
    public Vector2 step;
    /// <summary>On a building made in stages (<see cref="PhobosStagedBuildExtension"/>): it shows once so many stages stand. On any other, it always does.</summary>
    public int stage;
    /// <summary>The upgrades that must all be fitted for it to show.</summary>
    public List<PhobosBuildingUpgradeDef> with = new();
    /// <summary>The upgrades that must not be fitted, where another piece is for them.</summary>
    public List<PhobosBuildingUpgradeDef> without = new();
    /// <summary>The state its building must be in: working, idle, or one the building knows by itself (<see cref="IPhobosPictureStates"/>). Left out, any.</summary>
    [NoTranslate] public string when = "";
    /// <summary>The key of the vessel this is a picture of, on a building that runs a plant: what a drawing of the works finds its parts by. Left out, it is only
    /// a picture.</summary>
    [NoTranslate] public string vessel = "";

    public bool Shows(UpgradeView view, int stagesStanding, Func<string, bool> inState) =>
        stage <= stagesStanding && with.All(view.Has) && !without.Any(view.Has) && (when.Length == 0 || inState(when));
}

/// <summary>
/// A building, or a comp on one, that knows states its picture has pieces for (a furnace's "lit" and "cold"). Null is "not one of mine": the next is asked, and
/// then what any building can say, "working" and "idle". A look is taken every 250 ticks and at each of the building's signals; one that changes in between
/// calls <see cref="CompPhobosPictureLayout.Look"/>.
/// </summary>
public interface IPhobosPictureStates
{
    bool? InPictureState(string state);
}

/// <summary>
/// A building's picture as a layout of parts, all from one sheet. On the building's ThingDef; it gives the building its comp by itself. The building's own
/// <c>graphicData</c> stays for its blueprint, its icon and its place on the map: a picture of the whole, at the size the layout covers.
/// </summary>
public class PhobosPictureLayoutExtension : DefModExtension
{
    /// <summary>The states any building can say of itself.</summary>
    public const string Working = "working", Idle = "idle";

    /// <summary>The sheet that holds every part.</summary>
    [NoTranslate] public string texPath = "";
    /// <summary>The sheet's size in the pixels its regions are measured in, whatever size it is packed at.</summary>
    public Vector2 sheetSize;
    /// <summary>The game's shader for it; left out, Cutout, as a building's own picture.</summary>
    public ShaderTypeDef? shaderType;
    /// <summary>It turns with the building; left out, it lies as it is written whichever way the building faces.</summary>
    public bool turns;
    /// <summary>Another building whose layout this one shows, in place of one of its own: what a build in stages becomes.</summary>
    public ThingDef? sameAs;
    public List<PhobosPicturePart> parts = new();
    public List<PhobosPicturePiece> pieces = new();

    ThingDef? building; // the Def this is on, for its checks
    [Unsaved] Laid?[]? laid;
    [Unsaved] Material? material;
    [Unsaved] Dictionary<string, SheetShare>? regions;

    /// <summary>A layout worked out for one way of facing: from the Def alone, so it is worked out once.</summary>
    internal sealed class Laid
    {
        public readonly List<PlacedPiece> Placed;
        public readonly LayoutBox Box;
        public readonly int Levels;

        internal Laid(List<PlacedPiece> placed)
        {
            Placed = placed;
            Box = PictureLayoutRule.Box(placed);
            Levels = PictureLayoutRule.Levels(placed);
        }
    }

    /// <summary>The layout this building shows: its own, or the one of the building it names.</summary>
    internal PhobosPictureLayoutExtension Source => sameAs?.GetModExtension<PhobosPictureLayoutExtension>() is { sameAs: null } other ? other : this;

    /// <summary>The game resolves a Def's extensions before its comps, so one added here is as good as one written in the XML.</summary>
    public override void ResolveReferences(Def parentDef)
    {
        base.ResolveReferences(parentDef);
        building = parentDef as ThingDef;
        if (building == null) return;
        building.comps ??= new List<CompProperties>();
        if (!building.comps.Any(static comp => comp.compClass == typeof(CompPhobosPictureLayout)))
            building.comps.Add(new CompProperties(typeof(CompPhobosPictureLayout)));
    }

    PhobosPicturePart? Part(string name) => parts.Find(part => part.name == name);

    /// <summary>Its size in cells: the piece's own, or its part's.</summary>
    Vector2 SizeOf(PhobosPicturePiece piece) => piece.size != Vector2.zero ? piece.size : Part(piece.part)?.size ?? Vector2.zero;

    Laid LaidOut(int quarterTurns) => new(PictureLayoutRule.Place(pieces.Select(piece =>
    {
        Vector2 size = SizeOf(piece);
        return new LayoutPiece(piece.part, piece.at.x, piece.at.y, size.x, size.y, piece.angle, piece.order, piece.count, piece.step.x, piece.step.y);
    }).ToList(), quarterTurns));

    /// <summary>Where every piece goes on a building facing this way.</summary>
    internal Laid For(Rot4 facing)
    {
        int turned = turns ? facing.AsInt : 0;
        laid ??= new Laid?[4];
        return laid[turned] ??= LaidOut(turned);
    }

    /// <summary>The sheet, made on first use, on the main thread.</summary>
    internal Material Sheet
    {
        get
        {
            if (material != null) return material;
            material = MaterialPool.MatFrom(texPath, shaderType?.Shader ?? ShaderDatabase.Cutout);
            // Regions are shares of the sheet, so a sheet packed smaller is drawn right; one of another shape than its XML says is cut in the wrong places.
            if (material.mainTexture is { } sheet && Mathf.Abs(sheet.width * sheetSize.y - sheet.height * sheetSize.x) > sheetSize.x + sheetSize.y)
                FrameworkMod.Logger.Warn($"{building?.defName}: its picture sheet {texPath} is {sheet.width} by {sheet.height}, not the shape of its sheetSize, {sheetSize.x} by {sheetSize.y}, so its parts are cut in the wrong places");
            return material;
        }
    }

    /// <summary>What of the sheet a piece shows, in shares from the lower left.</summary>
    internal Rect RegionOf(PhobosPicturePiece piece)
    {
        if (regions == null)
        {
            regions = new Dictionary<string, SheetShare>();
            foreach (PhobosPicturePart part in parts)
                regions[part.name] = PictureLayoutRule.Region(part.region.x, part.region.y, part.region.width, part.region.height, sheetSize.x, sheetSize.y);
        }
        return regions.TryGetValue(piece.part, out SheetShare of) ? Rect.MinMaxRect((float)of.Left, (float)of.Low, (float)of.Right, (float)of.High) : new Rect(0f, 0f, 1f, 1f);
    }

    // ---- What the game says at start-up of a layout that would go wrong ----

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (building == null) yield break;
        if (building.thingClass == null || !typeof(ThingWithComps).IsAssignableFrom(building.thingClass)) yield return "a picture layout needs a building that takes comps (thingClass Building)";
        if (building.drawerType == DrawerType.RealtimeOnly) yield return "a picture layout is printed into the map's mesh, which a RealtimeOnly building never draws: use MapMeshOnly or MapMeshAndRealTime";
        if (sameAs == null)
        {
            foreach (string error in SheetErrors()) yield return error;
        }
        else
        {
            if (Source == this) yield return "its picture is the sameAs " + sameAs.defName + ", which has no picture layout of its own";
            if (parts.Count > 0 || pieces.Count > 0) yield return "it has a sameAs, so its own parts and pieces are never shown";
        }
        foreach (string error in Source.FitErrors(building)) yield return error;
    }

    /// <summary>What is wrong with the sheet and the lines themselves.</summary>
    IEnumerable<string> SheetErrors()
    {
        if (texPath.NullOrEmpty()) yield return "a picture layout has no texPath, the sheet its parts are on";
        if (pieces.Count == 0) yield return "a picture layout has no pieces";
        if (sheetSize.x <= 0f || sheetSize.y <= 0f) yield return "a picture layout has no sheetSize, the sheet's width and height in pixels";
        HashSet<string> names = new();
        foreach (PhobosPicturePart part in parts)
        {
            if (part.name.Length == 0) yield return "a picture part has no name";
            else if (!names.Add(part.name)) yield return "two picture parts are named " + part.name;
            if (!PictureLayoutRule.OnSheet(part.region.x, part.region.y, part.region.width, part.region.height, sheetSize.x, sheetSize.y))
                yield return "picture part " + part.name + "'s region does not lie on the sheet";
        }
        for (int i = 0; i < pieces.Count; i++)
        {
            PhobosPicturePiece piece = pieces[i];
            string named = "picture piece " + (i + 1) + " (" + piece.part + ")";
            Vector2 size = SizeOf(piece);
            if (!names.Contains(piece.part)) yield return named + " names no part of the layout";
            else if (size.x <= 0f || size.y <= 0f) yield return named + " has no size, nor has its part";
            if (piece.count < 1) yield return named + " has a count below 1";
            if (piece.count > 1 && piece.step == Vector2.zero) yield return named + " repeats with no step, so all of them lie in one place";
            if (piece.stage < 0) yield return named + " has a stage below 0";
        }
    }

    /// <summary>What is wrong with this layout on that building.</summary>
    IEnumerable<string> FitErrors(ThingDef on)
    {
        if (on.rotatable && on.size.x != on.size.z && !turns) yield return "it is not square and can be turned, but its picture layout does not turn: add turns to the layout, or rotatable false";
        Laid flat = LaidOut(0);
        if (on.graphicData is { } graphic && !PictureLayoutRule.Within(flat.Box, graphic.drawSize.x, graphic.drawSize.y))
            yield return "its picture layout reaches past its graphicData's drawSize, so it would vanish while still in view: give drawSize the layout's size";
        if (flat.Levels > PictureLayoutRule.MostLevels) yield return "its picture layout lies " + flat.Levels + " deep, more than the " + PictureLayoutRule.MostLevels + " that can be told apart";
        if (on.GetModExtension<PhobosStagedBuildExtension>() is { } build)
        {
            foreach (PhobosPicturePiece piece in pieces)
                if (piece.stage > build.stages.Count) yield return "picture piece " + piece.part + " waits for stage " + piece.stage + " of " + build.stages.Count;
        }
        // A build in stages shows the layout of what it becomes, which alone has the upgrades and the states.
        if (on != building) yield break;
        if (on.GetCompProperties<CompProperties_PhobosBuildingUpgrades>() == null && pieces.Any(static piece => piece.with.Count > 0 || piece.without.Count > 0))
            yield return "its picture layout asks for upgrades, but it takes none (CompProperties_PhobosBuildingUpgrades)";
        if (on.GetModExtension<PhobosUpgradeLooksExtension>()?.looks.Any(static look => look.replaces) == true)
            yield return "an upgrade look replaces its picture, which is a layout: use with and without on the layout's pieces instead";
        if (typeof(IPhobosPictureStates).IsAssignableFrom(on.thingClass) || on.comps.Any(static comp => typeof(IPhobosPictureStates).IsAssignableFrom(comp.compClass))) yield break;
        foreach (string state in pieces.Select(static piece => piece.when).Where(static when => when.Length > 0 && when != Working && when != Idle).Distinct())
            yield return "its picture layout has a piece for when it is " + state + ", which nothing on it can say: any building knows only working and idle";
    }
}

/// <summary>
/// Shows a building's layout of parts (<see cref="PhobosPictureLayoutExtension"/>, which gives the building this comp). It keeps which pieces show, prints those
/// into the map's mesh in place of the building's own picture, and has the mesh made again only when that changes. Derived, never saved. Presentation only.
/// </summary>
public sealed class CompPhobosPictureLayout : ThingComp, ISteadyLook
{
    /// <summary>Which pieces show, by their place in the layout: worked out again after a load, so not saved.</summary>
    readonly DamageMarkSet shown = new();
    /// <summary>The layout, from the Def; not saved.</summary>
    PhobosPictureLayoutExtension? layout;
    /// <summary>What says whether it is at work, found when it is set down; not saved.</summary>
    BuildingAtWork atWork;
    /// <summary>Whether any piece waits on a state, so it must be looked at steadily: from the Def, so not saved.</summary>
    bool watchesState;

    PhobosPictureLayoutExtension? Layout => layout ??= parent.def.GetModExtension<PhobosPictureLayoutExtension>()?.Source;

    /// <summary>The parts of the stage under way, by their place among the pieces laid out, in the order they come, and how many of them stand (Framework 0.1051.0):
    /// worked out again from the build, so not saved.</summary>
    List<int> coming = new();
    int arrived; // not saved, as above

    /// <summary>Whether any of it shows: while none does, the building draws what it would without a layout.</summary>
    public bool AnyShown => shown.Any || arrived > 0;
    /// <summary>Whether all that shows is what has come of a build's first stage with parts.</summary>
    public bool FirstComing => !shown.Any && arrived > 0;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        atWork = BuildingAtWork.On(parent);
        watchesState = Layout?.pieces.Exists(static piece => piece.when.Length > 0) == true;
        if (watchesState) MapRegistry<ISteadyLook>.Add(parent.Map, this);
        Forget();
        Look();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        if (watchesState) MapRegistry<ISteadyLook>.Remove(map, this);
        Forget();
        base.PostDeSpawn(map, mode);
    }

    public void SteadyLook() => Look();

    /// <summary>Power on or off, fuel in or out, an upgrade fitted or taken off: the building tells its comps of each.</summary>
    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        Look();
    }

    /// <summary>Works out which pieces show; when that changed, has the map's mesh made again under the building.</summary>
    public void Look()
    {
        if (!parent.Spawned || Layout is not { } laid) return;
        UpgradeView view = UpgradeView.Now(parent);
        int standing = StagesStanding;
        bool changed = false;
        for (int i = 0; i < laid.pieces.Count; i++) changed |= shown.Set(i, laid.pieces.Count, laid.pieces[i].Shows(view, standing, InState));
        List<int> next = Coming(laid, view, standing);
        int stand = StageGrowthRule.Standing(ShareOfStage, next.Count);
        changed |= stand != arrived || (stand > 0 && !next.SequenceEqual(coming));
        coming = next;
        arrived = stand;
        if (changed) parent.DirtyMapMesh(parent.Map);
    }

    void Forget()
    {
        shown.Clear();
        coming.Clear();
        arrived = 0;
    }

    float ShareOfStage => parent is Building_PhobosStagedBuild { AllBuilt: false } build ? build.StageShare : 0f;

    /// <summary>The parts the stage under way brings, in the order they come; none on anything but a build in stages.</summary>
    List<int> Coming(PhobosPictureLayoutExtension laid, UpgradeView view, int standing)
    {
        if (parent is not Building_PhobosStagedBuild { AllBuilt: false }) return new List<int>();
        List<PlacedPiece> placed = laid.For(parent.Rotation).Placed;
        IntVec2 size = parent.RotatedSize;
        return StageGrowthRule.Order(placed, i => laid.pieces[placed[i].Piece] is { } line && line.stage == standing + 1 && line.Shows(view, standing + 1, InState), size.x > size.z);
    }

    /// <summary>After a bit of work: when another part of the stage under way is due, or a hit took one back, has the mesh made again.</summary>
    /// <returns>The part that has just come, or null.</returns>
    public PlacedPiece? Grow()
    {
        if (coming.Count == 0 || !parent.Spawned || Layout is not { } laid) return null;
        int stand = StageGrowthRule.Standing(ShareOfStage, coming.Count);
        if (stand == arrived) return null;
        bool more = stand > arrived;
        arrived = stand;
        parent.DirtyMapMesh(parent.Map);
        return more ? laid.For(parent.Rotation).Placed[coming[stand - 1]] : null;
    }

    bool HasCome(int placed)
    {
        for (int i = 0; i < arrived; i++)
            if (coming[i] == placed) return true;
        return false;
    }

    /// <summary>The stages that stand of a build in stages; of anything else, all there could be.</summary>
    int StagesStanding => parent is Building_PhobosStagedBuild build ? build.Done : int.MaxValue;

    bool InState(string state)
    {
        if ((parent as IPhobosPictureStates)?.InPictureState(state) is { } itself) return itself;
        foreach (ThingComp comp in parent.AllComps)
            if ((comp as IPhobosPictureStates)?.InPictureState(state) is { } said) return said;
        return state switch
        {
            PhobosPictureLayoutExtension.Working => atWork.Now.working,
            PhobosPictureLayoutExtension.Idle => !atWork.Now.working,
            _ => false,
        };
    }

    /// <summary>The layout stands in place of the building's own picture.</summary>
    public override bool DontDrawParent() => AnyShown;

    public override void PostPrintOnto(SectionLayer layer)
    {
        base.PostPrintOnto(layer);
        if (!AnyShown || Layout is not { } laid) return;
        PhobosPictureLayoutExtension.Laid whole = laid.For(parent.Rotation);
        Material sheet = laid.Sheet;
        int before = layer.GetSubMesh(sheet).verts.Count, due = 0;
        for (int i = 0; i < whole.Placed.Count; i++)
        {
            PlacedPiece piece = whole.Placed[i];
            if (!shown.IsShown(piece.Piece) && !HasCome(i)) continue;
            due++;
            // The game turns a plane clockwise by its angle; the layout's angles run anticlockwise.
            BuildingPlanes.Print(layer, parent, new Vector3((float)piece.X, 0f, (float)piece.Z), new Vector2((float)piece.Width, (float)piece.Height), sheet,
                -(float)piece.AngleDegrees, region: laid.RegionOf(laid.pieces[piece.Piece]),
                height: north => (float)PictureLayoutRule.Height(whole.Box, whole.Levels, piece.Level, north));
        }
        if (Seen.On) NoteSeen(layer.GetSubMesh(sheet), before, due, laid);
    }

    /// <summary>Seen in play: read back from the mesh, that every piece due is in it, in the one material, and none higher than a layout may rise. The variant is
    /// what a player could tell apart: the stage, or the state.</summary>
    void NoteSeen(LayerSubMesh mesh, int before, int due, PhobosPictureLayoutExtension laid)
    {
        string variant = parent is Building_PhobosStagedBuild build ? "stage " + build.Done + (arrived > 0 ? " growing" : "")
            : laid.pieces.Where((piece, i) => piece.when.Length > 0 && shown.IsShown(i)).Select(static piece => piece.when).FirstOrDefault() ?? "plain";
        int printed = (mesh.verts.Count - before) / 4;
        float rise = 0f;
        for (int i = before; i < mesh.verts.Count; i++) rise = Mathf.Max(rise, mesh.verts[i].y - parent.DrawPos.y);
        bool held = printed == due && rise <= PictureLayoutRule.Top + 0.0001;
        if (Seen.WantsResult("framework.picture-layout", held, parent, variant))
            Seen.Result("framework.picture-layout", held, parent, printed + " of " + due + " pieces in the map's mesh", variant,
                new[] { new KeyValuePair<string, double>("pieces", printed), new KeyValuePair<string, double>("due", due), new KeyValuePair<string, double>("rise", rise) });
    }

    /// <summary>Adds its pieces for the Upgrades window, back to front, with the upgrades the window asks of; true when they are the building's whole picture.</summary>
    internal bool AddPieces(UpgradeView view, List<UpgradePiece> pieces)
    {
        if (Layout is not { } laid) return false;
        int standing = StagesStanding, before = pieces.Count;
        foreach (PlacedPiece piece in laid.For(parent.Rotation).Placed)
        {
            PhobosPicturePiece line = laid.pieces[piece.Piece];
            if (line.Shows(view, standing, InState))
                pieces.Add(new UpgradePiece(laid.Sheet.mainTexture, new Vector2((float)piece.X, (float)piece.Z), new Vector2((float)piece.Width, (float)piece.Height),
                    (float)piece.AngleDegrees, Color.white) { Region = laid.RegionOf(line) });
        }
        return pieces.Count > before;
    }
}

/// <summary>Prints a picture into the map's mesh over a building: the one printer of its upgrades' looks (<see cref="CompPhobosBuildingUpgrades"/>) and of its
/// layout of parts (Framework 0.1015.0).</summary>
static class BuildingPlanes
{
    /// <param name="offset">From the building's middle; its height is over the building's own.</param>
    /// <param name="clockwise">Degrees, as the game turns a plane.</param>
    /// <param name="region">What of the texture it shows, in shares from the lower left; the whole of it where none is given.</param>
    /// <param name="height">How high it lies over the offset's height, by cells north of the building's middle, in place of the game's own small rise from a
    /// picture's foot to its top.</param>
    public static void Print(SectionLayer layer, Thing building, Vector3 offset, Vector2 size, Material material, float clockwise = 0f, bool mirrored = false,
        Rect? region = null, Func<float, float>? height = null)
    {
        Vector2[]? uvs = null;
        if (region is { } share)
        {
            uvs = new Vector2[4];
            Printer_Plane.GetUVs(share, out uvs[0], out uvs[1], out uvs[2], out uvs[3], mirrored);
        }
        Vector3 middle = building.DrawPos;
        Printer_Plane.PrintPlane(layer, middle + offset, size, material, clockwise, mirrored, uvs);
        if (height == null) return;
        List<Vector3> verts = layer.GetSubMesh(material).verts;
        for (int i = verts.Count - 4; i < verts.Count; i++)
        {
            Vector3 at = verts[i];
            verts[i] = new Vector3(at.x, middle.y + offset.y + height(at.z - middle.z), at.z);
        }
    }
}
