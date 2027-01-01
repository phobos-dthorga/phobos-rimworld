using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Places;
using Phobos.Industry.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Recon;
using Phobos.Radio;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Prospecting;

/// <summary>
/// The survey desk's answers in the game (D'thorga Industry 0.21.0; PR6 and PR17 in docs/development/world/prospecting.md). It keeps nothing of its own: the lists come of
/// <see cref="ProspectPicture"/> and the satellites of the radio.
/// <para>Cost: only while the desk is open. A list is made again when the picture changed or another order is asked for; the satellites are read twice a second.</para>
/// </summary>
sealed class SurveyDesk : ISurveyDesk
{
    /// <summary>The most rows a list shows [A]: the picture on the map shows the rest.</summary>
    const int MostRows = 150;
    const float ReadEvery = 0.5f;

    List<SurveyThing>? things;
    (int Version, SurveyOrder Order, List<SurveyRow> Rows, int All) finds = (-1, SurveyOrder.Best, new(), 0), next = (-1, SurveyOrder.Best, new(), 0);
    List<DeskSatellite> satellites = new();
    List<DeskWatcher> watchers = new();
    float readAt = -99f;

    static GameComponent_PhobosGroundSurveys? Surveys => GameComponent_PhobosGroundSurveys.Current;

    public IReadOnlyList<SurveyThing> Things => things ??= ProspectResource.All.Select(static one => new SurveyThing(one.Key, one.Label.CapitalizeFirst(), one.Icon, one.Good.uiIconColor)).ToList();

    public string Chosen => ProspectPicture.Chosen?.Key ?? "";

    public void Choose(string key)
    {
        ProspectPicture.Choose(ProspectResource.Of(key));
        ProspectPicture.LookRoundAgain();
    }

    public bool OnMap
    {
        get => Surveys?.ShowSought ?? false;
        set { if (Surveys is { } surveys) surveys.ShowSought = value; }
    }

    public bool Working => ProspectPicture.Working;

    public (int Surveyed, int Looked) Known => Surveys is { } surveys ? (surveys.Count, surveys.LookedCount) : (0, 0);

    public (IReadOnlyList<SurveyRow> Rows, int All) Finds(SurveyOrder order)
    {
        if (finds.Version != ProspectPicture.Version || finds.Order != order)
        {
            (List<SurveyRow> rows, int all) = Make(order, static cell => cell.Mark == ProspectMark.Known && cell.Reading.Grade != GroundGrade.None);
            finds = (ProspectPicture.Version, order, rows, all);
            if (rows.Count > 0 && Seen.Wants("industry.survey-desk-finds", null, order.ToString()))
                Seen.Note("industry.survey-desk-finds", null, rows[0].Where + ": " + rows[0].Says, order.ToString(), new[] { new KeyValuePair<string, double>("finds", all) });
        }
        return (finds.Rows, finds.All);
    }

    public (IReadOnlyList<SurveyRow> Rows, int All) Next(SurveyOrder order)
    {
        if (next.Version != ProspectPicture.Version || next.Order != order)
        {
            (List<SurveyRow> rows, int all) = Make(order, static cell => cell.Mark == ProspectMark.Could || cell.Mark == ProspectMark.Estimate && cell.Reading.Grade >= GroundGrade.Fair);
            next = (ProspectPicture.Version, order, rows, all);
        }
        return (next.Rows, next.All);
    }

