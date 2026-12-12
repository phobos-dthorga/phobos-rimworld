using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Launch;
using Phobos.Framework.Space;
using Phobos.Framework.Upgrades;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Recon;

/// <summary>The anti-satellite missile launcher's figures (Radio 0.421.0; docs/development/recon-satellites.md, RS23's missile). Every figure authored.</summary>
public class CompProperties_SatelliteMissileLauncher : CompProperties
{
    /// <summary>The launch looks: hot from its tube, cold from the silo once that upgrade is fitted (the owner's card: "Both, by launcher upgrade").</summary>
    public PhobosLaunchLookDef? hotLook;
    public PhobosLaunchLookDef? coldLook;
    public PhobosBuildingUpgradeDef? silo;
    /// <summary>
    /// The highest orbit it reaches, in metres [authored, near the reach of real direct-ascent tests: China's SC-19 test of 2007 met its target at
    /// about 865 km, after the Secure World Foundation's fact sheet; see docs/development/radar-and-air-defence.md's sources].
    /// </summary>
    public double reachMetres = 1_000_000;
    /// <summary>How long it takes to climb to its target, in ticks: about a quarter of an hour [authored].</summary>
    public int flightTicks = 600;
    /// <summary>The rising missile's picture, pointing up.</summary>
    [NoTranslate] public string bodyTexPath = "";

    public CompProperties_SatelliteMissileLauncher() => compClass = typeof(CompSatelliteMissileLauncher);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (hotLook == null) yield return "needs a hotLook";
        if (silo != null && coldLook == null) yield return "a silo upgrade needs a coldLook";
        if (!parentDef.comps.Any(c => c is CompProperties_Refuelable)) yield return "a missile launcher is loaded as fuel, so it needs a CompProperties_Refuelable";
    }
}

/// <summary>
/// A ground-to-orbit missile launcher (Radio 0.421.0; docs/development/recon-satellites.md, RS23's missile; the owner's cards of 12 Dec 2026). It fires
/// only at a hostile faction's recon satellite the colony knows of (with "Orbital objects are found only by radar", radar must have found it), so no
/// goodwill is lost: the war is already on. A colonist loads a missile as its fuel. The player picks the satellite; the launcher then fires the first
/// time that satellite is over its home with the flight's time still left in the pass, and the satellite is destroyed as the missile reaches it
/// (<see cref="GameComponent_PhobosWatchers"/> keeps the shot, so a save made in flight keeps it). No roll: it reaches what it is fired at.
/// A hot launch from its tube blasts round it (the Framework's backblast); the silo upgrade launches it cold, sparing whoever stands near.
/// <para>Cost: nothing while no shot is ordered. Ordered, every 250 ticks: the target's kept pass over the home, and whether it is still hostile.</para>
/// </summary>
public class CompSatelliteMissileLauncher : ThingComp
{
    WorldObject_PhobosWatcherSatellite? target;

    public CompProperties_SatelliteMissileLauncher Props => (CompProperties_SatelliteMissileLauncher)props;

    public WorldObject_PhobosWatcherSatellite? Target => target;

    bool Loaded => parent.TryGetComp<CompRefuelable>() is { Fuel: >= 1f };

    bool Cold => Props.silo != null && parent.TryGetComp<CompPhobosBuildingUpgrades>()?.Has(Props.silo) == true;

    /// <summary>When it could fire at a satellite from here, and how long off that is, in ticks (0: now).</summary>
    public (InterceptChance Chance, int Ticks) ChanceAt(WorldObject_PhobosWatcherSatellite satellite)
    {
        if (parent.Map is not { } map || satellite.TrackOver(map.Tile) is not { } track) return (InterceptChance.NeverOver, 0);
        double clock = satellite.Clock;
        (double rises, double sets) = track.PassAt(clock);
        InterceptChance chance = InterceptRule.Chance(InterceptRule.InReach(satellite.HeightMetres, Props.reachMetres), true, track.Always, clock, rises, sets, Props.flightTicks);
        if (chance != InterceptChance.Later) return (chance, 0);
        // Too little left of the pass under way: the next one.
        if (rises <= clock) (rises, _) = track.PassAt(sets + 1);
        return (chance, (int)System.Math.Max(0, rises - clock));
    }

    /// <summary>Why it cannot be ordered to fire at all now, or null.</summary>
    string? Refusal()
    {
        if (!Loaded) return "PhobosRadioMissile_NotLoaded".Translate().Resolve();
        if (parent.TryGetComp<CompPowerTrader>() is { PowerOn: false }) return "PhobosRadioMissile_NoPower".Translate().Resolve();
        if (!Targets().Any()) return "PhobosRadioMissile_NoTargets".Translate().Resolve();
        return null;
    }

