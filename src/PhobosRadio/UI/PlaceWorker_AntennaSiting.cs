using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The siting preview while placing an antenna or station: its height, the roof over the cell and the
/// local noise. It warns under thick roof and never blocks placement. No coverage ring: distance never
/// decides a contact on one map.
/// </summary>
public class PlaceWorker_AntennaSiting : PlaceWorker
{
    public override void DrawPlaceMouseAttachments(float curX, ref float curY, BuildableDef def, IntVec3 center, Rot4 rot)
    {
        var map = Find.CurrentMap;
        if (map == null || !center.InBounds(map) || def is not ThingDef thingDef) return;
        var rules = RadioRulesDef.Current;
        var height = Height(thingDef);
        var roof = center.GetRoof(map);
        var roofLoss = ObstructionService.RoofLossDb(map, center, rules);
        (double lift, double noise) = NoiseText.At(map, center, thingDef);

        Text.Font = GameFont.Small;
        curY = Line(curX, curY, "PhobosRadio_SitingHeight".Translate(height.ToString("0.#").Named("HEIGHT")), Color.white);
        if (roof == null)
        {
            curY = Line(curX, curY, "PhobosRadio_SitingOpenSky".Translate(), Color.white);
        }
        else
        {
            var colour = roof.isThickRoof ? Color.red : roof.isNatural ? Color.yellow : Color.white;
            curY = Line(curX, curY, "PhobosRadio_SitingRoof".Translate(roof.LabelCap.ToString().Named("ROOF"), roofLoss.ToString("0").Named("LOSS")), colour);
        }
        // Radio 0.158.0: how far the colony lifts the noise here on this antenna's own band, and which machine to blame.
        curY = Line(curX, curY, NoiseText.Line(lift, noise), NoiseText.Colour(lift));
        if (NoiseText.Loudest(map, center, thingDef, lift) is { } loudest) curY = Line(curX, curY, loudest, NoiseText.Colour(lift));
    }

    private static float Height(ThingDef def)
    {
        var antenna = def.GetCompProperties<CompProperties_Antenna>();
        if (antenna != null) return Moving(def) is { } moving ? RadioUpgrades.Figure(moving, RadioUpgrades.HeightMetres, antenna.heightMetres) : antenna.heightMetres;
        var radio = def.GetCompProperties<CompProperties_Radio>();
        return radio?.antennaHeightMetres ?? 0f;
    }

    /// <summary>The very antenna being moved (Radio 0.154.0), whose fitted upgrades make it taller than a new one; null when building one.
    /// The game's install tool places whatever one thing is selected, packed or standing.</summary>
    private static Thing? Moving(ThingDef def) =>
        Find.DesignatorManager.SelectedDesignator is Designator_Install && Find.Selector.SingleSelectedThing?.GetInnerIfMinified() is { } thing && thing.def == def ? thing : null;

    private static float Line(float x, float y, string text, Color colour)
    {
        var previous = GUI.color;
        GUI.color = colour;
        Widgets.Label(new Rect(x, y, 360f, 29f), text);
        GUI.color = previous;
        return y + 24f;
    }
}
