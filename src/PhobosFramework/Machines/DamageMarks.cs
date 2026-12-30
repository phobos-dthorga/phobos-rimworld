using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;

// Framework 0.749.0 (docs/development/damage-marks.md; the owner's go of 17 Dec 2026 to unify the damage marks of vehicles and buildings, as
// their card of 11 Dec 2026 asked for one shared model "while each keep to the most minimal, unique parts"). What a mark watches and when it
// shows is shared: DamageMark here, DamageMarkRule and DamageMarkSet in Rules. Each side keeps only how it draws: a vehicle through Vehicle
// Framework's overlays (D'thorga Framework's Vehicles part: DamageLook), a building printed into the map's mesh here.
namespace Phobos.Framework.Machines;

/// <summary>
/// A damage mark's watch, shared by buildings and vehicles: it shows while the health it watches is below <see cref="belowHealth"/> of its
/// whole, and hides again once repaired. A vehicle's mark watches one of its parts by key; a building's watches the building's own hit points,
/// or, with <see cref="part"/> named, the parts of its machine playing that role.
/// </summary>
public class DamageMark
{
    /// <summary>What it watches: a vehicle's part by key; on a building, a role of its machine's parts, or nothing for its own hit points.</summary>
    public string part = "";
    /// <summary>Shown while that health is below this share (authored; the bulk tanker's 0.6).</summary>
    public float belowHealth = 0.6f;
}

/// <summary>A building's damage mark: a picture laid over the building while the mark shows, as its graphicData says (size, offset, shader).
/// A building that prints its own marks (<see cref="IPrintsDamageMarks"/>) needs none: it draws each where its own parts stand.</summary>
public class BuildingDamageMark : DamageMark
{
    public GraphicData? graphicData;
}

/// <summary>
/// A building that prints its damage marks onto its own parts (Framework 0.752.0; the HF wire antennas, whose masts move with their upgrades and
/// whose picture turns with their facing, so one picture laid over the whole building cannot sit on them). <see cref="CompPhobosDamageMarks"/>
/// still watches the health, keeps which marks show and has the map's mesh made again when that changes; the building asks
/// <see cref="CompPhobosDamageMarks.IsShown"/> while it prints itself, and the comp lays no picture of its own for a mark with no graphicData.
/// </summary>
public interface IPrintsDamageMarks
{
}

/// <summary>Damage pictures over a building of ours while it is damaged (<see cref="CompPhobosDamageMarks"/>). Over the game's own scratches,
/// not instead of them.</summary>
public class CompProperties_PhobosDamageMarks : CompProperties
{
    public List<BuildingDamageMark> marks = new();

    public CompProperties_PhobosDamageMarks() => compClass = typeof(CompPhobosDamageMarks);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (!parentDef.useHitPoints) yield return parentDef.defName + ": CompProperties_PhobosDamageMarks is on a building with no hit points, which is never damaged";
        if (parentDef.drawerType == DrawerType.RealtimeOnly) yield return parentDef.defName + ": CompProperties_PhobosDamageMarks prints into the map's mesh, which a RealtimeOnly building never draws";
        bool printsOwn = typeof(IPrintsDamageMarks).IsAssignableFrom(parentDef.thingClass);
        for (int i = 0; i < marks.Count; i++)
        {
            if (marks[i].graphicData is not { } graphic)
            {
                if (!printsOwn) yield return parentDef.defName + ": damage mark " + i + " has no graphicData";
            }
            else if (graphic.graphicClass == null) yield return parentDef.defName + ": damage mark " + i + "'s graphicData names no graphicClass";
            if (!string.IsNullOrEmpty(marks[i].part) && parentDef.GetCompProperties<CompProperties_PhobosMachine>() == null)
                yield return parentDef.defName + ": damage mark " + i + " watches the role \"" + marks[i].part + "\", but the building has no machine";
        }
    }
}

/// <summary>
/// Damage pictures over a building (Framework 0.749.0): each mark is printed into the map's mesh while it shows, so a mark costs nothing a frame,
/// and the mesh is made again only when one appears or goes. The game says when a building's hit points change (its map's
/// BuildingHitPointsChanged, on damage and on repair alike), so a building watching only its hit points is never looked at otherwise; one
/// watching its machine's parts, whose wear changes without that, is looked at with the steady looks, every 250 ticks. Derived, never saved.
/// Presentation only.
/// </summary>
public sealed class CompPhobosDamageMarks : ThingComp, ISteadyLook
{
    /// <summary>How far above the building a mark is laid: over its picture, under its gauge's lit bar (PlantMapLooks lays that 0.005 above).</summary>
    const float MarkLift = 0.002f;

