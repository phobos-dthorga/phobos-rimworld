using System.Collections.Generic;
using System.Linq;
using System.Text;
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
// - It draws as the game's own frames do (their underfield, corners and tiles, by how much of the whole build stands), printed into the map's mesh
//   once and again only when another tile is due, so it costs nothing a frame. A stage with a picture of its own prints that too.

/// <summary>One stage of a build in stages on a map: the world map's <see cref="SiteStage"/>, with what a map adds.</summary>
public class PhobosMapStage : SiteStage
{
    /// <summary>This stage's share of the frame's hit points (YD10): a hit takes work back off the stage under way by this, never off a finished stage.</summary>
    public int hitPoints = 500;
    /// <summary>The stage's own picture once it stands, printed over the game's frame look; none until its art is drawn.</summary>
    public GraphicData? graphicData;
}

/// <summary>
/// The stages of a building that is built in stages on a map (YD3, YD32), on the frame's ThingDef, whose thingClass is
/// <see cref="Building_PhobosStagedBuild"/>. Every figure is authored [A].
/// </summary>
public class PhobosStagedBuildExtension : DefModExtension
{
    public List<PhobosMapStage> stages = new();
    /// <summary>One builder for each this many cells of the frame's length (YD7) ...</summary>
    public int cellsPerHand = 4;
    /// <summary>... and never more than this many at once.</summary>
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

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (string error in SiteStage.Errors(stages.Cast<SiteStage>().ToList())) yield return error;
        if (stages.Exists(static stage => stage.hitPoints <= 0)) yield return "each stage needs hitPoints above 0";
    }

    public int TotalHitPoints => stages.Sum(static stage => stage.hitPoints);
}

/// <summary>
/// A frame built in stages on a map (YD3): each stage's goods are brought, then its work is done by up to <see cref="Hands"/> builders at once (YD7),
/// and a hit takes work back off the stage under way, never a finished one (YD10). It is never destroyed by damage: what is built stays built. Its
/// ThingDef should not be repairable (the game would mend hit points without the work behind them) and should not burn (a steel hull).
/// </summary>
public class Building_PhobosStagedBuild : Building, IBuildingWork, IBuildingWorkHands
{
    /// <summary>The share of a stage a hit must take before the player is told, and the hours between such messages [A].</summary>
    const float TellShare = 0.01f;
    const int TellEveryTicks = 2500;

    int done;
    float share;
    Dictionary<ThingDef, int> brought = new();

    int toldAt = -TellEveryTicks; // not saved: only spaces out the messages of hits
    int tilesPrinted = -1; // not saved: a cache of what the map's mesh shows
    bool failedToGiveWay; // not saved: only keeps a try that fails again each hour out of the log's errors
    bool justFinished; // not saved: whether this try comes as the last stage finished, for the seen-in-play note of a later one

    public PhobosStagedBuildExtension Stages => def.GetModExtension<PhobosStagedBuildExtension>() ?? Fallback;
    static readonly PhobosStagedBuildExtension Fallback = new();

    /// <summary>How many stages stand.</summary>
    public int Done => done;
    public int StageCount => Stages.stages.Count;
    public bool AllBuilt => done >= StageCount;
    /// <summary>The stage under way, or waiting for its goods; null once every stage stands.</summary>
    public PhobosMapStage? Stage => AllBuilt ? null : Stages.stages[done];
    /// <summary>The share of the stage under way that is built.</summary>
    public float StageShare => share;

    ThingWithComps IBuildingWork.Building => this;

    public int Hands => ManyHandsRule.ByLength(Mathf.Max(def.size.x, def.size.z), Stages.cellsPerHand, Stages.mostHands);

    float StageWork(PhobosMapStage stage) => StagedBuildRule.StageWork(stage.personDays, Stages.workScale);

    // ---- Being on the map ----

    public override void SpawnSetup(Map map, bool respawningAfterLoad)
    {
        base.SpawnSetup(map, respawningAfterLoad);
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
    }

