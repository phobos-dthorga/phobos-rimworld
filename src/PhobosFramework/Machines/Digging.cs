using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

// Framework 0.787.0 (docs/development/vehicle-excavator.md, "2. Dig ground" and "Its tools"; the owner's card wm-ground-wear of 18 Dec 2026, "Read
// the ground with the Fossor"): what counts as digging, what kind of ground a cell or a world tile is, and the tools a working machine holds. All
// of it is data, so another mod's dug terrain, its own soils and rocks, and its own tools join by a Def of their own, with no code. The ground's
// kind is the one reading every wear and dirt asks: a bucket's teeth, the hydraulic oil's dirt and the Kelly's drill bit all take it.
namespace Phobos.Framework.Machines;

/// <summary>A kind of ground as working machines meet it (Framework 0.787.0): soil, packed ground, soft stone, hard stone. Its figures are what
/// every tool's wear and every machine's dirt read from it; how fast a tool digs it is the tool's own (<see cref="PhobosToolExtension.rates"/>).</summary>
public class PhobosGroundKindDef : Def
{
    /// <summary>How hard it is on a tool, against soil at 1: rock wears a bucket's teeth about ten times as fast [A].</summary>
    public float hardness = 1f;
    /// <summary>How much dirt working it puts into a machine's hydraulic oil, against soil at 1 [A]: dust and grit from stone get everywhere.</summary>
    public float dust = 1f;
}

/// <summary>The Framework's own four kinds of ground (Framework 0.787.0).</summary>
[DefOf]
public static class PhobosGroundKindDefOf
{
    public static PhobosGroundKindDef PhobosGround_Soil = null!;
    public static PhobosGroundKindDef PhobosGround_Packed = null!;
    public static PhobosGroundKindDef PhobosGround_SoftStone = null!;
    public static PhobosGroundKindDef PhobosGround_HardStone = null!;
    /// <summary>Built things: walls and buildings marked to deconstruct (Framework 0.813.0, slice F3).</summary>
    public static PhobosGroundKindDef PhobosGround_Built = null!;

    static PhobosGroundKindDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PhobosGroundKindDefOf));
}

/// <summary>A row of the ground list: a terrain, or a rock (for a world tile, read from the stone under it), and the kind of ground it is.</summary>
public class GroundRow
{
    public TerrainDef? terrain;
    public ThingDef? rock;
    public PhobosGroundKindDef? kind;
}

/// <summary>
/// What working machines may dig, and what each ground is (Framework 0.787.0). Every Def of this kind adds to one list, so a mod's own dug terrain
/// (a moat, a pit, a cellar) or its own soils join by a Def of its own; rows naming another mod's things carry MayRequire. A digging machine works
/// a frame or a blueprint of anything in <see cref="dug"/>: the game's own build order, so nothing that is dug needs to know a machine exists.
/// </summary>
public class PhobosDiggingDef : Def
{
    /// <summary>Things and terrains built by digging: a grave, a dock basin, a ditch.</summary>
    public List<BuildableDef> dug = new();
    /// <summary>What kind of ground each terrain or rock is.</summary>
    public List<GroundRow> grounds = new();
    /// <summary>The kind of a terrain the game counts as diggable that no row names (another mod's soil): read as this, if given.</summary>
    public PhobosGroundKindDef? diggableOtherwise;
    /// <summary>The kind of any other terrain or rock no row names: read as this, if given.</summary>
    public PhobosGroundKindDef? otherwise;
    /// <summary>The kind of a mineable thing no rock row names (an ore, another mod's rock, a wall of blocks), when a machine quarries it
    /// (Framework 0.796.0, slice F2): read as this, if given; otherwise as <see cref="otherwise"/>.</summary>
    public PhobosGroundKindDef? minedOtherwise;
    /// <summary>The kind of a building marked to deconstruct that no rock row names (a wall, a ruin), when a machine knocks it down (Framework
    /// 0.813.0, slice F3): read as this, if given; otherwise as <see cref="otherwise"/>. A row may name a building's ThingDef as its rock.</summary>
    public PhobosGroundKindDef? builtOtherwise;
    /// <summary>The kind of a laid floor marked for removal that no terrain row names (Framework 0.813.0, slice F3): read as this, if given;
    /// otherwise as the terrain's own kind.</summary>
    public PhobosGroundKindDef? floorOtherwise;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (GroundRow row in grounds)
        {
            if (row.kind == null) yield return "a ground row names no kind";
            if ((row.terrain == null) == (row.rock == null)) yield return "a ground row must name one terrain or one rock";
        }
    }
}