    /// <summary>The satellites it may be aimed at: hostile factions' recon satellites the colony knows of, working or not, and none a missile is already on its way to.</summary>
    static IEnumerable<WorldObject_PhobosWatcherSatellite> Targets() =>
        Watchers.Known().Where(static one => one.Faction != null && one.Faction.HostileTo(Faction.OfPlayer) && GameComponent_PhobosWatchers.Current?.Shot(one) != true);

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        var fire = new Command_Action
        {
            defaultLabel = "PhobosRadioMissile_FireLabel".Translate(),
            defaultDesc = "PhobosRadioMissile_FireDesc".Translate((Props.reachMetres / 1000.0).ToString("#,0").Named("KM")),
            icon = TexCommand.Attack,
            action = () => Find.WindowStack.Add(new FloatMenu(Options())),
        };
        if (Refusal() is { } why) fire.Disable(why);
        yield return fire;
        if (target != null)
            yield return new Command_Action
            {
                defaultLabel = "PhobosRadioMissile_CancelLabel".Translate(),
                defaultDesc = "PhobosRadioMissile_CancelDesc".Translate(target.Label.Named("SATELLITE")),
                icon = TexCommand.ClearPrioritizedWork,
                action = () => target = null,
            };
    }

    List<FloatMenuOption> Options()
    {
        var options = new List<FloatMenuOption>();
        foreach (WorldObject_PhobosWatcherSatellite satellite in Targets())
        {
            (InterceptChance chance, int ticks) = ChanceAt(satellite);
            NamedArgument name = satellite.Label.Named("SATELLITE");
            string text = chance switch
            {
                InterceptChance.Now => "PhobosRadioMissile_OptionNow".Translate(name).Resolve(),
                InterceptChance.Later => "PhobosRadioMissile_OptionLater".Translate(name, ticks.ToStringTicksToPeriod().Named("TIME")).Resolve(),
                InterceptChance.TooHigh => "PhobosRadioMissile_OptionTooHigh".Translate(name).Resolve(),
                _ => "PhobosRadioMissile_OptionNever".Translate(name).Resolve(),
            };
            WorldObject_PhobosWatcherSatellite chosen = satellite;
            options.Add(chance is InterceptChance.Now or InterceptChance.Later
                ? new FloatMenuOption(text, () => Order(chosen))
                : new FloatMenuOption(text, null));
        }
        return options;
    }

    void Order(WorldObject_PhobosWatcherSatellite satellite)
    {
        target = satellite;
        List<Pawn> near = parent.TryGetComp<CompPhobosBackblast>()?.ColonistsInReach() ?? new List<Pawn>();
        if (!Cold && near.Count > 0)
            Messages.Message("PhobosRadioMissile_PeopleNear".Translate(near.Count.Named("COUNT")), parent, MessageTypeDefOf.CautionInput, historical: false);
        if (ChanceAt(satellite).Chance == InterceptChance.Now) Fire();
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (target == null) return;
        if (target.Destroyed || target.Faction == null || !target.Faction.HostileTo(Faction.OfPlayer) || !target.KnownToPlayer)
        {
            Messages.Message("PhobosRadioMissile_Called".Translate(target.Label.Named("SATELLITE")), parent, MessageTypeDefOf.NeutralEvent, historical: false);
            target = null;
            return;
        }
        if (Refusal() == null && ChanceAt(target).Chance == InterceptChance.Now) Fire();
    }

    /// <summary>Spends the missile, keeps the shot, plays the launch, and blasts at a hot one.</summary>
    void Fire()
    {
        if (target == null || parent.Map is not { } map || GameComponent_PhobosWatchers.Current is not { } watchers) return;
        WorldObject_PhobosWatcherSatellite aimed = target;
        target = null;
        parent.TryGetComp<CompRefuelable>().ConsumeFuel(1f);
        watchers.Shoot(aimed, map, Find.TickManager.TicksGame + Props.flightTicks);
        bool cold = Cold;
        CompPhobosHatch? hatch = parent.TryGetComp<CompPhobosHatch>();
        if (cold) hatch?.OpenForLaunch();
        Material? body = Props.bodyTexPath.NullOrEmpty() ? null : LaunchKit.BodyMaterial(Props.bodyTexPath);
        LaunchKit.Play(map, parent.TrueCenter(), cold ? Props.coldLook! : Props.hotLook!, body, ready: hatch != null && cold ? () => hatch.IsOpen : null);
        if (!cold) parent.TryGetComp<CompPhobosBackblast>()?.Blast();
        Messages.Message("PhobosRadioMissile_Launched".Translate(aimed.Label.Named("SATELLITE"), Props.flightTicks.ToStringTicksToPeriod().Named("TIME")),
            parent, MessageTypeDefOf.NeutralEvent, historical: false);
        string how = cold ? "cold" : "hot";
        if (Seen.Wants("radio.satellite-missile-launch", parent, how)) Seen.Note("radio.satellite-missile-launch", parent, aimed.Label, how);
    }

    public override string? CompInspectStringExtra()
    {
        if (target == null) return null;
        (InterceptChance chance, int ticks) = ChanceAt(target);
        return chance == InterceptChance.Later
            ? "PhobosRadioMissile_AimedLater".Translate(target.Label.Named("SATELLITE"), ticks.ToStringTicksToPeriod().Named("TIME")).Resolve()
            : "PhobosRadioMissile_AimedNow".Translate(target.Label.Named("SATELLITE")).Resolve();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_References.Look(ref target, "PhobosMissileTarget");
    }
}

/// <summary>A missile on its way up at a satellite (Radio 0.421.0): what it was fired at, from which home, and when it gets there. Saved.</summary>
public class SatelliteMissileShot : IExposable
{
    public WorldObject_PhobosWatcherSatellite? satellite;
    public Map? from;
    public int arrives;

    public void ExposeData()
    {
        Scribe_References.Look(ref satellite, "satellite");
        Scribe_References.Look(ref from, "from");
        Scribe_Values.Look(ref arrives, "arrives");
    }
}
