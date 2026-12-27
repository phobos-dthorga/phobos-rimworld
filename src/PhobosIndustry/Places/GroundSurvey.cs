using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Places;

/// <summary>
/// The ground the colony has surveyed (D'thorga Industry 0.8.0; world industry IN28; piece 7 of docs/development/world-industry-slice-4.md): on foot, from
/// the air or by a satellite's picture. A survey is for good: the ground does not change. <b>With Realistic Ore Generation its own surveys stand in</b>, and
/// none of ours is made. <b>Every key here is in saves: never rename one.</b>
/// <para>Cost: nothing on a tick. A lookup when asked.</para>
/// </summary>
public sealed class GameComponent_PhobosGroundSurveys : GameComponent
{
    HashSet<int> tiles = new();

    public GameComponent_PhobosGroundSurveys(Game game) => SurveyWords.Forget();

    public static GameComponent_PhobosGroundSurveys? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosGroundSurveys>();

    public int Count => tiles.Count;

    /// <summary>Whether another mod keeps the surveys in this game.</summary>
    public static bool KeptElsewhere(PlanetTile tile) => RealisticOres.Scanned(tile) != null;

    public static bool Surveyed(PlanetTile tile) => WorldPlaces.OnSurface(tile) && tile.Layer == Find.WorldGrid.Surface
        && (RealisticOres.Scanned(tile) ?? Current?.tiles.Contains(tile.tileId) ?? false);

    /// <summary>Adds a tile; false where it has no ground, is known already, or another mod keeps the surveys.</summary>
    public bool Add(PlanetTile tile, GroundSurveyWay way)
    {
        if (!Surveyable(tile) || KeptElsewhere(tile) || !tiles.Add(tile.tileId)) return false;
        SurveyWords.Forget();
        if (Seen.Wants("industry.place-surveyed", null, way.ToString()))
            Seen.Note("industry.place-surveyed", null, SurveyWords.Line(tile) ?? "", way.ToString(), new[] { new KeyValuePair<string, double>("surveyed", tiles.Count) });
        return true;
    }

    /// <summary>Whether a tile has ground that can be surveyed: land on the surface.</summary>
    public static bool Surveyable(PlanetTile tile) => WorldPlaces.OnSurface(tile) && tile.Layer == Find.WorldGrid.Surface && !Find.WorldGrid[tile].WaterCovered;

    // Whether this game came from a save, for the note that every survey is back. Not saved.
    bool loaded;

    public override void FinalizeInit()
    {
        base.FinalizeInit();
        if (loaded && tiles.Count > 0 && Seen.Wants("industry.place-surveys-kept"))
            Seen.Note("industry.place-surveys-kept", null, tiles.Count + " tiles", null, new[] { new KeyValuePair<string, double>("surveyed", tiles.Count) });
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref tiles, "PhobosIndustrySurveys_Tiles", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        loaded = true;
        tiles ??= new HashSet<int>();
    }
}

/// <summary>What is said of a tile's ground (D'thorga Industry 0.8.0): what anybody sees, and once surveyed the ore, the years and how good it is. Words only.</summary>
static class SurveyWords
{
    // The line last made, for the tile it was made for: a selected tile's text is asked for every frame. Not saved.
    static PlanetTile lineFor = PlanetTile.Invalid;
    static string? line;

    internal static void Forget() => (lineFor, line) = (PlanetTile.Invalid, null);

    static NamedArgument Percent(double share) => ((float)share).ToStringPercent("F0").Named("SHARE");

    /// <summary>A tile's lines, kept while the same tile is asked for; null where there is nothing to say.</summary>
    public static string? Line(PlanetTile tile)
    {
        // Where another mod keeps the surveys, its answer may change while the tile is selected, so nothing is kept.
        if (tile == lineFor && !RealisticOres.Active) return line;
        (lineFor, line) = (tile, Make(tile));
        return line;
    }