/// <summary>A tool's size: what fits the coupler on the arm. Set now, because changing it later would hurt (the design's "Its tools").</summary>
public enum ToolSize
{
    Light,
    Heavy,
}

/// <summary>What a tool is for. Saved and read by name: append only.</summary>
public enum ToolPurpose
{
    /// <summary>A digging bucket: soil, loading.</summary>
    Digging,
    /// <summary>A wide, smooth ditching bucket.</summary>
    Ditching,
    /// <summary>A rock breaker.</summary>
    Breaking,
    /// <summary>A ripper tooth.</summary>
    Ripping,
    /// <summary>A grapple: chunks, logs, wrecks.</summary>
    Grappling,
    /// <summary>A demolition shear.</summary>
    Shearing,
    /// <summary>An auger.</summary>
    Boring,
    /// <summary>A plate compactor.</summary>
    Compacting,
}

/// <summary>What kind of order a tool may work (Framework 0.813.0, slice F3). Saved and read by name: append only.</summary>
public enum ToolWork
{
    /// <summary>A dug order: a grave, a dock basin, a ditch.</summary>
    Dug,
    /// <summary>Rock marked with Mine or Mine vein.</summary>
    Rock,
    /// <summary>A building marked to deconstruct: a wall, a ruin.</summary>
    Demolish,
    /// <summary>A floor marked for removal.</summary>
    Floor,
    /// <summary>Loose things lying in reach (chunks, logs), lifted into a truck.</summary>
    Gather,
}

/// <summary>A tool's rate on a kind of ground, against an ordinary builder's hands (12: twelve times as fast).</summary>
public class ToolRate
{
    public PhobosGroundKindDef? ground;
    public float factor;
}

/// <summary>A tool's blunting stage, as XML writes it: below this share of its health it works at this factor.</summary>
public class ToolStageSpec
{
    public float below;
    public float factor = 1f;
}

/// <summary>
/// A tool a working machine holds on its arm (Framework 0.787.0): an item of its own, so its wear belongs to the tool and goes with it when it is
/// lent or swapped, and its health is its teeth or its point. It names a size and a purpose, never a machine, so any machine whose arm takes that
/// size may carry it (the design's "A few generations ahead").
/// </summary>
public class PhobosToolExtension : DefModExtension
{
    public ToolSize size = ToolSize.Heavy;
    public ToolPurpose purpose = ToolPurpose.Digging;
    /// <summary>The health it loses an hour of work on its ordinary ground, at the plain pace [A].</summary>
    public float wearPerHour = 1f;
    /// <summary>The ground it is made for: its wear is counted against this one's hardness.</summary>
    public PhobosGroundKindDef? ordinaryGround;
    /// <summary>How fast it works each kind of ground; a kind it does not name, it cannot work.</summary>
    public List<ToolRate> rates = new();
    /// <summary>How it blunts; none for the shared stages (75 % below half its health, half below a quarter).</summary>
    public List<ToolStageSpec> stages = new();
    /// <summary>What it is called when it is renewed ("new teeth"), and what it takes: the steel and the work.</summary>
    [MustTranslate] public string renewLabel = "";
    public ThingDef? renewStuff;
    public int renewCount = 10;
    public float renewWork = 600f;
    /// <summary>Whether it is a powered tool, run from the machine's own hydraulics through an auxiliary circuit (a breaker, a shear, a grapple):
    /// a machine without that circuit cannot work it (Framework 0.796.0, slice F2).</summary>
    public bool powered;
    /// <summary>How much more it heats the hydraulic oil while it works, as a share of a full working load's heat (Framework 0.796.0): a breaker
    /// hammers and runs the oil hot [A]. 0 for a tool that only digs.</summary>
    public float oilHeat;
    /// <summary>Whether what it digs out of a rock face stays in it, to be swung into a truck beside the machine (a bucket does; a breaker only
    /// breaks the rock, which falls) (Framework 0.796.0, slice F2).</summary>
    public bool loadsWhatItDigs;
    /// <summary>The work of taking it off an arm and fitting it, by hand at the machine (Framework 0.796.0): pins out, hoses off, pins in [A].</summary>
    public float swapWork = 1500f;
    /// <summary>The kinds of order it may work (Framework 0.813.0, slice F3). None written: a digging bucket's dug orders and rock, and any other
    /// tool's rock, as before F3.</summary>
    public List<ToolWork> works = new();
    /// <summary>What loose things it lifts into a truck, when it works <see cref="ToolWork.Gather"/> (Framework 0.813.0): these categories and
    /// these things, wherever they lie in reach outside storage.</summary>
    public List<ThingCategoryDef> gatherCategories = new();
    public List<ThingDef> gatherThings = new();
    /// <summary>How long one grab of a loose thing takes, in ticks, before it swings to the truck [A]: a grapple's jaws close twice as fast as a
    /// bucket scoops.</summary>
    public int gatherTicks = 120;