    /// <summary>The tiles that pass, in order: the best first (an estimate before country that only could, and of two alike the nearer), or the nearest first.</summary>
    static (List<SurveyRow>, int) Make(SurveyOrder order, System.Func<ProspectCell, bool> wanted)
    {
        if (ProspectPicture.Chosen is not { } what || Surveys is not { } surveys) return (new List<SurveyRow>(), 0);
        PlanetLayer layer = Find.WorldGrid.Surface;
        List<(PlanetTile Tile, string Name)> homes = Homes();
        var found = new List<(PlanetTile Tile, ProspectCell Cell, float Away, int Home)>();
        foreach (KeyValuePair<int, ProspectCell> one in ProspectPicture.Cells)
        {
            if (!wanted(one.Value)) continue;
            var tile = new PlanetTile(one.Key, layer);
            (float away, int home) = (0f, -1);
            for (int i = 0; i < homes.Count; i++)
            {
                float far = WorldPlaces.TilesApart(homes[i].Tile, tile);
                if (home < 0 || far < away) (away, home) = (far, i);
            }
            found.Add((tile, one.Value, away, home));
        }
        IEnumerable<(PlanetTile Tile, ProspectCell Cell, float Away, int Home)> sorted = order == SurveyOrder.Nearest
            ? found.OrderBy(static one => one.Away).ThenByDescending(static one => one.Cell.Reading.Ratio)
            : found.OrderByDescending(static one => one.Cell.Reading.Ratio).ThenBy(static one => one.Away);
        return (sorted.Take(MostRows).Select(one => Row(what, surveys, one.Tile, one.Cell, one.Away, one.Home < 0 ? null : homes[one.Home])).ToList(), found.Count);
    }

    static SurveyRow Row(ProspectResource what, GameComponent_PhobosGroundSurveys surveys, PlanetTile tile, ProspectCell cell, float away, (PlanetTile Tile, string Name)? home)
    {
        string where = Whereabouts(tile, away, home);
        Tile ground = Find.WorldGrid[tile];
        string says = cell.Mark switch
        {
            ProspectMark.Could => "PhobosProspect_SaysCould".Translate().Resolve(),
            ProspectMark.Estimate => "PhobosProspect_SaysEstimate".Translate(GradeWord(cell.Reading.Grade).Named("GRADE"),
                ((float)(surveys.EstimateOf(what.Key, tile.tileId)?.Sure ?? 0.0)).ToStringPercent("F0").Named("SURE")).Resolve(),
            _ => cell.Known == GroundKnown.Surveyed ? what.Exact(cell.Reading) : "PhobosProspect_SaysLooked".Translate().Resolve(),
        };
        return new SurveyRow(tile.tileId, where, "PhobosProspect_Ground".Translate(ground.PrimaryBiome.label.Named("BIOME"), ground.hilliness.GetLabel().Named("HILLS")).Resolve().CapitalizeFirst(), says,
            cell.Reading.Grade, cell.Mark, cell.Known == GroundKnown.Surveyed);
    }

    /// <summary>How far and which way a tile is from a home.</summary>
    static string Whereabouts(PlanetTile tile, float away, (PlanetTile Tile, string Name)? home) => home is not { } from ? "PhobosProspect_WhereNoHome".Translate().Resolve()
        : away < 0.5f ? "PhobosProspect_WhereHere".Translate(from.Name.Named("PLACE")).Resolve()
        : "PhobosProspect_Where".Translate(away.ToString("0").Named("TILES"), Find.WorldGrid.GetDirection8WayFromTo(from.Tile, tile).LabelShort().Named("WAY"), from.Name.Named("PLACE")).Resolve();

    /// <summary>A grade in one word.</summary>
    public static string GradeWord(GroundGrade grade) => (grade switch
    {
        GroundGrade.Rich => "PhobosProspect_Rich".Translate(),
        GroundGrade.Fair => "PhobosProspect_Fair".Translate(),
        GroundGrade.Poor => "PhobosProspect_Poor".Translate(),
        _ => "PhobosProspect_None".Translate(),
    }).Resolve();

    static List<(PlanetTile, string)> Homes()
    {
        PlanetLayer layer = Find.WorldGrid.Surface;
        return Find.Maps.Where(map => map.IsPlayerHome && map.Tile.Valid && map.Tile.Layer == layer).Select(static map => (map.Tile, map.Parent.LabelCap)).ToList();
    }

    public void GoTo(int tile)
    {
        var at = new PlanetTile(tile, Find.WorldGrid.Surface);
        KitGlobe.JumpTo(at);
        Find.WorldSelector.ClearSelection();
        Find.WorldSelector.SelectedTile = at;
    }

    // ---- Estimates (PR13) ----

