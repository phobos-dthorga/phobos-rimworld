using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Environment;
using Phobos.Framework.Upgrades;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>The mooring post's berth (working boats, WB16 and WB46; every figure authored [A]): the hull it holds as built. An upgrade's "berthCells" and
/// "berthBeam" figures hold a longer one, and one granting "PhobosMooringServices" brings a run of power, water or fuel to the boat moored there.</summary>
public class CompProperties_PhobosMooringPost : CompProperties
{
    /// <summary>The longest hull, in cells, and her widest beam: as built, the Trawler (2 by 5) and the Dinghy (2 by 4).</summary>
    public int berthCells = 5;
    public int berthBeam = 2;

    /// <summary>The fender drawn on the post's water side as built, and the one each upgrade brings in its place (D'thorga Vehicles 0.153.0).</summary>
    public string fenderTexPath = "";
    public List<PhobosMooringFender> fenders = new();

    /// <summary>The fender's size, and how far out from the post's middle it is drawn, in cells [A].</summary>
    public Vector2 fenderSize = new(2.1f, 0.7f);
    public float fenderOut = 0.55f;

    public CompProperties_PhobosMooringPost() => compClass = typeof(CompPhobosMooringPost);
}

/// <summary>The fender an upgrade brings: its picture is drawn with the long side along the shore and the rubber at the bottom, facing the water.</summary>
public class PhobosMooringFender
{
    public PhobosBuildingUpgradeDef? with;
    public string texPath = "";

    [Unsaved] Material? material;

    public Material Material => material ??= MaterialPool.MatFrom(texPath, ShaderDatabase.Cutout);
}

/// <summary>
/// A mooring post (D'thorga Vehicles 0.152.0, Framework 0.580.0; mooring itself 0.153.0 and 0.583.0; docs/development/working-boats.md, WB16 and WB46). It draws the
/// berth it holds on the water side it faces, and a boat stopped on that berth, if the berth holds her, is moored to it (<see cref="Moorings"/>). Its fender is
/// drawn on the berth's side. Its upgrades hold a longer hull, and the steel bollards bring the colony's runs of power, water and fuel out to the boat
/// (<see cref="VehiclePipes.Ground"/>). Saves nothing: who is moored is read from where the boats stand.
/// </summary>
public sealed class CompPhobosMooringPost : ThingComp
{
    public const string LengthFigure = "berthCells", BeamFigure = "berthBeam", Services = "PhobosMooringServices";

    /// <summary>The ability the iron and steel bollards grant (the owner's answer to wb-iron-loading, 10 Dec 2026), and the figure on the upgrade
    /// that says how much faster people carrying goods aboard a boat moored there walk [A].</summary>
    public const string QuickLoading = "PhobosMooringQuickLoading", LoadingFigure = "loadingSpeed";

    CompPhobosBuildingUpgrades? upgrades;

    public CompProperties_PhobosMooringPost Props => (CompProperties_PhobosMooringPost)props;

    public static IReadOnlyList<CompPhobosMooringPost> On(Map map) => MapRegistry<CompPhobosMooringPost>.On(map);

    public int BerthCells => (int)(upgrades?.Figure(LengthFigure, Props.berthCells) ?? Props.berthCells);
    public int BerthBeam => (int)(upgrades?.Figure(BeamFigure, Props.berthBeam) ?? Props.berthBeam);

    /// <summary>Whether it brings runs of power, water and fuel to the boat moored there: the steel bollards' service box.</summary>
    public bool GivesServices => upgrades?.Grants(Services) == true;

    /// <summary>How much faster people walk while carrying goods aboard a boat moored here: 1 at the timber pile, the upgrade's figure at the bollards.</summary>
    public float LoadingSpeed => upgrades != null && upgrades.Grants(QuickLoading) ? upgrades.Figure(LoadingFigure, 1f) : 1f;

    /// <summary>The berth's cells, as one rectangle.</summary>
    public CellRect Berth => MooringBerths.Rect(parent.Position, parent.Rotation, BerthCells, BerthBeam);

