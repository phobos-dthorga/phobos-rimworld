using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Effects;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.Framework.WorldMap;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Buildings;

// A build in stages on a map (YD3, YD7 and YD10 of docs/development/strategic-submarine-yard.md; Framework 0.778.0). Game-free figures are
// StagedBuildRule's. Nothing here names a submarine or a dock: the strategic submarine's frame is its first user (D'thorga Submarines), and a power
// station or a radar site on a map, or another author's long ship, can use it with Defs alone.
//
// How it works, and why it is made as it is:
// - It holds its stages as the world map's SiteBuild does (one stage at a time: its goods, then its work), and its stages keep SiteStage's shape,
//   with what a map adds (hit points, a picture), so one idea has one shape (YD32).
// - Its goods are hauled and its work is done by the Framework's own building-work jobs (IBuildingWork): several haulers bring goods and several
//   builders share the one figure of work, as building upgrades do. The work is kept on the frame, not in ResumableWork, which forgets work left a
//   day untouched: a stage's work must keep for a season.
// - A stage's own picture grows ring by ring as its work is done, and builders weld at it (Framework 0.1051.0; StageGrowthRule, WeldLook;
//   docs/development/boats-and-submarines/dock-looks.md). The map's mesh is made again once a ring, never once a tick.
// - It draws as the game's own frames do (their underfield, corners and tiles, by how much of the whole build stands), printed into the map's mesh
//   once and again only when another tile is due, so it costs nothing a frame. Once a stage with a picture of its own stands, that picture is drawn
//   in place of the frame look (Framework 0.945.0: until then the tiles lay over it).
//
// It is the part of the contract for other authors that says how a build goes in stages (YD32; docs/modding/ships-in-a-dock.md). A mistake in a Def
// is named at load: this extension's own with dev mode on, and a ship's and a dock's always (DockContract, in the vehicle tie-in).

/// <summary>Building work that is a whole great work of its own, built in stages, as others see it.</summary>
public interface IPhobosNoticedWork : IBuildingWork
{
    /// <summary>Whether it is still being built.</summary>
    bool BeingBuilt { get; }
    /// <summary>How many of its stages stand, as the player counts them.</summary>
    int StagesStanding { get; }
    /// <summary>What its stages still take: the one under way less what was brought, and those after it.</summary>
    List<(ThingDef What, int Count)> StillWanted();
    /// <summary>The tick it was begun; below 0 for one begun before this was kept.</summary>
    int BegunTick { get; }
    /// <summary>It carries on a work begun as another thing, a frame that gave way to it.</summary>
    void CarriesOn(int begunTick);
    /// <summary>And built its stages the other way, where they have two (Framework 0.1045.0).</summary>
    void CarriesOnTheOtherWay() { }
    /// <summary>And was built by these before it was this, by their ID numbers (Framework 0.1052.0).</summary>
    void BuiltBefore(IReadOnlyList<int> builders) { }
}

/// <summary>Somebody of another faction's who saw a work, or a finished thing that launches missiles, and has not left with word of it yet.</summary>
public sealed class PhobosWorkWitness : IExposable
{
    /// <summary>What <see cref="launchers"/> is for one who has only seen it being built.</summary>
    public const int NotCounted = -1;

    public Pawn? pawn;
    public Faction? faction;
    /// <summary>The work, by its ID number, and how many stages stood when they last saw it.</summary>
    public int work, stages;
    /// <summary>How many of its launchers they counted once it was finished (Framework 0.981.0), or <see cref="NotCounted"/>.</summary>
    public int launchers = NotCounted;

    public void ExposeData()
    {
        Scribe_References.Look(ref pawn, "PhobosPawn");
        Scribe_References.Look(ref faction, "PhobosFaction");
        Scribe_Values.Look(ref work, "PhobosWork");
        Scribe_Values.Look(ref stages, "PhobosStages");
        Scribe_Values.Look(ref launchers, "PhobosLaunchers", NotCounted);
    }
}

/// <summary>
/// Who tells others of a great work (Framework 0.957.0): the Framework's world part fills it (its NoticedWorks, with the knowledge kit), so the core
/// names neither. With nobody there, a build in stages is noticed by no one.
/// </summary>
public interface IPhobosWorkNotices
{
    /// <summary>A work, or what it became, is gone for good.</summary>
    void Gone(Thing work);
    /// <summary>A work now stands as another thing: what was known of it is known of that.</summary>
    void Became(Thing was, Thing now);
    /// <summary>The line for its inspect pane: whom the colony can tell know of it; null for nobody.</summary>
    string? InspectLine(Thing work);
    /// <summary>The hourly look at who walks past a work and who got home with word of it.</summary>
    void Hourly(List<PhobosWorkWitness> witnesses);
}