    public DeskEstimate Estimate
    {
        get
        {
            if (Surveys is not { } surveys || ProspectPicture.Chosen is not { } what) return new DeskEstimate("", null, "PhobosProspect_PickOne".Translate().Resolve());
            if (surveys.Estimating is { } work)
                return new DeskEstimate((work.WantsWork ? work.done <= 0f ? "PhobosProspect_EstimateWaits" : "PhobosProspect_EstimateRuns" : "PhobosProspect_EstimateSums")
                    .Translate((work.What?.Label ?? "?").Named("WHAT"), work.Part.ToStringPercent("F0").Named("PART")).Resolve(), work.Part, null);
            string says = surveys.EstimatesFor(what.Key) is { } made
                ? "PhobosProspect_EstimateMade".Translate(made.by.Named("BY"), ((int)System.Math.Max(0L, Find.TickManager.TicksAbs - made.at)).ToStringTicksToPeriod(allowSeconds: false).Named("AGO"),
                    made.Count.Named("COUNT"), made.Good.Named("GOOD")).Resolve()
                : "PhobosProspect_EstimateNone".Translate(EstimateWork.Needed.ToString("0.#").Named("HOURS")).Resolve();
            return new DeskEstimate(says, null, EstimateOrders.Refusal(surveys));
        }
    }

    public void PressEstimate()
    {
        if (Surveys is not { } surveys || ProspectPicture.Chosen is not { } what) return;
        if (surveys.Estimating != null) surveys.CallOffEstimate();
        else if (EstimateOrders.Refusal(surveys) == null) surveys.Order(what);
    }

    // ---- Sending somebody (PR8, PR10, PR11) ----

    /// <summary>How far out an area may reach, in tiles [A]: 37, 127, 469 and 1,261 tiles of it.</summary>
    public static readonly int[] Sizes = { 3, 6, 12, 20 };

    // The area last picked, kept while the desk is closed. Not saved: an order keeps its own.
    static SurveyArea? area;
    static int size = Sizes[0];
    List<DeskWay> ways = new();
    float waysAt = -99f;
    static (int Centre, int Radius, int Version) saidOf = (-1, 0, -1);
    static string said = "";

    /// <summary>For the start of a game.</summary>
    public static void Forget() => (area, size, saidOf, SurveyChoices.Every, SurveyChoices.ThenHome) = (null, Sizes[0], (-1, 0, -1), false, true);

    public string? Area
    {
        get
        {
            if (area is not { } picked) return null;
            var now = (picked.Centre.tileId, picked.Radius, ProspectPicture.Version);
            if (saidOf == now || Surveys is not { } surveys) return said;
            int land = 0, seen = 0;
            foreach (PlanetTile tile in picked.Tiles)
            {
                if (!GameComponent_PhobosGroundSurveys.Surveyable(tile)) continue;
                land++;
                if (surveys.KnownOf(tile) != GroundKnown.Not) seen++;
            }
            (List<(PlanetTile Tile, string Name)> homes, float away, int home) = (Homes(), 0f, -1);
            for (int i = 0; i < homes.Count; i++)
                if (WorldPlaces.TilesApart(homes[i].Tile, picked.Centre) is var far && (home < 0 || far < away)) (away, home) = (far, i);
            said = "PhobosProspect_AreaSays".Translate(Whereabouts(picked.Centre, away, home < 0 ? null : homes[home]).Named("WHERE"), land.Named("LAND"), seen.Named("SEEN")).Resolve();
            saidOf = now;
            return said;
        }
    }

    public int Size
    {
        get => size;
        set
        {
            size = value;
            if (area is { } picked) SetArea(picked.Centre);
        }
    }

    void SetArea(PlanetTile centre)
    {
        area = new SurveyArea(centre, size);
        waysAt = -99f;
    }

    public void AreaAt(int tile) => SetArea(new PlanetTile(tile, Find.WorldGrid.Surface));

    public void PickArea()
    {
        Find.WorldTargeter.BeginTargeting(target =>
        {
            if (!target.Tile.Valid || target.Tile.Layer != Find.WorldGrid.Surface)
            {
                Messages.Message("PhobosProspect_AreaNoGround".Translate(), MessageTypeDefOf.RejectInput, historical: false);
                return false;
            }
            SetArea(target.Tile);
            return true;
        }, canTargetTiles: true, mouseAttachment: SurveyDeskButton.Icon);
    }

