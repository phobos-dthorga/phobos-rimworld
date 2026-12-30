using System.Collections.Generic;
using Phobos.VehicleSystems;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Effects;

/// <summary>
/// A building that can say whether it is at work now, and how hard, 0 to 1 (Framework 0.810.0, slice fx-s1): the thing itself or one of its
/// comps. <see cref="CompPhobosWorkLooks"/> reads it first; without one it reads the building's heat pusher, then its power.
/// </summary>
public interface IFxWork
{
    bool WorkingNow { get; }

    /// <summary>How hard it works, 0 to 1: a radioisotope generator's heat left after decay, 1 for most.</summary>
    float WorkShare { get; }
}

/// <summary>
/// What says whether a building is at work, and how hard, 0 to 1: its own word (<see cref="IFxWork"/>), else its heat pusher's, else its power and
/// switch. Its looks (<see cref="CompPhobosWorkLooks"/>) and its picture laid out in parts read it (Framework 0.1015.0). Found once, when the building is
/// set down; never saved.
/// </summary>
public readonly struct BuildingAtWork
{
    readonly ThingWithComps? building;
    readonly IFxWork? work;
    readonly CompHeatPusher? heat;
    readonly CompPowerTrader? power;

    BuildingAtWork(ThingWithComps building)
    {
        this.building = building;
        work = building as IFxWork ?? building.AllComps.Find(static comp => comp is IFxWork) as IFxWork;
        heat = building.GetComp<CompHeatPusher>();
        power = building.GetComp<CompPowerTrader>();
    }

    public static BuildingAtWork On(ThingWithComps building) => new(building);

    public (bool working, float share) Now
    {
        get
        {
            if (work != null) return (work.WorkingNow, Mathf.Clamp01(work.WorkShare));
            if (heat != null) return (heat.ShouldPushHeatNow, 1f);
            return (power != null && power.PowerOn && FlickUtility.WantsToBeOn(building), 1f);
        }
    }
}

/// <summary>What one look is: puffs of a fleck, heat shimmer, or a lamp.</summary>
public enum WorkLookKind
{
    Fleck,
    Shimmer,
    Lamp,
}

/// <summary>One look a building shows while it works.</summary>
public class WorkLook
{
    public WorkLookKind kind = WorkLookKind.Fleck;
    /// <summary>The game's fleck, for <see cref="WorkLookKind.Fleck"/>.</summary>
    public FleckDef? fleck;
    /// <summary>A tint (alpha too); unset keeps the fleck's own, or white for a lamp.</summary>
    public Color colour = new(0f, 0f, 0f, 0f);
    public float perHour = 60f;
    /// <summary>A fleck's size, or a lamp's size in cells.</summary>
    public float scale = 1f;
    /// <summary>Where on the building, along its facing.</summary>
    public FxSpot at = FxSpot.Body;
    /// <summary>Carried off by the wind (smoke, steam, shimmer), or thrown from its place (sparks, chips).</summary>
    public bool drift = true;
    public float speed = 0.3f;
    public FxRank rank = FxRank.Work;
    /// <summary>A lamp's flash: lit for <see cref="litShare"/> of each period; a period of 0 is steady.</summary>
    public float periodTicks;
    public float litShare = 1f;

    public bool HasColour => colour.a > 0f;
}

/// <summary>
/// The looks a building shows while it works (Framework 0.810.0, slice fx-s1 of docs/development/more-effects.md, rows FX9 to FX11): steam
/// from a kitchen, shimmer over a heater or a radioisotope generator's fins, a fabrication bay's sparks and arc. Other mods can add it in XML.
/// Looks only, never saved: a building at rest costs a comparison a rare tick.
/// </summary>
public class CompProperties_PhobosWorkLooks : CompProperties
{
    public List<WorkLook> looks = new();

    public CompProperties_PhobosWorkLooks() => compClass = typeof(CompPhobosWorkLooks);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (looks.Count == 0) yield return "CompProperties_PhobosWorkLooks has no looks";
        foreach (WorkLook look in looks)
        {
            if (look.kind == WorkLookKind.Fleck && look.fleck == null) yield return "a fleck look names no FleckDef, or one that is not there";
        }
    }
}

public class CompPhobosWorkLooks : ThingComp
{
    const int LookTicks = 250;

    /// <summary>What says it is working, found when it is set down; not saved.</summary>
    BuildingAtWork atWork;

    public CompProperties_PhobosWorkLooks Props => (CompProperties_PhobosWorkLooks)props;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        atWork = BuildingAtWork.On(parent);
    }

    public override void CompTick()
    {
        base.CompTick();
        if (parent.IsHashIntervalTick(LookTicks)) Look(BuildingFx.HoldTicks);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        Look(BuildingFx.HoldTicks);
    }

    public override void CompTickLong()
    {
        base.CompTickLong();
        Look(GenTicks.TickLongInterval + 100);
    }

    void Look(int ticks)
    {
        if (!parent.Spawned || !BuildingFx.Shown) return;
        (bool working, float share) = atWork.Now;
        if (!working || share <= 0f) return;
        if (Seen.Wants("framework.work-looks", parent, parent.def.defName)) Seen.Note("framework.work-looks", parent, null, parent.def.defName);
        (float halfLength, float halfWidth) = MachineFx.Half(parent);
        foreach (WorkLook look in Props.looks)
        {
            if (look.kind == WorkLookKind.Lamp)
            {
                FxLamp lamp = look.periodTicks > 0f
                    ? FxLamp.Flashing(look.HasColour ? look.colour : Color.white, look.scale, look.periodTicks, look.litShare)
                    : FxLamp.Steady(look.HasColour ? look.colour : Color.white, look.scale);
                (lamp.forward, lamp.right, _) = MachineFx.Place(halfLength, halfWidth, look.at);
                BuildingFx.Lamp(parent, look, lamp, ticks);
                continue;
            }
            FxEmission e = look.kind == WorkLookKind.Shimmer
                ? BuildingFx.Shimmer(look.perHour * share, look.scale, look.rank)
                : FxEmission.Of(look.fleck!, look.perHour * share, look.scale);
            if (look.HasColour) e.colour = look.colour;
            (e.forward, e.right, e.spread) = MachineFx.Place(halfLength, halfWidth, look.at);
            e.drift = look.drift;
            e.speed = look.speed;
            e.rank = look.rank;
            BuildingFx.Hold(parent, look, e, ticks);
        }
    }
}