/// <summary>Where the one that tells others of great works stands, if any does.</summary>
public static class StagedBuildNotices
{
    public static IPhobosWorkNotices? Kit;
}

/// <summary>One stage of a build in stages on a map: the world map's <see cref="SiteStage"/>, with what a map adds.</summary>
public class PhobosMapStage : SiteStage
{
    /// <summary>This stage's share of the frame's hit points (YD10): a hit takes work back off the stage under way by this, never off a finished stage.</summary>
    public int hitPoints = 500;
    /// <summary>The stage's own picture once it stands, drawn in place of the game's frame look until a later stage's takes over; none until its art is drawn.
    /// A frame whose picture is a layout of parts (<see cref="PhobosPictureLayoutExtension"/>) needs none: its pieces wait for their stages.</summary>
    public GraphicData? graphicData;
    /// <summary>Whether its builders weld at it (Framework 0.1051.0): an arc and sparks where they stand. False for a stage of brick, stone or timber.</summary>
    public bool welded = true;
    /// <summary>A great piece is set in this stage (HM246): with a crane that reaches the site it takes its written work, and without one two and a half times that and 60 wood,
    /// by jacks and timber.</summary>
    public bool heavy;
    /// <summary>The same, but only for a build laid down since (Framework 0.1054.0, HM248), and only in a game with a crane to build: one begun before keeps its written work.</summary>
    public bool heavyForNew;
    /// <summary>
    /// A second way to build this stage (Framework 0.1045.0; docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM321 to HM323): what it takes in place of its
    /// cost, such as a few great forgings for many welded pieces. A build laid down since takes it where its goods can be made here; one begun before keeps the first; the
    /// player may choose on the building. None, and there is one way.
    /// </summary>
    public List<ThingDefCountClass>? otherCost;
}

/// <summary>
/// The stages of a building that is built in stages on a map (YD3, YD32), on the frame's ThingDef, whose thingClass is
/// <see cref="Building_PhobosStagedBuild"/>. Every figure is authored [A].
/// </summary>
public class PhobosStagedBuildExtension : DefModExtension, IPhobosStages
{
    public List<PhobosMapStage> stages = new();
    IReadOnlyList<PhobosMapStage> IPhobosStages.BuildStages => stages;
    /// <summary>One builder for each this many cells of the frame's length (YD7) ...</summary>
    public int cellsPerHand = 4;
    /// <summary>... at least four, as at any large thing, and never more than this many at once (one of four or fewer is kept to since Framework 0.945.1).</summary>
    public int mostHands = 12;
    /// <summary>The pace the owning mod's setting sets (half, normal or double, the owner's card yd-build-scale); written there, read here.</summary>
    public float workScale = 1f;
    /// <summary>The colour the game's frame look is drawn in.</summary>
    public Color color = Color.white;
    /// <summary>
    /// What the frame gives way to once every stage stands (YD6, Framework 0.782.0), set where it stood and turned as it was, with its owner: a
    /// building, or a vehicle where D'thorga Framework's vehicle tie-in is loaded. None: the frame stays, finished.
    /// </summary>
    public ThingDef? becomes;
    /// <summary>How many stages of the whole build are still to come once it has become that (Framework 0.933.0), so the player's count is the whole
    /// build's: a hull's machinery, worked round her as a vehicle. Left out, a ship's is counted from her own Def at start-up (Framework 0.945.0).</summary>
    public int stagesAfter;

    ThingDef? frame; // the Def this is on, for its checks

    public override void ResolveReferences(Def parentDef)
    {
        base.ResolveReferences(parentDef);
        frame = parentDef as ThingDef;
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (string error in SiteStage.Errors(stages.Cast<SiteStage>().ToList())) yield return error;
        if (stages.Exists(static stage => stage.hitPoints <= 0)) yield return "each stage needs hitPoints above 0";
        if (cellsPerHand <= 0 || mostHands <= 0) yield return "cellsPerHand and mostHands need to be 1 or more";
        if (stagesAfter < 0) yield return "stagesAfter cannot be below 0";
        if (frame != null && !IsFrame(frame)) yield return "a build in stages needs <thingClass>" + typeof(Building_PhobosStagedBuild).FullName + "</thingClass>";
        if (becomes != null && becomes == frame) yield return "it cannot become itself";
    }

    /// <summary>Whether a Def is a frame built in stages: the class that is worked, with the stages it is worked in.</summary>
    public static bool IsFrame(ThingDef def) =>
        def.thingClass != null && typeof(Building_PhobosStagedBuild).IsAssignableFrom(def.thingClass) && def.HasModExtension<PhobosStagedBuildExtension>();

    public int TotalHitPoints => stages.Sum(static stage => stage.hitPoints);
}