    public MooringFit FitFor(int length, int beam) => MooringRule.Fit(length, beam, BerthCells, BerthBeam);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        upgrades = parent.GetComp<CompPhobosBuildingUpgrades>();
        MapRegistry<CompPhobosMooringPost>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        // The boats it served take up what they laid over the water at once; their next look lays again what still stands (on land, or at another post).
        LiftServices(map);
        MapRegistry<CompPhobosMooringPost>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        // An upgrade fitted or taken off: the berth or the services may have changed.
        if (signal == CompPhobosBuildingUpgrades.ChangedSignal && parent.Spawned) LiftServices(parent.Map);
    }

    void LiftServices(Map map)
    {
        CellRect berth = Berth;
        foreach (VehiclePawn boat in Moorings.Boats(map))
        {
            if (!boat.OccupiedRect().Overlaps(berth)) continue;
            if (boat.AllComps.OfType<VehiclePipes.IHost>().FirstOrDefault() is { } host) VehiclePipes.Leave(host);
        }
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        MooringBerths.Draw(parent.Position, parent.Rotation, BerthCells, BerthBeam, parent.Map);
    }

    /// <summary>The fender of what is fitted, on the water side, into the map's mesh with the post: nothing is drawn each frame.</summary>
    public override void PostPrintOnto(SectionLayer layer)
    {
        base.PostPrintOnto(layer);
        Material? fender = Fender();
        if (fender == null) return;
        Rot4 facing = parent.Rotation;
        Vector3 at = parent.DrawPos + facing.FacingCell.ToVector3() * Props.fenderOut;
        at.y = parent.DrawPos.y - 0.01f;
        // Drawn with the rubber at the bottom, which faces the water when the post faces south.
        Printer_Plane.PrintPlane(layer, at, Props.fenderSize, fender, (facing.AsAngle + 180f) % 360f);
        if (Seen.Wants("vehicles.mooring-post.fender", parent, fender.mainTexture?.name ?? ""))
            Seen.Note("vehicles.mooring-post.fender", parent, facing.ToStringHuman(), fender.mainTexture?.name ?? "");
    }

    Material? Fender()
    {
        if (upgrades != null)
        {
            foreach (PhobosMooringFender fender in Props.fenders)
            {
                if (fender.with != null && upgrades.Fitted.Contains(fender.with)) return fender.Material;
            }
        }
        return Props.fenderTexPath.NullOrEmpty() ? null : MaterialPool.MatFrom(Props.fenderTexPath, ShaderDatabase.Cutout);
    }

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return "";
        int blocked = MooringBerths.Blocked(parent.Position, parent.Rotation, BerthCells, BerthBeam, parent.Map);
        if (Seen.Wants("vehicles.mooring-post.berth", parent, BerthCells.ToString()))
            Seen.Note("vehicles.mooring-post.berth", parent, BerthCells + " by " + BerthBeam, BerthCells.ToString(),
                values: new[] { new KeyValuePair<string, double>("cells", BerthCells), new KeyValuePair<string, double>("beam", BerthBeam), new KeyValuePair<string, double>("blocked", blocked) });
        var text = new StringBuilder("PhobosHarbour_Berth".Translate(BerthCells.Named("CELLS"), BerthBeam.Named("BEAM")).Resolve());
        if (blocked > 0) text.Append('\n').Append("PhobosHarbour_BerthBlocked".Translate(blocked.Named("COUNT")).Resolve());
        // WB16: only while selected, so the water is read only when someone looks.
        if (Find.Selector.IsSelected(parent))
        {
            (bool turns, bool getsOut) = Waterways.Look(parent.Position, parent.Rotation, BerthCells, BerthBeam, parent.Map);
            if (!turns) text.Append('\n').Append("PhobosHarbour_NoBasin".Translate(BerthCells.Named("CELLS")).Resolve());
            if (!getsOut) text.Append('\n').Append("PhobosHarbour_NoWayOut".Translate(BerthBeam.Named("BEAM")).Resolve());
        }
        bool anyone = false;
        CellRect berth = Berth;
        foreach (VehiclePawn boat in Moorings.Boats(parent.Map))
        {
            if (!boat.OccupiedRect().Overlaps(berth)) continue;
            anyone = true;
            text.Append('\n').Append(MooringWords.AtPost(boat, this));
        }
        if (!anyone) text.Append('\n').Append("PhobosHarbour_BerthEmpty".Translate().Resolve());
        if (LoadingSpeed > 1f) text.Append('\n').Append("PhobosHarbour_QuickLoading".Translate((LoadingSpeed - 1f).ToStringPercent().Named("SPEED")).Resolve());
        if (GivesServices) text.Append('\n').Append("PhobosHarbour_Services".Translate().Resolve());
        return text.ToString();
    }
}

