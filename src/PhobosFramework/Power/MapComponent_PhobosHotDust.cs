using System;
using System.Collections.Generic;
using Phobos.Framework.Gases;
using Phobos.Framework.Health;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Power;

[DefOf]
public static class RadioisotopeDefOf
{
    public static ThingDef PhobosFramework_Filth_RadioisotopeDust = null!;

    static RadioisotopeDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(RadioisotopeDefOf));
}

/// <summary>
/// The dust of a cracked radioisotope capsule, and whoever is in it (Framework 0.441.0; docs/development/rtg.md). Four times an hour it asks the
/// game's own list whether the map has any such dust, which is all it costs a map without; with some, it gives each person and animal on or beside
/// it a dose through <see cref="RadiationDoses"/>, less what their mask keeps out. Nothing is saved: the dust is.
/// </summary>
public sealed class MapComponent_PhobosHotDust : MapComponent
{
    const int PassTicks = 625;

    readonly Dictionary<Pawn, int> layersRound = new();

    public MapComponent_PhobosHotDust(Map map) : base(map) { }

    public override void MapComponentTick()
    {
        if ((Find.TickManager.TicksGame + map.uniqueID) % PassTicks != 0) return;
        List<Thing> dust = map.listerThings.ThingsOfDef(RadioisotopeDefOf.PhobosFramework_Filth_RadioisotopeDust);
        if (dust.Count == 0 || !RadiationDoses.Active) return;
        layersRound.Clear();
        for (int i = 0; i < dust.Count; i++)
        {
            int layers = dust[i] is Filth filth ? Math.Max(1, filth.thickness) : 1;
            foreach (IntVec3 cell in CellRect.CenteredOn(dust[i].Position, 1))
            {
                if (!cell.InBounds(map)) continue;
                List<Thing> things = cell.GetThingList(map);
                for (int t = 0; t < things.Count; t++)
                {
                    if (things[t] is Pawn { Dead: false } pawn && pawn.RaceProps.IsFlesh)
                        layersRound[pawn] = (layersRound.TryGetValue(pawn, out int before) ? before : 0) + layers;
                }
            }
        }
        foreach (KeyValuePair<Pawn, int> entry in layersRound)
        {
            float breathed = entry.Key.RaceProps.Humanlike ? MaskFactor.Filtered(entry.Key) : 1f;
            float grays = (float)RadioisotopeRule.Grays(entry.Value, breathed, PassTicks / (double)GenDate.TicksPerHour);
            if (RadiationDoses.Give(entry.Key, grays, "radioisotope dust") && Seen.Wants("framework.radioisotope.dose", entry.Key))
                Seen.Note("framework.radioisotope.dose", entry.Key, grays.ToString("0.000") + " Gy");
        }
        layersRound.Clear();
    }
}
