using System.Collections.Generic;
using Phobos.Framework.Effects;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The looks of one dry dock's water (Framework 0.1051.0; slice dl-s2 of docs/development/boats-and-submarines/dock-looks.md, DL10 to DL17): white water at the
/// gate as the sea comes in, a line of foam along the water's front, whirls over the pumps as they draw it out, and a wet floor behind it that dries by the
/// air's warmth and the wind. Looks only, by the Building effects setting: nothing here is saved, and which cells are water is the dock's and the map's.
/// </summary>
/// <remarks>
/// The basin turns to water, and back, in lots of cells at each of the gate's looks. While it fills, the front runs ahead of the last lot over a film of shallow
/// water, and is where the next lot will be as it comes. While it empties, the front follows the last lot in, over a film that lies where that lot was. So the
/// lots change under the film, out of sight. The flecks are the game's own. The film and the wet floor are two small meshes of plain colour, one draw each.
/// </remarks>
sealed class DockWaterLook : IFxSource, IFxDrawn, IFxCovers
{
    const int LookTicks = GenTicks.TickRareInterval;
    /// <summary>Below this a floor looks dry.</summary>
    const float LeastWet = 0.02f;
    /// <summary>So many places along the front are given a stretch of foam each pass.</summary>
    const int EdgeStretches = 10;
    const float MetresPerSecondPerKnot = 0.5144f;

    /// <summary>Just over the floor and under what is laid on it: pipes, dirt and the like hide it, as they would water.</summary>
    static readonly float Height = AltitudeLayer.Floor.AltitudeFor();

    readonly CompPhobosDryDock dock;
    readonly DockBasin basin;
    readonly int[] rank;
    readonly float[] wet;

    bool flooding;
    int flooded, lastLook = -LookTicks * 2, baredAt;
    float cellsPerLook, strength;
    bool anyWet, wetChanged, registered;
    Mesh? floor, film;
    readonly List<VehiclePawn> hulls = new(); // the boats lying in the basin as it fills
    int fullAt = -1; // the tick it was full, while they still settle
    readonly Vector3[] filmVerts;
    readonly Color32[] filmColours;

    public DockWaterLook(CompPhobosDryDock dock)
    {
        this.dock = dock;
        basin = dock.Basin;
        int[] order = DryDockRule.FromTheMiddle(basin.width);
        rank = new int[basin.width];
        for (int i = 0; i < order.Length; i++) rank[order[i]] = i;
        wet = new float[basin.Cells];
        filmVerts = new Vector3[basin.width * 4];
        filmColours = new Color32[basin.width * 4];
    }

    static PhobosDockFxRulesDef Rules => PhobosDockFxRulesDef.Rules;
    Thing Gate => dock.parent;
    public CellRect Covers => basin.basin.ExpandedBy(1);

    // ---- What the dock tells it ----

    /// <summary>The pumps have just moved a lot of cells.</summary>
    /// <param name="water">How many are water now.</param>
    /// <param name="lot">How many go by the next look while filling, or have just gone while emptying.</param>
    public void Moved(bool filling, int water, int lot, float cellsPerHour, float dockCellsPerHour)
    {
        flooding = filling;
        flooded = water;
        cellsPerLook = lot;
        strength = (float)DockWaterRule.Strength(cellsPerHour, dockCellsPerHour);
        lastLook = Find.TickManager.TicksGame;
        fullAt = -1;
        FindHulls(filling);
        Register();
    }

    /// <summary>The boats in the basin, by the cells down its middle and quarters: none is narrower than that.</summary>
    void FindHulls(bool any)
    {
        Map map = Gate.Map;
        var before = new List<VehiclePawn>(hulls);
        hulls.Clear();
        for (int row = basin.GateDepth; any && row < basin.length; row++)
        {
            for (int column = 1; column < basin.width; column += 3)
            {
                IntVec3 c = basin.At(row, column);
                if (!c.InBounds(map)) continue;
                List<Thing> things = map.thingGrid.ThingsListAtFast(c);
                for (int i = 0; i < things.Count; i++)
                    if (things[i] is VehiclePawn hull && Moorings.IsBoat(hull) && !hulls.Contains(hull)) hulls.Add(hull);
            }
        }
        foreach (VehiclePawn hull in before) if (!hulls.Contains(hull)) HullLift.Drop(hull);
    }