    static string? Make(PlanetTile tile)
    {
        if (!GameComponent_PhobosGroundSurveys.Surveyable(tile) || PlaceGround.Of(tile) is not { } yields) return null;
        var said = new List<string>();
        PhobosIndustryPlaceRulesDef rules = PhobosIndustryPlaceRulesDef.Rules;
        List<string> plain = rules.plain.Where(word => yields.TryGetValue(word.yield, out double gives) && gives >= rules.plainAt).Select(static word => word.words).ToList();
        string seen = plain.Count > 0 ? plain.ToCommaList(useAnd: true).CapitalizeFirst() + "." : "";
        if (!GameComponent_PhobosGroundSurveys.Surveyed(tile))
        {
            string not = "PhobosIndustry_GroundNotSurveyed".Translate().Resolve();
            return seen.Length > 0 ? seen + " " + not : not;
        }
        if (seen.Length > 0) said.Add(seen);
        if (GroundSheets.Of(tile) is { Ores.Count: > 0 } sheet)
            said.Add("PhobosIndustry_GroundOres".Translate(sheet.Ores.Take(3).Select(static ore =>
                "PhobosIndustry_GroundShare".Translate((DefDatabase<ThingDef>.GetNamedSilentFail(ore.Ore)?.label ?? ore.Ore).Named("WHAT"), Percent(ore.Share)).Resolve()).ToCommaList(useAnd: true).Named("ORES")).Resolve());
        var good = new List<(string What, double Ground)>();
        IndustryPlaceFigures f = rules.figures;
        foreach (PhobosPlaceKindDef kind in PhobosPlaceKindDef.Opened)
        {
            double best = 0.0;
            foreach (PlaceWant want in kind.Figures.Wants)
            {
                double ground = IndustryPlaceRule.Ground(want, yields);
                if (ground < f.leastGround) continue;
                best = Math.Max(best, ground);
                good.Add((DefDatabase<PhobosGoodsFamilyDef>.GetNamedSilentFail(want.Family)?.label ?? want.Family, ground));
            }
            if (best > 0.0 && IndustryPlaceRule.Deposit(kind.Figures, best) is > 0 and int quadrums)
                said.Add("PhobosIndustry_GroundLasts".Translate(Find.ActiveLanguageWorker.WithIndefiniteArticle(kind.label).CapitalizeFirst().Named("PLACE"),
                    (quadrums * GenDate.TicksPerQuadrum).ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve());
        }
        said.Add(good.Count == 0 ? "PhobosIndustry_GroundPoor".Translate().Resolve() : "PhobosIndustry_GroundGood".Translate(good.OrderByDescending(static one => one.Ground)
            .Select(static one => "PhobosIndustry_GroundShare".Translate(one.What.Named("WHAT"), Percent(one.Ground)).Resolve()).ToCommaList(useAnd: true).Named("GOODS")).Resolve());
        return string.Join("\n", said);
    }

    /// <summary>What a survey adds to a place's own lines: how good its ground is, and how much work is left in it. Empty until its tile is surveyed.</summary>
    public static string Place(IndustryPlace place)
    {
        if (place.Abandoned || Find.WorldGrid?.Surface is not { } surface || !GameComponent_PhobosGroundSurveys.Surveyed(new PlanetTile(place.tile, surface))) return "";
        return place.deposit > 0
            ? "PhobosIndustry_PlaceGroundLasts".Translate(Percent(place.ground), ((place.deposit - place.worked) * GenDate.TicksPerQuadrum).ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve()
            : "PhobosIndustry_PlaceGroundKeeps".Translate(Percent(place.ground)).Resolve();
    }
}

public class WorldObjectCompProperties_PhobosGroundSurvey : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosGroundSurvey() => compClass = typeof(WorldObjectComp_PhobosGroundSurvey);
}

/// <summary>
/// A caravan surveys the ground it stands on (D'thorga Industry 0.8.0): somebody with the Mining for it, a day on the tile. Saved with the caravan. The
/// button asks and says; <see cref="Refusal"/>, <see cref="Begin"/> and <see cref="CompTickInterval"/> decide.
/// <para>Cost: one comparison a tick for each caravan; while it surveys, a look every 250 ticks.</para>
/// </summary>
public class WorldObjectComp_PhobosGroundSurvey : WorldObjectComp
{
    // When it began, in game ticks, and the tile; -1 while it surveys nothing.
    int since = -1;
    int tile = -1;

    static int Needs => (int)(PhobosIndustryPlaceRulesDef.Rules.surveyDays * GenDate.TicksPerDay);

    Caravan? Party => parent as Caravan;

    public bool Surveying => since >= 0;

    public static int Mining(Pawn pawn) => pawn.skills?.GetSkill(SkillDefOf.Mining) is { TotallyDisabled: false } skill ? skill.Level : 0;

    /// <summary>The best reader of the ground among some people, or null where nobody has the Mining for it.</summary>
    public static Pawn? Reader(IEnumerable<Pawn> people)
    {
        Pawn? best = null;
        foreach (Pawn pawn in people)
            if (CaravanHands.CanWork(pawn) && Mining(pawn) >= PhobosIndustryPlaceRulesDef.Rules.surveyMining && (best == null || Mining(pawn) > Mining(best))) best = pawn;
        return best;
    }

    /// <summary>Why a caravan cannot survey the ground it is on now, in the player's words; null when it can.</summary>
    public static string? Refusal(Caravan caravan)
    {
        PlanetTile here = caravan.Tile;
        if (!GameComponent_PhobosGroundSurveys.Surveyable(here)) return "PhobosIndustry_SurveyNoGround".Translate();
        if (GameComponent_PhobosGroundSurveys.Surveyed(here)) return "PhobosIndustry_SurveyKnown".Translate();
        if (GameComponent_PhobosGroundSurveys.KeptElsewhere(here)) return "PhobosIndustry_SurveyScanner".Translate();
        if (CaravanTravel.UnderWay(caravan)) return "PhobosIndustry_SurveyMoving".Translate();
        if (Reader(CaravanHands.All(caravan)) != null) return null;
        int best = 0;
        foreach (Pawn pawn in CaravanHands.All(caravan)) best = Math.Max(best, Mining(pawn));
        return "PhobosIndustry_SurveyNobody".Translate(PhobosIndustryPlaceRulesDef.Rules.surveyMining.Named("NEEDED"), best.Named("BEST"));
    }

