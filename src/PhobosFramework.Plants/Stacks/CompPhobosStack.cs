using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Buildings;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.Framework.WorldMap;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A stack: it lets the smoke of the units near it go at its own height (Framework 0.1046.0, slice hm-s12.2; docs/development/machines-and-chemistry/tall-things.md,
/// HM413 to HM416). Its height is its <see cref="CompProperties_PhobosHeight"/>'s, and its smoke leaves at that comp's top. An upgrade with the figure
/// <c>smokePasses</c> is a scrubber: the share of the smoke that still gets out.
/// </summary>
public class CompProperties_PhobosStack : CompProperties
{
    /// <summary>How wide its mouth is, in cells: the size of the puffs that leave it.</summary>
    public float mouth = 0.6f;

    public CompProperties_PhobosStack() => compClass = typeof(CompPhobosStack);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (parentDef.GetCompProperties<CompProperties_PhobosHeight>() == null) yield return "CompProperties_PhobosStack needs a CompProperties_PhobosHeight: a stack is its height";
        if (parentDef.rotatable) yield return "a stack is drawn standing, and must not turn: its smoke leaves at the top of its picture";
    }
}

/// <summary>A stack on a map. Which units it serves is worked out by <see cref="MapComponent_PhobosStacks"/>, and never saved.</summary>
public class CompPhobosStack : ThingComp, IPhobosSmokeTop
{
    /// <summary>The upgrade figure of a scrubber: the share of the smoke it lets by.</summary>
    public const string PassesFigure = "smokePasses";

    /// <summary>The units it serves now, set by the map's look.</summary>
    internal readonly List<PlantMapLooks> Serves = new();

    public CompProperties_PhobosStack Props => (CompProperties_PhobosStack)props;
    public double Metres => TallThings.Of(parent);
    /// <summary>The share of the smoke that leaves it, 1 with no scrubber.</summary>
    public double Passes => UpgradeView.Now(parent).Figure(PassesFigure, 1f);
    /// <summary>What leaves it now, for an aerial at its top (Framework 0.1063.0).</summary>
    public double SmokeNow
    {
        get
        {
            double sum = 0;
            for (int i = 0; i < Serves.Count; i++) sum += StackRule.Smoke(Serves[i].SmokePuffs);
            return sum <= 0 ? 0 : sum * Passes;
        }
    }
    /// <summary>Where its smoke leaves it, from its middle.</summary>
    public Vector3 Mouth => TallThings.InPicture(parent, parent.GetComp<CompPhobosHeight>()?.Top ?? Vector3.zero);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapRegistry<CompPhobosStack>.Add(parent.Map, this);
        MapComponent_PhobosStacks.For(parent.Map)?.LookSoon();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<CompPhobosStack>.Remove(map, this);
        foreach (PlantMapLooks unit in Serves) unit.Stack = null;
        Serves.Clear();
        MapComponent_PhobosStacks.For(map)?.LookSoon();
    }

    public override string CompInspectStringExtra()
    {
        var text = new StringBuilder();
        if (Serves.Count == 0) text.Append("PhobosStack_ServesNone".Translate(StackRule.Reach.Named("CELLS")).Resolve());
        else
        {
            text.Append("PhobosStack_Serves".Translate(Serves.Select(static unit => unit.PlainName).ToCommaList(useAnd: true).Named("UNITS")).Resolve());
            double at = Serves.Average(unit => unit.GroundShare);
            text.AppendLine();
            text.Append(Plumes.Watch?.CarriedTo(parent.Map.Tile) is { } way
                ? "PhobosStack_LandsAway".Translate(((float)at).ToStringPercent("F0").Named("SHARE"), WorldPlaces.Compass(way).Named("SIDE")).Resolve()
                : "PhobosStack_Lands".Translate(((float)at).ToStringPercent("F0").Named("SHARE")).Resolve());
            if (Passes < 1)
            {
                text.AppendLine();
                text.Append("PhobosStack_Scrubs".Translate(((float)(1 - Passes)).ToStringPercent("F0").Named("SHARE")).Resolve());
            }
            // The plume that is seen from furthest off gives the works away.
            if (Plumes.Watch?.InspectLine(Serves.MaxBy(static unit => ((IPhobosPlume)unit).RiseMetres)!) is { } seen)
            {
                text.AppendLine();
                text.Append(seen);
            }
        }
        return text.ToString();
    }

    public override void PostDrawExtraSelectionOverlays()
    {
        base.PostDrawExtraSelectionOverlays();
        GenDraw.DrawRadiusRing(parent.Position, StackRule.Reach);
        foreach (PlantMapLooks unit in Serves) GenDraw.DrawLineBetween(parent.TrueCenter(), unit.Unit.TrueCenter());
    }
}

/// <summary>Open sky only. Shows how far it reaches, and a line to each unit it would serve.</summary>
public class PlaceWorker_PhobosStack : RimWorld.PlaceWorker_NotUnderRoof
{
    public override void DrawGhost(ThingDef def, IntVec3 center, Rot4 rot, Color ghostCol, Thing? thing = null)
    {
        base.DrawGhost(def, center, rot, ghostCol, thing);
        GenDraw.DrawRadiusRing(center, StackRule.Reach);
        Vector3 from = GenThing.TrueCenter(center, rot, def.size, AltitudeLayer.MetaOverlays.AltitudeFor());
        foreach (IPhobosPlume plume in Plumes.On(Find.CurrentMap))
            if (plume is PlantMapLooks { Smokes: true } unit && MapComponent_PhobosStacks.Cells(unit.Unit.TrueCenter(), from) <= StackRule.Reach) GenDraw.DrawLineBetween(from, unit.Unit.TrueCenter());
    }
}
