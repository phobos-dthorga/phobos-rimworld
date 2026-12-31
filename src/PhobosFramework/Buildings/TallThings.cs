using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Effects;
using Phobos.Framework.Environment;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Buildings;

/// <summary>
/// A comp whose building stands to a height in metres (Framework 0.1020.0, slice hm-s12.1; docs/development/machines-and-chemistry/tall-things.md,
/// HM410 and HM411). A radio mast answers with the figure its radio already works by, so no thing has two heights. The comp calls
/// <see cref="TallThings.Join"/> as it spawns and <see cref="TallThings.Leave"/> as it goes.
/// </summary>
public interface IPhobosTall
{
    /// <summary>The building that stands there.</summary>
    Thing TallThing { get; }
    /// <summary>How high its top is above its own ground now, in metres: with its upgrades, without the hills under it.</summary>
    double TallMetres { get; }
}

/// <summary>What a Def says of the height of what it builds, before any is built (Framework 0.1020.0): a comp's properties whose comp is an
/// <see cref="IPhobosTall"/>.</summary>
public interface IPhobosTallProps
{
    /// <summary>Its height as built, in metres, with no upgrade; 0 or less where this one has none.</summary>
    double TallMetres { get; }
}

/// <summary>
/// The tall things on each map, and how tall a building or a Def is (Framework 0.1020.0): read by the aircraft that fly over them, by whoever may see
/// a works from far, and by the lamps. A thing nobody has given a height has none, and counts as 0. Derived, never saved.
/// </summary>
public static class TallThings
{
    /// <summary>Raised when a tall building stands on a map, also as a saved one loads (Framework 0.1021.0).</summary>
    public static event System.Action<IPhobosTall>? Joined;

    /// <summary>Call from PostSpawnSetup. Only buildings are listed: a mast on a vehicle or in a pack stands nowhere.</summary>
    public static void Join(IPhobosTall tall)
    {
        if (tall.TallThing is not Building { Spawned: true } building) return;
        MapRegistry<IPhobosTall>.Add(building.Map, tall);
        Joined?.Invoke(tall);
    }

    /// <summary>Call from PostDeSpawn, with the map it is leaving.</summary>
    public static void Leave(IPhobosTall tall, Map? map) => MapRegistry<IPhobosTall>.Remove(map, tall);

    /// <summary>Everything with a height on this map. Do not change the list while walking it.</summary>
    public static IReadOnlyList<IPhobosTall> On(Map? map) => MapRegistry<IPhobosTall>.On(map);

    /// <summary>How tall this thing stands now, metres; 0 for one with no height.</summary>
    public static double Of(Thing thing)
    {
        double metres = 0;
        if (thing is not ThingWithComps { AllComps: { } comps }) return metres;
        foreach (ThingComp comp in comps) if (comp is IPhobosTall tall && tall.TallMetres > metres) metres = tall.TallMetres;
        return metres;
    }

    /// <summary>How tall what this Def builds would stand, metres; 0 for one with no height.</summary>
    public static double Of(ThingDef def)
    {
        double metres = 0;
        foreach (CompProperties comp in def.comps) if (comp is IPhobosTallProps tall && tall.TallMetres > metres) metres = tall.TallMetres;
        return metres;
    }

    /// <summary>Where a point of a building's picture is drawn, as a world offset from the building's centre: <paramref name="inPicture"/> is that point
    /// from the picture's middle, in cells, with the building facing north. It turns with a picture that turns.</summary>
    public static Vector3 InPicture(Thing thing, Vector3 inPicture)
    {
        Graphic graphic = thing.Graphic;
        return graphic.DrawOffset(thing.Rotation) + (graphic.ShouldDrawRotated ? inPicture.RotatedBy(thing.Rotation) : inPicture);
    }
}

/// <summary>
/// How tall a building stands, in metres (Framework 0.1020.0, slice hm-s12.1, HM410): one line on a Def, ours or another author's. Aircraft pass over
/// it higher and will not run in low through it, and from 30 m it carries red lights in the dark and in fog (HM412), at its top and part way up the
/// tallest. An upgrade with the figure <c>heightMetres</c> makes it taller. A radio mast needs none of this: it has its height already, and a Def that
/// gives it a second is a config error.
/// </summary>
public class CompProperties_PhobosHeight : CompProperties, IPhobosTallProps
{
    /// <summary>How high its top is above the ground, metres.</summary>
    public float metres;
    /// <summary>Where its top is drawn, in cells from the middle of its picture (x east, z north, facing north): where its red light stands.</summary>
    public Vector3 top;
    /// <summary>Where its top is drawn once an upgrade has made it taller, for one that then has a taller picture (Framework 0.1046.0); none, and it stays.</summary>
    public Vector3? tallerTop;

    public CompProperties_PhobosHeight() => compClass = typeof(CompPhobosHeight);

    double IPhobosTallProps.TallMetres => metres;

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (metres <= 0f) yield return "CompProperties_PhobosHeight needs its metres above 0";
        if (parentDef.comps.Any(other => other != this && other is IPhobosTallProps { TallMetres: > 0 }))
            yield return "CompProperties_PhobosHeight gives a second height to a thing that has one: a radio mast, a dish or a radar keeps its own";
    }

    /// <summary>Its height on the information card: as it stands, or as it would be built.</summary>
    public override IEnumerable<StatDrawEntry> SpecialDisplayStats(StatRequest req)
    {
        foreach (StatDrawEntry entry in base.SpecialDisplayStats(req)) yield return entry;
        double now = req.HasThing ? TallThings.Of(req.Thing) : metres;
        if (req.HasThing && Seen.Wants("framework.height-card", req.Thing, req.Thing.def.defName))
            Seen.Note("framework.height-card", req.Thing, variant: req.Thing.def.defName, values: new[] { new KeyValuePair<string, double>("metres", now) });
        yield return new StatDrawEntry(StatCategoryDefOf.Building, "PhobosHeight_Label".Translate(), "PhobosHeight_Metres".Translate(now.ToString("0").Named("METRES")),
            "PhobosHeight_Desc".Translate(), 2100);
    }
}

/// <summary>A building with a height (Framework 0.1020.0). Cost: one look at the sky's light each 250 ticks, and only at 30 m or taller.</summary>
public class CompPhobosHeight : ThingComp, IPhobosTall, ISteadyLook
{
    /// <summary>The upgrade figure that makes a building taller, in metres: the same one a radio mast's taller tower carries.</summary>
    public const string HeightFigure = "heightMetres";

    public CompProperties_PhobosHeight Props => (CompProperties_PhobosHeight)props;

    Thing IPhobosTall.TallThing => parent;

    public double TallMetres => UpgradeView.Now(parent).Figure(HeightFigure, Props.metres);

    /// <summary>Where its top is drawn as it stands now, in cells from the middle of its own picture's place.</summary>
    public Vector3 Top => Props.tallerTop is { } taller && TallMetres > Props.metres ? taller : Props.top;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        TallThings.Join(this);
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        TallThings.Leave(this, map);
        MapRegistry<ISteadyLook>.Remove(map, this);
    }

    void ISteadyLook.SteadyLook() => BuildingFx.ObstructionLights(parent, TallMetres, TallThings.InPicture(parent, Top));
}