    /// <summary>The pumps stand still, or are held: the water lies where it is.</summary>
    public void Rest()
    {
        if (flooding) cellsPerLook = 0f;
    }

    /// <summary>The basin has just filled or emptied: a dev button may have done it at once, with no lots between.</summary>
    public void Settled(int water)
    {
        flooded = water;
        cellsPerLook = 0f;
        if (flooding && hulls.Count > 0) fullAt = Find.TickManager.TicksGame;
        else hulls.Clear();
    }

    /// <summary>Whether boats lie half lifted, the pumps stopped or held as the dock fills.</summary>
    bool HalfUp => flooding && fullAt < 0 && hulls.Count > 0;

    /// <summary>Whether the boats in the full dock still settle to their own size.</summary>
    bool Settling => fullAt >= 0 && Find.TickManager.TicksGame - fullAt < Rules.liftSettleTicks;

    /// <summary>A cell the water has just left.</summary>
    public void Bared(int row, int column)
    {
        wet[row * basin.width + column] = 1f;
        anyWet = wetChanged = true;
        baredAt = Find.TickManager.TicksGame;
        Register();
    }

    public void Covered(int row, int column)
    {
        if (wet[row * basin.width + column] <= 0f) return;
        wet[row * basin.width + column] = 0f;
        wetChanged = true;
    }

    /// <summary>At each of the gate's looks, the pumps at work or not: the floor dries, and once nothing is left to show this costs nothing until the next flood.</summary>
    public void Look()
    {
        if (!registered) return;
        if (anyWet) DryOut();
        if (!anyWet && !Moving && !HalfUp && !Settling) Unregister(Gate.Map);
    }

    void DryOut()
    {
        Map map = Gate.Map;
        bool falling = map.weatherManager.RainRate > 0.01f || map.weatherManager.SnowRate > 0.01f;
        float celsius = basin.At(basin.length - 1, basin.width / 2).GetTemperature(map), wind = PhobosWind.Knots(map) * MetresPerSecondPerKnot;
        const double hours = LookTicks / (double)DryDockRule.TicksPerHour;
        anyWet = false;
        for (int row = 0; row < basin.length; row++)
        {
            for (int column = 0; column < basin.width; column++)
            {
                int i = row * basin.width + column;
                if (wet[i] <= 0f) continue;
                bool open = !basin.At(row, column).Roofed(map);
                float left = DockWaterRule.Dry(wet[i], hours, celsius, open ? wind : 0f, open && falling);
                wet[i] = left < LeastWet ? 0f : left;
                anyWet |= wet[i] > 0f;
            }
        }
        wetChanged = true;
        if (anyWet || !Seen.Wants("vehicles.dry-dock.floor-dried", Gate)) return;
        Seen.Note("vehicles.dry-dock.floor-dried", Gate, "the floor is dry", values: new[]
        {
            new KeyValuePair<string, double>("hours", (Find.TickManager.TicksGame - baredAt) / (double)DryDockRule.TicksPerHour),
            new KeyValuePair<string, double>("celsius", celsius), new KeyValuePair<string, double>("wind", wind),
        });
    }

    void Register()
    {
        if (registered || !Gate.Spawned || MapComponent_PhobosFx.For(Gate.Map) is not { } fx) return;
        fx.AddSource(Gate, this);
        registered = true;
    }