/// <summary>The next ring of a build whose picture grows: where it goes, how large it is, what of which picture it shows, how the build is turned, how far its work has come (0 to 1)
/// and a number that changes with each ring.</summary>
public readonly record struct ComingRing(Vector3 At, Vector2 Size, Material Material, Rect Region, float Turned, float Share, int Number);

/// <summary>
/// A frame built in stages on a map (YD3): each stage's goods are brought, then its work is done by up to <see cref="Hands"/> builders at once (YD7),
/// and a hit takes work back off the stage under way, never a finished one (YD10). It is never destroyed by damage: what is built stays built. Its
/// ThingDef should not be repairable (the game would mend hit points without the work behind them) and should not burn (a steel hull).
/// </summary>
public class Building_PhobosStagedBuild : Building, IPhobosNoticedWork, IBuildingWorkHands
{
    readonly StagedWork work;
    int begun = -1; // the tick it was laid down; a frame of an older save has none

    int tilesPrinted = -1; // not saved: a cache of what the map's mesh shows
    GraphicData? picturePrinted; // not saved: a cache of what the map's mesh shows
    int ringsPrinted; // not saved: a cache of what the map's mesh shows
    int workedTick = -1; // not saved: when somebody last worked at it, for the crane that stands by
    int ringsStood = -1; // not saved: the rings at the last look, so a new one is known from one that stood before a load
    bool failedToGiveWay; // not saved: only keeps a try that fails again each hour out of the log's errors
    bool justFinished; // not saved: whether this try comes as the last stage finished, for the seen-in-play note of a later one

    public PhobosStagedBuildExtension Stages => def.GetModExtension<PhobosStagedBuildExtension>() ?? Fallback;
    static readonly PhobosStagedBuildExtension Fallback = new();

    public Building_PhobosStagedBuild() =>
        work = new StagedWork(() => Stages.stages, () => Stages.workScale, whole: () => Stages.stages.Count + Stages.stagesAfter,
            craneReaches: () => HeavyCranes.Reach(this));

    /// <summary>How many stages stand.</summary>
    public int Done => work.Done;
    public int StageCount => work.Count;
    public bool AllBuilt => work.AllBuilt;
    /// <summary>The stage under way, or waiting for its goods; null once every stage stands.</summary>
    public PhobosMapStage? Stage => work.Stage;
    /// <summary>The share of the stage under way that is built.</summary>
    public float StageShare => work.Share;

    ThingWithComps IBuildingWork.Building => this;
    // As others see it (Framework 0.937.0): a frame is always still being built, since one that stands whole gives way or is only finished.
    public bool BeingBuilt => !AllBuilt || Stages.becomes != null;
    public int StagesStanding => work.NumberDone;
    public List<(ThingDef What, int Count)> StillWanted() => work.StillWanted();
    public int BegunTick => begun;
    public void CarriesOn(int begunTick) => begun = begunTick;

    public int Hands => ManyHandsRule.ByLength(Mathf.Max(def.size.x, def.size.z), Stages.cellsPerHand, Stages.mostHands);

