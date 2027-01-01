using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Prospecting;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Places;

/// <summary>
/// The ground the colony has surveyed (D'thorga Industry 0.8.0; world industry IN28; piece 7 of docs/development/world-industry-slice-4.md): on foot, from
/// the air or by a satellite's picture. A survey is for good: the ground does not change. <b>With Realistic Ore Generation its own surveys stand in</b>, and
/// none of ours is made. <b>Every key here is in saves: never rename one.</b>
/// <para>Since 0.21.0 (PR1 in docs/development/world/prospecting.md) there are two levels: ground <b>surveyed</b> on foot, with exact figures, and ground <b>looked at</b> from the
/// air, from orbit or from the next hill, of which is known what is there and whether it is poor, fair or rich. All that was surveyed before stays surveyed. It keeps which resource
/// is sought too, and what people at a bench estimated between surveys.</para>
/// <para>Cost: nothing on a tick but one look every 250 for flights that have landed. A lookup when asked; on the world map, what <see cref="ProspectPicture"/> spends.</para>
/// </summary>
public sealed class GameComponent_PhobosGroundSurveys : GameComponent
{
    HashSet<int> tiles = new();
    // Ground looked at but not surveyed: saved as one bit a tile, for a satellite may look at tens of thousands.
    HashSet<int> looked = new();
    string sought = "";
    bool showSought = true;
    List<GroundEstimates> estimates = new();
    EstimateWork? estimating;
    // Which surveys came on a town's sheet, and which were sold to whom (0.23.0, PR12).
    HashSet<int> bought = new();
    List<SoldTiles> sold = new();

    public GameComponent_PhobosGroundSurveys(Game game)
    {
        SurveyWords.Forget();
        FlightSurveys.Forget();
        SurveyDesk.Forget();
    }

    /// <summary>What the survey desk looks for, by its key (<see cref="ProspectResource.Key"/>); empty for nothing.</summary>
    public string Sought
    {
        get => sought;
        set => sought = value;
    }

    /// <summary>Whether the world map shows it.</summary>
    public bool ShowSought
    {
        get => showSought;
        set => showSought = value;
    }

    /// <summary>Every tile anything is known of.</summary>
    public IEnumerable<int> KnownTiles => tiles.Concat(looked);

    public int SurveyedCount => tiles.Count;
    public int LookedCount => looked.Count;

    /// <summary>How well a surface tile's ground is known.</summary>
    public GroundKnown KnownOf(PlanetTile tile) => Surveyed(tile) ? GroundKnown.Surveyed : looked.Contains(tile.tileId) ? GroundKnown.Looked : GroundKnown.Not;

    /// <summary>How well a tile's ground is known in this game.</summary>
    public static GroundKnown Known(PlanetTile tile) => !WorldPlaces.OnSurface(tile) || tile.Layer != Find.WorldGrid.Surface ? GroundKnown.Not
        : Current?.KnownOf(tile) ?? (Surveyed(tile) ? GroundKnown.Surveyed : GroundKnown.Not);

    /// <summary>
    /// Somebody or something looked at these tiles from above (PR1): each not known yet is known roughly from now on. Answers those that were new. Nothing where another mod keeps the
    /// surveys. Looking never undoes a survey.
    /// </summary>
    public List<PlanetTile> Look(IEnumerable<PlanetTile> seen, GroundSurveyWay way)
    {
        var fresh = new List<PlanetTile>();
        foreach (PlanetTile tile in seen)
            if (Surveyable(tile) && !KeptElsewhere(tile) && !tiles.Contains(tile.tileId) && looked.Add(tile.tileId)) fresh.Add(tile);
        if (fresh.Count == 0) return fresh;
        SurveyWords.Forget();
        ProspectPicture.Learned(fresh.Select(static tile => tile.tileId));
        if (Seen.Wants("industry.ground-looked", null, way.ToString()))
            Seen.Note("industry.ground-looked", null, fresh.Count + " tiles", way.ToString(), new[] { new KeyValuePair<string, double>("new", fresh.Count), new KeyValuePair<string, double>("looked", looked.Count) });
        return fresh;
    }