    /// <summary>What taking it down gives back, good by good.</summary>
    public Dictionary<ThingDef, int> GivenBack(float deconstructShare)
    {
        var used = new Dictionary<ThingDef, int>();
        for (int i = 0; i < done && i < StageCount; i++)
        {
            foreach (ThingDefCountClass cost in Stages.stages[i].cost)
                used[cost.thingDef] = (used.TryGetValue(cost.thingDef, out int n) ? n : 0) + cost.count;
        }
        var back = new Dictionary<ThingDef, int>();
        foreach (ThingDef what in used.Keys.Union(brought.Keys))
        {
            int count = StagedBuildRule.GivenBack(brought.TryGetValue(what, out int b) ? b : 0, used.TryGetValue(what, out int u) ? u : 0, deconstructShare);
            if (count > 0) back[what] = count;
        }
        return back;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref done, "PhobosStagedBuild_Done");
        Scribe_Values.Look(ref share, "PhobosStagedBuild_Share");
        Scribe_Collections.Look(ref brought, "PhobosStagedBuild_Brought", LookMode.Def, LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        brought ??= new Dictionary<ThingDef, int>();
        brought.RemoveAll(static pile => pile.Key == null || pile.Value <= 0);
        done = Mathf.Clamp(done, 0, StageCount);
        share = Mathf.Clamp01(share);
    }

    // ---- The work, as the Framework's building-work jobs see it ----

    public List<(ThingDef what, int count)> Missing()
    {
        var missing = new List<(ThingDef, int)>();
        if (Stage is not { } stage) return missing;
        foreach (ThingDefCountClass cost in stage.cost)
        {
            int left = cost.count - (brought.TryGetValue(cost.thingDef, out int n) ? n : 0);
            if (left > 0) missing.Add((cost.thingDef, left));
        }
        return missing;
    }

    public bool ReadyForWork => Spawned && Stage != null && Missing().Count == 0;

    public int SkillNeeded => Stage?.skill ?? 0;

    public float Progress => share;

    public void Brought(ThingDef what, int count) => brought[what] = (brought.TryGetValue(what, out int n) ? n : 0) + count;

    public bool Work(Pawn pawn, float amount)
    {
        if (Stage is not { } stage) return true;
        share = StagedBuildRule.Advance(share, amount, StageWork(stage));
        SetHitPoints();
        Redraw();
        if (!StagedBuildRule.Finished(share)) return false;
        FinishStage();
        return true;
    }