    // ---- Being on the map ----

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
        if (!respawningAfterLoad && begun < 0)
        {
            begun = Find.TickManager.TicksGame;
            work.LaidDown();
        }
        MapRegistry<IBuildingWork>.Add(map, this);
        SetHitPoints();
        // Framework 0.804.5: a frame that stands finished and has not become what it becomes (a failed try, or a save whose Def has since lost
        // stages) is tried again from the next tick on, never from here.
        if (WaitsToGiveWay) StagedBuildsGivingWay.Add(this);
    }

    public override void DeSpawn(DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<IBuildingWork>.Remove(Map, this);
        StagedBuildsGivingWay.Remove(this);
        base.DeSpawn(mode);
    }

    /// <summary>Whether every stage stands and the frame still waits to give way to what it becomes.</summary>
    public bool WaitsToGiveWay => AllBuilt && Stages.becomes != null;

    public override void Destroy(DestroyMode mode = DestroyMode.Vanish)
    {
        // Taken down by the player (the agent's lean on card yd-frame-down): what was brought for the stage under way comes back whole, and what the
        // finished stages used comes back at the game's own share for taking a building down. Nothing comes back when it simply vanishes.
        if (mode == DestroyMode.Deconstruct && Spawned) BuildingWorks.PutDown(GivenBack(def.resourcesFractionWhenDeconstructed), Position, Map);
        base.Destroy(mode);
        // What others knew of it goes with it; a frame that gave way has handed that on already (GiveWay).
        StagedBuildNotices.Kit?.Gone(this);
    }

    /// <summary>What taking it down gives back, good by good.</summary>
    public Dictionary<ThingDef, int> GivenBack(float deconstructShare) => work.GivenBack(deconstructShare);

    public override void ExposeData()
    {
        base.ExposeData();
        work.Expose("PhobosStagedBuild");
        work.ExposeBuilders("PhobosStagedBuild");
        Scribe_Values.Look(ref begun, "PhobosStagedBuild_Begun", -1);
    }

    // ---- The work, as the Framework's building-work jobs see it ----

    public List<(ThingDef what, int count)> Missing() => work.Missing();

    public bool ReadyForWork => Spawned && work.Ready;

    public int SkillNeeded => work.SkillNeeded;

    public float Progress => work.Share;

    public void Brought(ThingDef what, int count) => work.Brought(what, count);

    public bool Work(Pawn pawn, float amount)
    {
        if (Stage is not { } stage) return true;
        work.WorkedBy(pawn);
        workedTick = Find.TickManager.TicksGame;
        if (stage.welded) BuildingFx.Weld(this, pawn);
        return Worked(stage, work.Work(amount));
    }

    /// <summary>After a bit of the stage's work: what of its picture is due comes, and the stage stands once it is done.</summary>
    bool Worked(PhobosMapStage stage, bool finished)
    {
        SetHitPoints();
        Redraw();
        Grown(stage.welded);
        if (!finished) return false;
        FinishStage();
        return true;
    }

    /// <summary>The stage under way stands: its goods are built in, and the next stage waits for its own. Also the dev button's.</summary>
    public void FinishStage()
    {
        if (work.FinishStage() is not { } stage) return;
        SetHitPoints();
        Layout?.Look();
        ringsStood = 0;
        Redraw();
        Messages.Message(work.StoodMessage(LabelShort, stage, last: AllBuilt && Stages.stagesAfter == 0),
            this, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("framework.staged-build.stage", this, Done.ToString()))
            Seen.Note("framework.staged-build.stage", this, stage.label, Done.ToString(),
                new[] { new KeyValuePair<string, double>("stage", Done), new KeyValuePair<string, double>("stages", StageCount) });
        FrameworkMod.Logger.Debug($"{LabelShort}: stage {Done} of {StageCount} ({stage.label}) stands.");
        justFinished = true;
        if (WaitsToGiveWay) TryGiveWay();
    }

    /// <summary>For a picture alone, before it is put on a map (Framework 0.938.0, the screens run): this many stages stand, and nothing is said.</summary>
    internal void StandAt(int stages) => work.StandAt(stages);

    /// <summary>Gives way now, if every stage stands and it becomes something; on failure it is tried again each hour. True once it has.</summary>
    internal bool TryGiveWay()
    {
        if (!Spawned || !WaitsToGiveWay || Stages.becomes is not { } becomes) return false;
        bool again = failedToGiveWay || !justFinished;
        justFinished = false;
        if (GiveWay(becomes))
        {
            if (again && Seen.Wants("framework.staged-build.became-later", null, becomes.defName))
                Seen.Note("framework.staged-build.became-later", null, becomes.label, becomes.defName);
            return true;
        }
        if (Spawned) StagedBuildsGivingWay.Add(this);
        return false;
    }

    /// <summary>
    /// Every stage stands: the frame gives way to what it becomes (YD6), as the game's own frames give way to their building when the last work
    /// is done. The new thing is made before the frame goes, and the frame only steps off the map while it is placed (Framework 0.804.5), so a
    /// failure at either step leaves the frame standing, finished, says so in the log, and is tried again each hour.
    /// </summary>
    bool GiveWay(ThingDef becomes)
    {
        Map map = Map;
        IntVec3 at = Position;
        Rot4 facing = Rotation;
        CellRect covered = this.OccupiedRect();
        Faction? owner = Faction;
        bool selected = Find.Selector.IsSelected(this);
        Thing? made;
        try
        {
            made = StagedBuildMakers.Make(becomes, owner);
        }
        catch (System.Exception error)
        {
            Failed(becomes, error);
            return false;
        }
        string was = LabelShort;
        // Off the map first, so its cells are free, but kept until what it becomes stands: a failure puts the frame back as it was.
        DeSpawn(DestroyMode.Vanish);
        Thing spawned;
        try
        {
            // Where it covers the frame's own cells (Framework 0.945.0): a vehicle an even number of cells wide or long lies a cell off a building set
            // at the same place and facing.
            spawned = GenSpawn.Spawn(made, Footprints.CellCovering(made, covered, at, facing), map, facing);
        }
        catch (System.Exception error)
        {
            Failed(becomes, error);
            if (!made.Spawned)
            {
                GenSpawn.Spawn(this, at, map, facing);
                return false;
            }
            spawned = made;
        }
        StagedBuildNotices.Kit?.Became(this, spawned);
        IPhobosNoticedWork? goesOn = spawned as IPhobosNoticedWork ?? (spawned as ThingWithComps)?.AllComps.OfType<IPhobosNoticedWork>().FirstOrDefault();
        if (work.OtherWay) goesOn?.CarriesOnTheOtherWay();
        goesOn?.BuiltBefore(work.Builders);
        // What was brought and no stage used is set down beside it (Framework 0.933.0): a frame of an older save may hold goods its stages no longer ask for.
        BuildingWorks.PutDown(work.TakeBrought(), at, map);
        Destroy(DestroyMode.Vanish);
        if (selected) Find.Selector.Select(spawned, playSound: false);
        NamedArgument build = was.Named("BUILD"), now = spawned.LabelShort.Named("BECOMES");
        Messages.Message(Stages.stagesAfter > 0 ? "PhobosStagedBuild_BecameMore".Translate(build, now) : "PhobosStagedBuild_Became".Translate(build, now), spawned, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("framework.staged-build.became", spawned, becomes.defName))
            Seen.Note("framework.staged-build.became", spawned, was + " became " + spawned.LabelShort, becomes.defName);
        // Read back from the map: what it became lies on the very cells the frame lay on (Framework 0.945.0).
        CellRect lies = spawned.OccupiedRect();
        bool same = lies.Equals(covered);
        if (Seen.WantsResult("framework.staged-build.same-cells", same, spawned, becomes.defName))
            Seen.Result("framework.staged-build.same-cells", same, spawned, was + " lay on " + covered + ", " + spawned.LabelShort + " lies on " + lies, becomes.defName);
        return true;
    }

    /// <summary>The first failure is an error in the log; the same failure each hour after it, a debug line.</summary>
    void Failed(ThingDef becomes, System.Exception error)
    {
        if (failedToGiveWay) FrameworkMod.Logger.Debug($"{LabelShort} still could not become {becomes.defName}: {error.Message}");
        else FrameworkMod.Logger.Error($"{LabelShort} could not become {becomes.defName}; it is tried again each hour", error);
        failedToGiveWay = true;
    }

    // ---- Hits (YD10) ----

    public override void PreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
    {
        base.PreApplyDamage(ref dinfo, out absorbed);
        if (absorbed) return;
        // Every hit is taken here, never by the game's hit points, so the frame is never destroyed and a finished stage never lost.
        absorbed = true;
        if (Stage is not { } stage || dinfo.Amount <= 0f) return;
        float lost = work.Hit(dinfo.Amount), share = work.Share;
        SetHitPoints();
        // A hit that takes enough work back takes the last ring, or the last part of a layout, with it.
        Layout?.Grow();
        Redraw();
        if (lost <= 0f) return;
        work.TellHit(this, lost);
        if (Seen.Wants("framework.staged-build.hit", this))
            Seen.Note("framework.staged-build.hit", this, stage.label, values: new[]
                { new KeyValuePair<string, double>("damage", dinfo.Amount), new KeyValuePair<string, double>("lost", lost), new KeyValuePair<string, double>("left", share) });
    }

    /// <summary>The game's hit points follow what is built: the finished stages whole and the stage under way by its share, scaled to the Def's figure.</summary>
    void SetHitPoints()
    {
        int total = Mathf.Max(1, Stages.TotalHitPoints);
        int built = work.HitPoints();
        HitPoints = Mathf.Clamp(Mathf.RoundToInt(built * (float)MaxHitPoints / total), 1, MaxHitPoints);
    }

    // ---- What the player sees ----

    /// <summary>How much of the whole build stands, by its stages' work, 0 to 1: what the frame's tiles show.</summary>
    public float WholeShare => work.WholeShare;

    /// <summary>The picture of the last finished stage that has one, or null while none does: then the game's frame look is drawn.</summary>
    GraphicData? PictureDue
    {
        get
        {
            for (int stage = Mathf.Min(Done, StageCount) - 1; stage >= 0; stage--)
                if (Stages.stages[stage].graphicData is { } picture) return picture;
            return null;
        }
    }

    /// <summary>Its picture as a layout of parts, some of which wait for a stage (Framework 0.1015.0), where its Def has one: it has its own mesh made again.</summary>
    CompPhobosPictureLayout? Layout => GetComp<CompPhobosPictureLayout>();

    // ---- A stage's picture grows as it is worked (Framework 0.1051.0; docs/development/boats-and-submarines/dock-looks.md, DL1 to DL8) ----

    /// <summary>The picture of the stage under way, where it has one that can be cut in rings: one picture that turns with the frame. Others come whole, as their
    /// stage ends.</summary>
    GraphicData? PictureComing => Layout == null && Stage?.graphicData is { } coming && coming.Graphic.ShouldDrawRotated ? coming : null;

    static int RingsOf(GraphicData picture) => StageGrowthRule.Rings(Mathf.Max(picture.drawSize.x, picture.drawSize.y));

    /// <summary>How many rings of the coming picture stand now.</summary>
    int RingsDue => PictureComing is { } coming ? StageGrowthRule.Standing(work.Share, RingsOf(coming)) : 0;

    /// <summary>A stretch of a picture between two of its rings, printed where the whole picture would have it.</summary>
    void PrintRings(SectionLayer layer, GraphicData picture, int from, int to, int rings)
    {
        Graphic graphic = picture.Graphic;
        Vector2 size = graphic.drawSize;
        bool along = size.x > size.y;
        (double middle, double length) = StageGrowthRule.Stretch(from, to, rings);
        float m = (float)middle, l = (float)length, low = m - l / 2f + 0.5f;
        float turned = Rotation.AsAngle;
        Vector3 offset = Quaternion.AngleAxis(turned, Vector3.up) * (along ? new Vector3(m * size.x, 0f, 0f) : new Vector3(0f, 0f, m * size.y));
        BuildingPlanes.Print(layer, this, offset + graphic.DrawOffset(Rotation), along ? new Vector2(size.x * l, size.y) : new Vector2(size.x, size.y * l),
            graphic.MatAt(Rotation, this), turned, region: along ? new Rect(low, 0f, l, 1f) : new Rect(0f, low, 1f, l));
    }

    /// <summary>
    /// The ring that comes next (Framework 0.1054.0; slice dl-s5, DL30 of docs/development/boats-and-submarines/dock-looks.md), for a crane that hangs it over its
    /// place while the builders work. False where nobody has worked within <paramref name="withinTicks"/>, or its picture does not grow in rings.
    /// </summary>
    public bool NextRing(int withinTicks, out ComingRing ring)
    {
        ring = default;
        if (workedTick < 0 || Find.TickManager.TicksGame - workedTick > withinTicks || !work.Ready || PictureComing is not { } coming) return false;
        int rings = RingsOf(coming), standing = StageGrowthRule.Standing(work.Share, rings);
        if (rings < 2 || standing >= rings) return false;
        Vector2 size = coming.drawSize;
        bool along = size.x > size.y;
        (double middle, double length) = StageGrowthRule.Stretch(standing, standing + 1, rings);
        float m = (float)middle, l = (float)length, low = m - l / 2f + 0.5f;
        Vector3 offset = Quaternion.AngleAxis(Rotation.AsAngle, Vector3.up) * (along ? new Vector3(m * size.x, 0f, 0f) : new Vector3(0f, 0f, m * size.y));
        ring = new ComingRing(DrawPos + offset + coming.Graphic.DrawOffset(Rotation), along ? new Vector2(size.x * l, size.y) : new Vector2(size.x, size.y * l),
            coming.Graphic.MatAt(Rotation, this), along ? new Rect(low, 0f, l, 1f) : new Rect(0f, low, 1f, l), Rotation.AsAngle, Mathf.Clamp01(work.Share * rings - standing),
            standing + 100 * Done);
        return true;
    }

    /// <summary>The rings that stand show the coming stage; the rest of the picture is still the last one, or the bare frame's ground.</summary>
    void PrintGrowing(SectionLayer layer, GraphicData coming)
    {
        int rings = RingsOf(coming);
        if (picturePrinted is not { } last) StagedFrameLook.PrintGround(layer, this);
        else if (last.Graphic.ShouldDrawRotated) PrintRings(layer, last, ringsPrinted, rings, rings);
        PrintRings(layer, coming, 0, ringsPrinted, rings);
        if (Seen.Wants("framework.staged-build.ring", this, NumberOfStage))
            Seen.Note("framework.staged-build.ring", this, Stage?.label, NumberOfStage, new[]
                { new KeyValuePair<string, double>("rings", ringsPrinted), new KeyValuePair<string, double>("of", rings), new KeyValuePair<string, double>("share", work.Share) });
    }

    string NumberOfStage => (Done + 1).ToString();

    /// <summary>After a bit of work: a part of its layout that is due comes, and the seam of what has just come is welded.</summary>
    void Grown(bool welded)
    {
        if (Layout is { } layout)
        {
            if (layout.Grow() is not { } part || !welded) return;
            bool wide = part.Box.Right - part.Box.Left >= part.Box.High - part.Box.Low;
            var from = new Vector3((float)(wide ? part.Box.Left : part.X), 0f, (float)(wide ? part.Z : part.Box.Low));
            var to = new Vector3((float)(wide ? part.Box.Right : part.X), 0f, (float)(wide ? part.Z : part.Box.High));
            BuildingFx.Seam(this, DrawPos + from, DrawPos + to);
            return;
        }
        int rings = RingsDue, before = ringsStood;
        ringsStood = rings;
        if (!welded || before < 0 || rings <= before || PictureComing is not { } coming) return;
        Vector2 size = coming.drawSize;
        bool along = size.x > size.y;
        // Where the new ring meets the one before it.
        float seam = (rings - 1f) / RingsOf(coming) - 0.5f, half = (along ? size.y : size.x) * 0.42f;
        Quaternion turn = Quaternion.AngleAxis(Rotation.AsAngle, Vector3.up);
        Vector3 At(float across) => DrawPos + turn * (along ? new Vector3(seam * size.x, 0f, across) : new Vector3(across, 0f, seam * size.y));
        BuildingFx.Seam(this, At(-half), At(half));
    }

    /// <summary>The tiles of the frame look due now; none while a stage's own picture, or any part of its layout, is drawn in their place.</summary>
    int TilesDue => PictureDue != null || RingsDue > 0 || Layout is { AnyShown: true } ? 0 : Mathf.CeilToInt(WholeShare * def.size.x * def.size.z * StagedFrameLook.TilesPerCell);

    /// <summary>Asks for the map's mesh again only when another of the frame's tiles or of its picture's rings is due, or its stage's picture changed.</summary>
    void Redraw()
    {
        if (!Spawned || (TilesDue == tilesPrinted && PictureDue == picturePrinted && RingsDue == ringsPrinted)) return;
        Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
    }

    public override void Print(SectionLayer layer)
    {
        tilesPrinted = TilesDue;
        picturePrinted = PictureDue;
        ringsPrinted = RingsDue;
        // In place of the frame look, never under it (Framework 0.945.0): the look's tiles are drawn above everything built, so they hid the picture.
        if (Layout is { AnyShown: true } layout)
        {
            if (layout.FirstComing) StagedFrameLook.PrintGround(layer, this);
            layout.PostPrintOnto(layer);
        }
        else if (ringsPrinted > 0 && PictureComing is { } coming) PrintGrowing(layer, coming);
        else if (picturePrinted is { } picture) picture.Graphic.Print(layer, this, 0f);
        else StagedFrameLook.Print(layer, this, tilesPrinted, Stages.color);
    }

    public override string GetInspectString()
    {
        var text = new StringBuilder(base.GetInspectString());
        void Line(string line)
        {
            if (text.Length > 0) text.Append('\n');
            text.Append(line);
        }
        if (AllBuilt)
            Line(Stages.becomes is { } becomes
                ? "PhobosStagedBuild_InspectBecomes".Translate(StageCount.Named("ALL"), becomes.label.Named("BECOMES")).Resolve()
                : "PhobosStagedBuild_InspectAllBuilt".Translate(StageCount.Named("ALL")).Resolve());
        foreach (string line in work.InspectLines(Hands)) Line(line);
        if (StagedBuildNotices.Kit?.InspectLine(this) is { } known) Line(known);
        return text.ToString();
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (work.WayButton(this) is { } way) yield return way;
        if (!DebugSettings.ShowDevGizmos || Stage is not { } stage) yield break;
        yield return new Command_Action { defaultLabel = "DEV: Finish this stage", action = FinishStage };
        yield return new Command_Action { defaultLabel = "DEV: Do a tenth of this stage", action = () => Worked(stage, work.WorkShare(0.1f)) };
    }
}

