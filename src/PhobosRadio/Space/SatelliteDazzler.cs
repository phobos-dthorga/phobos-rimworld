using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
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
/// <para>Since Radio 0.593.0 (WM18 in docs/development/strategic-submarine-world.md) it leaves alone the satellites of a faction that checks the colony's launchers under a treaty,
/// hostile or not, unless the player tells it to blind them too: blinding one breaks the treaty, and no machine breaks the colony's word by itself.</para>
/// <para>Cost: every 250 ticks, a read of one list kept 250 ticks (the satellites overhead) and a power figure set.</para>
/// </summary>
public class CompSatelliteDazzler : ThingComp
{
    /// <summary>Its power part and the watts it draws while it waits, not saved: read again as it spawns.</summary>
    CompPowerTrader? power;
    /// <summary>Not saved: as above.</summary>
    float idleWatts;
    /// <summary>The satellite it is blinding now, or null; never saved, found again at its next look.</summary>
    WorldObject_PhobosWatcherSatellite? blinding;
    /// <summary>Whether it blinds a treaty partner's satellites too.</summary>
    bool blindsPartners;

    public CompProperties_SatelliteDazzler Props => (CompProperties_SatelliteDazzler)props;

    /// <summary>Whether it can blind a pass now: powered, and not under a roof.</summary>
    public bool Ready => power is { PowerOn: true } && parent.Spawned && !parent.Position.Roofed(parent.Map);

    /// <summary>Whether it blinds this faction's satellites: a hostile one's, but a treaty partner's only as the player told it.</summary>
    bool Aims(Faction? faction) => faction != null && (IsPartner(faction) ? blindsPartners : faction.HostileTo(Faction.OfPlayer));

    static bool IsPartner(Faction faction) => LauncherLimits.Checks(faction, Faction.OfPlayer);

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
        blinding = parent.Position.Roofed(parent.Map) ? null : Watchers.Over(hostile: !blindsPartners).FirstOrDefault(each => each.Home == parent.Map && Aims(each.Satellite.Faction)).Satellite;
        power.PowerOutput = -(blinding != null ? Props.activeWatts : idleWatts);
    }

    public override string CompInspectStringExtra()
    {
        string text = (blinding != null && Ready ? "PhobosRadioDazzle_Blinding".Translate(blinding.Label.Named("SATELLITE"))
            : "PhobosRadioDazzle_Waiting".Translate(Props.activeWatts.Named("WATTS"))).Resolve();
        List<string> partners = Partners();
        return partners.Count == 0 ? text
            : text + "\n" + (blindsPartners ? "PhobosRadioDazzle_BlindsPartners" : "PhobosRadioDazzle_SparesPartners").Translate(partners.ToCommaList(useAnd: true).Named("FACTIONS")).Resolve();
    }

    static List<string> Partners() => LauncherLimits.On(Faction.OfPlayer).Select(static pact => pact.with!.Name).Distinct().ToList();

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        // Shown while there is such a treaty, or while it is on, so it can be switched off again after one.
        if (parent.Faction != Faction.OfPlayer || !blindsPartners && !LauncherLimits.On(Faction.OfPlayer).Any()) yield break;
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosRadioDazzle_PartnersLabel".Translate(),
            defaultDesc = "PhobosRadioDazzle_PartnersDesc".Translate(),
            icon = TexCommand.Attack,
            isActive = () => blindsPartners,
            toggleAction = () => blindsPartners = !blindsPartners,
        };
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref blindsPartners, "PhobosDazzlerBlindsPartners");
    }

    /// <summary>A dazzler on the map ready to blind a pass of this faction's satellite, or null.</summary>
    internal static CompSatelliteDazzler? ReadyOn(Map map, Faction faction)
    {
        foreach (Building building in map.listerBuildings.allBuildingsColonist)
            if (building.GetComp<CompSatelliteDazzler>() is { Ready: true } dazzler && dazzler.Aims(faction)) return dazzler;
        return null;
    }
}
