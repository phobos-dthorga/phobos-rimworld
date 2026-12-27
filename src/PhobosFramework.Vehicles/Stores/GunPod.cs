using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// On an item that hangs on a station and has a gun in it (Framework 0.930.0; docs/development/vehicle-f35b-stores.md, JW17). The gun is a turret Def that no
/// vehicle lists: its bullet, sound, rate of fire, magazine and ammunition are read, and its run kind (<see cref="PhobosAttackRunExtension"/>).
/// </summary>
public class CompProperties_PhobosGunPod : CompProperties
{
    public VehicleTurretDef? gun;

    List<ThingDef>? takes;

    public CompProperties_PhobosGunPod() => compClass = typeof(CompPhobosGunPod);

    /// <summary>What its magazine takes, in the Def's order; nothing for a gun fed from nothing.</summary>
    public List<ThingDef> Takes => takes ??= gun?.ammunition?.AllowedThingDefs.ToList() ?? new List<ThingDef>();

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (gun == null) yield return parentDef.defName + ": a gun pod names its gun (gun)";
        else if (gun.GetModExtension<PhobosAttackRunExtension>()?.kind is not { shape: RunShape.GunLine })
            yield return parentDef.defName + ": the gun in a pod names a gun line's run kind (PhobosAttackRunExtension on " + gun.defName + ")";
        if (parentDef.stackLimit != 1) yield return parentDef.defName + ": a gun pod counts its own rounds, so its stackLimit is 1";
        if (parentDef.GetModExtension<PhobosCarriedStoreExtension>() == null) yield return parentDef.defName + ": a gun pod hangs on a station (PhobosCarriedStoreExtension)";
    }
}

/// <summary>A gun pod's magazine: the rounds in it go wherever the pod goes, on an aircraft or in store. Made full.</summary>
public class CompPhobosGunPod : ThingComp
{
    int rounds;
    ThingDef? loaded;

    public CompProperties_PhobosGunPod Props => (CompProperties_PhobosGunPod)props;
    public VehicleTurretDef Gun => Props.gun!;

    /// <summary>What it holds. A gun fed from nothing has a full pass every time, as one in a turret has.</summary>
    public int Rounds => Endless ? Gun.GetModExtension<PhobosAttackRunExtension>()?.kind?.roundsAPass ?? 0 : rounds;
    public int Most => Gun.magazineCapacity;
    public bool Endless => Props.Takes.Count == 0;
    int Missing => Endless ? 0 : Mathf.Max(0, Most - rounds);

    /// <summary>What is in it, for its bullet and Combat Extended's; null for ammunition that is no shell of its own (steel).</summary>
    public ThingDef? Shells => Gun.genericAmmo ? null : loaded;
    public ThingDef? Bullet => Shells?.projectileWhenLoaded ?? Gun.projectile;

    public override void PostPostMake()
    {
        base.PostPostMake();
        if (Endless) return;
        rounds = Most;
        loaded = Props.Takes[0];
    }

    /// <summary>What fills it, and how many: more of what is in it, or the first of what it takes that lies on the map once it is empty. Null when it is full.</summary>
    public (ThingDef What, int Count)? Wants(Map? map)
    {
        if (Missing == 0) return null;
        ThingDef what = rounds > 0 && loaded != null ? loaded : (map == null ? null : Props.Takes.FirstOrDefault(d => map.listerThings.ThingsOfDef(d).Count > 0)) ?? loaded ?? Props.Takes[0];
        return (what, GunPodRule.ThingsFor(Missing, Gun.chargePerAmmoCount));
    }

    /// <summary>So many of a thing go into its magazine.</summary>
    public void Load(ThingDef what, int count)
    {
        int more = GunPodRule.RoundsFrom(count, Gun.chargePerAmmoCount, Missing);
        if (more <= 0) return;
        rounds += more;
        loaded = what;
    }

    public void Take() => rounds = Mathf.Max(0, rounds - 1);

    public string Count => "PhobosStores_PodRounds".Translate(Rounds.Named("ROUNDS"), Most.Named("MOST")).Resolve();

    public override string CompInspectStringExtra() => Endless ? "" : Count.CapitalizeFirst();

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref rounds, "PhobosGunPod_Rounds", 0);
        Scribe_Defs.Look(ref loaded, "PhobosGunPod_Loaded");
    }
}
