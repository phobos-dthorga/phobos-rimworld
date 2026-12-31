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

    /// <summary>This post's own berth's cells, as one rectangle.</summary>
    public CellRect Berth => MooringBerths.Rect(parent.Position, parent.Rotation, BerthCells, BerthBeam);

    /// <summary>The berth this post makes with the posts joined to it along the same jetty (SB10): itself alone where none is.</summary>
    public MooringLine Line => MooringLines.Of(this);

    /// <summary>Whether the berth it is part of holds a hull: the joined berth's figures, not this post's alone.</summary>
    public MooringFit FitFor(int length, int beam) => Line.FitFor(length, beam);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        upgrades = parent.GetComp<CompPhobosBuildingUpgrades>();
        MapRegistry<CompPhobosMooringPost>.Add(parent.Map, this);
        MooringLines.Changed(parent.Map);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        // The boats it served take up what they laid over the water at once; their next look lays again what still stands (on land, or at another post).
        LiftServices(map);
        MapRegistry<CompPhobosMooringPost>.Remove(map, this);
        MooringLines.Changed(map);
        base.PostDeSpawn(map, mode);
    }

    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        // An upgrade fitted or taken off: the berth or the services may have changed, and with them the posts it joins.
        if (signal == CompPhobosBuildingUpgrades.ChangedSignal && parent.Spawned)
        {
            LiftServices(parent.Map);
            MooringLines.Changed(parent.Map);
        }
    }

    void LiftServices(Map map)
    {
        // The whole joined berth: a boat served through another post of the line loses that post's join too.
        CellRect berth = Line.Berth;
        foreach (VehiclePawn boat in Moorings.Boats(map))
        {
            if (!boat.OccupiedRect().Overlaps(berth)) continue;
            if (boat.AllComps.OfType<VehiclePipes.IHost>().FirstOrDefault() is { } host) VehiclePipes.Leave(host);
        }
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        MooringLine line = Line;
        if (line.Joined) MooringBerths.DrawLine(line, parent.Map);
        else MooringBerths.Draw(parent.Position, parent.Rotation, BerthCells, BerthBeam, parent.Map);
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
        MooringLine line = Line;
        if (line.Joined)
        {
            // SB10: posts joined along one jetty make one berth; its figures are the ones that hold a boat.
            blocked = MooringBerths.Blocked(line.Berth, parent.Map);
            text.Append('\n').Append("PhobosHarbour_Joined".Translate((line.Posts.Count - 1).Named("OTHERS"), line.Length.Named("CELLS"), line.Beam.Named("BEAM")).Resolve());
            if (Seen.Wants("vehicles.mooring-post.joined", parent, line.Length.ToString()))
                Seen.Note("vehicles.mooring-post.joined", parent, line.Posts.Count + " posts, " + line.Length + " by " + line.Beam, line.Length.ToString(),
                    values: new[] { new KeyValuePair<string, double>("posts", line.Posts.Count), new KeyValuePair<string, double>("cells", line.Length), new KeyValuePair<string, double>("beam", line.Beam) });
        }
        if (blocked > 0) text.Append('\n').Append("PhobosHarbour_BerthBlocked".Translate(blocked.Named("COUNT")).Resolve());
        // WB16: only while selected, so the water is read only when someone looks; for a joined berth, the basin its whole length needs.
        if (Find.Selector.IsSelected(parent))
        {
            (bool turns, bool getsOut) = line.Joined
                ? Waterways.LookLine(line, parent.Map)
                : Waterways.Look(parent.Position, parent.Rotation, BerthCells, BerthBeam, parent.Map);
            if (!turns) text.Append('\n').Append("PhobosHarbour_NoBasin".Translate(line.Length.Named("CELLS")).Resolve());
            if (!getsOut) text.Append('\n').Append("PhobosHarbour_NoWayOut".Translate(line.Beam.Named("BEAM")).Resolve());
        }
        bool anyone = false;
        CellRect berth = line.Berth;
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

    /// <summary>
    /// The post she is moored at, or null: she must be a boat, stopped, on a berth, and held by it. On posts joined into one berth (SB10) it is the
    /// line's lead for her: the post that brings services, else the quickest to load at, else the nearest her middle.
    /// </summary>
    public static CompPhobosMooringPost? PostOf(VehiclePawn vehicle)
    {
        if (!vehicle.Spawned || !IsBoat(vehicle)) return null;
        IReadOnlyList<MooringLine> lines = MooringLines.On(vehicle.Map);
        if (lines.Count == 0) return null;
        bool stopped = Stopped(vehicle);
        (int length, int beam) = Hull(vehicle);
        CellRect hull = vehicle.OccupiedRect();
        for (int i = 0; i < lines.Count; i++)
        {
            MooringLine line = lines[i];
            if (MooringRule.Moored(stopped, line.Berth.Overlaps(hull), line.FitFor(length, beam))) return line.Lead(hull);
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
        MooringLine line = post.Line;
        if (fit == MooringFit.TooLong)
            return "PhobosHarbour_TooLong".Translate(boat.LabelShort.Named("BOAT"), length.Named("CELLS"), line.Length.Named("BERTH")).Resolve();
        if (fit == MooringFit.TooWide)
            return "PhobosHarbour_TooWide".Translate(boat.LabelShort.Named("BOAT"), beam.Named("BEAM"), line.Beam.Named("BERTH")).Resolve();
        if (!Moorings.Stopped(boat)) return "PhobosHarbour_Passing".Translate(boat.LabelShort.Named("BOAT")).Resolve();
        // SB10: moored along posts joined into one berth, longer than any one of them holds.
        if (line.Joined && Seen.Wants("vehicles.mooring.moored-joined", boat, line.Posts.Count.ToString()))
            Seen.Note("vehicles.mooring.moored-joined", boat, line.Posts.Count + " posts", line.Posts.Count.ToString(),
                values: new[] { new KeyValuePair<string, double>("length", length), new KeyValuePair<string, double>("berth", line.Length), new KeyValuePair<string, double>("posts", line.Posts.Count) });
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

    /// <summary>The cells of a joined berth (SB10) a boat could not lie on now.</summary>
    public static int Blocked(CellRect berth, Map map)
    {
        int count = 0;
        foreach (IntVec3 cell in berth)
            if (!Open(cell, map)) count++;
        return count;
    }

    /// <summary>A joined berth (SB10), green where open and red where not, with the basin and the way out its whole length needs.</summary>
    public static void DrawLine(MooringLine line, Map map)
    {
        open.Clear();
        closed.Clear();
        foreach (IntVec3 cell in line.Berth)
        {
            if (!cell.InBounds(map)) continue;
            (Open(cell, map) ? open : closed).Add(cell);
        }
        if (open.Count > 0) GenDraw.DrawFieldEdges(open, Color.green);
        if (closed.Count > 0) GenDraw.DrawFieldEdges(closed, Color.red);
        Waterways.DrawLine(line, map);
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
    /// The same from any stretch of water a boat sets out from (Framework 0.773.0): what lies beyond a dry dock's gate, deep enough to hold a clear square of her beam. Not noted as the post's
    /// waterway, since no post is asked about.
    /// </summary>
    public static (bool turns, bool getsOut) LookFrom(CellRect starts, int length, int beam, Map map) => Ask(starts, length, beam, map, notePost: false);

    /// <summary>The same for posts joined into one berth (SB10): from the whole berth, for a hull its whole length and its narrowest beam.</summary>
    public static (bool turns, bool getsOut) LookLine(MooringLine line, Map map) => Ask(line.Berth, line.Length, line.Beam, map, notePost: true);

    /// <summary>The way in to a joined berth from the map's edge, edge first, for a boat of this length and beam; null where she cannot turn or get out.</summary>
    public static List<IntVec3>? WayIn(MooringLine line, int length, int beam, Map map)
    {
        (bool canTurn, bool canLeave) = Ask(line.Berth, length, beam, map, notePost: true);
        if (!canTurn || !canLeave || way.Count == 0) return null;
        var cells = new List<IntVec3>(way);
        cells.Reverse();
        return cells;
    }

    public static void DrawLine(MooringLine line, Map map)
    {
        LookLine(line, map);
        DrawFound();
    }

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

/// <summary>
/// Posts joined into one long berth (the strategic submarine, SB10; the owner's card sh-berth, 16 Dec 2026, "Posts joined into one long berth, in
/// D'thorga Vehicles"): posts facing the same way from one row of a jetty, whose berths touch or overlap (<see cref="MooringRule.Join"/>). A post
/// alone is a line of one, with its own berth. Worked out from the posts standing, never saved.
/// </summary>
public sealed class MooringLine
{
    public readonly List<CompPhobosMooringPost> Posts;
    public readonly Rot4 Facing;

    /// <summary>Its cells: the stretch its posts cover together, out from the jetty as far as its narrowest berth.</summary>
    public readonly CellRect Berth;

    public readonly int Length, Beam;

    public MooringLine(List<CompPhobosMooringPost> posts, Rot4 facing, CellRect berth, int length, int beam)
    {
        Posts = posts;
        Facing = facing;
        Berth = berth;
        Length = length;
        Beam = beam;
    }

    public bool Joined => Posts.Count > 1;

    public MooringFit FitFor(int length, int beam) => MooringRule.Fit(length, beam, Length, Beam);

    /// <summary>The post a boat on this berth is moored to: one that brings services first, then the quickest to load at, then the nearest her middle.</summary>
    public CompPhobosMooringPost Lead(CellRect hull)
    {
        if (Posts.Count == 1) return Posts[0];
        IntVec3 middle = hull.CenterCell;
        return Posts.OrderByDescending(static p => p.GivesServices).ThenByDescending(static p => p.LoadingSpeed)
            .ThenBy(p => p.parent.Position.DistanceToSquared(middle)).ThenBy(static p => p.parent.thingIDNumber).First();
    }
}

/// <summary>
/// The joined berths on each map (SB10). Worked out again only after a post is built, taken down or has an upgrade fitted (<see cref="Changed"/>), so
/// asking costs a dictionary look-up; never saved.
/// </summary>
public static class MooringLines
{
    // Weakly held, so a map the game lets go of takes its lines with it.
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Map, List<MooringLine>> lines = new();

    public static void Changed(Map map) => lines.Remove(map);

    public static IReadOnlyList<MooringLine> On(Map map)
    {
        if (lines.TryGetValue(map, out List<MooringLine>? found)) return found;
        found = Work(CompPhobosMooringPost.On(map));
        lines.AddOrUpdate(map, found);
        return found;
    }

    /// <summary>The line this post is part of; a line of its own while it is not on a map.</summary>
    public static MooringLine Of(CompPhobosMooringPost post)
    {
        if (post.parent.Spawned)
        {
            foreach (MooringLine line in On(post.parent.Map))
                if (line.Posts.Contains(post)) return line;
        }
        return Alone(post);
    }

    static MooringLine Alone(CompPhobosMooringPost post) =>
        new(new List<CompPhobosMooringPost> { post }, post.parent.Rotation, post.Berth, post.BerthCells, post.BerthBeam);

    /// <summary>Along the jetty for a post facing this way: x for a post facing north or south, z for one facing east or west.</summary>
    static bool AlongX(Rot4 facing) => facing == Rot4.North || facing == Rot4.South;

    static List<MooringLine> Work(IReadOnlyList<CompPhobosMooringPost> posts)
    {
        var spans = new BerthSpan[posts.Count];
        for (int i = 0; i < posts.Count; i++)
        {
            CompPhobosMooringPost post = posts[i];
            Rot4 facing = post.parent.Rotation;
            IntVec3 at = post.parent.Position;
            CellRect berth = post.Berth;
            bool alongX = AlongX(facing);
            // One line per facing and row: the row is the post's own coordinate out from the shore.
            int line = facing.AsInt * 100_000 + (alongX ? at.z : at.x);
            spans[i] = alongX ? new BerthSpan(line, berth.minX, berth.maxX, post.BerthBeam) : new BerthSpan(line, berth.minZ, berth.maxZ, post.BerthBeam);
        }
        var found = new List<MooringLine>();
        foreach (List<int> group in MooringRule.Join(spans))
        {
            CompPhobosMooringPost first = posts[group[0]];
            if (group.Count == 1)
            {
                found.Add(Alone(first));
                continue;
            }
            (int length, int beam) = MooringRule.Joined(spans, group);
            Rot4 facing = first.parent.Rotation;
            int start = spans[group[0]].Start;
            int end = start + length - 1;
            IntVec3 at = first.parent.Position;
            IntVec3 outward = facing.FacingCell;
            // From the row of cells beside the jetty out to the narrowest beam.
            int near = AlongX(facing) ? at.z + outward.z : at.x + outward.x;
            int far = AlongX(facing) ? at.z + outward.z * beam : at.x + outward.x * beam;
            CellRect rect = AlongX(facing)
                ? CellRect.FromLimits(start, Mathf.Min(near, far), end, Mathf.Max(near, far))
                : CellRect.FromLimits(Mathf.Min(near, far), start, Mathf.Max(near, far), end);
            found.Add(new MooringLine(group.Select(i => posts[i]).ToList(), facing, rect, length, beam));
        }
        return found;
    }
}