    public void Begin()
    {
        if (Party is { } caravan && Refusal(caravan) == null) (since, tile) = (Find.TickManager.TicksGame, caravan.Tile.tileId);
    }

    void Stop() => (since, tile) = (-1, -1);

    public override void CompTickInterval(int delta)
    {
        if (since < 0 || (Find.TickManager.TicksGame + parent.ID) % 250 >= delta) return;
        if (Party is not { } caravan) return;
        if (caravan.Tile.tileId != tile || CaravanTravel.UnderWay(caravan))
        {
            Stop();
            Messages.Message("PhobosIndustry_SurveyLeft".Translate(caravan.LabelCap.Named("CARAVAN")).Resolve(), caravan, MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        if (Find.TickManager.TicksGame - since < Needs) return;
        Stop();
        // Whoever could read the ground may have fallen ill, or been told of it another way, since the morning.
        if (Refusal(caravan) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        GroundSurveys.Survey(caravan.Tile, GroundSurveyWay.OnFoot, Reader(CaravanHands.All(caravan))!.LabelShortCap);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        if (Party is not { IsPlayerControlled: true } caravan || Find.WorldSelector.SingleSelectedObject != parent) yield break;
        if (Surveying)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosIndustry_SurveyStop".Translate(),
                defaultDesc = "PhobosIndustry_SurveyStopDesc".Translate(),
                icon = KitIcons.Get("UI/Designators/Cancel"),
                action = Stop,
            };
            yield break;
        }
        var survey = new Command_Action
        {
            defaultLabel = "PhobosIndustry_Survey".Translate(),
            defaultDesc = "PhobosIndustry_SurveyDesc".Translate(Needs.ToStringTicksToPeriod(allowSeconds: false).Named("TIME"), PhobosIndustryPlaceRulesDef.Rules.surveyMining.Named("NEEDED")).Resolve(),
            icon = KitIcons.Get("UI/Designators/Mine"),
            action = Begin,
        };
        if (Refusal(caravan) is { } why) survey.Disable(why);
        yield return survey;
    }

    public override string CompInspectStringExtra() => !Surveying ? ""
        : "PhobosIndustry_Surveying".Translate(Math.Max(0, Needs - (Find.TickManager.TicksGame - since)).ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve();

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref since, "PhobosIndustrySurvey_Since", -1);
        Scribe_Values.Look(ref tile, "PhobosIndustrySurvey_Tile", -1);
    }
}

/// <summary>Registers the surveys with the Framework at start-up, the button on every caravan, and what is said of a selected tile.</summary>
[StaticConstructorOnStartup]
static class GroundSurveyStartup
{
    static GroundSurveyStartup()
    {
        GroundSurveys.Register(new Surveyor());
        TileLines.Register(SurveyWords.Line);
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
            if (def.worldObjectClass != null && typeof(Caravan).IsAssignableFrom(def.worldObjectClass) && !def.comps.Exists(static comp => comp is WorldObjectCompProperties_PhobosGroundSurvey))
                def.comps.Add(new WorldObjectCompProperties_PhobosGroundSurvey());
    }

    sealed class Surveyor : IGroundSurveyor
    {
        public bool Surveyed(PlanetTile tile) => GameComponent_PhobosGroundSurveys.Surveyed(tile);

        public void Survey(PlanetTile tile, GroundSurveyWay way, string by)
        {
            if (GameComponent_PhobosGroundSurveys.Current?.Add(tile, way) != true) return;
            string found = (SurveyWords.Line(tile) ?? "").Replace('\n', ' ');
            string said = way == GroundSurveyWay.FromOrbit ? "PhobosIndustry_SurveyedFromOrbit".Translate(by.Named("BY"), found.Named("FOUND")).Resolve()
                : "PhobosIndustry_SurveyedOnFoot".Translate(by.Named("BY"), found.Named("FOUND")).Resolve();
            Messages.Message(said, new GlobalTargetInfo(tile), MessageTypeDefOf.PositiveEvent);
        }

        public void FlownOver(PlanetTile from, PlanetTile to, WorldObject aircraft, IReadOnlyList<Pawn> aboard, bool first)
        {
            if (GameComponent_PhobosGroundSurveys.Current is not { } surveys || WorldObjectComp_PhobosGroundSurvey.Reader(aboard) is not { } reader) return;
            bool any = false;
            foreach (PlanetTile tile in GroundSurveys.Between(from, to)) any |= surveys.Add(tile, GroundSurveyWay.FromTheAir);
            // Told once a flight, as it sets out: a line for every tile passed would bury everything else.
            if (first && any) Messages.Message("PhobosIndustry_SurveyingFromAir".Translate(reader.LabelShortCap.Named("PAWN"), aircraft.LabelCap.Named("AIRCRAFT")).Resolve(), aircraft, MessageTypeDefOf.NeutralEvent, historical: false);
        }
    }
}
