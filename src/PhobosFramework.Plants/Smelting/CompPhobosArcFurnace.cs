using System.Collections.Generic;
using System.Text;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>What an arc furnace is besides a plant: its electrodes' heats, its next tap, and what its arc does to the lamps on its line.</summary>
public class CompProperties_PhobosArcFurnace : CompProperties
{
    [NoTranslate] public string hearth = "", solid = "", liquid = "", meltStep = "", lining = "", electrodes = "";
    /// <summary>How hot it is poured, and what a heat takes of its arc, kilowatt-hours: for the figures it shows.</summary>
    public float pourCelsius = 1590f, heatKilowattHours = 105f;
    /// <summary>The dip in a lamp's light, drawn over it.</summary>
    public FleckDef? dim;

    public CompProperties_PhobosArcFurnace() => compClass = typeof(CompPhobosArcFurnace);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        PlantSpec? plant = parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.plant;
        if (plant == null || plant.Vessel(hearth) < 0 || plant.Part(electrodes) < 0 || plant.Device(lining) < 0 || !plant.substances.Contains(solid) || !plant.substances.Contains(liquid)
            || plant.batch?.steps.Exists(step => step.key == meltStep) != true || !plant.devices.Exists(device => device.strikes > 0))
            yield return parentDef.defName + ": CompProperties_PhobosArcFurnace names something its plant has not, or the plant strikes no arc";
    }
}

/// <summary>
/// An arc furnace's own lines and its flicker (Framework 0.1045.0; docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM307 and HM310). An arc's draw swings
/// from moment to moment, and every lamp on its power line dips with it. The dip is only drawn, over lamps in view: the light on the ground is not worked out again.
/// <para>Cost: with no arc burning, one test a tick. While one burns, every few ticks a test for each lamp on its line that is in view.</para>
/// </summary>
public class CompPhobosArcFurnace : ThingComp
{
    /// <summary>How often the arc's swing is looked at, ticks; the share of lamps that dip each time; and how often the lamps are counted again.</summary>
    const int DipTicks = 7, CountTicks = 500;
    const float DipShare = 0.35f, DipAlpha = 0.5f;

    [Unsaved]
    CompPhobosPlant? plant;
    readonly List<Thing> lamps = new();
    [Unsaved]
    int countedTick = -CountTicks;

    CompProperties_PhobosArcFurnace Props => (CompProperties_PhobosArcFurnace)props;
    CompPhobosPlant? Plant => plant ??= parent.GetComp<CompPhobosPlant>();

    public override void CompTick()
    {
        base.CompTick();
        if (!parent.IsHashIntervalTick(DipTicks) || Props.dim == null || Plant is not { ArcBurns: true } || Find.CurrentMap != parent.Map || !Effects.BuildingFx.Shown) return;
        int now = Find.TickManager.TicksGame;
        if (now - countedTick >= CountTicks)
        {
            countedTick = now;
            CountLamps();
        }
        CellRect view = Find.CameraDriver.CurrentViewRect;
        int dipped = 0;
        foreach (Thing lamp in lamps)
        {
            if (!lamp.Spawned || !view.Contains(lamp.Position) || !Rand.Chance(DipShare)) continue;
            FleckCreationData dip = FleckMaker.GetDataStatic(lamp.DrawPos, parent.Map, Props.dim, 1.3f);
            dip.instanceColor = new Color(0f, 0f, 0f, DipAlpha);
            parent.Map.flecks.CreateFleck(dip);
            dipped++;
        }
        if (dipped > 0 && Seen.Wants("chemistry.arc-flicker", parent))
            Seen.Note("chemistry.arc-flicker", parent, null, null, new[] { new KeyValuePair<string, double>("lamps", lamps.Count) });
    }

    /// <summary>The small lit things on its power line: lamps, and not machines that happen to glow.</summary>
    void CountLamps()
    {
        lamps.Clear();
        if (parent.GetComp<CompPowerTrader>()?.PowerNet is not { } net) return;
        foreach (CompPowerTrader user in net.powerComps)
        {
            if (user.PowerOn && user.parent != parent && user.parent.def.size.Area <= 2 && user.parent.GetComp<CompGlower>() is { Glows: true }) lamps.Add(user.parent);
        }
    }

    public override string CompInspectStringExtra()
    {
        if (Plant?.Run is not { } run) return "";
        var text = new StringBuilder();
        text.Append("PhobosArc_Electrodes".Translate(Heats(run).Named("HEATS")).Resolve());
        if (Tap(run) is { } hours)
            text.Append('\n').Append(hours < 0 ? "PhobosArc_NoTap".Translate().Resolve() : "PhobosArc_Tap".Translate(hours.ToString("0.0").Named("HOURS")).Resolve());
        return text.ToString();
    }

    /// <summary>The whole heats its electrodes still last.</summary>
    int Heats(PlantRun run)
    {
        int part = run.Spec.Part(Props.electrodes);
        PartSpec spec = run.Spec.parts[part];
        double full = Props.heatKilowattHours / run.Spec.devices[run.Strikes].rating / 24;
        return ArcMeltRule.HeatsLeft(run.HealthOf(part), spec.wear.perDay * full * Machines.MachineWear.Factor, spec.does[0].from);
    }

    /// <summary>The hours until it pours while its arc burns, below nothing where it would never get there; null while it is not melting.</summary>
    double? Tap(PlantRun run)
    {
        if (!Plant!.ArcBurns || run.Batch?.Now?.key != Props.meltStep) return null;
        ProcessDevice arc = run.Plant.Devices[run.Strikes];
        return ArcMeltRule.HoursToPour(run.VesselOf(Props.hearth), run.SubstanceOf(Props.solid), run.SubstanceOf(Props.liquid), PlantSpec.Kelvin(Props.pourCelsius), arc.Rating * arc.Working,
            run.DeviceOf(Props.lining).Rating, run.Plant.AirKelvin);
    }
}