    [Unsaved] IReadOnlyList<ToolStage>? resolvedStages;

    /// <summary>Its stages as the wear rule reads them.</summary>
    public IReadOnlyList<ToolStage>? Stages
    {
        get
        {
            if (stages.Count == 0) return null;
            if (resolvedStages != null) return resolvedStages;
            var list = new List<ToolStage>(stages.Count);
            foreach (ToolStageSpec stage in stages) list.Add(new ToolStage(stage.below, stage.factor));
            return resolvedStages = list;
        }
    }

    /// <summary>Whether it may work this kind of order: its own list, or with none written the rule before F3.</summary>
    public bool Works(ToolWork work)
    {
        if (works.Count > 0) return works.Contains(work);
        return work == ToolWork.Rock || (work == ToolWork.Dug && purpose == ToolPurpose.Digging);
    }

    /// <summary>Whether it works any kind of order at all.</summary>
    public bool WorksAnything => works.Count > 0 || purpose is ToolPurpose.Digging or ToolPurpose.Breaking;

    /// <summary>Whether it lifts this loose thing into a truck: a gathering tool, and the thing of a kind it names.</summary>
    public bool Gathers(ThingDef def)
    {
        if (!Works(ToolWork.Gather)) return false;
        if (gatherThings.Contains(def)) return true;
        foreach (ThingCategoryDef category in gatherCategories)
        {
            if (category.ContainedInThisOrDescendant(def)) return true;
        }
        return false;
    }

    /// <summary>Its rate on this kind of ground, or 0 where it cannot work it.</summary>
    public float RateOn(PhobosGroundKindDef? ground)
    {
        if (ground == null) return 0f;
        foreach (ToolRate rate in rates)
        {
            if (rate.ground == ground) return rate.factor;
        }
        return 0f;
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (ordinaryGround == null) yield return "a tool names no ordinary ground";
        bool gathersOnly = works.Count > 0 && works.TrueForAll(w => w == ToolWork.Gather);
        if (rates.Count == 0 && !gathersOnly) yield return "a tool works no ground";
        if (works.Contains(ToolWork.Gather) && gatherCategories.Count == 0 && gatherThings.Count == 0) yield return "a gathering tool names nothing to gather";
        if (gatherTicks <= 0) yield return "a tool's gatherTicks must be above 0";
        if (renewStuff == null) yield return "a tool names nothing to renew it with";
    }
}

/// <summary>
/// The digging lists as one, built from every <see cref="PhobosDiggingDef"/> once and kept (Framework 0.787.0): what is dug, and the kind of any
/// terrain, rock or world tile. Defs do not change in play, so nothing is worked out again.
/// </summary>
public static class Digging
{
    static HashSet<BuildableDef>? dug;
    static Dictionary<TerrainDef, PhobosGroundKindDef>? byTerrain;
    static Dictionary<ThingDef, PhobosGroundKindDef>? byRock;
    static PhobosGroundKindDef? diggableOtherwise;
    static PhobosGroundKindDef? otherwise;
    static PhobosGroundKindDef? minedOtherwise;
    static PhobosGroundKindDef? builtOtherwise;
    static PhobosGroundKindDef? floorOtherwise;
    // The game's "Diggable" affordance, which its DefOf does not name.
    static TerrainAffordanceDef? diggable;
    static TerrainAffordanceDef? DiggableAffordance => diggable ??= DefDatabase<TerrainAffordanceDef>.GetNamedSilentFail("Diggable");

