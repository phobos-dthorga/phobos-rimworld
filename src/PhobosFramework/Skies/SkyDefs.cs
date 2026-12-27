using System;
using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using RimWorld;
using Verse;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Skies;

/// <summary>
/// A kind of air defence a faction may have (Framework 0.458.0; docs/development/faction-dispatches.md, FD24): missiles at its towns, or a radar station on its own. Data, so another mod adds a kind
/// with a Def. Reaches are in world tiles, about 30 km each, against something the size of a helicopter or a small transport.
/// </summary>
public class PhobosSkySiteDef : Def
{
    /// <summary>How far its missiles fly; 0 for a site that only looks.</summary>
    public float missileTiles;
    /// <summary>What its missiles home on (slice 12 of the 6 Dec 2026 round, ACM13): chaff lures radar, flares heat. Radar, as a site's
    /// missiles are guided by its own radar [A].</summary>
    public Phobos.Framework.Rules.SeekerKind seeker = Phobos.Framework.Rules.SeekerKind.Radar;
    /// <summary>How far its own radar sees, before the horizon.</summary>
    public float radarTiles;
    /// <summary>The frequency its radar works on, in MHz (Framework 0.943.0; JS17): what an aircraft that jams it must be able to send on. Missiles' radars work about 9,400.</summary>
    public float radarMegahertz = 9400f;
    /// <summary>How far it warns the missiles of its own side, which reach further and hit better for it; 0 for none.</summary>
    public float warnsTiles;
    /// <summary>The chance that it brings down what passes straight over it, when warned.</summary>
    public float hitChance;
    /// <summary>The chance that it fires by mistake at somebody who is no enemy of its side, as a share of <see cref="hitChance"/> (a setting allows it at all).</summary>
    public float mistakeShare = 0.05f;

    public TechLevel minTechLevel = TechLevel.Industrial;
    public TechLevel maxTechLevel = TechLevel.Archotech;

    /// <summary>The sizes of town that may have it, and how likely one of them does; what is left over of 1 is towns with nothing.</summary>
    public List<TownSize> townSizes = new();
    public float townChance;

    /// <summary>Above 0, some factions keep these on high ground away from their towns: one for so many towns.</summary>
    public int townsForOne;
    /// <summary>The share of factions that keep any, and the most one keeps.</summary>
    public float factionShare = 0.6f;
    public int mostForFaction = 3;
    /// <summary>How far from a town of theirs such a station stands, in tiles.</summary>
    public IntRange fromTown = new(3, 7);
    /// <summary>How long a faction takes to put up another once one is destroyed, in days.</summary>
    public int rebuildDays = 60;
    /// <summary>The place it is on the world map, and what stands there.</summary>
    public WorldObjectDef? worldObject;
    public SitePartDef? sitePart;

    /// <summary>Whether it stands on its own.</summary>
    public bool Station => townsForOne > 0;

    public bool Fits(Faction faction) => faction.def.techLevel >= minTechLevel && faction.def.techLevel <= maxTechLevel;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (missileTiles <= 0f && warnsTiles <= 0f) yield return "it does nothing: it has no missiles and warns nobody";
        if (missileTiles > 0f && (radarTiles <= 0f || hitChance <= 0f)) yield return "its missiles need radarTiles and hitChance";
        if (radarMegahertz <= 0f) yield return "radarMegahertz must be above 0";
        if (Station && (worldObject == null || sitePart == null)) yield return "a station needs a worldObject and a sitePart";
        if (!Station && (townSizes.Count == 0 || townChance <= 0f)) yield return "it is found nowhere: neither at towns (townSizes, townChance) nor on its own (townsForOne)";
    }
}

/// <summary>
/// A sort of danger to what flies across the world map (Framework 0.458.0, FD20): all of them are asked about every way that is looked at. A mod adds one with a Def and a class
/// (<see cref="SkyDanger"/>); it then holds for supply drops, helpers and whatever else asks.
/// </summary>
public class PhobosSkyDangerDef : Def
{
    public Type workerClass = null!;
    /// <summary>For the class to use: how near something must be, in tiles, and the chance it brings about.</summary>
    public float reachTiles = 1f;
    public float chance = 0.1f;

    SkyDanger? worker;

    public SkyDanger Worker => DefWorkers.Made(ref worker, workerClass, null, this, static (w, d) => w.def = d);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<SkyDanger>(workerClass) is { } workerProblem) yield return workerProblem;
    }
}
