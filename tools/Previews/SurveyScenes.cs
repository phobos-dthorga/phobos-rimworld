using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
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
        scenes.Window("survey-desk-satellites", "The survey desk: the recon satellites", () => Open(Window_SurveyDesk.Page.Satellites, "o3"));
    }

    static Window_SurveyDesk Open(Window_SurveyDesk.Page page, string chosen)
    {
        Window_SurveyDesk.Show(page);
        return new Window_SurveyDesk(new Desk { Chosen = chosen });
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

        public (IReadOnlyList<SurveyRow> Rows, int All) Finds(SurveyOrder order)
        {
            var rows = new List<SurveyRow>
            {
                new(1, Where(23, "northeast"), Ground("boreal forest", "mountainous"), Exact("31%", 24), GroundGrade.Rich, ProspectMark.Known, true),
                new(2, Where(9, "west"), Ground("temperate forest", "large hills"), "PhobosProspect_SaysLooked".Translate().Resolve(), GroundGrade.Rich, ProspectMark.Known, false),
                new(3, Where(4, "south"), Ground("temperate forest", "small hills"), Exact("12%", 6), GroundGrade.Fair, ProspectMark.Known, true),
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
    }

    static class SurveyDeskWords
    {
        public static string Rich => "PhobosProspect_Rich".Translate().Resolve();
    }
}