    /// <summary>What people at a bench made of a tile for a resource (PR13), or null.</summary>
    public GroundEstimate? EstimateOf(string resource, int tile) => estimates.Find(each => each.resource == resource)?.Of(tile);

    /// <summary>Writes down a new set of estimates for a resource, in place of the last.</summary>
    internal void Estimated(GroundEstimates made)
    {
        GroundEstimates? before = estimates.Find(each => each.resource == made.resource);
        estimates.RemoveAll(each => each.resource == made.resource);
        estimates.Add(made);
        SurveyWords.Forget();
        ProspectPicture.Learned(before == null ? made.Tiles : before.Tiles.Concat(made.Tiles));
    }

    /// <summary>Whether a tile's survey is not the colony's to sell a faction: it had it, or the colony has it from a town's sheet itself.</summary>
    internal bool Sold(Faction faction, int tile) => bought.Contains(tile) || sold.Find(one => one.faction == faction) is { } had && had.tiles.Contains(tile);

    internal void NoteBought(IEnumerable<PlanetTile> tiles) => bought.UnionWith(tiles.Select(static tile => tile.tileId));

    internal void NoteSold(Faction faction, IEnumerable<int> tiles)
    {
        SoldTiles? had = sold.Find(one => one.faction == faction);
        if (had == null) sold.Add(had = new SoldTiles { faction = faction });
        had.tiles.UnionWith(tiles);
    }

    /// <summary>A survey truck has read what lies deep under a tile (0.23.0, PR14).</summary>
    internal void ReadDeep(PlanetTile tile)
    {
        SurveyWords.Forget();
        ProspectPicture.Learned(new[] { tile.tileId });
        if (DeepGround.Known(tile) is { } deep && Seen.Wants("industry.ground-deep", null)) Seen.Note("industry.ground-deep", null, SurveyWords.Deep(tile), null, new[] { new KeyValuePair<string, double>("units", deep.Units) });
    }

    /// <summary>The estimate people are making now (0.23.0), or null.</summary>
    public EstimateWork? Estimating => estimating;

    /// <summary>Orders an estimate of a resource; nothing while another is in the making.</summary>
    public void Order(ProspectResource what) => estimating ??= new EstimateWork { resource = what.Key };

    public void CallOffEstimate() => estimating = null;

    /// <summary>What estimates say of a tile nobody has seen, the best first.</summary>
    internal IEnumerable<(ProspectResource What, GroundEstimate Made)> EstimatesAt(int tile) => estimates.Select(each => (What: ProspectResource.Of(each.resource), Made: each.Of(tile)))
        .Where(static one => one.What != null && one.Made != null).Select(static one => (one.What!, one.Made!.Value)).OrderByDescending(static one => one.Item2.Ratio);

