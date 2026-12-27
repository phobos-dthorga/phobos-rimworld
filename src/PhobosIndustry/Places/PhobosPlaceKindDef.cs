using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Defs;
using Phobos.Framework.Initiatives;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using UnityEngine;
using Verse;

// The mod's root namespace, not Places: other mods' XML names these types.
namespace Phobos.Industry;

/// <summary>The places' figures as a Def (D'thorga Industry 0.3.0; world industry IN24, IN29, IN42), so a pack of Defs can tune them. One Def; the first loaded wins.</summary>
public class PhobosIndustryPlaceRulesDef : PhobosRulesDef
{
    public IndustryPlaceFigures figures = new();
    /// <summary>The Mining somebody needs to read the ground, on foot or from the air, and the days a caravan must stay on a tile to survey it (0.8.0).</summary>
    public int surveyMining = 6;
    public float surveyDays = 1f;
    /// <summary>How well a tile must give something, 0 to 1, for it to be plain to anybody who looks, and the words then said, by the yield's name.</summary>
    public float plainAt = 0.7f;
    public List<PlaceGroundWord> plain = new();

    /// <summary>The Def in play.</summary>
    public static PhobosIndustryPlaceRulesDef Rules => Current<PhobosIndustryPlaceRulesDef>();
}

/// <summary>What anybody can see of a tile that gives plenty of one thing: "metal country" (0.8.0).</summary>
public sealed class PlaceGroundWord
{
    public string yield = "";
    [MustTranslate] public string words = "";
}

/// <summary>One thing the ground gives that a kind of place wants, by its name on the ground sheet, and how much it counts, above 0 to 1.</summary>
public sealed class PlaceYield
{
    public string yield = "";
    public float counts = 1f;
}

/// <summary>A family of goods a kind of place may work for, the ground it wants for it, and the share of its smoke that is metals while it does.</summary>
public sealed class PlaceWork
{
    public PhobosGoodsFamilyDef? family;
    public List<PlaceYield> yields = new();
    public float metalsShare;
    /// <summary>
    /// What a caravan gets of it here, each with its part of the worth (0.10.0): what a place at work sells, or what stripping one its people left gives.
    /// None named: a place sells what it digs, or the common goods of the family.
    /// </summary>
    public List<PlaceGood> sells = new();
}

/// <summary>One good a place has for a caravan, and its part of the worth of them all.</summary>
public sealed class PlaceGood
{
    public ThingDef? thing;
    public float share = 1f;
}

/// <summary>
/// A kind of place a town may open on its own land (D'thorga Industry 0.3.0; world industry IN24, IN29, IN32; piece 2 of
/// docs/development/world-industry-slice-4.md): what it works for, the ground it wants, how long that ground lasts, its smoke, the stages it opens in and
/// what it leaves behind. Another mod adds a kind in XML alone. The place itself is <c>WorldObject_PhobosIndustryPlace</c>, kept by
/// <c>GameComponent_PhobosIndustryPlaces</c> (0.4.0), and a town opens one by the choice that names the kind (<see cref="PhobosPlaceChoice"/>, 0.5.0).
/// </summary>
public class PhobosPlaceKindDef : Def
{
    /// <summary>What it may work for. The ground, and who is short of what, decide which (<see cref="IndustryPlaceRule.Site"/>).</summary>
    public List<PlaceWork> works = new();
    /// <summary>The most of its town's output it moves into its family, on the best ground, new and at full work.</summary>
    public float movesMost = 0.08f;
    /// <summary>How many years its ground lasts, on the barest and on the richest; 0 for a kind that never runs out.</summary>
    public FloatRange years = FloatRange.Zero;
    /// <summary>The part of a tile's pollution it puts out in a quadrum of full work.</summary>
    public float smoke;
    /// <summary>
    /// Whose towns lean to it (0.10.0; world industry IN44): those of a faction at least half of whose people carry one of these genes, and how many times
    /// over such a town counts it. They also take over places others left. Found by the genes, so another mod's faction of the same people leans too.
    /// </summary>
    public List<GeneDef> leanGenes = new();
    public float leanTimes = 1f;
    /// <summary>The stages it opens in, in order. A stage's key is saved: never rename one.</summary>
    public List<PhobosInitiativeStage> stages = new();
    /// <summary>The kind it becomes when it is worked out or left; null to leave nothing.</summary>
    public PhobosPlaceKindDef? leaves;
    /// <summary>What is left of a place nobody works: no town opens one.</summary>
    public bool abandoned;
    /// <summary>Its pictures on the world map, near and far; null until they are drawn and picked.</summary>
    [NoTranslate] public string? texture;
    [NoTranslate] public string? expandingTexture;

    // Its pictures as the game holds them, looked for once, on the main thread. Not saved: content is found again each session.
    [Unsaved] Texture2D? near, far;
    [Unsaved] bool looked;

    void Look()
    {
        if (looked) return;
        looked = true;
        near = texture.NullOrEmpty() ? null : ContentFinder<Texture2D>.Get(texture, reportFailure: false);
        far = expandingTexture.NullOrEmpty() ? null : ContentFinder<Texture2D>.Get(expandingTexture, reportFailure: false);
    }

    /// <summary>Its picture on the world map up close; null while it has none, and then its mark draws nothing: no picture ever stands in for it.</summary>
    public Texture2D? Picture
    {
        get
        {
            Look();
            return near ?? far;
        }
    }

