using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>The pictures of a kind of line's buttons. One that is not given, or is missing, is the power lines'.</summary>
public class WorldLinePictures
{
    const string Ours = "Phobos/Framework/UI/PowerLines/";

    [NoTranslate] public string window = Ours + "PowerLines";
    [NoTranslate] public string plan = Ours + "PlanPowerLine";
    [NoTranslate] public string lay = Ours + "LayPowerLine";
    [NoTranslate] public string mend = Ours + "MendPowerLine";
    [NoTranslate] public string tend = Ours + "TendPowerLine";
    [NoTranslate] public string takeDown = Ours + "TakeDownPowerLine";
    [NoTranslate] public string stop = Ours + "StopPowerLine";

    static readonly WorldLinePictures usual = new();

    [Unsaved] Texture2D? windowIcon, planIcon, stopIcon;
    [Unsaved] Texture2D?[]? workIcons;

    static Texture2D Get(string path, string otherwise) =>
        ContentFinder<Texture2D>.Get(path, reportFailure: false) ?? ContentFinder<Texture2D>.Get(otherwise, reportFailure: false) ?? BaseContent.WhiteTex;

    public Texture2D Window => windowIcon ??= Get(window, usual.window);
    public Texture2D Plan => planIcon ??= Get(plan, usual.plan);
    public Texture2D Stop => stopIcon ??= Get(stop, usual.stop);

    string PathOf(LineWorkKind kind) => kind switch { LineWorkKind.Lay => lay, LineWorkKind.Mend => mend, LineWorkKind.Tend => tend, _ => takeDown };

    public Texture2D Of(LineWorkKind kind) => (workIcons ??= new Texture2D?[4])[(int)kind] ??= Get(PathOf(kind), usual.PathOf(kind));
}

/// <summary>How a kind of line looks on the world map: a strip from tile to tile, in a colour for each state it can be in. What is not given is as power lines look.</summary>
public class WorldLineLook
{
    /// <summary>The strip's picture, laid once along each stretch: what stands, and what is only planned.</summary>
    [NoTranslate] public string texture = "Phobos/Framework/World/PowerLine";
    [NoTranslate] public string plannedTexture = "Phobos/Framework/World/PowerLinePlanned";
    /// <summary>How wide the strip is beside its length.</summary>
    public float width = 0.25f;
    public Color standing = new(0.93f, 0.90f, 0.78f, 0.95f);
    public Color fallen = new(1f, 0.36f, 0.30f, 1f);
    public Color leaving = new(0.98f, 0.66f, 0.25f, 0.95f);
    public Color planned = new(0.55f, 0.82f, 1f, 0.9f);

    static readonly WorldLineLook usual = new();

    [Unsaved] Material? standingStrip, fallenStrip, leavingStrip, plannedStrip, choosingLine;

    static Material Make(string path, string otherwise, Color colour) =>
        MaterialPool.MatFrom(ContentFinder<Texture2D>.Get(path, reportFailure: false) != null ? path : otherwise, ShaderDatabase.WorldOverlayTransparent, colour, WorldMaterials.WorldObjectRenderQueue - 10);

    /// <summary>What a stretch is drawn with, by the state it is in.</summary>
    public Material For(WorldStretch stretch) =>
        !stretch.built ? plannedStrip ??= Make(plannedTexture, usual.plannedTexture, planned)
        : stretch.down ? fallenStrip ??= Make(texture, usual.texture, fallen)
        : stretch.takeDown ? leavingStrip ??= Make(texture, usual.texture, leaving)
        : standingStrip ??= Make(texture, usual.texture, standing);

    /// <summary>The route under the mouse while a line is being planned.</summary>
    public Material Choosing => choosingLine ??= MaterialPool.MatFrom(GenDraw.LineTexPath, ShaderDatabase.WorldOverlayTransparent, planned, WorldMaterials.DynamicObjectRenderQueue);
}