    void Unregister(Map? map)
    {
        if (!registered) return;
        // Only this look: the gate's beacons are lamps of its own.
        MapComponent_PhobosFx.For(map)?.DropSource(Gate);
        registered = false;
        foreach (VehiclePawn hull in hulls) HullLift.Drop(hull);
        hulls.Clear();
        fullAt = -1;
    }

    /// <summary>The gate has left the map.</summary>
    public void Gone(Map map)
    {
        Unregister(map);
        if (floor != null) Object.Destroy(floor);
        if (film != null) Object.Destroy(film);
        floor = film = null;
    }

    // ---- Where the water's front is now ----

    float SinceLook => (Find.TickManager.TicksGame - lastLook) / (float)LookTicks;

    /// <summary>Whether the front is on its way: until the next look, and none is due where the pumps have stopped.</summary>
    bool Moving => cellsPerLook > 0f && SinceLook <= 1.05f;

    double Rows => DockWaterRule.Rows(flooded, cellsPerLook, flooding ? SinceLook : 1f - SinceLook, basin.width, basin.length);

    /// <summary>A place in the basin on the map: rows in from the gate's seaward edge, and columns across from its first side.</summary>
    Vector3 At(double row, double column, float height)
    {
        Vector3 first = basin.At(0, 0).ToVector3Shifted(), inward = (basin.At(1, 0) - basin.At(0, 0)).ToVector3();
        Vector3 across = basin.facing.IsHorizontal ? Vector3.forward : Vector3.right;
        Vector3 at = first + inward * ((float)row - 0.5f) + across * ((float)column - 0.5f);
        at.y = height;
        return at;
    }

    float InwardHeading => basin.facing.Opposite.AsAngle;

    // ---- Each pass: the flecks ----

    public void Emit(Map map, int ticks)
    {
        if (!Moving || !BuildingFx.Shown || MapComponent_PhobosFx.For(map) is not { } fx) return;
        PhobosDockFxRulesDef r = Rules;
        float share = BuildingFx.Share(FxRank.Motion) * strength, height = Gate.DrawPos.y;
        double rows = Rows;
        Edge(fx, r, rows, share, ticks, height);
        bool within = rows > basin.GateDepth + 0.5;
        if (flooding && within) AtTheGate(fx, r, rows, share, ticks, height);
        if (flooding) foreach (VehiclePawn hull in hulls) Waterline(fx, r, hull, rows);
        int turning = !flooding && rows > basin.GateDepth + r.whirlRadius * 2f ? Whirls(fx, r, height) : 0;
        if (!flooding && turning == 0 && rows > 0) LastRings(fx, r, height);
        string variant = flooding ? "flooding" : "draining";
        if ((flooding ? within : turning > 0) && Seen.Wants("vehicles.dry-dock.water", Gate, variant))
            Seen.Note("vehicles.dry-dock.water", Gate, null, variant, new[]
            {
                new KeyValuePair<string, double>("rows", rows), new KeyValuePair<string, double>("strength", strength), new KeyValuePair<string, double>("whirls", turning),
            });
    }

    /// <summary>A line of foam along the front, and puffs that break from it.</summary>
    void Edge(MapComponent_PhobosFx fx, PhobosDockFxRulesDef r, double rows, float share, int ticks, float height)
    {
        Vector3 On(double across) => At(DockWaterRule.Front(rows, across, basin.length), across * basin.width, height);
        FxEmission line = FxEmission.Of(VehicleMotionFx.WakeLine, 0f, 1f);
        line.colour = r.foam;
        line.width = r.edgeWidth;
        for (int i = 0; i < EdgeStretches; i++)
        {
            Vector3 from = On(i / (double)EdgeStretches), to = On((i + 1) / (double)EdgeStretches), along = to - from;
            line.length = along.magnitude * 1.3f;
            fx.MakeAt((from + to) / 2f, along.AngleFlat(), line);
        }
        FxEmission puff = FxEmission.Of(FleckDefOf.DustPuff, 0f, r.edgePuffScale);
        puff.colour = r.foam;
        puff.spread = 0.2f;
        puff.speed = 0.25f;
        puff.towards = flooding ? 0f : 180f;
        for (int left = FxRule.Count(r.edgePuffsPerHour * share, ticks, Rand.Value); left > 0; left--) fx.MakeAt(On(Rand.Value), InwardHeading, puff);
    }