/// <summary>The game's own frame look (its underfield, corners and tiles), printed once into the map's mesh for a staged build.</summary>
[StaticConstructorOnStartup]
public static class StagedFrameLook
{
    /// <summary>The game's frames lay four tiles to a cell as they are built (Frame.DrawAt, read 18 Dec 2026).</summary>
    public const int TilesPerCell = 4;
    /// <summary>The corners' size, as a share of the frame's shorter side (the game's 0.38).</summary>
    const float CornerShare = 0.38f;

    static readonly Material Underfield = MaterialPool.MatFrom("Things/Building/BuildingFrame/Underfield", ShaderDatabase.Transparent);
    static readonly Texture2D Corner = ContentFinder<Texture2D>.Get("Things/Building/BuildingFrame/Corner");
    static readonly Texture2D Tile = ContentFinder<Texture2D>.Get("Things/Building/BuildingFrame/Tile");
    static readonly Dictionary<Color, (Material corner, Material tile)> ByColour = new();

    static (Material corner, Material tile) MaterialsIn(Color colour)
    {
        if (!ByColour.TryGetValue(colour, out (Material, Material) mats))
            ByColour[colour] = mats = (MaterialPool.MatFrom(Corner, ShaderDatabase.MetaOverlay, colour), MaterialPool.MatFrom(Tile, ShaderDatabase.MetaOverlay, colour));
        return mats;
    }