/// <summary>Where a kind of line may go. Never over mountains nobody can cross, or in space; into water only where <see cref="water"/> says so.</summary>
public class WorldLineGround
{
    /// <summary>The steepest ground it is laid over.</summary>
    public Hilliness steepest = Hilliness.Mountainous;
    /// <summary>Only through these kinds of country, where any are named.</summary>
    public List<BiomeDef> onlyIn = new();
    /// <summary>Never through these.</summary>
    public List<BiomeDef> neverIn = new();
    /// <summary>Whether it goes through water (Framework 0.895.0): never, as well as over land, or only there, with its ends ashore.</summary>
    public LineWater water = LineWater.Never;

    /// <summary>Whether it may pass through such a tile.</summary>
    public bool Allows(Tile ground) => LineWaterRule.Passes(water, ground.WaterCovered) && Suits(ground);

    /// <summary>Whether the country is of a kind it is laid in, water or not.</summary>
    internal bool Suits(Tile ground) => ground.hilliness != Hilliness.Impassable && ground.hilliness <= steepest
        && (onlyIn.Count == 0 || onlyIn.Contains(ground.PrimaryBiome)) && !neverIn.Contains(ground.PrimaryBiome);
}

/// <summary>
/// A kind of line laid across the world map from tile to tile, written in XML (Framework 0.853.0; docs/development/world-lines.md, WL11; docs/modding/world-lines.md): the work, the wear, where it may go, its
/// texts and its pictures. What it is laid with is a <see cref="PhobosWorldLineMaterialDef"/>, one or more. Code is only for what it does, in <see cref="workerClass"/>. Power lines are one.
/// </summary>
public class PhobosWorldLineDef : Def
{
    /// <summary>What the keys of its own texts begin with. A text it does not have is the kit's, which names the line by its label.</summary>
    [NoTranslate] public string texts = "";
    /// <summary>What it does: a <see cref="WorldLineWorker"/> of yours. Without one it is only laid.</summary>
    public Type workerClass = typeof(WorldLineWorker);
    /// <summary>What a stretch of it is, where yours keep something more: a <see cref="WorldStretch"/> of yours.</summary>
    public Type stretchClass = typeof(WorldStretch);
    /// <summary>Kept and shown by a world component of the mod's own, as power lines are: the kit makes no buttons, no window and no store for it.</summary>
    public bool keptElsewhere;
    public List<ResearchProjectDef> researchPrerequisites = new();

    // ---- The work at a stretch, in hours of one person of middling skill by hand on flat ground ----
    public float layHours = 18f;
    public float mendHours = 5f;
    public float tendHours = 1.5f;
    public float takeDownHours = 6f;
    /// <summary>What a mended stretch takes, and the share of what a stretch cost that comes back when it is taken down.</summary>
    public List<ThingDefCountClass> mendCost = new();
    public float takeDownReturns = 0.6f;
    /// <summary>A stretch seen to more lately than this is passed by when the line is gone over.</summary>
    public float tendAfterDays = 5f;
    /// <summary>How the work divides into carrying, digging and raising; what is not given is as <see cref="PhobosWorldLineRulesDef"/> says for every line.</summary>
    public LineWorkShares? layShares, mendShares, tendShares, takeDownShares;

    // ---- What befalls it ----
    /// <summary>For a new stretch where a metre of rain falls in a year; 0 for a line that never falls by itself.</summary>
    public float fallChancePerDay;
    /// <summary>How often a hostile town within so many tiles cuts it, in days on average where the storyteller allows all of it; 0 for never.</summary>
    public float cutEveryDays;
    public float enemyTiles = 5f;

    public WorldLineGround ground = new();
    public WorldLinePictures pictures = new();
    public WorldLineLook look = new();

    /// <summary>What it can be laid with, in the order of menus.</summary>
    public List<PhobosWorldLineMaterialDef> Materials => materials ??= DefDatabase<PhobosWorldLineMaterialDef>.AllDefsListForReading.Where(one => one.line == this).OrderBy(static one => one.order).ToList();

    [Unsaved] List<PhobosWorldLineMaterialDef>? materials;
    [Unsaved] WorldLineTexts? words;

    /// <summary>Its texts: its own, and the kit's for the rest.</summary>
    public WorldLineTexts Texts => words ??= new WorldLineTexts(texts, () => label);

