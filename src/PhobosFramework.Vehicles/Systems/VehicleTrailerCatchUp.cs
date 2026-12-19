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
/// A trailer's catch-up (Framework 0.133.0; docs/development/vehicle-trailers.md): whether what tows it is moving, and its tractor
/// bringing its systems up to now while it rides off the map, where nothing ticks it. Split out of <see cref="CompPhobosVehicleSystems"/>
/// by concern (Framework 0.804.4, the owner's card rv-systems-file); the comp holds one and forwards what other code reads.
/// </summary>
internal sealed class VehicleTrailerCatchUp
{
    readonly CompPhobosVehicleSystems comp;

    internal VehicleTrailerCatchUp(CompPhobosVehicleSystems comp) => this.comp = comp;

    /// <summary>The tractor catching this trailer up while it rides off the map in the hitch's holder, where nothing ticks it. Set only
    /// for the length of that update; never saved.</summary>
    internal CompPhobosVehicleSystems? catchingUpFor;

    /// <summary>Whether what tows this trailer is moving: on a map, its tractor's pather (the hitch drags the trailer cell by cell, so
    /// the trailer's own pather never moves); off the map, the tractor that is catching it up.</summary>
    internal bool TowMoving()
    {
        if (catchingUpFor != null) return catchingUpFor.Moving;
        // The vehicle that drives the line, not the one just in front: in a line that one is itself towed, and its own wheels never "move"
        // (the fault-read of 21 Nov 2026, H6: nothing behind an articulated tractor's rear half, or behind a plough, wore its tyres).
        return Hitches.Towing(comp.Vehicle) != null && CompPhobosHitch.HeadOf(comp.Vehicle) is { Spawned: true, vehiclePather.Moving: true };
    }

    /// <summary>
    /// The tractor's rare tick, while this trailer rides with it off the map (a caravan, the garage): brings the trailer's systems up to
    /// now, moving as the tractor moves. A trailer in the holder has no ticks of its own, so without this its tyres would never wear on
    /// the world map, and its next update on a map would count every hour away as standing still.
    /// </summary>
    public void CatchUpTowedBy(CompPhobosVehicleSystems tractor)
    {
        if (!comp.IsTrailer || catchingUpFor != null) return;
        catchingUpFor = tractor;
        try { comp.UpdateNow(); }
        finally { catchingUpFor = null; }
    }
}