    public GroundEstimates? EstimatesFor(string resource) => estimates.Find(each => each.resource == resource);

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % 250 == 0) FlightSurveys.Settle();
        if (estimating is not { WantsWork: false } work) return;
        // The thing it was of may be gone with its mod.
        if (work.What is not { } what) estimating = null;
        else if (work.Step(this) is { } made)
        {
            estimating = null;
            EstimateOrders.Finish(this, made, what);
        }
    }

    public override void GameComponentUpdate()
    {
        if (!WorldRendererUtility.WorldSelected) return;
        if (sought.Length > 0) ProspectPicture.Update();
        SurveyDesk.DrawArea();
    }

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
        looked.Remove(tile.tileId);
        SurveyWords.Forget();
        ProspectPicture.Learned(new[] { tile.tileId });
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
        // PR14: ground a survey truck halted on before 0.23.0 was walked over as well, so it counts as surveyed. Nothing changes the second time.
        foreach (PlanetTile tile in DeepGround.KnownTiles) GroundSurveyStartup.OnFoot(tile);
        if (!loaded || tiles.Count + looked.Count == 0) return;
        string? variant = looked.Count > 0 ? "looked" : null;
        if (Seen.Wants("industry.place-surveys-kept", null, variant))
            Seen.Note("industry.place-surveys-kept", null, tiles.Count + " tiles", variant, new[] { new KeyValuePair<string, double>("surveyed", tiles.Count), new KeyValuePair<string, double>("looked", looked.Count) });
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref tiles, "PhobosIndustrySurveys_Tiles", LookMode.Value);
        byte[]? bits = Scribe.mode == LoadSaveMode.Saving ? ProspectRule.Pack(looked) : null;
        DataExposeUtility.LookByteArray(ref bits, "PhobosIndustrySurveys_Looked");
        if (Scribe.mode == LoadSaveMode.LoadingVars) looked = ProspectRule.Unpack(bits);
        Scribe_Values.Look(ref sought, "PhobosIndustrySurveys_Sought", "");
        Scribe_Values.Look(ref showSought, "PhobosIndustrySurveys_ShowSought", true);
        Scribe_Collections.Look(ref estimates, "PhobosIndustrySurveys_Estimates", LookMode.Deep);
        Scribe_Deep.Look(ref estimating, "PhobosIndustrySurveys_Estimating");
        byte[]? sheets = Scribe.mode == LoadSaveMode.Saving ? ProspectRule.Pack(bought) : null;
        DataExposeUtility.LookByteArray(ref sheets, "PhobosIndustrySurveys_Bought");
        if (Scribe.mode == LoadSaveMode.LoadingVars) bought = ProspectRule.Unpack(sheets);
        Scribe_Collections.Look(ref sold, "PhobosIndustrySurveys_Sold", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        loaded = true;
        tiles ??= new HashSet<int>();
        looked ??= new HashSet<int>();
        looked.ExceptWith(tiles);
        sought ??= "";
        sold ??= new List<SoldTiles>();
        sold.RemoveAll(static each => each?.faction == null);
        estimates ??= new List<GroundEstimates>();
        estimates.RemoveAll(static each => each == null || each.resource.NullOrEmpty());
    }
}

/// <summary>What is said of a tile's ground (D'thorga Industry 0.8.0): what anybody sees, and once surveyed the ore, the years and how good it is. Words only.</summary>
static class SurveyWords
{
    // The line last made, for the tile it was made for: a selected tile's text is asked for every frame. Not saved.
    static PlanetTile lineFor = PlanetTile.Invalid;
    static int lineAt;
    static string? line;

    internal static void Forget() => (lineFor, line) = (PlanetTile.Invalid, null);

    static NamedArgument Percent(double share) => ((float)share).ToStringPercent("F0").Named("SHARE");

    /// <summary>A tile's lines, kept while the same tile is asked for; null where there is nothing to say.</summary>
    public static string? Line(PlanetTile tile)
    {
        // Where another mod keeps the surveys, its answer may change while the tile is selected, so nothing is kept.
        // Its ore may be being mined, so an hour at the most (0.24.0).
        if (tile == lineFor && !RealisticOres.Active && Find.TickManager.TicksGame < lineAt + GenDate.TicksPerHour) return line;
        (lineFor, line, lineAt) = (tile, Make(tile), Find.TickManager.TicksGame);
        return line;
    }

    static string? Make(PlanetTile tile) => Deep(tile) is { Length: > 0 } deep ? (Upper(tile) is { } upper ? upper + "\n" + deep : deep) : Upper(tile);

    /// <summary>What a survey truck read deep under a tile (PR14); empty where none did, or where it found nothing.</summary>
    internal static string Deep(PlanetTile tile) => DeepGround.Known(tile) is { Ore: { } ore, Units: > 0 } deep
        ? "PhobosProspect_Deep".Translate(deep.Units.ToString("N0").Named("UNITS"), ore.label.Named("WHAT")).Resolve() + Found(tile) : Found(tile).TrimStart();