    /// <summary>How far under the building's own height the bare ground of a frame lies, so that what grows on it is never lost in it.</summary>
    const float GroundBelow = 0.02f;

    /// <summary>Only the ground the game marks out under a frame, for a build whose first picture is still growing on it (Framework 0.1051.0).</summary>
    public static void PrintGround(SectionLayer layer, Thing thing)
    {
        IntVec2 size = thing.RotatedSize;
        Printer_Plane.PrintPlane(layer, thing.TrueCenter() + new Vector3(0f, -GroundBelow, 0f), new Vector2(size.x * 1.15f, size.z * 1.15f), Underfield);
    }

    public static void Print(SectionLayer layer, Thing thing, int tiles, Color colour)
    {
        IntVec2 size = thing.RotatedSize;
        Vector3 centre = thing.TrueCenter();
        (Material corner, Material tile) = MaterialsIn(colour);
        Printer_Plane.PrintPlane(layer, centre, new Vector2(size.x * 1.15f, size.z * 1.15f), Underfield);
        float cornerSize = Mathf.Min(size.x, size.z) * CornerShare;
        for (int i = 0; i < 4; i++)
        {
            int sx = i is 0 or 1 ? -1 : 1, sz = i is 1 or 2 ? 1 : -1;
            var at = new Vector3(sx * (size.x / 2f - cornerSize / 2f), 0.03f, sz * (size.z / 2f - cornerSize / 2f));
            Printer_Plane.PrintPlane(layer, centre + at, new Vector2(cornerSize, cornerSize), corner, new Rot4(i).AsAngle);
        }
        int across = size.x * 2;
        for (int j = 0; j < tiles; j++)
        {
            int z = j / across, x = j - z * across;
            var at = new Vector3(x * 0.5f - (size.x * 0.5f - 0.25f), 0.02f, z * 0.5f - (size.z * 0.5f - 0.25f));
            Printer_Plane.PrintPlane(layer, centre + at, new Vector2(0.5f, 0.5f), tile);
        }
    }
}

