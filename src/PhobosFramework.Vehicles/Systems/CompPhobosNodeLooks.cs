using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Vehicles.Rules;
using SmashTools;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A comp that switches a node look on and off by its own state (Framework 0.196.0): a reversible plough's two sides. A look naming
/// <see cref="NodeLook.when"/> is shown while any comp of the vehicle says yes; the comp calls <see cref="CompPhobosNodeLooks.Refresh"/>
/// when its answer changes.
/// </summary>
public interface IVehicleLookSwitch
{
    bool ShowsLook(string when);
}

/// <summary>
/// One picture of a slot: shown when <see cref="node"/> or <see cref="fitting"/> is fitted, or while a comp says <see cref="when"/>, or the
/// stock look when none is named.
/// </summary>
public class NodeLook
{
    /// <summary>The upgrade node's key; null for the stock look.</summary>
    public string? node;
    /// <summary>A fitting whose picture this is, shown while it is fitted on any part (Framework 0.105.0: the recovery winch on a bumper,
    /// the auxiliary fuel tank in its cradle). Named instead of <see cref="node"/>.</summary>
    public PhobosVehicleFittingDef? fitting;
    /// <summary>A state a comp of the vehicle reports (IVehicleLookSwitch), such as "turned" (Framework 0.196.0). Named instead of the others.</summary>
    public string? when;
    public GraphicDataOverlay? look;

    /// <summary>Whether this is the stock look: no node, no fitting and no state.</summary>
    public bool Stock => node == null && fitting == null && when == null;
}

/// <summary>A place on the vehicle whose picture depends on the upgrades fitted, such as a fan, a mast or a tipping body.</summary>
public class NodeLookSlot
{
    /// <summary>A stable name for the slot, unique on the vehicle; it names the slot's overlay and is never saved.</summary>
    public string key = "";
    /// <summary>In order: the first whose node is fitted is shown, else the stock look (<see cref="NodeLookRule"/>).</summary>
    public List<NodeLook> looks = new();
    /// <summary>
    /// Turret keys (Framework 0.296.0; the owner's card of 25 Nov 2026, the gun shield): the slot's picture is drawn where the first of
    /// these turrets on the vehicle stands and turned with it, about the picture's centre, as Vehicle Framework turns a turret. Empty for a
    /// picture that stays put.
    /// </summary>
    public List<string> followsTurrets = new();
    /// <summary>Made at start-up from a fitting's own picture (<see cref="PhobosFittingPictureExtension"/>), not written in XML.</summary>
    [Unsaved] internal bool ofFitting;
}

/// <summary>Pictures that change with what is fitted, on any VehicleDef: each slot shows the first of its looks whose upgrade node or
/// fitting is fitted (or whose state a comp reports), else its stock look, so a stock part's picture gives way to its upgrade's.
/// Vehicle Framework's own node overlays can only add a picture, never take the stock one away. Each slot needs its own <c>key</c>,
/// and each look names at most one of <c>node</c>, <c>fitting</c> and <c>when</c>.</summary>
public class CompProperties_PhobosNodeLooks : VehicleCompProperties
{
    public List<NodeLookSlot> slots = new();

    public CompProperties_PhobosNodeLooks() => compClass = typeof(CompPhobosNodeLooks);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        foreach (IGrouping<string, NodeLookSlot> twin in slots.GroupBy(s => s.key).Where(g => g.Count() > 1))
            yield return $"CompProperties_PhobosNodeLooks: slot key \"{twin.Key}\" is used {twin.Count()} times; each slot needs its own key";
        foreach (NodeLookSlot slot in slots)
        {
            if (slot.looks.Any(l => (l.node != null ? 1 : 0) + (l.fitting != null ? 1 : 0) + (l.when != null ? 1 : 0) > 1))
                yield return $"CompProperties_PhobosNodeLooks: a look in slot \"{slot.key}\" names more than one of a node, a fitting and a state; name one";
        }
    }

    /// <summary>Whether any look is shown by a fitting, so the comp watches the fittings.</summary>
    public bool WatchesFittings => slots.Any(s => s.looks.Any(l => l.fitting != null || l.when != null));

    /// <summary>Whether any look is shown by a state of a fitting's own (Framework 0.494.0: a radar mast raised at a halt), so the comp asks the
    /// states on the rare tick as well.</summary>
    public bool WatchesFittingStates => slots.Any(s => s.ofFitting && s.looks.Any(l => l.when != null));
}

