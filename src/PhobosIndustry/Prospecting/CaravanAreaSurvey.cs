using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Persistence;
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
/// A caravan's order to survey an area (D'thorga Industry 0.22.0; PR8 in docs/development/world/prospecting.md): where, what it seeks, and what it has done of it. <b>Every key here is in
/// saves: never rename one.</b>
/// </summary>
public sealed class AreaOrder : IExposable
{
    public int centre = -1;
    public int radius = 3;
    /// <summary>What is sought, by <see cref="ProspectResource.Key"/>; empty for anything.</summary>
    public string seeks = "";
    /// <summary>Every tile, not only the promising ones.</summary>
    public bool every;
    /// <summary>Whether it comes home once done.</summary>
    public bool home = true;
    /// <summary>The tile it goes to or surveys now; -1 before the first.</summary>
    public int next = -1;
    /// <summary>What it surveyed on this order, and how many tiles it saw besides.</summary>
    public List<int> surveyed = new();
    public int seen;
    /// <summary>Tiles it found no way to.</summary>
    public List<int> noWay = new();

    /// <summary>Where it was at its last look, and for how many looks it has stood though it should move. Not saved: both are taken again.</summary>
    [Unsaved] public int lookedFrom = -1;
    [Unsaved] public int stuck;
    [Unsaved] SurveyArea? area;

    public SurveyArea Area => area ??= new SurveyArea(new PlanetTile(centre, Find.WorldGrid.Surface), radius);

    public ProspectResource? Seeks => ProspectResource.Of(seeks);

    public void ExposeData()
    {
        Scribe_Values.Look(ref centre, "PhobosSurveyArea_Centre", -1);
        Scribe_Values.Look(ref radius, "PhobosSurveyArea_Radius", 3);
        Scribe_Values.Look(ref seeks, "PhobosSurveyArea_Seeks", "");
        Scribe_Values.Look(ref every, "PhobosSurveyArea_Every");
        Scribe_Values.Look(ref home, "PhobosSurveyArea_Home", true);
        Scribe_Values.Look(ref next, "PhobosSurveyArea_Next", -1);
        Scribe_Values.Look(ref seen, "PhobosSurveyArea_Seen");
        Scribe_Collections.Look(ref surveyed, "PhobosSurveyArea_Surveyed", LookMode.Value);
        Scribe_Collections.Look(ref noWay, "PhobosSurveyArea_NoWay", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        seeks ??= "";
        surveyed ??= new List<int>();
        noWay ??= new List<int>();
    }
}

/// <summary>
/// The caravan's side of surveying an area (PR8): it goes to the most promising ground first, looks about on its way, surveys, and goes on until nothing there is worth the walk, or
/// until it must turn back; then one letter says what it found.
/// <para>Cost: nothing without an order; with one, a look every 250 ticks, a pass over the area's tiles each time it is done with one, and the way home worked out at most four times a
/// day.</para>
/// </summary>
public partial class WorldObjectComp_PhobosGroundSurvey
{
    /// <summary>How many looks it may stand, though it should move, before it gives the order up: a third of a day [A].</summary>
    const int MostStuck = 80;
    /// <summary>How often it reckons its food and fuel against the way home, in ticks [A].</summary>
    const int ReckonEvery = 15000;

    AreaOrder? order;
    // When the way home was last reckoned, and why it must turn, if it must. Not saved: reckoned again.
    [Unsaved] int reckonedAt = -ReckonEvery;

    public AreaOrder? Order => order;

    /// <summary>Why a caravan cannot be sent to survey an area, in the player's words; null when it can.</summary>
    public static string? AreaRefusal(Caravan caravan)
    {
        if (caravan.Tile.Layer != Find.WorldGrid.Surface) return "PhobosIndustry_SurveyNoGround".Translate();
        if (RealisticOres.Active) return "PhobosIndustry_SurveyScanner".Translate();
        if (Reader(CaravanHands.All(caravan)) == null) return "PhobosIndustry_SurveyNobody".Translate(PhobosIndustryPlaceRulesDef.Rules.surveyMining.Named("NEEDED"), BestMining(caravan).Named("BEST"));
        return caravan.ImmobilizedByMass ? "PhobosProspect_CaravanLaden".Translate() : null;
    }

    static int BestMining(Caravan caravan)
    {
        int best = 0;
        foreach (Pawn pawn in CaravanHands.All(caravan)) best = Math.Max(best, Mining(pawn));
        return best;
    }