    /// <summary>The stage under way stands: its goods are built in, and the next stage waits for its own. Also the dev button's.</summary>
    public void FinishStage()
    {
        if (Stage is not { } stage) return;
        foreach (ThingDefCountClass cost in stage.cost)
        {
            int left = (brought.TryGetValue(cost.thingDef, out int n) ? n : 0) - cost.count;
            if (left > 0) brought[cost.thingDef] = left;
            else brought.Remove(cost.thingDef);
        }
        done++;
        share = 0f;
        SetHitPoints();
        Redraw();
        Messages.Message(AllBuilt
                ? "PhobosStagedBuild_AllBuilt".Translate(LabelShort.Named("BUILD"))
                : "PhobosStagedBuild_StageBuilt".Translate(LabelShort.Named("BUILD"), stage.label.Named("STAGE"), done.Named("NUMBER"), StageCount.Named("ALL")),
            this, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("framework.staged-build.stage", this, done.ToString()))
            Seen.Note("framework.staged-build.stage", this, stage.label, done.ToString(),
                new[] { new KeyValuePair<string, double>("stage", done), new KeyValuePair<string, double>("stages", StageCount) });
        FrameworkMod.Logger.Debug($"{LabelShort}: stage {done} of {StageCount} ({stage.label}) stands.");
        justFinished = true;
        if (WaitsToGiveWay) TryGiveWay();
    }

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
            spawned = GenSpawn.Spawn(made, at, map, facing);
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
        Destroy(DestroyMode.Vanish);
        if (selected) Find.Selector.Select(spawned, playSound: false);
        Messages.Message("PhobosStagedBuild_Became".Translate(was.Named("BUILD"), spawned.LabelShort.Named("BECOMES")), spawned, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("framework.staged-build.became", spawned, becomes.defName))
            Seen.Note("framework.staged-build.became", spawned, was + " became " + spawned.LabelShort, becomes.defName);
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
        float before = share;
        share = StagedBuildRule.Hit(share, dinfo.Amount, stage.hitPoints);
        SetHitPoints();
        Redraw();
        float lost = before - share;
        if (lost <= 0f) return;
        // Told once an hour at most, and only for a hit that took a noticeable share, so a fire's many small hits do not fill the messages.
        int now = Find.TickManager.TicksGame;
        if (lost >= TellShare && now - toldAt >= TellEveryTicks)
        {
            toldAt = now;
            Messages.Message("PhobosStagedBuild_Hit".Translate(LabelShort.Named("BUILD"), stage.label.Named("STAGE"), share.ToStringPercent().Named("LEFT")),
                this, MessageTypeDefOf.NegativeEvent);
        }
        if (Seen.Wants("framework.staged-build.hit", this))
            Seen.Note("framework.staged-build.hit", this, stage.label, values: new[]
                { new KeyValuePair<string, double>("damage", dinfo.Amount), new KeyValuePair<string, double>("lost", lost), new KeyValuePair<string, double>("left", share) });
    }

    /// <summary>The game's hit points follow what is built: the finished stages whole and the stage under way by its share, scaled to the Def's figure.</summary>
    void SetHitPoints()
    {
        int finished = 0;
        for (int i = 0; i < done && i < StageCount; i++) finished += Stages.stages[i].hitPoints;
        int stageHitPoints = Stage?.hitPoints ?? 0;
        int total = Mathf.Max(1, Stages.TotalHitPoints);
        int built = StagedBuildRule.HitPoints(finished, stageHitPoints, share);
        HitPoints = Mathf.Clamp(Mathf.RoundToInt(built * (float)MaxHitPoints / total), 1, MaxHitPoints);
    }

    // ---- What the player sees ----

    /// <summary>How much of the whole build stands, by its stages' work, 0 to 1: what the frame's tiles show.</summary>
    public float WholeShare
    {
        get
        {
            float all = 0f, built = 0f;
            for (int i = 0; i < StageCount; i++)
            {
                float days = Stages.stages[i].personDays;
                all += days;
                if (i < done) built += days;
                else if (i == done) built += days * share;
            }
            return all <= 0f ? 1f : Mathf.Clamp01(built / all);
        }
    }

    int TilesDue => Mathf.CeilToInt(WholeShare * def.size.x * def.size.z * StagedFrameLook.TilesPerCell);

    /// <summary>Asks for the map's mesh again only when another of the frame's tiles is due, or its stage's picture changed.</summary>
    void Redraw()
    {
        if (!Spawned || TilesDue == tilesPrinted) return;
        Map.mapDrawer.MapMeshDirty(Position, MapMeshFlagDefOf.Things);
    }

    public override void Print(SectionLayer layer)
    {
        tilesPrinted = TilesDue;
        StagedFrameLook.Print(layer, this, tilesPrinted, Stages.color);
        // The last stage that stands draws its own picture, where it has one (none yet for her: her art waits, docs/development/strategic-submarine-yard.md).
        if (done > 0 && Stages.stages[Mathf.Min(done, StageCount) - 1].graphicData is { } picture)
            picture.Graphic.Print(layer, this, 0f);
    }

    public override string GetInspectString()
    {
        var text = new StringBuilder(base.GetInspectString());
        void Line(string line)
        {
            if (text.Length > 0) text.Append('\n');
            text.Append(line);
        }
        if (Stage is not { } stage)
        {
            Line(Stages.becomes is { } becomes
                ? "PhobosStagedBuild_InspectBecomes".Translate(StageCount.Named("ALL"), becomes.label.Named("BECOMES")).Resolve()
                : "PhobosStagedBuild_InspectAllBuilt".Translate(StageCount.Named("ALL")).Resolve());
            return text.ToString();
        }
        NamedArgument label = stage.label.Named("STAGE"), number = (done + 1).Named("NUMBER"), all = StageCount.Named("ALL");
        // The one thing it waits for: its goods, else its builders.
        List<(ThingDef what, int count)> missing = Missing();
        if (missing.Count > 0)
            Line("PhobosStagedBuild_InspectWants".Translate(label, number, all, missing.Select(static m => m.count + " " + m.what.label).ToCommaList(useAnd: true).Named("MISSING")).Resolve());
        else
            Line("PhobosStagedBuild_InspectWorking".Translate(label, number, all, share.ToStringPercent().Named("DONE"),
                StageWork(stage) is var work && work > 0f ? (work * (1f - share) / StagedBuildRule.WorkPerPersonDay).ToString("0.#").Named("DAYS") : "0".Named("DAYS")).Resolve());
        Line("PhobosStagedBuild_InspectHands".Translate(Hands.Named("HANDS"), stage.skill.Named("SKILL")).Resolve());
        return text.ToString();
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (DebugSettings.ShowDevGizmos && !AllBuilt)
            yield return new Command_Action { defaultLabel = "DEV: Finish this stage", action = FinishStage };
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

/// <summary>Ticks <see cref="StagedBuildsGivingWay"/>: saves nothing.</summary>
public sealed class GameComponent_PhobosStagedBuilds : GameComponent
{
    bool tried;

    public GameComponent_PhobosStagedBuilds(Game game) { }

    public override void GameComponentTick()
    {
        if (tried && Find.TickManager.TicksGame % GenDate.TicksPerHour != 0) return;
        tried = true;
        StagedBuildsGivingWay.TryAll();
    }
}