/// <summary>
/// Who makes what a frame becomes (YD6): a part of ours that knows a kind of thing the core cannot make itself (D'thorga Framework's vehicle tie-in
/// makes vehicles) adds a maker at start-up; anything no maker takes is made as the game makes any thing.
/// </summary>
public static class StagedBuildMakers
{
    static readonly List<System.Func<ThingDef, Faction?, Thing?>> makers = new();

    /// <summary>Adds a maker: it answers null for a kind it does not make.</summary>
    public static void Add(System.Func<ThingDef, Faction?, Thing?> maker) => makers.Add(maker);

    public static Thing Make(ThingDef def, Faction? owner)
    {
        foreach (System.Func<ThingDef, Faction?, Thing?> maker in makers)
            if (maker(def, owner) is { } made) return made;
        Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
        if (owner != null && thing.def.CanHaveFaction) thing.SetFaction(owner);
        return thing;
    }
}

/// <summary>
/// The finished frames still waiting to give way to what they become (Framework 0.804.5; the mid-work review of 20 Dec 2026): tried at the first
/// tick after a load or a new game, then once a game hour. A frame's own Def need not tick, so the game component does it for them.
/// <para>Cost: one check of an empty set a tick; a try per waiting frame an hour, and none wait unless a try has failed.</para>
/// </summary>
public static class StagedBuildsGivingWay
{
    static readonly HashSet<Building_PhobosStagedBuild> waiting = new();