/// <summary>
/// Draws each slot's picture over the body, chosen by the upgrades fitted, and changes it when an upgrade is fitted or removed (owner, 12 Nov
/// 2026: the generator set's stock fan gives way to the heavy-duty fan). Presentation only: it reads the upgrade tree and changes nothing
/// else. Vehicle Framework's own node overlays can only add a picture, never take the stock one away, which is why this exists. Nothing is
/// saved: the pictures are set again from the fitted upgrades at every spawn.
/// </summary>
public class CompPhobosNodeLooks : VehicleComp, ICarriedLook
{
    const string KeyPrefix = "PhobosNodeLook_";
    bool registered;
    /// <summary>Whether the pictures are laid now, so a carry lays them once (Framework 0.898.1). Never saved.</summary>
    bool laid;
    /// <summary>How many pictures are laid now. Never saved.</summary>
    int shownCount;
    /// <summary>The fittings' change count when the pictures were last set; -1 to set them again. Never saved.</summary>
    int fittingsVersion = -1;
    /// <summary>Which fittings' state looks were shown when the pictures were last set, one bit each in slot order. Never saved.</summary>
    long statesShown;
    /// <summary>The pictures shown now that follow a turret, set again at each refresh (Framework 0.296.0). Never saved.</summary>
    readonly List<(NodeLookSlot slot, GraphicOverlay overlay)> following = new();

    /// <summary>The fittings' slots with a picture since this was loaded. Never saved.</summary>
    readonly HashSet<string> fittingShown = new();

