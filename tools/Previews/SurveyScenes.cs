using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Prospecting;
using Phobos.Industry.Rules;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>The survey desk over made-up ground: the places and figures are the scene's own, the words and the drawing the mod's. Resources wear plain squares, since the ores' pictures are the game's.</summary>
public sealed class SurveyScenes : IScenes
{
    public void Add(SceneList scenes)
    {
        scenes.Window("survey-desk-finds", "The survey desk: where silver was found", () => Open(Window_SurveyDesk.Page.Finds, "o3"));
        scenes.Window("survey-desk-empty", "The survey desk: nothing chosen yet", () => Open(Window_SurveyDesk.Page.Finds, ""));
        scenes.Window("survey-desk-next", "The survey desk: where to look next", () => Open(Window_SurveyDesk.Page.Next, "o3"));
        scenes.Window("survey-desk-send", "The survey desk: sending somebody over an area", () => Open(Window_SurveyDesk.Page.Send, "o3"));
        scenes.Window("survey-desk-send-empty", "The survey desk: no area picked yet", () => Open(Window_SurveyDesk.Page.Send, "", area: false));
        scenes.Window("survey-desk-next-estimating", "The survey desk: an estimate in the making", () => Open(Window_SurveyDesk.Page.Next, "o3", working: true));
        scenes.Window("survey-desk-sheets", "The survey desk: survey sheets of towns", () => Open(Window_SurveyDesk.Page.Sheets, "o3"));
        scenes.Window("survey-desk-satellites", "The survey desk: the recon satellites", () => Open(Window_SurveyDesk.Page.Satellites, "o3"));
    }

    static Window_SurveyDesk Open(Window_SurveyDesk.Page page, string chosen, bool area = true, bool working = false)
    {
        Window_SurveyDesk.Show(page);
        return new Window_SurveyDesk(new Desk { Chosen = chosen, Picked = area, Estimating = working });
    }

    sealed class Desk : ISurveyDesk
    {
        static readonly string[] Names = { "Brown coal", "Hard coal", "Gold", "Silver", "Steel", "Plasteel", "Uranium", "Jade", "Components", "Iron ore", "Copper ore", "Salt", "Sulphur", "Tin ore", "Bauxite", "Nickel ore" };

        public IReadOnlyList<SurveyThing> Things { get; } = Names.Select(static (name, i) => new SurveyThing("o" + i, name, BaseContent.WhiteTex, new Color(.4f + .15f * (i % 4), .45f + .12f * (i / 4), .9f - .1f * (i % 5)))).ToList();
        public string Chosen { get; init; } = "";
        public void Choose(string key) { }
        public bool OnMap { get; set; } = true;
        public bool Working => false;
        public (int Surveyed, int Looked) Known => (1041, 2260);

        static string Where(int tiles, string way) => "PhobosProspect_Where".Translate(tiles.Named("TILES"), way.Named("WAY"), "Amber Anchorage".Named("PLACE")).Resolve();
        static string Ground(string biome, string hills) => "PhobosProspect_Ground".Translate(biome.Named("BIOME"), hills.Named("HILLS")).Resolve().CapitalizeFirst();
        static string Exact(string share, int lumps) => "PhobosProspect_ExactOre".Translate(share.Named("SHARE"), lumps.Named("LUMPS")).Resolve();
        static string Deep(string units) => "PhobosProspect_ExactDeep".Translate(units.Named("UNITS")).Resolve();

        public (IReadOnlyList<SurveyRow> Rows, int All) Finds(SurveyOrder order)
        {
            var rows = new List<SurveyRow>
            {
                new(1, Where(23, "northeast"), Ground("boreal forest", "mountainous"), Exact("31%", 24), GroundGrade.Rich, ProspectMark.Known, true),
                new(2, Where(9, "west"), Ground("temperate forest", "large hills"), "PhobosProspect_SaysLooked".Translate().Resolve(), GroundGrade.Rich, ProspectMark.Known, false),
                new(3, Where(4, "south"), Ground("temperate forest", "small hills"), "PhobosProspect_ExactMined".Translate("38%".Named("SHARE")).Resolve() + "; " + Deep("1,800") + "; " + Exact("12%", 6), GroundGrade.Fair, ProspectMark.Known, true),
                new(4, Where(112, "northwest"), Ground("arid shrubland", "flat"), "PhobosProspect_SaysLooked".Translate().Resolve(), GroundGrade.Poor, ProspectMark.Known, false),
            };
            for (int i = 0; i < 20; i++) rows.Add(rows[i % 4]);
            return (rows, 318);
        }