    /// <summary>Which marks are shown: worked out again after a load, so not saved.</summary>
    readonly DamageMarkSet shown = new();
    /// <summary>Whether any mark watches the machine's parts, so needs the steady looks: from the Def, so not saved.</summary>
    bool watchesParts;
    /// <summary>The building's machine, for a mark watching a role: a sibling comp, found when it is set down, so not saved.</summary>
    IMachineHost? machine;

    CompProperties_PhobosDamageMarks Props => (CompProperties_PhobosDamageMarks)props;

    /// <summary>Whether mark <paramref name="index"/> (its place in the Def's list) shows now: for a building that prints its own
    /// (<see cref="IPrintsDamageMarks"/>).</summary>
    public bool IsShown(int index) => shown.IsShown(index);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        machine = parent.GetComp<CompPhobosMachine>();
        watchesParts = Props.marks.Exists(mark => !string.IsNullOrEmpty(mark.part));
        if (watchesParts) MapRegistry<ISteadyLook>.Add(parent.Map, this);
        DamageMarkWatch.Watch(parent.Map);
        shown.Clear();
        Look();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        if (watchesParts) MapRegistry<ISteadyLook>.Remove(map, this);
        shown.Clear();
        base.PostDeSpawn(map, mode);
    }

    public void SteadyLook() => Look();

    /// <summary>Works out which marks show; when that changed, has the map's mesh made again under the building.</summary>
    public void Look()
    {
        if (!parent.Spawned) return;
        List<BuildingDamageMark> marks = Props.marks;
        bool changed = false;
        for (int i = 0; i < marks.Count; i++) changed |= shown.Set(i, marks.Count, DamageMarkRule.Shown(Health(marks[i]), marks[i].belowHealth));
        if (!changed) return;
        parent.DirtyMapMesh(parent.Map);
        // Seen in play (row 2658): a building's damage mark shown or taken away again, by whether any shows now.
        string variant = shown.Any ? "shown" : "hidden";
        if (Seen.Wants("framework.damage-mark", parent, variant))
            Seen.Note("framework.damage-mark", parent, parent.def.defName, variant, new[] { new KeyValuePair<string, double>("health", Health(new DamageMark())) });
    }

    /// <summary>The share of its whole the health a mark watches has: the building's hit points, or its machine's parts playing the role.</summary>
    double Health(DamageMark mark)
    {
        if (!string.IsNullOrEmpty(mark.part)) return machine?.PartHealthShare(mark.part, 1f) ?? 1;
        return parent.def.useHitPoints && parent.MaxHitPoints > 0 ? parent.HitPoints / (double)parent.MaxHitPoints : 1;
    }

    public override void PostPrintOnto(SectionLayer layer)
    {
        base.PostPrintOnto(layer);
        if (!shown.Any) return;
        List<BuildingDamageMark> marks = Props.marks;
        for (int i = 0; i < marks.Count; i++)
        {
            if (shown.IsShown(i) && marks[i].graphicData?.Graphic is { } graphic) Print(layer, graphic);
        }
    }

    /// <summary>Lays one mark over the building as the game lays the building's own picture, a little above it.</summary>
    void Print(SectionLayer layer, Graphic graphic)
    {
        Rot4 rot = parent.Rotation;
        bool turned = graphic.ShouldDrawRotated;
        Vector2 size = turned || !rot.IsHorizontal ? graphic.drawSize : graphic.drawSize.Rotated();
        Vector3 centre = parent.TrueCenter() + graphic.DrawOffset(rot);
        // Over every part of a picture laid out in parts, which rises further than one picture does (Framework 0.1015.0).
        centre.y += MarkLift + (parent.GetComp<CompPhobosPictureLayout>() is { AnyShown: true } ? (float)PictureLayoutRule.Top : 0f);
        Printer_Plane.PrintPlane(layer, centre, size, graphic.MatAt(rot, parent), turned ? rot.AsAngle : 0f);
    }
}

/// <summary>
/// Tells a building's damage marks when its hit points change (Framework 0.749.0): the game's own event, joined once a map, so nothing ticks.
/// The event comes for every building on the map; one with no marks costs a comp lookup. Derived, never saved: a map that goes away takes its
/// watch with it, and a loaded one is watched again as its buildings spawn.
/// </summary>
public static class DamageMarkWatch
{
    static readonly ConditionalWeakTable<Map, object> Watched = new();

    /// <summary>Joins the map's hit points event, once.</summary>
    public static void Watch(Map? map)
    {
        if (map == null || Watched.TryGetValue(map, out _)) return;
        Watched.Add(map, new object());
        map.events.BuildingHitPointsChanged += Changed;
    }

    static void Changed(Building building) => building.GetComp<CompPhobosDamageMarks>()?.Look();
}