/// <summary>
/// Which boats are moored, and where (working boats, WB16; D'thorga Vehicles 0.153.0, Framework 0.583.0). A boat of any side, stopped on some cell of a post's berth
/// that holds her, is moored to that post: a caller of another side's moors as the colony's own boats do (WB48). Read from where the boats stand, never saved;
/// a few posts are looked over at each ask, so it is asked at a vehicle's pipe look and in inspect panes, never each tick.
/// </summary>
public static class Moorings
{
    public static bool IsBoat(VehiclePawn vehicle) => vehicle.VehicleDef.type == VehicleType.Sea;

    /// <summary>Every boat spawned on the map, of any side.</summary>
    public static IEnumerable<VehiclePawn> Boats(Map map)
    {
        IReadOnlyList<Pawn> pawns = map.mapPawns.AllPawnsSpawned;
        for (int i = 0; i < pawns.Count; i++)
        {
            if (pawns[i] is VehiclePawn vehicle && IsBoat(vehicle)) yield return vehicle;
        }
    }

    public static (int length, int beam) Hull(VehiclePawn boat) => MooringRule.Hull(boat.VehicleDef.size.x, boat.VehicleDef.size.z);

    public static bool Stopped(VehiclePawn boat) => boat.vehiclePather is not { Moving: true };

    /// <summary>The post she is moored at, or null: she must be a boat, stopped, on its berth, and held by it.</summary>
    public static CompPhobosMooringPost? PostOf(VehiclePawn vehicle)
    {
        if (!vehicle.Spawned || !IsBoat(vehicle)) return null;
        IReadOnlyList<CompPhobosMooringPost> posts = CompPhobosMooringPost.On(vehicle.Map);
        if (posts.Count == 0) return null;
        bool stopped = Stopped(vehicle);
        (int length, int beam) = Hull(vehicle);
        CellRect hull = vehicle.OccupiedRect();
        for (int i = 0; i < posts.Count; i++)
        {
            CompPhobosMooringPost post = posts[i];
            if (MooringRule.Moored(stopped, post.Berth.Overlaps(hull), post.FitFor(length, beam))) return post;
        }
        return null;
    }
}

/// <summary>The words for a boat at a post, for the post's pane and the harbour board. Presentation only.</summary>
public static class MooringWords
{
    /// <summary>What the boat on this post's berth is doing there: moored, passing, or too large for it.</summary>
    public static string AtPost(VehiclePawn boat, CompPhobosMooringPost post)
    {
        (int length, int beam) = Moorings.Hull(boat);
        MooringFit fit = post.FitFor(length, beam);
        if (fit == MooringFit.TooLong)
            return "PhobosHarbour_TooLong".Translate(boat.LabelShort.Named("BOAT"), length.Named("CELLS"), post.BerthCells.Named("BERTH")).Resolve();
        if (fit == MooringFit.TooWide)
            return "PhobosHarbour_TooWide".Translate(boat.LabelShort.Named("BOAT"), beam.Named("BEAM"), post.BerthBeam.Named("BERTH")).Resolve();
        if (!Moorings.Stopped(boat)) return "PhobosHarbour_Passing".Translate(boat.LabelShort.Named("BOAT")).Resolve();
        if (Seen.Wants("vehicles.mooring.moored", boat, post.GivesServices ? "services" : "plain"))
            Seen.Note("vehicles.mooring.moored", boat, post.parent.LabelShort, post.GivesServices ? "services" : "plain",
                values: new[] { new KeyValuePair<string, double>("length", length), new KeyValuePair<string, double>("berth", post.BerthCells) });
        // Her name and port (Framework 0.590.0; WB58).
        if (BoatRegistry.PortOf(boat) is { } port)
            return "PhobosHarbour_MooredFrom".Translate(boat.LabelShort.Named("BOAT"), port.Named("PORT")).Resolve();
        return "PhobosHarbour_Moored".Translate(boat.LabelShort.Named("BOAT")).Resolve();
    }

    /// <summary>The board's word for where a boat of the colony lies: moored, or loose on the water.</summary>
    public static string Where(VehiclePawn boat) => Moorings.PostOf(boat) != null
        ? "PhobosHarbour_WhereMoored".Translate().Resolve()
        : "PhobosHarbour_WhereLoose".Translate().Resolve();
}