        public (IReadOnlyList<SurveyRow> Rows, int All) Next(SurveyOrder order)
        {
            string could = "PhobosProspect_SaysCould".Translate().Resolve();
            string guess = "PhobosProspect_SaysEstimate".Translate(SurveyDeskWords.Rich.Named("GRADE"), "71%".Named("SURE")).Resolve();
            var rows = new List<SurveyRow>
            {
                new(5, Where(8, "west"), Ground("temperate forest", "large hills"), guess, GroundGrade.Rich, ProspectMark.Estimate, false),
                new(6, Where(14, "north"), Ground("boreal forest", "mountainous"), could, GroundGrade.None, ProspectMark.Could, false),
                new(7, Where(17, "northeast"), Ground("boreal forest", "mountainous"), could, GroundGrade.None, ProspectMark.Could, false),
            };
            return (rows, rows.Count);
        }

        public void GoTo(int tile) { }

        public bool Estimating { get; init; }
        public DeskEstimate Estimate => Estimating
            ? new DeskEstimate("PhobosProspect_EstimateRuns".Translate("silver".Named("WHAT"), "42%".Named("PART")).Resolve(), .42f, null)
            : new DeskEstimate("PhobosProspect_EstimateMade".Translate("Vesna".Named("BY"), "3 days".Named("AGO"), 1204.Named("COUNT"), 163.Named("GOOD")).Resolve(), null, "PhobosProspect_EstimateNoBench".Translate().Resolve());
        public void PressEstimate() { }

        public string SheetCopy(bool buying) => (buying ? "PhobosRadioQuality_Normal" : "PhobosRadioQuality_Full").Translate().Resolve();
        public void PickSheetCopy(bool buying) { }
        static string Carried(int tiles, float times, string time) => " " + "PhobosProspect_SheetCarried".Translate(DataWords.Size(SheetRule.Kilobytes(tiles, times) * 8000.0).Named("SIZE"), time.Named("TIME")).Resolve();
        static string Buys(int tiles) => "PhobosProspect_SheetBuySays".Translate(tiles.Named("COUNT"), SheetRule.Silver(tiles, SheetRule.BuyTile).Named("SILVER")).Resolve() + Carried(tiles, 1f, "4.3 hours");
        static string Sells(int tiles) => "PhobosProspect_SheetSellSays".Translate(tiles.Named("COUNT"), SheetRule.Silver(tiles, SheetRule.SellTile, 1.3334f).Named("SILVER")).Resolve() + Carried(tiles, 4f, "6.1 hours");
        static string Town(string faction, int tiles, string way) => "PhobosProspect_SheetTown".Translate(faction.Named("FACTION"), Where(tiles, way).Named("WHERE")).Resolve();

        public IReadOnlyList<DeskSheetTown> Sheets { get; } = new[]
        {
            new DeskSheetTown(1, "Mirefold", Town("The Salt Compact", 6, "north"), BaseContent.WhiteTex, new Color(.4f, .7f, .9f), Buys(60), null, Sells(41), null),
            new DeskSheetTown(2, "Old Carrow", Town("The Harrow League", 14, "east"), BaseContent.WhiteTex, new Color(.9f, .7f, .3f), Buys(22), "PhobosProspect_SheetSilver".Translate(264.Named("SILVER")).Resolve(),
                "", "PhobosProspect_SheetNoSilver".Translate().Resolve()),
            new DeskSheetTown(3, "Thistle Reach", Town("Union of the Eastern Vale", 31, "southwest"), BaseContent.WhiteTex, new Color(.6f, .9f, .5f), Buys(18), "PhobosProspect_SheetCold".Translate("Union of the Eastern Vale".Named("FACTION")).Resolve(),
                "", "PhobosProspect_SheetNothingToSell".Translate().Resolve()),
        };
        public void BuySheet(int town) { }
        public void SellSheet(int town) { }
        public void GoToTown(int town) { }

        static string Over(string biome) => "PhobosProspect_Over".Translate(biome.Named("BIOME")).Resolve();
        static readonly Texture2D Recon = KitIcons.Get("Phobos/Radio/Satellites/Recon");

