using Phobos.Framework.Interface;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using Phobos.VehicleSystems;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>
/// The foot of a helicopter's engine card on the Systems tab: the tab needs Vehicle Framework, which is not here, so the rows round the weight are the same
/// shared row with made-up figures. The weights are the Hind's, the Ka-52's and the C-27J's real ones.
/// </summary>
public sealed class AircraftScenes : IScenes
{
    /// <summary>The card's width on the tab, and where a row under a system's readings begins.</summary>
    const float Width = 412f, Under = 34f, Edge = 12f;

    public void Add(SceneList scenes)
    {
        Rows(scenes, "aircraft-weight", "What a loaded Hind weighs, of the heaviest it may be", 10898, 12000);
        Rows(scenes, "aircraft-weight-over", "A Ka-52 with every missile and full tanks, over it", 11036, 10800);
        Rows(scenes, "aircraft-weight-widest", "The longest figures: a six-figure aeroplane", 265352, 265352);
    }

    static void Rows(SceneList scenes, string id, string title, double kilograms, double heaviest) =>
        scenes.Part(id, title, new Vector2(Width + 2f * Edge, 4 * PhobosWidgets.FigureRowHeight + 2f * Edge), rect =>
        {
            float y = rect.y + Edge, x = rect.x + Edge + Under, width = Width - Under;
            PhobosWidgets.FigureRow(ref y, x, width, "PhobosVehicleSystems_SysRowRating".Translate(), "maximum continuous");
            PhobosWidgets.FigureRow(ref y, x, width, "PhobosVehicleSystems_SysRowBleed".Translate(), .005f.ToStringPercent("0.#"));
            AircraftWeightRow.Draw(ref y, x, width, kilograms, heaviest);
            PhobosWidgets.FigureRow(ref y, x, width, "PhobosVehicleSystems_SysRowHover".Translate(), 1.15f.ToStringPercent());
        });
}