    /// <summary>The picked area's edge on the world map, or a selected caravan's own. Once a frame while the world map shows.</summary>
    public static void DrawArea()
    {
        // One ring at a time: the game works a ring out again whenever its middle changes.
        SurveyArea? shown = Window_SurveyDesk.Sending ? area
            : (Find.WorldSelector.SingleSelectedObject as Caravan)?.GetComponent<WorldObjectComp_PhobosGroundSurvey>()?.Order?.Area;
        if (shown != null) KitGlobe.TileRing(shown.Centre, shown.Radius);
    }

    public bool Every
    {
        get => SurveyChoices.Every;
        set => (SurveyChoices.Every, waysAt) = (value, -99f);
    }

    public bool ThenHome
    {
        get => SurveyChoices.ThenHome;
        set => SurveyChoices.ThenHome = value;
    }

    public IReadOnlyList<DeskWay> Ways
    {
        get
        {
            if (Time.realtimeSinceStartup - waysAt < ReadEvery) return ways;
            waysAt = Time.realtimeSinceStartup;
            return ways = AreaSurveys.Ways.Select(static (way, index) => new DeskWay(index, way.Title, way.Tip, way.For(area).ToList())).ToList();
        }
    }

    public void Send(int way, int id)
    {
        if (area is not { } picked) return;
        AreaSurveys.Ways[way].Send(id, picked);
        waysAt = -99f;
    }

    public void CallOff(int way, int id)
    {
        AreaSurveys.Ways[way].CallOff(id);
        waysAt = -99f;
    }

    public void GoToParty(SurveyParty party) => KitGlobe.JumpTo(party.Where);

    // ---- Survey sheets (PR12) ----

    /// <summary>How often the towns are asked again, in seconds: each has the ground round it gone over.</summary>
    const float AskEvery = 10f;
    List<DeskSheetTown> sheets = new();
    readonly Dictionary<int, (Settlement Town, Map Home)> sheetTowns = new();
    float sheetsAt = -99f;

    public IReadOnlyList<DeskSheetTown> Sheets
    {
        get
        {
            if (Time.realtimeSinceStartup - sheetsAt < AskEvery) return sheets;
            sheetsAt = Time.realtimeSinceStartup;
            sheetTowns.Clear();
            sheets = new List<DeskSheetTown>();
            using (Framework.Debug.PhobosTiming.Measure("survey sheets"))
                foreach ((Settlement town, Map home, float away) in SurveySheets.Towns())
                {
                    sheetTowns[town.ID] = (town, home);
                    (SheetOffer buy, SheetOffer sell) = (SurveySheets.ToBuy(town, home), SurveySheets.ToSell(town, home));
                    sheets.Add(new DeskSheetTown(town.ID, town.LabelCap, "PhobosProspect_SheetTown".Translate(town.Faction.Name.Named("FACTION"), Whereabouts(town.Tile, away, (home.Tile, home.Parent.LabelCap)).Named("WHERE")).Resolve(),
                        town.ExpandingIcon, town.ExpandingIconColor, Says(buy, "PhobosProspect_SheetBuySays"), buy.Refused,
                        Says(sell, "PhobosProspect_SheetSellSays"), sell.Refused));
                }
            return sheets;
        }
    }

    /// <summary>What an offer holds and costs, in words; nothing for one too small to draw up, whose refusal says it all.</summary>
    static string Says(SheetOffer offer, string key) => offer.Refused != null && offer.Tiles.Count < SheetRule.LeastTiles ? ""
        : key.Translate(offer.Tiles.Count.Named("COUNT"), offer.Silver.Named("SILVER")).Resolve() + " " + (offer.Takes is { } takes
            ? "PhobosProspect_SheetCarried".Translate(DataWords.Size(offer.Kilobytes * 8000.0).Named("SIZE"), takes.ToStringTicksToPeriod().Named("TIME")).Resolve() : DataWords.Size(offer.Kilobytes * 8000.0) + ".");

    static SatelliteMailDef SheetOf(bool buying) => buying ? SheetDefOf.PhobosIndustry_BuySurveySheet : SheetDefOf.PhobosIndustry_SellSurveySheet;

