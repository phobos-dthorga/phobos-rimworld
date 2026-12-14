using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Radio.Recon;

/// <summary>The satellite dazzler's figures (Radio 0.416.0, RS23): what it draws while it blinds a pass, beyond its idle draw.</summary>
public class CompProperties_SatelliteDazzler : CompProperties
{
    /// <summary>Its draw while a hostile satellite is over its home, in watts [authored: a laser of some kilowatts out, at a few per cent wall-plug efficiency].</summary>
    public float activeWatts = 6000f;

    public CompProperties_SatelliteDazzler() => compClass = typeof(CompSatelliteDazzler);
}

/// <summary>
/// A ground laser that blinds a hostile recon satellite's camera as it passes (Radio 0.416.0; docs/development/recon-satellites.md, RS23; the owner's
/// cards of 12 Dec 2026: "Both: the dazzler first, the missile later", and "Automatic while powered"). While powered, under the open sky, and a known
/// hostile faction's recon satellite is over its home, it draws its full power and that satellite takes no picture of the home that pass. It cannot
/// aim at what the colony does not know of: with "Orbital objects are found only by radar", radar must have found the satellite first. No war comes of it.
/// <para>Cost: every 250 ticks, a read of one list kept 250 ticks (the satellites overhead) and a power figure set.</para>
/// </summary>
public class CompSatelliteDazzler : ThingComp
{
    CompPowerTrader? power;
    float idleWatts;
    /// <summary>The satellite it is blinding now, or null; never saved, found again at its next look.</summary>
    WorldObject_PhobosWatcherSatellite? blinding;

    public CompProperties_SatelliteDazzler Props => (CompProperties_SatelliteDazzler)props;

    /// <summary>Whether it can blind a pass now: powered, and not under a roof.</summary>
    public bool Ready => power is { PowerOn: true } && parent.Spawned && !parent.Position.Roofed(parent.Map);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        idleWatts = power?.Props.PowerConsumption ?? 0f;
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (power == null) return;
        // Under a roof it cannot blind anything, so it draws only its idle power (it drew its full power during every pass before).
        blinding = parent.Position.Roofed(parent.Map) ? null : Watchers.Overhead.FirstOrDefault(each => each.Home == parent.Map).Satellite;
        power.PowerOutput = -(blinding != null ? Props.activeWatts : idleWatts);
    }

    public override string CompInspectStringExtra() => (blinding != null && Ready
        ? "PhobosRadioDazzle_Blinding".Translate(blinding.Label.Named("SATELLITE"))
        : "PhobosRadioDazzle_Waiting".Translate(Props.activeWatts.Named("WATTS"))).Resolve();

    /// <summary>A dazzler on the map ready to blind a pass, or null.</summary>
    internal static CompSatelliteDazzler? ReadyOn(Map map)
    {
        foreach (Building building in map.listerBuildings.allBuildingsColonist)
            if (building.GetComp<CompSatelliteDazzler>() is { Ready: true } dazzler) return dazzler;
        return null;
    }
}