    internal static void Add(Building_PhobosStagedBuild frame) => waiting.Add(frame);

    internal static void Remove(Building_PhobosStagedBuild frame) => waiting.Remove(frame);

    /// <summary>Tries each waiting frame once; a frame that gave way, or left the map, is no longer waiting.</summary>
    internal static void TryAll()
    {
        if (waiting.Count == 0) return;
        foreach (Building_PhobosStagedBuild frame in waiting.ToList())
        {
            waiting.Remove(frame);
            // A frame of a game since left, or of a map since gone, is only forgotten.
            if (frame.Spawned && Find.Maps.Contains(frame.Map)) frame.TryGiveWay();
        }
    }
}

/// <summary>The hourly looks of what is built in stages: <see cref="StagedBuildsGivingWay"/>, and since Framework 0.937.0 the works others notice (<see cref="StagedBuildNotices"/>), whose
/// witnesses it saves.</summary>
public sealed class GameComponent_PhobosStagedBuilds : GameComponent
{
    bool tried; // not saved: the first look after a load comes at once

    /// <summary>Other factions' people who saw a great work and have not left yet.</summary>
    public List<PhobosWorkWitness> witnesses = new();

    public GameComponent_PhobosStagedBuilds(Game game) { }

    public override void GameComponentTick()
    {
        if (tried && Find.TickManager.TicksGame % GenDate.TicksPerHour != 0) return;
        tried = true;
        StagedBuildsGivingWay.TryAll();
        StagedBuildNotices.Kit?.Hourly(witnesses);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref witnesses, "PhobosStagedBuilds_Witnesses", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        witnesses ??= new List<PhobosWorkWitness>();
        witnesses.RemoveAll(static each => each == null || each.faction == null);
    }
}