        public IReadOnlyList<DeskSatellite> Satellites { get; } = new[]
        {
            new DeskSatellite(1, "DO-27", Recon, Over("temperate forest"), .34f, 6, 2, 5, ReconSweep.Standard, new[] { new DeskSense(ReconSense.Light, "Camera", true) }, null),
            new DeskSatellite(2, "DO-31", Recon, "PhobosProspect_OverSea".Translate().Resolve(), .93f, 21, 0, 0, ReconSweep.Broad, new[]
            {
                new DeskSense(ReconSense.Light, "Camera", true), new DeskSense(ReconSense.Heat, "Heat camera", false), new DeskSense(ReconSense.Radar, "Imaging radar", true),
            }, "PhobosRadioRecon_AskDead".Translate().Resolve()),
        };

        public IReadOnlyList<DeskWatcher> Watchers { get; } = new[]
        {
            new DeskWatcher(3, "Salt Compact recon satellite 4", Recon, new Color(.95f, .3f, .25f), Over("desert")),
            new DeskWatcher(4, "The Harrow League recon satellite 11", Recon, new Color(.95f, .3f, .25f), "PhobosProspect_OverSea".Translate().Resolve()),
        };

        public SatellitesShown Shown { get; set; } = SatellitesShown.Recon;
        public void GoToSatellite(int id) { }
        public void AskCloseLook(int id) { }
        public void ForgetAsked(int id) { }
        public void Sweep(int id, ReconSweep sweep) { }
        public void Switch(int id, ReconSense sense, bool on) { }

        public bool Picked { get; init; } = true;
        public string? Area => Picked ? "PhobosProspect_AreaSays".Translate(Where(38, "northeast").Named("WHERE"), 397.Named("LAND"), 41.Named("SEEN")).Resolve() : null;
        public int Size { get; set; } = 12;
        public void PickArea() { }
        public void AreaAt(int tile) { }
        public bool Every { get; set; }
        public bool ThenHome { get; set; } = true;
        public void Send(int way, int id) { }
        public void CallOff(int way, int id) { }
        public void GoToParty(SurveyParty party) { }

        static SurveyParty Party(int id, string name, Texture2D icon, string says, string? refused = null, bool on = false) => new(id, name, icon, Color.white, says, refused, on, default);

        public IReadOnlyList<DeskWay> Ways => new[]
        {
            new DeskWay(0, "PhobosProspect_WayCaravans".Translate(), "PhobosProspect_WayCaravansTip".Translate(6.Named("NEEDED")).Resolve(), new[]
            {
                Party(1, "D'thorga's Amber Squad #1", BaseContent.WhiteTex, Picked ? "PhobosProspect_PlanCaravan".Translate("2.4".Named("WAY"), "11".Named("DAYS"), "14.2 days".Named("FOOD")).Resolve() : ""),
                Party(2, "Twik's prospectors", BaseContent.WhiteTex, "PhobosProspect_AreaOnWay".Translate("gold".Named("WHAT"), 7.Named("COUNT")).Resolve(), on: true),
                Party(3, "The salt road caravan", BaseContent.WhiteTex, "", "PhobosIndustry_SurveyNobody".Translate(6.Named("NEEDED"), 3.Named("BEST")).Resolve()),
            }),
            new DeskWay(1, "PhobosSurveyFlight_Way".Translate(), "PhobosSurveyFlight_WayTip".Translate(2.Named("TILES")).Resolve(), new[]
            {
                Party(4, "Audeamus", BaseContent.WhiteTex, Picked ? "PhobosSurveyFlight_Part".Translate(3.Named("PASSES"), 5.Named("ALL"), "6 hours".Named("TIME")).Resolve() : ""),
                Party(5, "Old Kestrel", BaseContent.WhiteTex, "", Picked ? "PhobosProspect_FlightNobody".Translate(6.Named("NEEDED")).Resolve() : null),
            }),
            new DeskWay(2, "PhobosRadioRecon_RegionWay".Translate(), "PhobosRadioRecon_RegionWayTip".Translate(), new[]
            {
                Party(6, "DO-27", Recon, Picked ? "PhobosRadioRecon_RegionPlan".Translate(356.Named("TILES"), "375".Named("SIZE")).Resolve() + " " + "PhobosRadioRecon_RegionByDay".Translate().Resolve() : ""),
                Party(7, "DO-31", Recon, "PhobosRadioRecon_RegionLeft".Translate(112.Named("LEFT"), 356.Named("ALL")).Resolve(), on: true),
            }),
        };
    }

    static class SurveyDeskWords
    {
        public static string Rich => "PhobosProspect_Rich".Translate().Resolve();
    }
}
