using System.Collections.Generic;
using System.Text;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// A VLF transmitter (Radio 0.496.0; docs/development/submarine-signals.md, VL7 to VL10): it sends the colony's VLF timetable (<see cref="VlfTimetable"/>),
/// one way, to every receiver of the colony's in reach. Presentation and state only: what is sent, when and who hears it is the timetable's.
/// <para>Cost: nothing by the tick. Its reach is the link-budget service's, worked once a world; its inspect text reads it.</para>
/// </summary>
public class CompVlfStation : ThingComp
{
    public CompProperties_VlfStation Props => (CompProperties_VlfStation)props;

    CompPowerTrader? power;

    /// <summary>Whether it can send now: powered, switched on, not broken down, not tripped by a pulse.</summary>
    public bool OnAir => parent.Spawned && parent.Faction is { IsPlayer: true } && RadioFlare.Works(parent) && (power == null || power.PowerOn);

    /// <summary>Why it cannot send now, in words; null when it can.</summary>
    public string? OffAirReason()
    {
        if (OnAir) return null;
        if (parent.TryGetComp<CompBreakdownable>() is { BrokenDown: true }) return "PhobosVlf_OffBroken".Translate();
        if (parent.TryGetComp<CompFlickable>() is { SwitchIsOn: false }) return "PhobosVlf_OffSwitched".Translate();
        return "PhobosVlf_OffPower".Translate();
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        VlfStations.Add(this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        VlfStations.Remove(this);
    }

    public override string CompInspectStringExtra()
    {
        var text = new StringBuilder();
        text.Append("PhobosVlf_Sends".Translate(Props.frequencyKHz.ToString("0.0").Named("KHZ"), (Props.radiatedWatts / 1000f).ToString("0.#").Named("KW"),
            Props.antennaBandwidthHz.ToString("0").Named("HZ")));
        foreach (ModeDef mode in Props.modes)
        {
            double km = LinkBudgetService.VlfReachKm(Props, mode);
            text.AppendLine();
            text.Append(LinkBudgetService.VlfEverywhere(Props, mode)
                ? "PhobosVlf_ReachEverywhere".Translate(mode.LabelCap.Named("MODE"), VlfTimetable.SpeedText(Props, mode).Named("SPEED"))
                : "PhobosVlf_Reach".Translate(mode.LabelCap.Named("MODE"), VlfTimetable.SpeedText(Props, mode).Named("SPEED"), WorldDistance.Text(km).Named("KM")));
        }
        text.AppendLine();
        text.Append(VlfTimetable.WaitingText(this));
        if (OffAirReason() is { } why)
        {
            text.AppendLine();
            text.Append("PhobosVlf_OffAir".Translate(why.Named("WHY")));
        }
        return text.ToString();
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction is not { IsPlayer: true }) yield break;
        var send = new Command_Action
        {
            defaultLabel = "PhobosVlf_SendLabel".Translate(),
            defaultDesc = "PhobosVlf_SendDesc".Translate(),
            icon = VlfIcons.Send,
            action = () => Find.WindowStack.Add(new UI.Dialog_VlfSend(this)),
        };
        if (VlfTimetable.Full) send.Disable("PhobosVlf_TimetableFull".Translate(VlfTimetable.MostWaiting.Named("COUNT")));
        yield return send;
    }
}

/// <summary>The VLF buttons' pictures: the radio's own letter, with the kit's visible fallback (never the game's red X).</summary>
public static class VlfIcons
{
    public static Texture2D Send => Phobos.Framework.Kit.KitIcons.Get("Phobos/Radio/UI/RadioLetter");
}