    public string SheetCopy(bool buying) => SatelliteMail.QualityWord(SatelliteMail.QualityOf(SheetOf(buying)));

    public void PickSheetCopy(bool buying)
    {
        SatelliteMailDef def = SheetOf(buying);
        Find.WindowStack.Add(new FloatMenu(SatelliteMail.QualitiesOf(def).Select(quality => new FloatMenuOption(
            SatelliteMail.QualityWord(quality).CapitalizeFirst() + ": " + SatelliteMail.QualityDoes(def, quality), () =>
            {
                SatelliteMail.ChooseQuality(def, quality);
                sheetsAt = -99f;
            })).ToList()));
    }

    public void BuySheet(int town)
    {
        if (sheetTowns.TryGetValue(town, out (Settlement Town, Map Home) one)) SurveySheets.Buy(one.Town, one.Home);
        sheetsAt = -99f;
    }

    public void SellSheet(int town)
    {
        if (sheetTowns.TryGetValue(town, out (Settlement Town, Map Home) one)) SurveySheets.Sell(one.Town, one.Home);
        sheetsAt = -99f;
    }

    public void GoToTown(int town)
    {
        if (sheetTowns.TryGetValue(town, out (Settlement Town, Map Home) one)) KitGlobe.JumpTo(new GlobalTargetInfo(one.Town));
    }

    // ---- Satellites (PR17) ----

    public IReadOnlyList<DeskSatellite> Satellites
    {
        get
        {
            ReadSky();
            return satellites;
        }
    }

    public IReadOnlyList<DeskWatcher> Watchers
    {
        get
        {
            ReadSky();
            return watchers;
        }
    }

    public SatellitesShown Shown
    {
        get => SatelliteView.Choice;
        set => SatelliteView.Choose(value);
    }

    void ReadSky()
    {
        if (Time.realtimeSinceStartup - readAt < ReadEvery) return;
        readAt = Time.realtimeSinceStartup;
        satellites = ReconPictures.Cameras().Select(static camera => new DeskSatellite(camera.Satellite.ID, camera.Satellite.LabelCap, camera.Satellite.MapIcon, Over(camera.Satellite),
            camera.MemoryBits > 0 ? (float)(camera.UsedBits / camera.MemoryBits) : 0f, camera.Aboard.Count, camera.Tasks.Count, camera.TurnsLeft, camera.Sweep,
            camera.Working.Select(sense => new DeskSense(sense.sense, sense.Label.CapitalizeFirst(), camera.IsOn(sense.sense))).ToList(), camera.AskRefusal)).ToList();
        watchers = Radio.Recon.Watchers.Known().Select(static one => new DeskWatcher(one.ID, one.LabelCap, one.MapIcon, one.ExpandingIconColor, Over(one))).ToList();
    }

    static string Over(WorldObject up) => !up.Tile.Valid ? "" : Find.WorldGrid[up.Tile] is { WaterCovered: true } ? "PhobosProspect_OverSea".Translate().Resolve()
        : "PhobosProspect_Over".Translate(Find.WorldGrid[up.Tile].PrimaryBiome.label.Named("BIOME")).Resolve();

    static WorldObjectComp_ReconCamera? Camera(int id) => ReconPictures.Cameras().FirstOrDefault(camera => camera.Satellite.ID == id);

    void Again() => readAt = -99f;

    public void GoToSatellite(int id)
    {
        if (Find.WorldObjects.AllWorldObjects.Find(one => one.ID == id) is { } up) KitGlobe.JumpTo(new GlobalTargetInfo(up));
    }

    public void AskCloseLook(int id)
    {
        if (Camera(id) is not { } camera) return;
        camera.AskByHand();
        if (Seen.Wants("industry.survey-desk-ask")) Seen.Note("industry.survey-desk-ask", null, camera.Satellite.Label);
    }

    public void ForgetAsked(int id)
    {
        Camera(id)?.ForgetTasks();
        Again();
    }

    public void Sweep(int id, ReconSweep sweep)
    {
        Camera(id)?.SweepBy(sweep);
        Again();
    }

    public void Switch(int id, ReconSense sense, bool on)
    {
        Camera(id)?.SwitchByHand(sense, on);
        Again();
    }
}
