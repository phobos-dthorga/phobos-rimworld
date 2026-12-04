using System.Collections.Generic;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>Why something of another faction's is in the air.</summary>
public enum SkyReason
{
    /// <summary>From a town to another that is no enemy of theirs, with goods.</summary>
    Trade,
    /// <summary>Out towards an enemy's nearest town, and home again.</summary>
    Patrol,
    /// <summary>A doctor on the way to somebody.</summary>
    Doctor,
    /// <summary>Round in a loop, looking at the land.</summary>
    Survey,
    /// <summary>Somebody who has lost the way, and passes near the colony.</summary>
    Lost,
    /// <summary>At an enemy's town, with bombs. Only in an exchange between two at war.</summary>
    Strike,
    /// <summary>At an enemy's town, with nobody aboard. Only in an exchange.</summary>
    Missile,
    /// <summary>Up at one of those. Only in an exchange.</summary>
    Interceptor,
}

/// <summary>
/// One sort of flight over the region (Radio 0.213.0; docs/development/living-region.md, LR6 and LR11). It is never a thing on the world: only a radar or a radio notices it. A modder adds sorts of their
/// own here, with no code.
/// </summary>
public class PhobosSkyTrafficDef : Def
{
    public SkyReason reason = SkyReason.Trade;
    /// <summary>How often this sort is picked beside the others that fly by themselves; 0 for one that only flies in an exchange.</summary>
    public float commonality = 1f;
    /// <summary>It may come again and again on the same way, at about the same hour.</summary>
    public bool regular;
    /// <summary>How many days apart a regular one comes.</summary>
    public IntRange everyDays = new(1, 3);
    /// <summary>The factions that fly it, by their level.</summary>
    public TechLevel minTechLevel = TechLevel.Industrial, maxTechLevel = TechLevel.Archotech;
    /// <summary>How high it flies, or how high its arc goes, in metres above the ground.</summary>
    public float metres = 3000f;
    /// <summary>How large a radar sees it.</summary>
    public float squareMetres = 10f;
    /// <summary>How long it takes over one tile.</summary>
    public float ticksPerTile = 120f;
    /// <summary>The longest way it flies, in tiles.</summary>
    public float longestTiles = 30f;
    /// <summary>It answers every radar that asks who it is, as civil aircraft do, so it is known at first sight.</summary>
    public bool transponder;
    public SkyPath path = SkyPath.Level;
    /// <summary>The pilot's radio; null for something with nobody aboard, or that keeps silent.</summary>
    public ThingDef? radio;

    /// <summary>What a radar calls it before it is identified.</summary>
    [MustTranslate] public string unknown = "";
    /// <summary>The aircraft it may be where the game has them, by defName: each is named, and seen, as it is. Those of mods that are not there are passed over.</summary>
    public List<string> vehicles = new();
    /// <summary>What it may be, where no mod has an aircraft to name.</summary>
    [MustTranslate] public List<string> craft = new();
    /// <summary>What is overheard of it: {LISTENER}, {FACTION}, {FROM}, {TO} and {CRAFT}.</summary>
    [MustTranslate] public List<string> heard = new();

    /// <summary>Whether somebody sits in it.</summary>
    public bool Flown => reason is not (SkyReason.Missile or SkyReason.Interceptor);

    public bool Fits(Faction faction) => faction.def.techLevel >= minTechLevel && faction.def.techLevel <= maxTechLevel;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (unknown.NullOrEmpty()) yield return "it has no name for a radar that has not identified it";
        if (craft.Count == 0) yield return "it has no craft to be";
        if (radio != null && heard.Count == 0) yield return "it has a radio and nothing is said on it";
        if (ticksPerTile <= 0f || squareMetres <= 0f || metres <= 0f || longestTiles <= 0f) yield return "its speed, size, height and longest way must be above 0";
        if (commonality > 0f && reason is SkyReason.Strike or SkyReason.Missile or SkyReason.Interceptor) yield return "what belongs to an exchange between enemies never flies by itself: its commonality must be 0";
        if (regular && reason is SkyReason.Lost or SkyReason.Strike or SkyReason.Missile or SkyReason.Interceptor) yield return "nobody is lost, or at war, by timetable";
    }
}

[DefOf]
public static class SkyTrafficDefOf
{
    public static PhobosTownEventDef PhobosRadio_PastPlayStruck = null!;
    public static PhobosTownEventDef PhobosRadio_PastPlayStruckNear = null!;
    public static HistoryEventDef PhobosRadio_TalkedPilotHome = null!;
    public static HistoryEventDef PhobosRadio_SentMedicine = null!;
    public static LetterDef PhobosRadio_LostPilot = null!;

    static SkyTrafficDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SkyTrafficDefOf));
}