    /// <summary>What is left of what was found deep under a tile (0.24.0, PR24), after a space; empty where nothing was.</summary>
    static string Found(PlanetTile tile) => DeepGround.Says(tile) is { Length: > 0 } left ? " " + "PhobosGround_DeepLeft".Translate(left.Named("ORES")).Resolve() : "";

    static string? Upper(PlanetTile tile)
    {
        if (!GameComponent_PhobosGroundSurveys.Surveyable(tile) || PlaceGround.Of(tile) is not { } yields) return null;
        var said = new List<string>();
        PhobosIndustryPlaceRulesDef rules = PhobosIndustryPlaceRulesDef.Rules;
        List<string> plain = rules.plain.Where(word => yields.TryGetValue(word.yield, out double gives) && gives >= rules.plainAt).Select(static word => word.words).ToList();
        string seen = plain.Count > 0 ? plain.ToCommaList(useAnd: true).CapitalizeFirst() + "." : "";
        if (!GameComponent_PhobosGroundSurveys.Surveyed(tile))
        {
            string not = GameComponent_PhobosGroundSurveys.Known(tile) == GroundKnown.Looked ? Looked(tile) : "PhobosIndustry_GroundNotSurveyed".Translate().Resolve() + Thought(tile);
            return seen.Length > 0 ? seen + " " + not : not;
        }
        if (seen.Length > 0) said.Add(seen);
        if (GroundSheets.OresOf(tile) is { Shares.Count: > 0 } sheet)
        {
            said.Add("PhobosIndustry_GroundOres".Translate(sheet.Shares.Take(3).Select(static ore =>
                "PhobosIndustry_GroundShare".Translate((DefDatabase<ThingDef>.GetNamedSilentFail(ore.Ore)?.label ?? ore.Ore).Named("WHAT"), Percent(ore.Share)).Resolve()).ToCommaList(useAnd: true).Named("ORES")).Resolve());
            if (GroundStoreRule.Notable(sheet.Richness))
                said.Add((sheet.Richness > 1.0 ? "PhobosIndustry_GroundRich" : "PhobosIndustry_GroundLean").Translate(sheet.Richness.ToString("0.0").Named("TIMES")).Resolve());
            if (sheet.Left.Where(static one => one.Value < 0.995).OrderBy(static one => one.Value).ToList() is { Count: > 0 } mined)
                said.Add("PhobosIndustry_GroundMined".Translate(mined.Select(static one => DeepGround.LeftSays(DefDatabase<ThingDef>.GetNamedSilentFail(one.Key)?.label ?? one.Key, one.Value)).ToCommaList(useAnd: true).Named("ORES")).Resolve());
        }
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

    /// <summary>What a look from above says of a tile: what is there and whether it is poor, fair or rich, the best first; and how to know more.</summary>
    static string Looked(PlanetTile tile)
    {
        List<(ProspectResource What, ProspectReading Reading)> found = ProspectResource.At(tile);
        return found.Count == 0 ? "PhobosProspect_LookedNone".Translate().Resolve()
            : "PhobosProspect_Looked".Translate(Graded(found.Take(MostLooked)).Named("FOUND")).Resolve();
    }

    /// <summary>What people at a bench think of a tile nobody has seen (PR13), after a space; empty where they think nothing of it.</summary>
    static string Thought(PlanetTile tile)
    {
        List<(ProspectResource What, GroundEstimate Made)> thought = GameComponent_PhobosGroundSurveys.Current?.EstimatesAt(tile.tileId).Take(MostLooked).ToList() ?? new();
        return thought.Count == 0 ? "" : " " + "PhobosProspect_Thought".Translate(thought.Select(static one => "PhobosProspect_ThoughtOne".Translate(one.What.Label.Named("WHAT"),
            SurveyDesk.GradeWord(ProspectRule.Grade(one.Made.Ratio)).Named("GRADE"), Percent(one.Made.Sure)).Resolve()).ToCommaList(useAnd: true).Named("FOUND")).Resolve();
    }

    /// <summary>The most things a look from above names on one tile [A].</summary>
    const int MostLooked = 5;

    /// <summary>Finds in words: "rich silver, fair steel and poor gold".</summary>
    internal static string Graded(IEnumerable<(ProspectResource What, ProspectReading Reading)> found) =>
        found.Select(static one => ("PhobosProspect_Graded" + one.Reading.Grade).Translate(one.What.Label.Named("WHAT")).Resolve()).ToCommaList(useAnd: true);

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
/// <para>Since 0.22.0 it can be sent over a whole area on one order (CaravanAreaSurvey.cs).</para>
/// <para>Cost: one comparison a tick for each caravan; while it surveys or has an order, a look every 250 ticks.</para>
/// </summary>
public partial class WorldObjectComp_PhobosGroundSurvey : WorldObjectComp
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
        if (since < 0 && order == null || (Find.TickManager.TicksGame + parent.ID) % 250 >= delta) return;
        if (Party is not { } caravan) return;
        LookAtOrder(caravan);
        if (since < 0) return;
        if (caravan.Tile.tileId != tile || CaravanTravel.UnderWay(caravan))
        {
            Stop();
            if (order != null) return;
            Messages.Message("PhobosIndustry_SurveyLeft".Translate(caravan.LabelCap.Named("CARAVAN")).Resolve(), caravan, MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        if (Find.TickManager.TicksGame - since < Needs) return;
        Stop();
        // Whoever could read the ground may have fallen ill, or been told of it another way, since the morning.
        string? refused = Refusal(caravan);
        if (order is { } at)
        {
            // On an order nothing is told tile by tile: the letter at its end says it all.
            if (refused == null && GroundSurveyStartup.OnFoot(caravan.Tile)) at.surveyed.Add(caravan.Tile.tileId);
            GoOn(caravan);
            return;
        }
        if (refused is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        GroundSurveys.Survey(caravan.Tile, GroundSurveyWay.OnFoot, Reader(CaravanHands.All(caravan))!.LabelShortCap);
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        if (Party is not { IsPlayerControlled: true } caravan || Find.WorldSelector.SingleSelectedObject != parent) yield break;
        if (order != null)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosProspect_AreaStop".Translate(),
                defaultDesc = "PhobosProspect_AreaStopDesc".Translate(),
                icon = KitIcons.Get("UI/Designators/Cancel"),
                action = CallOff,
            };
            yield break;
        }
        yield return new Command_Action
        {
            defaultLabel = "PhobosProspect_AreaGizmo".Translate(),
            defaultDesc = "PhobosProspect_AreaGizmoDesc".Translate(),
            icon = SurveyDeskButton.Icon,
            action = () => Window_SurveyDesk.OpenToSend(caravan.Tile),
        };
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

    public override string CompInspectStringExtra() => !Surveying ? OrderLine ?? ""
        : (OrderLine is { } line ? line + "\n" : "") + "PhobosIndustry_Surveying".Translate(Math.Max(0, Needs - (Find.TickManager.TicksGame - since)).ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve();

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref since, "PhobosIndustrySurvey_Since", -1);
        Scribe_Values.Look(ref tile, "PhobosIndustrySurvey_Tile", -1);
        Scribe_Deep.Look(ref order, "PhobosIndustrySurvey_Order");
    }
}

/// <summary>Registers the surveys with the Framework at start-up, the button on every caravan, and what is said of a selected tile.</summary>
[StaticConstructorOnStartup]
static class GroundSurveyStartup
{
    static GroundSurveyStartup()
    {
        GroundSurveys.Register(new Surveyor());
        AreaSurveys.Register(new CaravanSurveyors());
        DeepGround.Read += static tile => GameComponent_PhobosGroundSurveys.Current?.ReadDeep(tile);
        TileLines.Register(SurveyWords.Line);
        WorldComponent_PhobosGroundStock.Changed += static tile =>
        {
            SurveyWords.Forget();
            ProspectPicture.Learned(new[] { tile.tileId });
        };
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
            if (def.worldObjectClass != null && typeof(Caravan).IsAssignableFrom(def.worldObjectClass) && !def.comps.Exists(static comp => comp is WorldObjectCompProperties_PhobosGroundSurvey))
                def.comps.Add(new WorldObjectCompProperties_PhobosGroundSurvey());
    }