    /// <summary>The sea bursting in through the gate's sluices, and rings on the water behind it.</summary>
    void AtTheGate(MapComponent_PhobosFx fx, PhobosDockFxRulesDef r, double rows, float share, int ticks, float height)
    {
        FxEmission burst = FxEmission.Of(FleckDefOf.DustPuffThick, 0f, r.gatePuffScale);
        burst.colour = r.foam;
        burst.spread = 0.25f;
        burst.towards = 0f;
        burst.speed = r.gateSpeed * strength;
        for (int left = FxRule.Count(r.gatePuffsPerHour * share, ticks, Rand.Value); left > 0; left--)
            fx.MakeAt(At(basin.GateDepth + 0.1, Rand.Range(0.7f, basin.width - 0.7f), height), InwardHeading, burst);
        FxEmission ring = FxEmission.Of(VehicleMotionFx.WaterRipple, 0f, r.rippleScale);
        for (int left = FxRule.Count(r.ripplesPerHour * share, ticks, Rand.Value); left > 0; left--)
            fx.MakeAt(At(Rand.Range(basin.GateDepth, (float)rows), Rand.Range(0.7f, basin.width - 0.7f), height), 0f, ring);
    }

    /// <summary>The first and last of a hull's rows in the basin.</summary>
    (int First, int Last) RowsOf(VehiclePawn hull)
    {
        CellRect over = hull.OccupiedRect();
        int a = basin.Row(new IntVec3(over.minX, 0, over.minZ)), b = basin.Row(new IntVec3(over.maxX, 0, over.maxZ));
        return (Mathf.Min(a, b), Mathf.Max(a, b));
    }

    /// <summary>Foam along a hull's sides, as far as the water has come along her (DL26).</summary>
    void Waterline(MapComponent_PhobosFx fx, PhobosDockFxRulesDef r, VehiclePawn hull, double rows)
    {
        if (!hull.Spawned) return;
        (int first, int last) = RowsOf(hull);
        double to = System.Math.Min(rows, last + 1);
        if (to <= first + 1) return;
        CellRect over = hull.OccupiedRect();
        bool sideways = basin.facing.IsHorizontal;
        float half = (sideways ? over.Height : over.Width) / 2f - r.waterlineInset, height = hull.DrawPos.y;
        Vector3 across = sideways ? Vector3.forward : Vector3.right, middle = over.CenterVector3;
        FxEmission line = FxEmission.Of(VehicleMotionFx.WakeLine, 0f, 1f);
        line.colour = r.foam;
        line.width = r.edgeWidth * 0.7f;
        line.length = r.waterlineLength;
        int stretches = Mathf.Max(1, Mathf.RoundToInt(r.waterlineStretches * BuildingFx.Share(FxRank.Motion)));
        for (int i = 0; i < stretches; i++)
        {
            Vector3 at = At(Rand.Range(first + 1f, (float)to), basin.width / 2.0, height), side = across * (Rand.Bool ? half : -half);
            if (sideways) at.z = middle.z;
            else at.x = middle.x;
            fx.MakeAt(at + side, InwardHeading, line);
        }
        if (Seen.Wants("vehicles.dry-dock.waterline", hull)) Seen.Note("vehicles.dry-dock.waterline", hull, null, null, new[] { new KeyValuePair<string, double>("rows", to - first) });
    }

    /// <summary>Rings where the last of the water goes down: what is seen as the pumps gurgle (DL20).</summary>
    void LastRings(MapComponent_PhobosFx fx, PhobosDockFxRulesDef r, float height)
    {
        for (int whirl = 0; whirl < r.whirls; whirl++)
            fx.MakeAt(At(basin.GateDepth + 0.5, basin.width * (whirl + 0.5) / r.whirls, height), 0f, FxEmission.Of(VehicleMotionFx.WaterRipple, 0f, r.rippleScale * 0.7f));
    }

