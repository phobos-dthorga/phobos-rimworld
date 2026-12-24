using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The preview while placing a missile launcher or its fire-control radar (Radio 0.551.0; docs/development/radar-and-air-defence.md, RD37):
/// the radars' rings and a line to each partner in reach, green; for a launcher no radar reaches, a red line to the nearest of its own kind.
/// Partners still planned or being built count, so a whole battery can be laid out at once. It never blocks placement.
/// <para>Cost: only while one is being placed; a few short lists of things by Def a frame.</para>
/// </summary>
public class PlaceWorker_Battery : PlaceWorker
{
    private static readonly List<Thing> partners = new();

    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        Map map = Find.CurrentMap;
        if (map == null) return;
        Vector3 from = GenThing.TrueCenter(center, rot, def.size, AltitudeLayer.MetaOverlays.AltitudeFor());
        if (def.GetCompProperties<CompProperties_FireControlRadar>() is { } radar)
        {
            Ring(center, radar.linkCells);
            Gather(map, BatteryKinds.Launchers(radar.system));
            foreach (Thing launcher in partners)
                if (launcher.Position.InHorDistOf(center, radar.linkCells)) GenDraw.DrawLineBetween(from, launcher.TrueCenter(), SimpleColor.Green);
        }
        else if (def.GetCompProperties<CompProperties_SamLauncher>() is { } own)
        {
            Gather(map, BatteryKinds.Controls(own.system));
            Thing? nearest = null;
            bool reached = false;
            foreach (Thing control in partners)
            {
                CompFireControlRadar? built = control.TryGetComp<CompFireControlRadar>();
                float link = built?.LinkCells ?? (control.def.entityDefToBuild as ThingDef)?.GetCompProperties<CompProperties_FireControlRadar>()?.linkCells ?? 0f;
                bool everywhere = built?.ReachesWholeMap == true;
                if (!everywhere) Ring(control.Position, link);
                if (everywhere || center.InHorDistOf(control.Position, link))
                {
                    reached = true;
                    GenDraw.DrawLineBetween(from, control.TrueCenter(), SimpleColor.Green);
                }
                else if (nearest == null || center.DistanceToSquared(control.Position) < center.DistanceToSquared(nearest.Position)) nearest = control;
            }
            if (!reached && nearest != null) GenDraw.DrawLineBetween(from, nearest.TrueCenter(), SimpleColor.Red);
        }
        partners.Clear();
    }

    private static void Ring(IntVec3 centre, float cells)
    {
        if (cells > 0f && cells < GenRadial.MaxRadialPatternRadius) GenDraw.DrawRadiusRing(centre, cells);
    }

    /// <summary>The player's things of these kinds on the map, standing, planned or being built.</summary>
    private static void Gather(Map map, List<ThingDef> kinds)
    {
        partners.Clear();
        foreach (ThingDef kind in kinds)
        {
            Add(map, kind);
            Add(map, kind.blueprintDef);
            Add(map, kind.frameDef);
        }
    }

    private static void Add(Map map, ThingDef? def)
    {
        if (def == null) return;
        foreach (Thing thing in map.listerThings.ThingsOfDef(def))
            if (thing.Faction == Faction.OfPlayer) partners.Add(thing);
    }
}