    /// <summary>Somebody walked over a tile: it is surveyed, and the six round it are seen (PR3: whoever walks the ground sees the next hill). False where it was known already.</summary>
    internal static bool OnFoot(PlanetTile tile)
    {
        if (GameComponent_PhobosGroundSurveys.Current?.Add(tile, GroundSurveyWay.OnFoot) != true) return false;
        var round = new List<PlanetTile>();
        Find.WorldGrid.GetTileNeighbors(tile, round);
        GameComponent_PhobosGroundSurveys.Current.Look(round, GroundSurveyWay.OnFoot);
        return true;
    }

    sealed class Surveyor : IGroundSurveyor
    {
        public bool Surveyed(PlanetTile tile) => GameComponent_PhobosGroundSurveys.Surveyed(tile);

        public bool ToLearn(PlanetTile tile) => GameComponent_PhobosGroundSurveys.Surveyable(tile) && !GameComponent_PhobosGroundSurveys.KeptElsewhere(tile)
            && GameComponent_PhobosGroundSurveys.Known(tile) == GroundKnown.Not;

        public void Survey(PlanetTile tile, GroundSurveyWay way, string by)
        {
            if (way != GroundSurveyWay.OnFoot)
            {
                // PR1: from above, a picture says what is there, not how much to the tonne.
                Looked(new[] { tile }, way, by, tell: true);
                return;
            }
            if (!OnFoot(tile)) return;
            string found = (SurveyWords.Line(tile) ?? "").Replace('\n', ' ');
            string said = "PhobosIndustry_SurveyedOnFoot".Translate(by.Named("BY"), found.Named("FOUND")).Resolve();
            Messages.Message(said, new GlobalTargetInfo(tile), MessageTypeDefOf.PositiveEvent);
        }