    /// <summary>How the work at a stretch divides. At sea it is <see cref="PhobosWorldLineRulesDef.sea"/>, whatever is laid.</summary>
    public LineWorkShares SharesOf(LineWorkKind kind, bool atSea = false) => atSea ? PhobosWorldLineRulesDef.Current.sea
        : kind switch { LineWorkKind.Lay => layShares, LineWorkKind.Mend => mendShares, LineWorkKind.Tend => tendShares, _ => takeDownShares } ?? PhobosWorldLineRulesDef.Current.SharesOf(kind);

    /// <summary>Whether the stretch between two tiles is laid and mended from the water, by boats (Framework 0.895.0).</summary>
    public bool AtSea(PlanetTile a, PlanetTile b) => ground.water != LineWater.Never && LineWaterRule.AtSea(WorldLineRoutes.Water(a), WorldLineRoutes.Water(b));

    /// <summary>The hours by hand between two tiles, by the steeper of them.</summary>
    public float HoursOf(LineWorkKind kind, PlanetTile a, PlanetTile b)
    {
        float hours = kind switch { LineWorkKind.Lay => layHours, LineWorkKind.Mend => mendHours, LineWorkKind.Tend => tendHours, _ => takeDownHours };
        return hours * (float)WorldLineRule.WorkFactor(Math.Max(WorldLineRoutes.Steepness(a), WorldLineRoutes.Steepness(b)));
    }

    /// <summary>The first research it still wants, or null.</summary>
    public ResearchProjectDef? Wants => researchPrerequisites.FirstOrDefault(static project => !project.IsFinished);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (label.NullOrEmpty()) yield return "a kind of line needs a label: its texts name it by that";
        if (DefWorkers.Problem<WorldLineWorker>(workerClass) is { } worker) yield return worker;
        if (DefWorkers.Problem<WorldStretch>(stretchClass, nameof(stretchClass)) is { } stretch) yield return stretch;
        if (Materials.Count == 0) yield return "nothing to lay it with: a PhobosWorldLineMaterialDef must name it as its line";
        if (layHours <= 0f || mendHours <= 0f || tendHours <= 0f || takeDownHours <= 0f) yield return "layHours, mendHours, tendHours and takeDownHours must be above 0";
        if (takeDownReturns is < 0f or > 1f) yield return "takeDownReturns must be from 0 to 1";
        if (fallChancePerDay is < 0f or > 1f) yield return "fallChancePerDay must be from 0 to 1";
        if (cutEveryDays is not 0f and < 1f) yield return "cutEveryDays must be 0 for never, or at least 1";
        if ((fallChancePerDay > 0f || cutEveryDays > 0f) && mendCost.Count == 0) yield return "a line that can come down needs a mendCost";
        if (look.width <= 0f) yield return "look.width must be above 0";
        foreach (LineWorkShares? shares in new[] { layShares, mendShares, tendShares, takeDownShares })
            if (shares is { Valid: false }) yield return LineWorkShares.Error;
    }
}

/// <summary>What a kind of line is laid with, and what each stretch of it takes (Framework 0.853.0). A line may have several, chosen as it is planned: another mod's can be one.</summary>
public class PhobosWorldLineMaterialDef : Def
{
    /// <summary>The kind of line it is for.</summary>
    public PhobosWorldLineDef line = null!;
    /// <summary>What each stretch, from one tile to the next, takes.</summary>
    public List<ThingDefCountClass> cost = new();
    /// <summary>What every so many stretches take besides.</summary>
    public List<ThingDefCountClass> partCost = new();
    public int partEvery = 5;
    /// <summary>The order in menus, the lowest first.</summary>
    public int order;

    /// <summary>What a stretch takes, with its part or without.</summary>
    public IEnumerable<ThingDefCountClass> CostOf(bool part) => part ? cost.Concat(partCost) : cost;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (line == null) yield return "what a line is laid with must name its line";
        if (cost.Count == 0) yield return "it must cost something";
        if (partCost.Count > 0 && partEvery <= 0) yield return "partEvery must be above 0";
    }
}