    /// <summary>Its picture from far off; its near one where it has only that; null while it has none.</summary>
    public Texture2D? ExpandingPicture
    {
        get
        {
            Look();
            return far ?? near;
        }
    }

    /// <summary>The kind of a defName a save holds, or null where its mod is gone.</summary>
    public static PhobosPlaceKindDef? Of(string defName) => defName.NullOrEmpty() ? null : DefDatabase<PhobosPlaceKindDef>.GetNamedSilentFail(defName);

    /// <summary>The figures every place goes by.</summary>
    public static IndustryPlaceFigures F => PhobosRulesDef.Current<PhobosIndustryPlaceRulesDef>().figures;

    readonly Dictionary<FactionDef, bool> leans = new();

    /// <summary>How many times over a faction's towns count this kind; 1 for one that does not lean to it. Worked out once a faction.</summary>
    public double LeanOf(FactionDef? faction)
    {
        if (faction == null || leanGenes.Count == 0) return 1.0;
        if (!leans.TryGetValue(faction, out bool lean))
        {
            double share = 0.0;
            if (faction.xenotypeSet is { } people)
                for (int i = 0; i < people.Count; i++)
                    if (people[i].xenotype?.genes is { } genes && genes.Any(leanGenes.Contains)) share += people[i].chance;
            leans[faction] = lean = share >= 0.5;
        }
        return lean ? leanTimes : 1.0;
    }

    static List<PhobosPlaceKindDef>? opened;

    /// <summary>Every kind a town may open, in defName order.</summary>
    public static IReadOnlyList<PhobosPlaceKindDef> Opened => opened ??= DefDatabase<PhobosPlaceKindDef>.AllDefsListForReading
        .Where(static kind => !kind.abandoned).OrderBy(static kind => kind.defName, StringComparer.Ordinal).ToList();

    [Unsaved] PlaceKindFigures? figures;

    /// <summary>The kind as the game-free rules know it, worked out on first use.</summary>
    public PlaceKindFigures Figures => figures ??= new PlaceKindFigures
    {
        Key = defName, MovesMost = movesMost, LeastYears = years.min, MostYears = years.max, Smoke = smoke,
        Wants = works.Where(static work => work.family != null).Select(static work => new PlaceWant(work.family!.defName,
            work.yields.GroupBy(static one => one.yield).ToDictionary(static one => one.Key, static one => (double)one.Max(static y => y.counts)), work.metalsShare)).ToList(),
    };

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (works.Count == 0) yield return "works for no family of goods";
        foreach (PlaceWork work in works)
        {
            if (work.family == null) yield return "one of its works has no family of goods";
            if (!abandoned && work.yields.Count == 0) yield return "wants no ground for " + work.family + ": no town could ever open one for it";
            foreach (PlaceYield one in work.yields)
                if (one.yield.NullOrEmpty() || one.counts is <= 0f or > 1f) yield return "a yield it wants has no name, or counts " + one.counts + ": give a share above 0, to 1";
            if (work.sells.Any(static good => good.thing == null || good.share <= 0f)) yield return "a good it sells has no thing, or no share above 0";
            if (work.metalsShare is < 0f or > 1f) yield return "metalsShare " + work.metalsShare + " is not a share from 0 to 1";
        }
        if (works.Where(static work => work.family != null).GroupBy(static work => work.family).Any(static group => group.Count() > 1)) yield return "names one family of goods twice";
        if (movesMost is < 0f or > 1f) yield return "movesMost " + movesMost + " is not a share from 0 to 1";
        if (years.min < 0f || years.max < years.min) yield return "years " + years + " is not a range from 0 up, least first";
        if (leanTimes < 1f) yield return "leanTimes " + leanTimes + " is below 1: a town that leans to it would count it for less";
        if (smoke is < 0f or > 1f) yield return "smoke " + smoke + " is not a part of a tile's pollution, 0 to 1";
        if (abandoned)
        {
            if (stages.Count > 0 || leaves != null) yield return "is an abandoned place, so it has no stages and leaves nothing";
            if (years.min <= 0f) yield return "is an abandoned place, so it needs the years it stands before it is gone";
            yield break;
        }
        if (stages.Count == 0) yield return "has no stages: it could never open";
        if (stages.Any(static stage => stage.key.NullOrEmpty() || stage.days < 0f)) yield return "a stage has no key, or fewer than no days";
        if (stages.GroupBy(static stage => stage.key).Any(static group => group.Count() > 1)) yield return "gives one stage key twice";
        if (leaves is { abandoned: false }) yield return "leaves " + leaves.defName + ", which is not an abandoned place";
    }
}

/// <summary>
/// Which kind of place a town's choice opens (D'thorga Industry 0.5.0), on a <see cref="PhobosInitiativeDef"/> whose worker is
/// <see cref="Places.OpenPlaceWorker"/>. The choice's stages are the kind's own, taken from it as the game loads, so they are written once.
/// </summary>
public sealed class PhobosPlaceChoice : DefModExtension
{
    public PhobosPlaceKindDef? kind;

    public override void ResolveReferences(Def parentDef)
    {
        base.ResolveReferences(parentDef);
        if (parentDef is PhobosInitiativeDef choice && choice.stages.Count == 0 && kind != null) choice.stages = kind.stages;
    }

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (kind == null) yield return "PhobosPlaceChoice names no kind of place";
        else if (kind.abandoned) yield return "PhobosPlaceChoice names " + kind.defName + ", an abandoned place, which no town opens";
    }
}
