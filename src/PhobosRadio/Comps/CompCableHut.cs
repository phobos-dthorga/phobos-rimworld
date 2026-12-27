using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.WorldLines;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>Makes a building the end of a telephone cable at home (Radio 0.558.0; docs/development/world-lines.md, WL29).</summary>
public class CompProperties_PhobosCableHut : CompProperties
{
    /// <summary>The share of its hit points from which it works; below that it is wrecked, until somebody mends it.</summary>
    public float worksFrom = 0.5f;

    public CompProperties_PhobosCableHut() => compClass = typeof(CompPhobosCableHut);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (worksFrom is < 0f or > 1f) yield return "worksFrom must be from 0 to 1";
        if (!parentDef.useHitPoints) yield return "a cable hut needs hit points";
    }
}

/// <summary>
/// The hut a telephone cable ends at (Radio 0.558.0). While it is wrecked or has no power, no call and no data goes by the cable from this home; <see cref="CableWays"/> decides that, and this says so.
/// <para>Cost: nothing on its own. It speaks when it is damaged, destroyed, or its power comes or goes.</para>
/// </summary>
public class CompPhobosCableHut : ThingComp
{
    public CompProperties_PhobosCableHut Props => (CompProperties_PhobosCableHut)props;

    public bool Wrecked => CableHutRule.Wrecked(parent.HitPoints, parent.MaxHitPoints, Props.worksFrom);

    public bool Powered => RadioFlare.Works(parent);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapRegistry<CompPhobosCableHut>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<CompPhobosCableHut>.Remove(map, this);
    }

    public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
    {
        base.PostPostApplyDamage(dinfo, totalDamageDealt);
        // The blow that wrecked it, and none after. One that destroyed it outright is told below.
        if (parent.Spawned && Wrecked && !CableHutRule.Wrecked(parent.HitPoints + UnityEngine.Mathf.RoundToInt(totalDamageDealt), parent.MaxHitPoints, Props.worksFrom)) CableWays.TellLost(parent.Map, parent);
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        if (mode == DestroyMode.KillFinalize && previousMap != null && parent.Faction == Faction.OfPlayer) CableWays.TellLost(previousMap, parent);
    }

    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (parent.Spawned && signal is CompPowerTrader.PowerTurnedOffSignal or CompPowerTrader.PowerTurnedOnSignal) CableWays.NotePower(this, signal == CompPowerTrader.PowerTurnedOnSignal);
    }

    public override string CompInspectStringExtra() => parent.Faction == Faction.OfPlayer && parent.Spawned ? CableWays.HutText(this) : string.Empty;

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || !parent.Spawned || WorldComponent_PhobosWorldLines.Of(CableDefOf.PhobosRadio_TelephoneCable) is not { } net) yield break;
        yield return WorldLineButtons.Plan(net, parent.Map.Tile, net.PlanRefusal(parent.Map.Tile));
        yield return new Command_Action
        {
            defaultLabel = net.Texts.Of("Open"),
            defaultDesc = net.Texts.Of("OpenDesc"),
            icon = net.Kind.pictures.Window,
            action = () => Window_PhobosWorldLines.Open(net),
        };
    }
}
