using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>Names each yard whose coal is close to smouldering, or does (HM256). Builders began turning it well before: the alert means nobody has found the time. Presentation only.</summary>
public class Alert_PhobosHeapWarm : Alert_PhobosNamed
{
    public Alert_PhobosHeapWarm() : base("PhobosYard_AlertWarm".Translate()) { }

    protected override TaggedString Intro => "PhobosYard_AlertWarmDesc".Translate();
    protected override int RecheckTicks => 250;

    protected override void Collect()
    {
        foreach (Map map in Find.Maps)
        {
            IReadOnlyList<CompPhobosHeap> heaps = MapRegistry<CompPhobosHeap>.On(map);
            for (int i = 0; i < heaps.Count; i++)
            {
                if (heaps[i].parent.Faction != Faction.OfPlayer) continue;
                foreach (HeapBay bay in heaps[i].Bays)
                {
                    if (!heaps[i].WantsTurning(bay) || (!bay.smoulders && bay.warmed < HeapRule.AlertAt)) continue;
                    string line = "PhobosYard_AlertWarmLine".Translate(heaps[i].parent.LabelShortCap.Named("YARD"), heaps[i].WarmWords(bay).Named("TROUBLE")).Resolve();
                    if (!map.mapPawns.FreeColonistsSpawned.Any(static pawn => pawn.workSettings?.WorkIsActive(WorkTypeDefOf.Construction) == true))
                        line += " " + "PhobosYard_AlertNoBuilders".Translate().Resolve();
                    Name(heaps[i].parent, line);
                }
            }
        }
    }
}
