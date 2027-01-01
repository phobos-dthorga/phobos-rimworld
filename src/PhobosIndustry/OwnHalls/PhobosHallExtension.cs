using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Industry.People;
using Phobos.Industry.Rules;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>One of the things a hall is built by, and the room there is once it stands.</summary>
public class HallStage : SiteStage
{
    /// <summary>How many people can work there; 0 while there is no floor to stand on.</summary>
    public int places;
    /// <summary>What it can keep, goods to work with and goods that are made, in kilograms.</summary>
    public float holds;
}

/// <summary>
/// Makes a kind of world object a hall the colony builds and runs (D'thorga Industry 0.27.0; docs/development/world/world-industry.md, IN55 to IN74). <b>What it makes is not here</b>: that is the kind of
/// hall chosen as it is founded (<see cref="PhobosHallKindDef"/>, the kinds towns build too), so another author's kind is the colony's to build with no code. Every figure is authored [A].
/// </summary>
public class PhobosHallExtension : DefModExtension
{
    public List<SiteStage> stages = new();
    /// <summary>It stands inside a town (0.29.0; IN68): the town's people build it and work in it.</summary>
    public bool inTown;
    /// <summary>How many of the town's people work in it at most, by the town's size: a village, a town, a large town, a city.</summary>
    public List<int> townHands = new();
    /// <summary>It is a works copied from a pilot plant (0.31.0; docs/development/world/scale-up.md, HM445 to HM457): its stages here give only their names, pictures and skill, and what each takes is its plans'.</summary>
    public bool works;
    public OwnHallFigures figures = new();
    /// <summary>What a radio for it takes, brought by a caravan, so that it can be read from afar (IN74).</summary>
    public List<ThingDefCountClass> radioCost = new();
    /// <summary>What a neutral people asks, once, for leave to build on its land (IN67). An ally asks nothing.</summary>
    public int leaveSilver = 250;
    /// <summary>The share of what it was built from that comes back when it is taken down (IN71).</summary>
    public float givesBack = 0.5f;

    // ---- Hired hands ----
    /// <summary>How far away a town may be to send hands, in tiles, how many each sends, and the most a hall takes. What they are paid is the figures' (IN62).</summary>
    public float hireTiles = 15f;
    public int handsEachTown = 4;
    public int mostHired = 12;
    /// <summary>How many days with too little food those who live there bear before they pack up.</summary>
    public int hungryDays = 2;

    /// <summary>For how many days of work it buys goods, and keeps the pay of its hired hands back as it does (0.28.0).</summary>
    public int buyDays = 3;
    /// <summary>For how many days the hired hands' pay stays there when silver goes home, and the least that is worth sending.</summary>
    public int payDaysKept = 5, leastHome = 50;

    internal PeopleTerms Terms => new(figures.payPerDay, hireTiles, handsEachTown, mostHired, hungryDays);

    /// <summary>The most people who can ever work there.</summary>
    public int MostPlaces => stages.OfType<HallStage>().Select(static stage => stage.places).DefaultIfEmpty(0).Max();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        foreach (string error in figures.Errors()) yield return error;
        if (works)
        {
            if (stages.Count != ScaleUpRule.Stages) yield return "a works needs " + ScaleUpRule.Stages + " stages";
        }
        else foreach (string error in SiteStage.Errors(stages)) yield return error;
        if (stages.Exists(static stage => stage is not HallStage)) yield return "a hall's stages need Class=\"Phobos.Industry.OwnHalls.HallStage\"";
        else if (!works && stages.Count > 0 && stages[^1] is HallStage { places: <= 0 } or HallStage { holds: <= 0f }) yield return "a hall's last stage must have places and hold something";
        if (inTown && townHands.Count == 0 || townHands.Exists(static hands => hands < 0)) yield return "a hall in a town needs townHands, none below 0";
        if (leaveSilver < 0 || givesBack is < 0f or > 1f) yield return "leaveSilver must not be below 0, and givesBack from 0 to 1";
        if (hireTiles < 0f || handsEachTown < 0 || mostHired < 0 || hungryDays < 1 || buyDays < 1 || payDaysKept < 0) yield return "the hired hands' figures must not be below 0, and hungryDays and buyDays not below 1";
    }
}
