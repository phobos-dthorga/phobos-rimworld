using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using Phobos.Industry.People;
using Phobos.Industry.Rules;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>One of the things a pit is built by, and what digging it allows once it stands.</summary>
public class PitStage : SiteStage
{
    /// <summary>The share of what people could dig that they can once this stands; 0 while there is no face to dig at.</summary>
    public float digs;
    /// <summary>What can lie there waiting to be fetched, in kilograms.</summary>
    public float holds;
}

/// <summary>
/// Makes a kind of world object a pit the colony founds, builds in stages and digs (D'thorga Industry 0.12.0; docs/development/world/open-cut.md, HM370 to HM375). <b>What is dug is the Def's word</b>
/// (<see cref="good"/>), and so is the ground it lies in, so a quarry for limestone or an iron cut is another Def with this on it and no new code (HM375). Every figure is authored unless it says
/// otherwise.
/// </summary>
public class PhobosPitExtension : DefModExtension
{
    /// <summary>What is dug. One of it weighs what its own Def says.</summary>
    public ThingDef good = null!;
    public PitFigures figures = new();
    /// <summary>The rocks (their defNames, the game's or any mod's) that such ground is made of; any one of them will do.</summary>
    [NoTranslate] public List<string> rocks = new();
    public List<SiteStage> stages = new();
    /// <summary>What its first stage takes besides, where a river runs through the tile: a bank to keep it out (HM399).</summary>
    public List<ThingDefCountClass> riverCost = new();
    /// <summary>What a radio for it takes, brought by a caravan, so that it can be read from afar (HM373).</summary>
    public List<ThingDefCountClass> radioCost = new();
    /// <summary>How a day's digging divides, for the machines that help: mostly digging, the rest carrying it off.</summary>
    public LineWorkShares crew = new() { carry = 0.2f, dig = 0.8f };

    // ---- Hired hands ----
    /// <summary>What a hired hand is paid a day, in silver, food included.</summary>
    public float payPerDay = 15f;
    /// <summary>How far away a town may be to send hands, in tiles, how many each sends, and the most a pit has work for.</summary>
    public float hireTiles = 15f;
    public int handsEachTown = 4;
    public int mostHired = 12;
    internal PeopleTerms Terms => new(payPerDay, hireTiles, handsEachTown, mostHired, hungryDays);

    // ---- What may stand beside it (0.13.0) ----
    /// <summary>A works that presses what is dug, a power station that burns it, and a gas works that takes what the press makes (0.17.0). Any of them, or none.</summary>
    public PitPress? press;
    public PitPower? power;
    public PitGas? gas;
    /// <summary>A dredger on its floor, which digs in place of people's hands (0.18.0).</summary>
    public PitDredger? dredger;

    /// <summary>All of them, in the order they are offered.</summary>
    public IEnumerable<PitWork> Works => new PitWork?[] { press, power, gas, dredger }.OfType<PitWork>();

    /// <summary>Every good that could ever lie at such a pit to be carried off, the best first.</summary>
    public IEnumerable<ThingDef> Goods => new[] { gas?.makes, press?.makes, good }.OfType<ThingDef>();

    /// <summary>Its mark on the world map once something stands beside it, as a texture's path (0.14.0). Without one, the last stage's mark stays.</summary>
    public string worksPicture = "";
    /// <summary>The same with a gas works among them (0.17.0); without one, the mark above.</summary>
    public string gasPicture = "";
    /// <summary>The same with a dredger in it (0.18.0), whatever else stands there.</summary>
    public string dredgerPicture = "";

    /// <summary>What bare faces and a fire in them go by, for a good that burns (0.14.0). None for stone or ore.</summary>
    public PitFireFigures? fire;

    /// <summary>The larder's last days, before those who live there pack up: how many days with too little food they bear.</summary>
    public int hungryDays = 2;

    /// <summary>Whether a river runs through a tile.</summary>
    public static bool River(PlanetTile tile) => tile.Valid && Find.WorldGrid[tile] is SurfaceTile { Rivers.Count: > 0 };

    /// <summary>The stages, the first dearer beside a river. A list of its own, so the Def's is never changed.</summary>
    public List<SiteStage> Stages(bool river)
    {
        if (!river || riverCost.Count == 0 || stages.Count == 0 || stages[0] is not PitStage first) return stages;
        var cost = first.cost.Concat(riverCost).GroupBy(static one => one.thingDef).Select(static same => new ThingDefCountClass(same.Key, same.Sum(static one => one.count))).ToList();
        var banked = new PitStage { label = first.label, cost = cost, personDays = first.personDays, skill = first.skill, picture = first.picture, digs = first.digs, holds = first.holds };
        return stages.Skip(1).Prepend(banked).ToList();
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (good == null) yield return "a pit needs a good to dig";
        else if (good.BaseMass <= 0f) yield return "what a pit digs needs a mass";
        foreach (string error in figures.Errors()) yield return error;
        foreach (string error in SiteStage.Errors(stages)) yield return error;
        if (stages.Exists(static stage => stage is not PitStage)) yield return "a pit's stages need Class=\"Phobos.Industry.Pits.PitStage\"";
        else if (stages.Count > 0 && stages[^1] is PitStage { digs: <= 0f } or PitStage { holds: <= 0f }) yield return "a pit's last stage must dig and hold something";
        foreach (string error in Works.SelectMany(static work => work.Errors())) yield return error;
        if (gas != null && press == null) yield return "a pit's gas works needs a press, whose goods it takes";
        foreach (string error in fire?.Errors() ?? Enumerable.Empty<string>()) yield return error;
        if (!crew.Valid) yield return "crew needs shares of at least 0 that come to more than 0";
        if (payPerDay < 0f || hireTiles < 0f || handsEachTown < 0 || mostHired < 0 || hungryDays < 1) yield return "the hired hands' figures must not be below 0, and hungryDays not below 1";
    }
}
