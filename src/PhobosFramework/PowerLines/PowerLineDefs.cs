using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Defs;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>A kind of wire a line across the world map can be strung with (Framework 0.455.0; docs/development/remote-power.md, RP3). Data, so another mod's metal can be one.</summary>
public class PhobosPowerWireDef : Def
{
    public float ohmsPerKilometre = 11f;
    /// <summary>What each stretch, from one tile to the next, takes.</summary>
    public List<ThingDefCountClass> cost = new();
    /// <summary>What every so many stretches take besides: a fuse or an isolator.</summary>
    public List<ThingDefCountClass> partCost = new();
    public int partEvery = 5;
    /// <summary>The order in menus, the lowest first.</summary>
    public int order;
    /// <summary>Whether power flows along it (Framework 0.756.0). False for a wire that is only an aerial, as Signals and Society's ELF aerial wire: it stands,
    /// costs goodwill where it crosses a town's land and can be cut like any line, but the power sums leave it out.</summary>
    public bool carriesPower = true;

    public double OhmsPerTile => PowerLineRule.TileOhms(ohmsPerKilometre);

    /// <summary>What a stretch takes, with its part or without.</summary>
    public IEnumerable<ThingDefCountClass> CostOf(bool part) => part ? cost.Concat(partCost) : cost;

    public static List<PhobosPowerWireDef> All => DefDatabase<PhobosPowerWireDef>.AllDefsListForReading.OrderBy(static wire => wire.order).ToList();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (ohmsPerKilometre <= 0f) yield return "a wire's ohmsPerKilometre must be above 0";
        if (cost.Count == 0) yield return "a wire must cost something";
        if (partCost.Count > 0 && partEvery <= 0) yield return "partEvery must be above 0";
    }
}

/// <summary>The starting figures for power lines (Framework 0.455.0). One Def; the first loaded wins.</summary>
public class PhobosPowerLineRulesDef : PhobosRulesDef
{
    /// <summary>From the wire to the ground.</summary>
    public float volts = 12700f;
    /// <summary>What a transformer can be set to, in watts; the last is the most one carries.</summary>
    public List<int> transformerWatts = new() { 500, 1000, 2000, 3500, 5000, 7500, 10000, 15000, 25000 };

    // ---- The work, in hours of one person of middling skill on flat ground ----
    public float layHours = 18f;
    public float mendHours = 5f;
    public float tendHours = 1.5f;
    public float takeDownHours = 6f;
    /// <summary>Steel a mended stretch takes, and the share of what a stretch cost that comes back when it is taken down.</summary>
    public List<ThingDefCountClass> mendCost = new();
    public float takeDownReturns = 0.6f;
    /// <summary>A stretch seen to more lately than this is passed by when a line is gone over.</summary>
    public float tendAfterDays = 5f;

    // ---- Wear ----
    public float fallChancePerDay = 0.0004f;

    // ---- A fallen wire that burns (Framework 0.457.0), with its setting on ----
    /// <summary>No fire where the day stays cooler than this, the most at this heat, and how likely that is.</summary>
    public float fireNoneBelowC = 25f;
    public float fireMostAtC = 42f;
    public float fireMostChance = 0.6f;
    /// <summary>How many more stretches may come down with their poles alight, and the chance of each.</summary>
    public int firePoles = 3;
    public float firePoleChance = 0.5f;
    /// <summary>At a home of ours: how many spots are lit at its edge, and how large.</summary>
    public int fireSpots = 4;
    public float fireSize = 0.6f;
    public int fireGoodwill = -15;

    // ---- Enemies (Framework 0.457.0), with their settings on ----
    public float enemyTiles = 5f;
    /// <summary>How often a hostile town cuts a line or pulls down a power place near it, and how often it taps a line, in days on average where the storyteller allows all of it.</summary>
    public float cutEveryDays = 30f;
    public float tapEveryDays = 45f;
    /// <summary>How often they choose the power place where both are in reach.</summary>
    public float wreckRatherThanCut = 0.2f;
    public IntRange tapWatts = new(500, 2000);

    // ---- Land near towns ----
    public float townTiles = 3f;
    public int leaveSilverPerTile = 15;
    public int leaveLeastSilver = 50;
    public int crossedGoodwill = -8;

    // ---- Towns that buy power ----
    public TechLevel leastTech = TechLevel.Industrial;
    public float wattsPerPerson = 12f;
    public int leastWatts = 1000;
    public int mostWatts = 20000;
    public float silverPerKilowattDay = 8f;
    public float allyPays = 1.25f;
    public float noticeDays = 5f;
    /// <summary>How long they sit in the dark before they are angry: when nobody seems to be doing anything, and when a fallen stretch is the reason.</summary>
    public float darkHours = 12f;
    public float darkHoursFallen = 72f;
    public float darkDaysToEnd = 8f;
    public int angerFirst = 6;
    public float angerDaysForOneMore = 10f;
    public int angerMost = 20;
    public float lapseDays = 60f;
    /// <summary>How often they send the silver and are thanked for, and the least they trouble to send.</summary>
    public float sendDays = 15f;
    public int sendLeastSilver = 100;
    public int thanksGoodwill = 2;

    public static PhobosPowerLineRulesDef Current => Current<PhobosPowerLineRulesDef>();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (volts <= 0f) yield return "volts must be above 0";
        if (transformerWatts.Count == 0 || transformerWatts.Any(static watts => watts <= 0)) yield return "transformerWatts needs figures above 0";
        if (cutEveryDays < 1f || tapEveryDays < 1f) yield return "cutEveryDays and tapEveryDays must be at least 1";
        if (silverPerKilowattDay < 0f || townTiles < 0f) yield return "silverPerKilowattDay and townTiles must not be below 0";
    }
}

[DefOf]
public static class PowerLineDefOf
{
    public static HistoryEventDef PhobosFramework_PowerLineCrossed = null!;
    public static HistoryEventDef PhobosFramework_PowerCutOff = null!;
    public static HistoryEventDef PhobosFramework_PowerSteady = null!;
    public static HistoryEventDef PhobosFramework_PowerLineFire = null!;

    static PowerLineDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PowerLineDefOf));
}