/// <summary>
/// The berth beside a mooring post: a strip of water its hull's length along the shore and her beam out from it, on the side the post faces, centred on the post. Drawn
/// green where it is open water and red where it is not (land, a bridge, or something built). Game-side; worked out when drawn or read, never saved.
/// </summary>
public static class MooringBerths
{
    static readonly List<IntVec3> open = new(), closed = new();

    /// <summary>The berth's cells, beyond the post on the side it faces.</summary>
    public static IEnumerable<IntVec3> Cells(IntVec3 post, Rot4 facing, int length, int beam)
    {
        IntVec3 outward = facing.FacingCell;
        IntVec3 along = facing.Rotated(RotationDirection.Clockwise).FacingCell;
        int first = -(length - 1) / 2;
        for (int out_ = 1; out_ <= beam; out_++)
        {
            for (int i = 0; i < length; i++) yield return post + outward * out_ + along * (first + i);
        }
    }

    /// <summary>The same cells as one rectangle: its two far corners.</summary>
    public static CellRect Rect(IntVec3 post, Rot4 facing, int length, int beam)
    {
        IntVec3 outward = facing.FacingCell;
        IntVec3 along = facing.Rotated(RotationDirection.Clockwise).FacingCell;
        int first = -(length - 1) / 2;
        IntVec3 a = post + outward + along * first;
        IntVec3 b = post + outward * beam + along * (first + length - 1);
        return CellRect.FromLimits(Mathf.Min(a.x, b.x), Mathf.Min(a.z, b.z), Mathf.Max(a.x, b.x), Mathf.Max(a.z, b.z));
    }

    /// <summary>Whether a boat could lie on this cell now: water with nothing built on it, and no bridge over it.</summary>
    public static bool Open(IntVec3 cell, Map map)
    {
        if (!cell.InBounds(map)) return false;
        TerrainDef? terrain = cell.GetTerrain(map);
        if (terrain == null || !terrain.IsWater || terrain.bridge) return false;
        if (map.terrainGrid.FoundationAt(cell) != null) return false;
        return cell.GetEdifice(map) == null;
    }

    public static int Blocked(IntVec3 post, Rot4 facing, int length, int beam, Map map)
    {
        int count = 0;
        foreach (IntVec3 cell in Cells(post, facing, length, beam))
            if (!Open(cell, map)) count++;
        return count;
    }

    public static void Draw(IntVec3 post, Rot4 facing, int length, int beam, Map map)
    {
        open.Clear();
        closed.Clear();
        foreach (IntVec3 cell in Cells(post, facing, length, beam))
        {
            if (!cell.InBounds(map)) continue;
            (Open(cell, map) ? open : closed).Add(cell);
        }
        if (open.Count > 0) GenDraw.DrawFieldEdges(open, Color.green);
        if (closed.Count > 0) GenDraw.DrawFieldEdges(closed, Color.red);
        Waterways.Draw(post, facing, length, beam, map);
    }
}

/// <summary>
/// The basin to turn in and the way out to the map's edge for a post's longest hull (working boats, WB16; Framework 0.589.0), so a jetty that pens
/// its boat in shows it. <see cref="WaterwayRule"/> decides; this reads the map into its grid and draws. Worked out only while a post is placed or
/// selected: the map's clearance is kept for a couple of seconds, and a post's way only while the same post, facing and berth are asked about.
/// </summary>
public static class Waterways
{
    /// <summary>How long a map's clearance is kept before the water is read again, in real seconds [A]: long enough to sweep a ghost over the shore.</summary>
    const float ClearanceSeconds = 2f;

    static readonly Color BasinColour = new(0.35f, 0.8f, 1f), WayColour = new(1f, 1f, 1f, 0.8f);

    static Map? clearanceMap;
    static float clearanceAt = -100f;
    static int[] clearance = System.Array.Empty<int>();

    static (Map? map, CellRect starts, int length, int beam, float at) key;
    static readonly List<IntVec3> basin = new(), way = new();
    static bool turns, getsOut;

    /// <summary>What the last ask found: whether she has room to turn and a way out. Read by the post's pane after <see cref="Look"/>.</summary>
    public static (bool turns, bool getsOut) Look(IntVec3 post, Rot4 facing, int length, int beam, Map map) =>
        Ask(MooringBerths.Rect(post, facing, length, beam), length, beam, map, notePost: true);

    /// <summary>
    /// The same from any strip of water a boat sets out from (Framework 0.773.0): a dry dock's mouth, beyond its gate. Not noted as the post's
    /// waterway, since no post is asked about.
    /// </summary>
    public static (bool turns, bool getsOut) LookFrom(CellRect starts, int length, int beam, Map map) => Ask(starts, length, beam, map, notePost: false);