    /// <summary>How far up each boat has come, for this frame (DL26): she rises as the water passes along her, and settles once the dock is full.</summary>
    void Lift()
    {
        PhobosDockFxRulesDef r = Rules;
        double rows = Moving ? Rows : fullAt >= 0 ? basin.length : DockWaterRule.Rows(flooded, 0f, 0f, basin.width, basin.length);
        double settled = fullAt >= 0 ? (Find.TickManager.TicksGame - fullAt) / (double)Mathf.Max(1, r.liftSettleTicks) : 0;
        foreach (VehiclePawn hull in hulls)
        {
            (int first, int last) = RowsOf(hull);
            float grow = 1f + r.liftGrow * (float)DockWaterRule.Lift(rows, first, last + 1, settled);
            HullLift.Set(hull, grow);
            if (grow >= 1f + r.liftGrow * 0.95f && Seen.Wants("vehicles.dry-dock.lift", hull))
                Seen.Note("vehicles.dry-dock.lift", hull, null, null, new[] { new KeyValuePair<string, double>("grow", grow) });
        }
    }

    /// <summary>The water turning as it goes down over the pumps' intakes, just inside the gate.</summary>
    int Whirls(MapComponent_PhobosFx fx, PhobosDockFxRulesDef r, float height)
    {
        int arms = BuildingFx.Level == FxLevel.Light ? 2 : 3;
        float turned = Find.TickManager.TicksGame * r.whirlTurn % 360f;
        FxEmission line = FxEmission.Of(VehicleMotionFx.WakeLine, 0f, 1f);
        line.colour = r.foam;
        line.width = r.whirlLineWidth;
        for (int whirl = 0; whirl < r.whirls; whirl++)
        {
            Vector3 middle = At(basin.GateDepth + r.whirlRadius + 0.3, basin.width * (whirl + 0.5) / r.whirls, height);
            for (int arm = 0; arm < arms; arm++)
            {
                // Each arm is two stretches, the outer one trailing.
                for (int part = 0; part < 2; part++)
                {
                    float reach = r.whirlRadius * (part == 0 ? 0.4f : 0.85f);
                    (double x, double z, double way) = DockWaterRule.Whirl(turned + arm * 360.0 / arms - part * 45.0, reach, r.whirlInward);
                    line.length = reach * 0.9f;
                    fx.MakeAt(middle + new Vector3((float)x, 0f, (float)z), (float)way, line);
                }
            }
            if (Rand.Chance(0.15f)) fx.MakeAt(middle, 0f, FxEmission.Of(VehicleMotionFx.WaterRipple, 0f, r.rippleScale));
        }
        return r.whirls;
    }

    // ---- Each frame: the film of shallow water and the wet floor ----

    public void Draw(Map map)
    {
        if (!BuildingFx.Shown)
        {
            foreach (VehiclePawn hull in hulls) HullLift.Drop(hull);
            return;
        }
        Material plain = SolidColorMaterials.SimpleSolidColorMaterial(Color.white, careAboutVertexColors: true);
        if (anyWet)
        {
            if (wetChanged) LayFloor();
            if (floor != null) Graphics.DrawMesh(floor, Vector3.zero, Quaternion.identity, plain, 0);
            if (Seen.Wants("vehicles.dry-dock.wet-floor", Gate)) Seen.Note("vehicles.dry-dock.wet-floor", Gate, "the floor is wet where the water was");
        }
        if (hulls.Count > 0) Lift();
        if (!Moving) return;
        LayFilm();
        Graphics.DrawMesh(film, Vector3.zero, Quaternion.identity, plain, 0);
    }

