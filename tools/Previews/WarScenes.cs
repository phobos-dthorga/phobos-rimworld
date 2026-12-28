using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using Phobos.Radio.UI;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>The table of the tensions window by itself, since its window needs a world. The factions and their figures are made up; the words are the mods' own.</summary>
public sealed class WarScenes : IScenes
{
    public void Add(SceneList scenes) => scenes.Part("war-tensions", "Tensions between neighbours, with the lines of a missile boat", new Vector2(924f, 330f), rect => Table().Draw(rect, Rows()));

    static WarTensionTable table;

    static WarTensionTable Table() => table ??= new WarTensionTable("PhobosRadioWar_TensionsPair".Translate(), new[]
    {
        Column("Total"), Column("Border"), Column("Hunger"), Column("Losses"), Column("Faith"), Column("Goodwill"), Column("Pact"), Column("Arms"),
    }, Column("Standing"));

    static (string, string) Column(string name) => (("PhobosRadioWar_Tensions" + name).Translate().Resolve(), "");

    static List<WarTensionRow> Rows()
    {
        NamedArgument boat = "DTV Audeamus".Named("BOAT"), times = "2".Named("TIMES");
        return new List<WarTensionRow>
        {
            Row("Anlium / New Amber Eyrie", "Deterred", KitColours.Good, ("PhobosRadioWar_DeterredLine".Translate(boat, times).Resolve(), "", KitColours.Good), .71, .28, .03, .20, .10, .00, .00, .10),
            Row("The Union of the Long Salt Flats / New Amber Eyrie", "Threat", KitColours.Bad, ("PhobosRadioWar_DeterredFound".Translate(boat).Resolve(), "", KitColours.Bad), .62, .30, .00, .12, .00, .10, .00, .10),
            Row("Harrow / New Amber Eyrie", "Colony", Color.white, ("PhobosRadioWar_DeterredEmpty".Translate(boat).Resolve(), "", KitColours.Caution), .35, .20, .00, .00, .00, .10, .00, .05),
            Row("The Cannibal Lineup / Ryumon Protectorate", "WouldBegin", KitColours.Bad, null, .75, .30, .05, .30, .10, .00, .00, .00),
            Row("Anlium / Hinistia", "NoHope", KitColours.Caution, null, .53, .23, .00, .30, .00, .00, .00, .00),
        };
    }

    static WarTensionRow Row(string names, string standing, Color colour, (string, string, Color)? line, params double[] figures)
    {
        var row = new WarTensionRow { Names = names, Standing = (("PhobosRadioWar_Standing" + standing).Translate(), "", colour), Line = line };
        foreach (double figure in figures) row.Cells.Add((figure.ToString("0.00"), figure <= 0 ? KitColours.Quiet : Color.white));
        return row;
    }
}
