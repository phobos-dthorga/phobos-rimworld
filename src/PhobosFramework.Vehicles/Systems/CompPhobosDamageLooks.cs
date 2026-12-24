using System;
using System.Collections.Generic;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using SmashTools;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A picture of damage, shown over the vehicle while one of its parts is below a share of its health. What it watches and when it
/// shows (<c>part</c>, <c>belowHealth</c>) are the damage mark every building and vehicle of ours shares (Framework 0.749.0); a vehicle's own
/// part is how it is drawn.</summary>
public class DamageLook : DamageMark
{
    public GraphicDataOverlay? overlay;
}

/// <summary>Damage pictures by part health, on any VehicleDef: each look is shown over the vehicle while its part is below
/// <c>belowHealth</c> of its health (cracked glass over <c>PhobosGlass</c>, for example), and hidden again once it is repaired. Written
/// by hand in the vehicle's <c>comps</c>; works on any faction's vehicle.</summary>
public class CompProperties_PhobosDamageLooks : VehicleCompProperties
{
    public List<DamageLook> looks = new();

    public CompProperties_PhobosDamageLooks() => compClass = typeof(CompPhobosDamageLooks);
}

/// <summary>
/// Damage pictures by part health, for any vehicle (12 Nov 2026; the bulk tanker's own comp did this for its tanks first). Vehicle
/// Framework never reads a part's health for an overlay, so this shows and hides them itself, on spawn and every rare tick: one
/// comparison per picture, and nothing saved, so a load shows what the parts' health calls for. Works on any faction's vehicle.
/// Presentation only. Draws through <see cref="DamageLookDrawer"/>, as the tank's damage looks do.
/// </summary>
public class CompPhobosDamageLooks : VehicleComp, ICarriedLook
{
    const string KeyPrefix = "PhobosDamageLook_";
    /// <summary>Which looks are drawn now: derived from part health, so not saved.</summary>
    readonly DamageMarkSet shown = new();
    /// <summary>Whether this carry's looks are laid (Framework 0.898.1). Never saved.</summary>
    bool laidCarried;

    CompProperties_PhobosDamageLooks Props => (CompProperties_PhobosDamageLooks)props;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        // Whatever a carry laid comes off first, so no look is ever laid twice (Framework 0.898.1).
        DamageLookDrawer.Clear(Vehicle, Props.looks, shown, KeyPrefix);
        laidCarried = false;
        LongEventHandler.ExecuteWhenFinished(Sync);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        Sync();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        DamageLookDrawer.Clear(Vehicle, Props.looks, shown, KeyPrefix);
        laidCarried = false;
        base.PostDeSpawn(map, mode);
    }

    /// <summary>Carried by another vehicle, its damage shows as it did on the ground (Framework 0.898.1, LL17).</summary>
    public int DrawCarried(Rot8 facing)
    {
        if (CarriedLooks.LayNow(Vehicle, laidCarried))
        {
            Sync();
            laidCarried = true;
        }
        return DamageLookDrawer.Count(shown, Props.looks.Count);
    }

    void Sync() => DamageLookDrawer.Sync(Vehicle, Props.looks, shown, KeyPrefix);
}

/// <summary>
/// Shows and hides a vehicle's damage looks through Vehicle Framework's overlays (Framework 0.749.0): the one drawer behind every vehicle's
/// damage looks and the bulk tanker's tank looks, each look keyed by its place in its list under the caller's prefix. Only what changed is
/// added or taken away. Presentation only.
/// </summary>
public static class DamageLookDrawer
{
    /// <summary>
    /// Shows each look while its part is below its share, and, where <paramref name="applies"/> is given, while that says the look applies
    /// (the tank's looks, for the kind of tank fitted). Does nothing unless the vehicle
    /// is on a map, or carried and drawn by its carrier (<see cref="CarriedLooks.Shown"/>).
    /// </summary>
    public static void Sync<T>(VehiclePawn vehicle, IReadOnlyList<T> looks, DamageMarkSet shown, string keyPrefix, Func<T, bool>? applies = null)
        where T : DamageLook
    {
        GraphicOverlayRenderer? renderer = vehicle.DrawTracker?.overlayRenderer;
        if (renderer == null || !CarriedLooks.Shown(vehicle) || looks.Count == 0) return;
        for (int i = 0; i < looks.Count; i++)
        {
            T look = looks[i];
            VehicleComponent? part = vehicle.statHandler?.GetComponent(look.part);
            bool show = look.overlay != null && part != null && (applies == null || applies(look))
                && DamageMarkRule.Shown(part.HealthPercent, look.belowHealth);
            if (!shown.Set(i, looks.Count, show)) continue;
            if (show) renderer.AddOverlay(keyPrefix + i, GraphicOverlay.Create(look.overlay!, vehicle));
            else renderer.RemoveOverlays(keyPrefix + i);
        }
    }

    /// <summary>How many of a list's looks are laid now (Framework 0.898.1).</summary>
    public static int Count(DamageMarkSet shown, int looks)
    {
        int laid = 0;
        for (int i = 0; i < looks; i++)
        {
            if (shown.IsShown(i)) laid++;
        }
        return laid;
    }

    /// <summary>Takes every look away, as when the vehicle leaves the map or must be drawn again from nothing.</summary>
    public static void Clear<T>(VehiclePawn vehicle, IReadOnlyList<T> looks, DamageMarkSet shown, string keyPrefix) where T : DamageLook
    {
        GraphicOverlayRenderer? renderer = vehicle.DrawTracker?.overlayRenderer;
        if (renderer != null)
        {
            for (int i = 0; i < looks.Count; i++) renderer.RemoveOverlays(keyPrefix + i);
        }
        shown.Clear();
    }
}