    static Color32 Faded(Color colour, float share)
    {
        colour.a *= share;
        return colour;
    }

    /// <summary>From the last cells that are water to the front, a quad a column.</summary>
    void LayFilm()
    {
        double rows = Rows;
        Color shallows = Rules.shallows;
        Color32 deep = shallows, thin = Faded(shallows, 0.45f);
        float height = Height + 0.01f;
        for (int column = 0; column < basin.width; column++)
        {
            double edge = DockWaterRule.Edge(flooded, basin.width, rank[column]);
            double left = System.Math.Max(edge, DockWaterRule.Front(rows, column / (double)basin.width, basin.length));
            double right = System.Math.Max(edge, DockWaterRule.Front(rows, (column + 1) / (double)basin.width, basin.length));
            int v = column * 4;
            filmVerts[v] = At(edge, column, height);
            filmVerts[v + 1] = At(left, column, height);
            filmVerts[v + 2] = At(right, column + 1, height);
            filmVerts[v + 3] = At(edge, column + 1, height);
            filmColours[v] = filmColours[v + 3] = deep;
            filmColours[v + 1] = filmColours[v + 2] = thin;
        }
        bool first = film == null;
        film ??= new Mesh { name = "PhobosDockFilm" };
        film.MarkDynamic();
        film.vertices = filmVerts;
        film.colors32 = filmColours;
        if (first) film.triangles = Quads(basin.width);
        film.RecalculateBounds();
    }

    /// <summary>The wet floor, each corner as wet as the cells round it, so it fades and has no steps.</summary>
    void LayFloor()
    {
        wetChanged = false;
        Color colour = Rules.wet;
        var verts = new List<Vector3>();
        var colours = new List<Color32>();
        for (int row = 0; row < basin.length; row++)
        {
            for (int column = 0; column < basin.width; column++)
            {
                if (wet[row * basin.width + column] <= 0f) continue;
                verts.Add(At(row, column, Height));
                verts.Add(At(row + 1, column, Height));
                verts.Add(At(row + 1, column + 1, Height));
                verts.Add(At(row, column + 1, Height));
                colours.Add(Faded(colour, Corner(row, column)));
                colours.Add(Faded(colour, Corner(row + 1, column)));
                colours.Add(Faded(colour, Corner(row + 1, column + 1)));
                colours.Add(Faded(colour, Corner(row, column + 1)));
            }
        }
        floor ??= new Mesh { name = "PhobosDockWetFloor" };
        floor.Clear();
        floor.SetVertices(verts);
        floor.SetColors(colours);
        floor.SetTriangles(Quads(verts.Count / 4), 0);
        floor.RecalculateBounds();
    }

    /// <summary>How wet a corner is: as the cells of the basin that meet there. One that is under water counts as wet through.</summary>
    float Corner(int row, int column)
    {
        float sum = 0f;
        int cells = 0;
        for (int r = row - 1; r <= row; r++)
        {
            for (int c = column - 1; c <= column; c++)
            {
                if (r < 0 || c < 0 || r >= basin.length || c >= basin.width) continue;
                cells++;
                sum += r < DockWaterRule.Edge(flooded, basin.width, rank[c]) ? 1f : wet[r * basin.width + c];
            }
        }
        return cells == 0 ? 0f : sum / cells;
    }

    /// <summary>Quads whose corners go from a low row to a high one and then across. Both sides are drawn, since which way round they lie turns with the gate.</summary>
    static int[] Quads(int count)
    {
        var tris = new int[count * 12];
        for (int i = 0; i < count; i++)
        {
            int v = i * 4, t = i * 12;
            tris[t] = tris[t + 3] = tris[t + 6] = tris[t + 9] = v;
            tris[t + 1] = tris[t + 8] = v + 1;
            tris[t + 2] = tris[t + 7] = tris[t + 4] = tris[t + 11] = v + 2;
            tris[t + 5] = tris[t + 10] = v + 3;
        }
        return tris;
    }
}