        public int Looked(IEnumerable<PlanetTile> seen, GroundSurveyWay way, string by, bool tell)
        {
            if (GameComponent_PhobosGroundSurveys.Current is not { } surveys) return 0;
            List<PlanetTile> fresh = surveys.Look(seen, way);
            if (tell && fresh.Count > 0) SurveyNews.Tell("PhobosProspect_SeenFromOrbit", by, fresh);
            return fresh.Count;
        }

        public string? FlightRefusal(IReadOnlyList<Pawn> aboard) => RealisticOres.Active ? "PhobosIndustry_SurveyScanner".Translate().Resolve()
            : WorldObjectComp_PhobosGroundSurvey.Reader(aboard) != null ? null : "PhobosProspect_FlightNobody".Translate(PhobosIndustryPlaceRulesDef.Rules.surveyMining.Named("NEEDED")).Resolve();

        public void FlownOver(PlanetTile from, PlanetTile to, WorldObject aircraft, IReadOnlyList<Pawn> aboard, bool first)
        {
            if (GameComponent_PhobosGroundSurveys.Current is not { } surveys || WorldObjectComp_PhobosGroundSurvey.Reader(aboard) is not { } reader) return;
            FlightSurveys.Flown(aircraft, surveys.Look(GroundSurveys.Strip(from, to, GroundSurveys.LookHalfWidth), GroundSurveyWay.FromTheAir));
            // Told as it sets out, and what it found once it is down: a line for every tile passed would bury everything else.
            if (first) Messages.Message("PhobosIndustry_SurveyingFromAir".Translate(reader.LabelShortCap.Named("PAWN"), aircraft.LabelCap.Named("AIRCRAFT")).Resolve(), aircraft, MessageTypeDefOf.NeutralEvent, historical: false);
        }
    }
}