    static (bool turns, bool getsOut) Ask(CellRect starts, int length, int beam, Map map, bool notePost)
    {
        if (key.map != map || key.starts != starts || key.length != length || key.beam != beam || key.at != clearanceAt
            || Time.realtimeSinceStartup - clearanceAt > ClearanceSeconds)
            Work(starts, length, beam, map, notePost);
        return (turns, getsOut);
    }

    /// <summary>
    /// The way in to a post's berth from the map's edge, edge first, for a boat of this length and beam (Framework 0.595.0; WB48): the way out read
    /// backwards. Null where she has no room to turn or no way out.
    /// </summary>
    public static List<IntVec3>? WayIn(IntVec3 post, Rot4 facing, int length, int beam, Map map)
    {
        (bool canTurn, bool canLeave) = Look(post, facing, length, beam, map);
        if (!canTurn || !canLeave || way.Count == 0) return null;
        var cells = new List<IntVec3>(way);
        cells.Reverse();
        return cells;
    }

    public static void Draw(IntVec3 post, Rot4 facing, int length, int beam, Map map)
    {
        Look(post, facing, length, beam, map);
        DrawFound();
    }

    /// <summary>The basin to turn in and the way out from a strip of water (Framework 0.773.0): a dry dock's mouth.</summary>
    public static void DrawFrom(CellRect starts, int length, int beam, Map map)
    {
        LookFrom(starts, length, beam, map);
        DrawFound();
    }

    static void DrawFound()
    {
        if (basin.Count > 0) GenDraw.DrawFieldEdges(basin, BasinColour);
        if (way.Count > 0) GenDraw.DrawFieldEdges(way, WayColour);
    }

    static void ReadClearance(Map map)
    {
        int w = map.Size.x, h = map.Size.z;
        var open = new bool[w * h];
        for (int z = 0; z < h; z++)
            for (int x = 0; x < w; x++) open[z * w + x] = MooringBerths.Open(new IntVec3(x, 0, z), map);
        clearance = WaterwayRule.Clearance(open, w, h);
        clearanceMap = map;
        clearanceAt = Time.realtimeSinceStartup;
    }

    static void Work(CellRect from, int length, int beam, Map map, bool notePost)
    {
        if (clearanceMap != map || Time.realtimeSinceStartup - clearanceAt > ClearanceSeconds) ReadClearance(map);
        key = (map, from, length, beam, clearanceAt);
        basin.Clear();
        way.Clear();
        int w = map.Size.x, h = map.Size.z;
        var starts = new List<int>();
        foreach (IntVec3 cell in from)
            if (cell.InBounds(map)) starts.Add(cell.z * w + cell.x);
        int pass = WaterwayRule.Needed(beam), turn = WaterwayRule.Needed(length);
        int at = WaterwayRule.Basin(clearance, w, h, starts, pass, turn);
        turns = at >= 0;
        if (turns)
        {
            // The clear square of her length, round the nearest place she can turn.
            int r = turn - 1;
            IntVec3 centre = new(at % w, 0, at / w);
            foreach (IntVec3 cell in CellRect.CenteredOn(centre, r)) if (cell.InBounds(map)) basin.Add(cell);
        }
        List<int>? found = WaterwayRule.WayOut(clearance, w, h, turns ? new[] { at } : starts, pass);
        getsOut = found != null;
        if (found != null) foreach (int i in found) way.Add(new IntVec3(i % w, 0, i / w));
        if (notePost && Seen.Wants("vehicles.mooring-post.waterway", null, turns && getsOut ? "clear" : "penned"))
            Seen.Note("vehicles.mooring-post.waterway", null, length + " by " + beam, turns && getsOut ? "clear" : "penned");
    }
}

/// <summary>Draws the berth while a mooring post is placed, so the player sees the water it needs before building it.</summary>
public class PlaceWorker_PhobosBerth : PlaceWorker
{
    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        Map map = Find.CurrentMap;
        if (map == null || def.GetCompProperties<CompProperties_PhobosMooringPost>() is not { } props) return;
        CompPhobosMooringPost? built = (thing as ThingWithComps)?.GetComp<CompPhobosMooringPost>();
        MooringBerths.Draw(center, rot, built?.BerthCells ?? props.berthCells, built?.BerthBeam ?? props.berthBeam, map);
    }
}
