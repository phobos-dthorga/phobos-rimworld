using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Defs;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldLines;
using RimWorld;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>A kind of wire a line across the world map can be strung with (Framework 0.455.0; docs/development/remote-power.md, RP3). Data, so another mod's metal can be one.</summary>
public class PhobosPowerWireDef : PhobosWorldLineMaterialDef
{
    public float ohmsPerKilometre = 11f;
    /// <summary>Whether power flows along it (Framework 0.756.0). False for a wire that is only an aerial (Signals and Society's ELF aerial wire was one until Radio 0.546.1): it stands,
    /// costs goodwill where it crosses a town's land and can be cut like any line, but the power sums leave it out.</summary>
    public bool carriesPower = true;

    public double OhmsPerTile => PowerLineRule.TileOhms(ohmsPerKilometre);

    public static List<PhobosPowerWireDef> All => DefDatabase<PhobosPowerWireDef>.AllDefsListForReading.OrderBy(static wire => wire.order).ToList();

    /// <summary>A wire is for power lines without saying so.</summary>
    public override void ResolveReferences()
    {
        base.ResolveReferences();
        line = DefDatabase<PhobosWorldLineDef>.GetNamed(nameof(PowerLineDefOf.PhobosFramework_PowerLine));
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (ohmsPerKilometre <= 0f) yield return "a wire's ohmsPerKilometre must be above 0";
    }
}

/// <summary>The starting figures for what power lines do (Framework 0.455.0): their work, wear and looks are the line's own, <see cref="PowerLineDefOf.PhobosFramework_PowerLine"/>. One Def; the first loaded wins.</summary>
public class PhobosPowerLineRulesDef : PhobosRulesDef
{
    /// <summary>From the wire to the ground.</summary>
    public float volts = 12700f;
    /// <summary>What a transformer can be set to, in watts; the last is the most one carries.</summary>
    public List<int> transformerWatts = new() { 500, 1000, 2000, 3500, 5000, 7500, 10000, 15000, 25000 };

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
    /// <summary>How often a hostile town taps a line near it, in days on average where the storyteller allows all of it. How near, and how often it cuts one, is with the line's own figures.</summary>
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
        if (tapEveryDays < 1f) yield return "tapEveryDays must be at least 1";
        if (silverPerKilowattDay < 0f || townTiles < 0f) yield return "silverPerKilowattDay and townTiles must not be below 0";
    }
}

[DefOf]
public static class PowerLineDefOf
{
    public static PhobosWorldLineDef PhobosFramework_PowerLine = null!;
    public static HistoryEventDef PhobosFramework_PowerLineCrossed = null!;
    public static HistoryEventDef PhobosFramework_PowerCutOff = null!;
    public static HistoryEventDef PhobosFramework_PowerSteady = null!;
    public static HistoryEventDef PhobosFramework_PowerLineFire = null!;

    static PowerLineDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PowerLineDefOf));
}