    CompProperties_PhobosNodeLooks Props => (CompProperties_PhobosNodeLooks)props;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        LongEventHandler.ExecuteWhenFinished(Refresh);
    }

    public override void EventRegistration()
    {
        base.EventRegistration();
        if (registered) return;
        registered = true;
        Vehicle.AddEvent(VehicleEventDefOf.UpgradeCompleted, Refresh);
        Vehicle.AddEvent(VehicleEventDefOf.UpgradeRefundCompleted, Refresh);
    }

    /// <summary>A fitting is fitted or taken off by a job, with no event of Vehicle Framework's, so a slot shown by a fitting checks the
    /// fittings' change count on the rare tick: one comparison, and a refresh only when something changed.</summary>
    public override void CompTickRare()
    {
        base.CompTickRare();
        if (!Props.WatchesFittings) return;
        int version = Systems?.Fittings.Version ?? -1;
        if (version != fittingsVersion || (Props.WatchesFittingStates && Vehicle.Spawned && FittingStates() != statesShown)) Refresh();
    }

    /// <summary>The fittings' state looks shown now, one bit each (Framework 0.494.0): a few comp lookups on the rare tick, only on a design whose
    /// fittings have a state look.</summary>
    long FittingStates()
    {
        long bits = 0;
        int bit = 0;
        foreach (NodeLookSlot slot in Props.slots)
        {
            if (!slot.ofFitting) continue;
            foreach (NodeLook look in slot.looks)
            {
                if (look.when == null) continue;
                if (bit < 64 && StateShown(look.when)) bits |= 1L << bit;
                bit++;
            }
        }
        return bits;
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        GraphicOverlayRenderer? renderer = Vehicle.DrawTracker?.overlayRenderer;
        if (renderer != null)
        {
            foreach (NodeLookSlot slot in Props.slots) renderer.RemoveOverlays(KeyPrefix + slot.key);
        }
        following.Clear();
        laid = false;
        fittingsVersion = -1;
        base.PostDeSpawn(map, mode);
    }

    CompPhobosVehicleSystems? Systems => Vehicle.GetComp<CompPhobosVehicleSystems>();

    bool Met(NodeLook look, VehicleFittings? fittings)
    {
        if (look.when != null) return StateShown(look.when);
        return look.fitting != null ? fittings?.Has(look.fitting) == true : VehicleUpgrades.Unlocked(Vehicle, look.node!);
    }

    bool StateShown(string when)
    {
        List<ThingComp> comps = Vehicle.AllComps;
        for (int i = 0; i < comps.Count; i++)
        {
            if (comps[i] is IVehicleLookSwitch lookSwitch && lookSwitch.ShowsLook(when)) return true;
        }
        return false;
    }

    /// <summary>Shows each slot's chosen picture, and only that one. Public since Framework 0.196.0, for a comp whose state a look follows.</summary>
    public void Refresh()
    {
        GraphicOverlayRenderer? renderer = Vehicle.DrawTracker?.overlayRenderer;
        if (renderer == null) return;
        VehicleFittings? fittings = Systems?.Fittings;
        fittingsVersion = fittings?.Version ?? -1;
        if (Props.WatchesFittingStates) statesShown = FittingStates();
        following.Clear();
        // On the map, or carried and shown (Framework 0.898.1, LL17).
        laid = CarriedLooks.Shown(Vehicle);
        shownCount = 0;
        foreach (NodeLookSlot slot in Props.slots)
        {
            string key = KeyPrefix + slot.key;
            renderer.RemoveOverlays(key);
            if (!laid) continue;
            int chosen = NodeLookRule.Choose(slot.looks.Select(l => l.Stock ? (bool?)null : Met(l, fittings)).ToList());
            GraphicDataOverlay? look = chosen < 0 ? null : slot.looks[chosen].look;
            // Test row 1136: a fitting's picture shown before, and none in its slot now.
            if (slot.ofFitting && look == null && fittingShown.Remove(slot.key)) Seen.Note("vehicles.fitting-picture-gone", Vehicle, null, slot.key);
            if (look == null) continue;
            if (slot.ofFitting) fittingShown.Add(slot.key);
            GraphicOverlay overlay = GraphicOverlay.Create(look, Vehicle);
            renderer.AddOverlay(key, overlay);
            shownCount++;
            if (slot.ofFitting && Seen.Wants("vehicles.fitting-picture", Vehicle, slot.key)) Seen.Note("vehicles.fitting-picture", Vehicle, Vehicle.LabelShort, slot.key);
            // A fitting's picture for a state of it, shown (Framework 0.494.0, row 1975): the radar mast up at a halt.
            if (slot.ofFitting && slot.looks[chosen].when is { } state && Seen.Wants("vehicles.fitting-state-look", Vehicle, state))
                Seen.Note("vehicles.fitting-state-look", Vehicle, Vehicle.LabelShort, state);
            if (slot.followsTurrets.Count == 0) continue;
            following.Add((slot, overlay));
            // A picture that turns with a turret, shown (Framework 0.296.0, row 536): the gun shield.
            if (Seen.Wants("vehicles.turret-follow", Vehicle, slot.key)) Seen.Note("vehicles.turret-follow", Vehicle, Vehicle.LabelShort, slot.key);
        }
        if (following.Count > 0) Follow(Vehicle.FullRotation);
    }

    /// <summary>
    /// Keeps each turret-following picture on its turret, turned as the turret is (Framework 0.296.0): a few field writes a frame, and only
    /// while such a picture is shown, so a vehicle without one pays a list count. Presentation only.
    /// </summary>
    public override void PostDraw()
    {
        base.PostDraw();
        if (following.Count > 0) Follow(Vehicle.FullRotation);
    }

    /// <summary>Carried by another vehicle: the same pictures, the turret-following ones by the way it is drawn (Framework 0.898.1).</summary>
    public int DrawCarried(Rot8 facing)
    {
        if (CarriedLooks.LayNow(Vehicle, laid)) Refresh();
        if (following.Count > 0) Follow(facing);
        return laid ? shownCount : 0;
    }

    void Follow(Rot8 facing)
    {
        IReadOnlyList<VehicleTurret>? turrets = Vehicle.CompVehicleTurrets?.Turrets;
        if (turrets == null) return;
        foreach ((NodeLookSlot slot, GraphicOverlay overlay) in following)
        {
            VehicleTurret? gun = null;
            for (int i = 0; i < turrets.Count && gun == null; i++)
            {
                if (slot.followsTurrets.Contains(turrets[i].key)) gun = turrets[i];
            }
            if (gun == null) continue;
            overlay.Transform.rotation = gun.TurretRotation - facing.AsAngle;
            OverlayPosition.Set(overlay.Transform, gun.TurretOffset(facing));
        }
    }
}
