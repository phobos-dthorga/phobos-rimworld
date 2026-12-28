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
/// The pipes and conduits a parked vehicle lays beneath it: the underlay for each network (saved by the comp), whether it lays them now,
/// what a fuel line touching it is doing, and settling them once a loaded game stands. Split out of <see cref="CompPhobosVehicleSystems"/>
/// by concern (Framework 0.804.4, the owner's card rv-systems-file); the comp holds one and forwards what other code reads.
/// </summary>
internal sealed class VehiclePipeUnderlays
{
    readonly CompPhobosVehicleSystems comp;

    internal VehiclePipeUnderlays(CompPhobosVehicleSystems comp) => this.comp = comp;

    internal void SettlePipesAfterLoad()
    {
        if (!comp.Vehicle.Spawned) return;
        VehiclePipes.AfterLoad(comp);
        VehiclePipes.Update(comp);
    }

    /// <summary>The pipes this vehicle has laid beneath it for one network, made the first time they are asked for.</summary>
    public Phobos.Framework.Persistence.PipeUnderlay Underlay(string key)
    {
        if (!comp.pipeUnderlays.TryGetValue(key, out Phobos.Framework.Persistence.PipeUnderlay? underlay))
        {
            underlay = new Phobos.Framework.Persistence.PipeUnderlay();
            comp.pipeUnderlays[key] = underlay;
        }
        return underlay;
    }

    /// <summary>The networks it holds pipes for whose keys start like this, for a link to take up what it no longer needs.</summary>
    public List<KeyValuePair<string, Phobos.Framework.Persistence.PipeUnderlay>> UnderlaysStartingWith(string prefix) =>
        comp.pipeUnderlays.Where(pair => pair.Key.StartsWith(prefix, System.StringComparison.Ordinal)).ToList();

    /// <summary>What a fuel line touching the parked vehicle is doing for its tank, in words, for the inspect pane; set by the pipe link
    /// at each look, never saved.</summary>
    public string? PipeFuelLine { get; set; }

    /// <summary>
    /// Whether its pipes and conduits lie beneath it now (Framework 0.108.0; owner, 13 Nov 2026, UndersideRule): the player's, standing on a map, not moving.
    /// Framework 0.120.5 (fault-read H5): a vehicle on the recovery tow counts as moving, as a towed trailer does. On a trailer this host lays none
    /// (Framework 0.133.0): the trailer's own comp (CompPhobosTrailer) lays its pipes. Framework 0.618.1 (the owner's answer of 12 Dec 2026, R5): its
    /// engine starting no longer takes them up; only moving does. Framework 0.965.1: nor does it lay any in the air.
    /// </summary>
    public bool ParkedForPipes => !comp.IsTrailer && Phobos.Framework.Rules.UndersideRule.Lays(comp.Vehicle.Spawned, comp.Vehicle.Faction == Faction.OfPlayer,
        comp.Vehicle.vehiclePather is { Moving: true } || Hitches.Towing(comp.Vehicle) != null, OnMapFlight.Airborne(comp.Vehicle));

    bool parkedAtLook;
    IntVec3 stoodAtLook = IntVec3.Invalid;

    /// <summary>
    /// Whether its pipes want a look now rather than at their next turn (Framework 0.965.1): it has taken off or landed since the last, or stands
    /// parked somewhere else with no word that it moved. Asked every rare tick; one read of its state and a comparison.
    /// </summary>
    internal bool LookDue()
    {
        bool parked = ParkedForPipes;
        if (parked == parkedAtLook && (!parked || comp.Vehicle.Position == stoodAtLook)) return false;
        parkedAtLook = parked;
        stoodAtLook = comp.Vehicle.Position;
        return true;
    }
}
