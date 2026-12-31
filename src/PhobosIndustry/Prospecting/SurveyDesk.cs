using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Places;
using Phobos.Industry.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Recon;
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
        string where = home is not { } from ? "PhobosProspect_WhereNoHome".Translate().Resolve()
            : away < 0.5f ? "PhobosProspect_WhereHere".Translate(from.Name.Named("PLACE")).Resolve()
            : "PhobosProspect_Where".Translate(away.ToString("0").Named("TILES"), Find.WorldGrid.GetDirection8WayFromTo(from.Tile, tile).LabelShort().Named("WAY"), from.Name.Named("PLACE")).Resolve();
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