    static void Build()
    {
        if (dug != null) return;
        dug = new HashSet<BuildableDef>();
        byTerrain = new Dictionary<TerrainDef, PhobosGroundKindDef>();
        byRock = new Dictionary<ThingDef, PhobosGroundKindDef>();
        foreach (PhobosDiggingDef def in DefDatabase<PhobosDiggingDef>.AllDefsListForReading)
        {
            foreach (BuildableDef thing in def.dug)
            {
                if (thing != null) dug.Add(thing);
            }
            foreach (GroundRow row in def.grounds)
            {
                if (row.kind == null) continue;
                if (row.terrain != null) byTerrain[row.terrain] = row.kind;
                if (row.rock != null) byRock[row.rock] = row.kind;
            }
            diggableOtherwise = def.diggableOtherwise ?? diggableOtherwise;
            otherwise = def.otherwise ?? otherwise;
            minedOtherwise = def.minedOtherwise ?? minedOtherwise;
            builtOtherwise = def.builtOtherwise ?? builtOtherwise;
            floorOtherwise = def.floorOtherwise ?? floorOtherwise;
        }
    }

    /// <summary>Whether this is built by digging, so a digging machine may work its order.</summary>
    public static bool IsDug(BuildableDef? def)
    {
        Build();
        return def != null && dug!.Contains(def);
    }

    /// <summary>The kind of ground a terrain is: its row, else the diggable default for ground the game counts as diggable, else the default.</summary>
    public static PhobosGroundKindDef? KindOf(TerrainDef? terrain)
    {
        Build();
        if (terrain == null) return otherwise;
        if (byTerrain!.TryGetValue(terrain, out PhobosGroundKindDef? kind)) return kind;
        return terrain.affordances != null && terrain.affordances.Contains(DiggableAffordance) ? diggableOtherwise ?? otherwise : otherwise;
    }

    /// <summary>The kind of ground a rock is: its row, else the default.</summary>
    public static PhobosGroundKindDef? KindOfRock(ThingDef? rock)
    {
        Build();
        if (rock != null && byRock!.TryGetValue(rock, out PhobosGroundKindDef? kind)) return kind;
        return otherwise;
    }

    /// <summary>The kind of ground a mineable thing is, when a machine quarries it (Framework 0.796.0): its rock row, else the mined default
    /// (ores and other mods' rock), else the default.</summary>
    public static PhobosGroundKindDef? KindOfMineable(ThingDef? mineable)
    {
        Build();
        if (mineable != null && byRock!.TryGetValue(mineable, out PhobosGroundKindDef? kind)) return kind;
        return minedOtherwise ?? otherwise;
    }

    /// <summary>The kind of a building a machine knocks down (Framework 0.813.0, slice F3): its row, else the built default, else the default.</summary>
    public static PhobosGroundKindDef? KindOfBuilding(ThingDef? building)
    {
        Build();
        if (building != null && byRock!.TryGetValue(building, out PhobosGroundKindDef? kind)) return kind;
        return builtOtherwise ?? otherwise;
    }

    /// <summary>The kind of a laid floor a machine tears up (Framework 0.813.0, slice F3): its row, else the floor default, else its own kind.</summary>
    public static PhobosGroundKindDef? KindOfFloor(TerrainDef? floor)
    {
        Build();
        if (floor != null && byTerrain!.TryGetValue(floor, out PhobosGroundKindDef? kind)) return kind;
        return floorOtherwise ?? KindOf(floor);
    }

    /// <summary>The kind of ground in a cell: the terrain under anything built on it.</summary>
    public static PhobosGroundKindDef? KindAt(IntVec3 cell, Map map) => KindOf(map.terrainGrid.BaseTerrainAt(cell));

    /// <summary>The kind of ground under a world tile: the first of the stone kinds the game gives it, which a bore meets beneath the soil.</summary>
    public static PhobosGroundKindDef? KindOfTile(PlanetTile tile)
    {
        if (!tile.Valid || Find.World == null) return KindOfRock(null);
        foreach (ThingDef rock in Find.World.NaturalRockTypesIn(tile)) return KindOfRock(rock);
        return KindOfRock(null);
    }

    /// <summary>How hard this ground is on a tool made for that one: ten in rock for a bucket made for soil, 1 on its own ground (ToolWearRule).</summary>
    public static double HardnessFor(PhobosGroundKindDef? ground, PhobosGroundKindDef? ordinary) =>
        ToolWearRule.GroundFactor(ground?.hardness ?? 1f, ordinary?.hardness ?? 1f);
}
