using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Debug;
using Phobos.Framework.Defs;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Supplies used up from the vehicle's work store and cargo, and what each thing used up held (its charge and health), kept for the tick
/// it was taken in so a fitting can read it as its materials are paid. Split out of <see cref="CompPhobosVehicleSystems"/> by concern
/// (Framework 0.804.4, the owner's card rv-systems-file); the comp holds one and forwards what other code reads.
/// </summary>
internal sealed class VehicleTakenKits
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleTakenKits(CompPhobosVehicleSystems comp) => this.comp = comp;

    /// <summary>Uses up so many of a thing from the vehicle's work store, then its cargo; in a convoy away from any map, the whole convoy's
    /// (Framework 0.181.0, EM1). The store first (Framework 0.272.0), so supplies an older save carried in the hold are still used.</summary>
    // A building named as a supply is used up packed (PackedThings, Framework 0.265.0).
    internal void TakeFromCargo(ThingDef def, int count)
    {
        int fromStore = comp.WorkStore?.Take(def, count, NoteTaken) ?? 0;
        if (fromStore < count) Phobos.Framework.Items.PackedThings.Take(comp.Servicing.CargoNow(), def, count - fromStore, NoteTaken);
    }

    /// <summary>
    /// What the things just used up held, by Def (Framework 0.333.0: a house battery's charge, read from the battery a fitting was made
    /// from). Kept only for the tick it was taken in, since a fitting reads it in the same breath as its materials are paid. Never saved.
    /// </summary>
    readonly List<CompPhobosVehicleSystems.TakenKit> takenKits = new();
    int takenTick = -1;

    void NoteTaken(Thing thing)
    {
        int now = GameNow.Ticks();
        if (now != takenTick)
        {
            takenKits.Clear();
            takenTick = now;
        }
        double? charge = thing.TryGetComp<Phobos.Framework.Items.CompPhobosCharges>() is { } charges ? charges.Share : null;
        double health = thing.def.useHitPoints && thing.MaxHitPoints > 0 ? (double)thing.HitPoints / thing.MaxHitPoints : 1.0;
        for (int i = 0; i < thing.stackCount; i++) takenKits.Add(new CompPhobosVehicleSystems.TakenKit(thing.def, charge, health, CompPhobosForged.Of(thing)));
    }

    /// <summary>The things of these Defs used up this tick, which are then forgotten; empty when none were.</summary>
    internal List<CompPhobosVehicleSystems.TakenKit> TakeTakenKits(IEnumerable<ThingDef> defs)
    {
        var kits = new List<CompPhobosVehicleSystems.TakenKit>();
        if (takenTick != (GameNow.Ticks())) return kits;
        var wanted = new HashSet<ThingDef>(defs);
        for (int i = takenKits.Count - 1; i >= 0; i--)
        {
            if (!wanted.Contains(takenKits[i].Def)) continue;
            kits.Add(takenKits[i]);
            takenKits.RemoveAt(i);
        }
        return kits;
    }
}