    /// <summary>Takes an order, in place of any before it.</summary>
    public void Begin(AreaOrder given)
    {
        if (Party is not { } caravan) return;
        if (AreaRefusal(caravan) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Stop();
        (order, reckonedAt) = (given, -ReckonEvery);
        if (MustTurn(caravan) is { } short_)
        {
            order = null;
            Messages.Message(short_, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (!GoOn(caravan)) return;
        Messages.Message("PhobosProspect_CaravanSent".Translate(caravan.LabelCap.Named("CARAVAN"), Seeking(given).Named("WHAT")).Resolve(), caravan, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("industry.area-caravan", null, "sent")) Seen.Note("industry.area-caravan", null, caravan.Label, "sent", new[] { new KeyValuePair<string, double>("radius", given.radius) });
    }

    /// <summary>The player's own Stop: it stays where it is.</summary>
    public void CallOff()
    {
        if (order == null || Party is not { } caravan) return;
        if (CaravanTravel.UnderWay(caravan)) caravan.pather?.StopDead();
        Stop();
        Report(caravan, "PhobosProspect_AreaCalledOff".Translate(caravan.LabelCap.Named("CARAVAN")).Resolve(), done: false);
    }

    static string Seeking(AreaOrder order) => order.Seeks?.Label ?? "PhobosProspect_Anything".Translate().Resolve();

    /// <summary>A look at the order: what it passes is seen, and what stands in its way is told.</summary>
    void LookAtOrder(Caravan caravan)
    {
        if (order is not { } at) return;
        int here = caravan.Tile.tileId;
        if (here != at.lookedFrom)
        {
            at.lookedFrom = here;
            at.seen += GameComponent_PhobosGroundSurveys.Current?.Look(Round(caravan.Tile).Append(caravan.Tile), GroundSurveyWay.OnFoot).Count ?? 0;
        }
        if (MustTurn(caravan) is { } why)
        {
            End(caravan, why, home: true);
            return;
        }
        if (Surveying) return;
        if (CaravanTravel.UnderWay(caravan))
        {
            // Sent somewhere else by hand: that order is the newer.
            if (caravan.pather is { Moving: true } pather && pather.Destination.tileId != at.next)
            {
                End(caravan, "PhobosProspect_AreaLeft".Translate(caravan.LabelCap.Named("CARAVAN")).Resolve(), home: false);
                return;
            }
            if (CaravanTravel.Stuck(caravan) is not { } stuck) at.stuck = 0;
            else if (++at.stuck > MostStuck) End(caravan, stuck, home: false);
            return;
        }
        if (here != at.next)
        {
            End(caravan, "PhobosProspect_AreaLeft".Translate(caravan.LabelCap.Named("CARAVAN")).Resolve(), home: false);
            return;
        }
        if (Refusal(caravan) == null) Begin();
        else GoOn(caravan);
    }

    /// <summary>Goes to the next tile worth it, or begins with the one it is on. False when the order is over.</summary>
    bool GoOn(Caravan caravan)
    {
        if (order is not { } at || GameComponent_PhobosGroundSurveys.Current is not { } surveys) return false;
        var left = Stops(caravan, at, surveys).ToList();
        while (ProspectRule.Next(left, at.every) is { } next)
        {
            at.next = next;
            var tile = new PlanetTile(next, Find.WorldGrid.Surface);
            if (caravan.Tile == tile)
            {
                (since, this.tile) = (Find.TickManager.TicksGame, next);
                return true;
            }
            if (CaravanTravel.SendTo(caravan, tile)) return true;
            at.noWay.Add(next);
            left.RemoveAll(stop => stop.Tile == next);
        }
        End(caravan, null, at.home);
        return false;
    }

    static IEnumerable<SurveyStop> Stops(Caravan caravan, AreaOrder at, GameComponent_PhobosGroundSurveys surveys)
    {
        ProspectResource? seeks = at.Seeks;
        foreach (PlanetTile tile in at.Area.Tiles)
        {
            if (at.noWay.Contains(tile.tileId) || !GameComponent_PhobosGroundSurveys.Surveyable(tile)) continue;
            GroundKnown known = surveys.KnownOf(tile);
            if (known == GroundKnown.Surveyed) continue;
            int unseen = known == GroundKnown.Not ? 1 : 0, round = 1;
            foreach (PlanetTile beside in Round(tile))
            {
                if (!GameComponent_PhobosGroundSurveys.Surveyable(beside)) continue;
                round++;
                if (surveys.KnownOf(beside) == GroundKnown.Not) unseen++;
            }
            yield return new SurveyStop(tile.tileId, WorldPlaces.TilesApart(caravan.Tile, tile), unseen / (double)round,
                known == GroundKnown.Looked && seeks != null ? seeks.Read(tile).Grade : GroundGrade.None);
        }
    }

    static readonly List<PlanetTile> neighbours = new();

    static List<PlanetTile> Round(PlanetTile tile)
    {
        neighbours.Clear();
        Find.WorldGrid.GetTileNeighbors(tile, neighbours);
        return neighbours;
    }

    /// <summary>Why it must turn back now, in the player's words; null while it need not. Somebody down, nobody left to read the ground, or food or fuel for little more than the way home.</summary>
    string? MustTurn(Caravan caravan)
    {
        NamedArgument who = caravan.LabelCap.Named("CARAVAN");
        if (caravan.PawnsListForReading.Exists(static pawn => pawn.RaceProps.Humanlike && pawn.Downed && !pawn.IsPrisoner)) return "PhobosProspect_TurnDowned".Translate(who).Resolve();
        if (Reader(CaravanHands.All(caravan)) == null) return "PhobosProspect_TurnNobody".Translate(who).Resolve();
        if (Find.TickManager.TicksGame - reckonedAt < ReckonEvery) return null;
        reckonedAt = Find.TickManager.TicksGame;
        double home = WorldPlaces.NearestHome(caravan.Tile, out _) is { } place ? CaravanTravel.WayTicks(caravan, place.Tile) / (double)GenDate.TicksPerDay : 0.0;
        return ProspectRule.MustTurn(caravan.DaysWorthOfFood.days, CaravanTravel.FuelTicks(caravan) / GenDate.TicksPerDay, home) switch
        {
            SurveyTurn.Food => "PhobosProspect_TurnFood".Translate(who, home.ToString("0.#").Named("DAYS")).Resolve(),
            SurveyTurn.Fuel => "PhobosProspect_TurnFuel".Translate(who, home.ToString("0.#").Named("DAYS")).Resolve(),
            _ => null,
        };
    }

    void End(Caravan caravan, string? why, bool home)
    {
        Stop();
        bool done = why == null;
        Report(caravan, why ?? "PhobosProspect_AreaDone".Translate(caravan.LabelCap.Named("CARAVAN")).Resolve(), done);
        if (!home || WorldPlaces.NearestHome(caravan.Tile, out _) is not { HasMap: true } place || place.Tile == caravan.Tile) return;
        if (!CaravanTravel.SendInto(caravan, place)) return;
        Messages.Message("PhobosProspect_ComingHome".Translate(caravan.LabelCap.Named("CARAVAN"), place.LabelCap.Named("PLACE")).Resolve(), caravan, MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>The one letter of an order: why it is over, how much was surveyed and seen, and the best of it.</summary>
    void Report(Caravan caravan, string first, bool done)
    {
        if (order is not { } at) return;
        order = null;
        // Taken back before anything was done: a line is enough.
        if (!done && at.surveyed.Count == 0)
        {
            Messages.Message(first, caravan, MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        var tiles = at.surveyed.Select(static tile => new PlanetTile(tile, Find.WorldGrid.Surface)).ToList();
        GlobalTargetInfo look = caravan;
        var lines = new List<string> { first, "PhobosProspect_AreaCount".Translate(tiles.Count.Named("SURVEYED"), at.seen.Named("SEEN")).Resolve() };
        if (at.Seeks is { } what)
        {
            var best = tiles.Select(tile => (Tile: tile, Reading: what.Read(tile))).Where(static one => one.Reading.Grade != GroundGrade.None)
                .OrderByDescending(static one => one.Reading.Ratio).Take(3).ToList();
            foreach ((PlanetTile tile, ProspectReading reading) in best)
                lines.Add("  - " + "PhobosProspect_AreaFind".Translate(("PhobosProspect_Graded" + reading.Grade).Translate(what.Label.Named("WHAT")).CapitalizeFirst().Named("WHAT"),
                    WorldPlaces.Describe(tile).Named("PLACE"), what.Exact(reading).Named("FIGURE")).Resolve());
            if (best.Count == 0 && tiles.Count > 0) lines.Add("PhobosProspect_AreaNoFind".Translate(what.Label.Named("WHAT")).Resolve());
            if (best.Count > 0) look = new GlobalTargetInfo(best[0].Tile);
        }
        if (tiles.Count > 0)
        {
            (List<(ProspectResource What, ProspectReading Reading)> rich, PlanetTile where) = SurveyNews.Best(tiles);
            if (rich.Count > 0) lines.Add("PhobosProspect_BestSeen".Translate(SurveyWords.Graded(rich).Named("FOUND")).Resolve());
            if (at.Seeks == null && rich.Count > 0) look = new GlobalTargetInfo(where);
        }
        Find.LetterStack.ReceiveLetter((done ? "PhobosProspect_AreaDoneLabel" : "PhobosProspect_AreaOverLabel").Translate(), string.Join("\n", lines), done ? LetterDefOf.PositiveEvent : LetterDefOf.NeutralEvent, look);
        string variant = done ? "done" : "ended early";
        if (Seen.Wants("industry.area-caravan", null, variant))
            Seen.Note("industry.area-caravan", null, first, variant, new[] { new KeyValuePair<string, double>("surveyed", tiles.Count), new KeyValuePair<string, double>("seen", at.seen) });
    }

    /// <summary>What it is doing on its order, in a line; null without one.</summary>
    public string? OrderLine => order is not { } at ? null
        : (Surveying ? "PhobosProspect_AreaSurveying" : "PhobosProspect_AreaOnWay").Translate(Seeking(at).Named("WHAT"), at.surveyed.Count.Named("COUNT")).Resolve();
}

/// <summary>Caravans among those who can survey an area (PR8): what the survey desk lists and sends.</summary>
sealed class CaravanSurveyors : ISurveyParties
{
    public string Title => "PhobosProspect_WayCaravans".Translate();
    public string Tip => "PhobosProspect_WayCaravansTip".Translate(PhobosIndustryPlaceRulesDef.Rules.surveyMining.Named("NEEDED")).Resolve();
    public int Order => 0;

    static readonly TickCache<(int, int, int, string, bool), string> plans = new(GenDate.TicksPerHour, 128);

    static IEnumerable<(Caravan Caravan, WorldObjectComp_PhobosGroundSurvey Survey)> All()
    {
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
            if (caravan.IsPlayerControlled && caravan.GetComponent<WorldObjectComp_PhobosGroundSurvey>() is { } survey) yield return (caravan, survey);
    }

    public IEnumerable<SurveyParty> For(SurveyArea? area)
    {
        foreach ((Caravan caravan, WorldObjectComp_PhobosGroundSurvey survey) in All())
        {
            string? refused = survey.Order != null ? null : WorldObjectComp_PhobosGroundSurvey.AreaRefusal(caravan);
            string says = survey.OrderLine ?? (area == null ? "" : Plan(caravan, area));
            yield return new SurveyParty(caravan.ID, caravan.LabelCap, caravan.ExpandingIcon, caravan.ExpandingIconColor, says, refused, survey.Order != null, caravan);
        }
    }

    /// <summary>About how long the area would take it, kept for a game hour.</summary>
    static string Plan(Caravan caravan, SurveyArea area)
    {
        bool every = SurveyChoices.Every;
        var key = (caravan.ID, area.Centre.tileId, area.Radius, SurveyChoices.Seeks, every);
        return plans.Get(key, _ =>
        {
            if (GameComponent_PhobosGroundSurveys.Current is not { } surveys) return "";
            int land = 0, unseen = 0;
            foreach (PlanetTile tile in area.Tiles)
            {
                if (!GameComponent_PhobosGroundSurveys.Surveyable(tile)) continue;
                GroundKnown known = surveys.KnownOf(tile);
                if (known != GroundKnown.Surveyed) land++;
                if (known == GroundKnown.Not) unseen++;
            }
            float apart = WorldPlaces.TilesApart(caravan.Tile, area.Centre);
            int way = CaravanTravel.WayTicks(caravan, area.Centre);
            double perTile = apart >= 1f ? way / (double)apart : caravan.TicksPerMove * 1.5;
            double days = ProspectRule.AreaDays(every ? land : 0, every ? 0 : unseen, PhobosIndustryPlaceRulesDef.Rules.surveyDays, perTile / GenDate.TicksPerDay);
            return days <= 0.0 ? "PhobosProspect_PlanNothingNew".Translate().Resolve()
                : "PhobosProspect_PlanCaravan".Translate((way / (float)GenDate.TicksPerDay).ToString("0.#").Named("WAY"), days.ToString("0").Named("DAYS"),
                    Mathf.Min(caravan.DaysWorthOfFood.days, 99f).ToString("0.#").Named("FOOD")).Resolve();
        });
    }

    public void Send(int id, SurveyArea area)
    {
        foreach ((Caravan caravan, WorldObjectComp_PhobosGroundSurvey survey) in All())
            if (caravan.ID == id)
                survey.Begin(new AreaOrder { centre = area.Centre.tileId, radius = area.Radius, seeks = SurveyChoices.Seeks, every = SurveyChoices.Every, home = SurveyChoices.ThenHome });
    }

    public void CallOff(int id)
    {
        foreach ((Caravan caravan, WorldObjectComp_PhobosGroundSurvey survey) in All())
            if (caravan.ID == id) survey.CallOff();
    }
}

/// <summary>What the desk's orders are given with: what is sought, how thoroughly, and whether they come home after. The desk sets it; nothing here is saved.</summary>
static class SurveyChoices
{
    public static bool Every;
    public static bool ThenHome = true;
    public static string Seeks => ProspectPicture.Chosen?.Key ?? "";
}
