using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Environment;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A building that is one vehicle's own place: a depot bay's pad, an aircraft's stand (Framework 0.891.0; docs/development/aircraft-orders.md, AO5).
/// It holds the assignment and saves it; whose place is whose is asked of <see cref="AssignedPlaces{T}"/>. A subclass joins its map's list
/// (<see cref="MapRegistry{T}"/>) under its own type.
/// </summary>
public abstract class CompPhobosAssignedPlace : ThingComp
{
    VehiclePawn? assigned;

    /// <summary>The name its vehicle is saved under; never changed once a save holds it.</summary>
    protected abstract string SavedKey { get; }

    /// <summary>The vehicle it is kept for, or null.</summary>
    public VehiclePawn? Assigned => assigned is { Destroyed: false } ? assigned : null;

    internal void SetAssigned(VehiclePawn? vehicle)
    {
        if (assigned == vehicle) return;
        assigned = vehicle;
        AssignmentChanged();
    }

    /// <summary>Its vehicle was changed.</summary>
    protected virtual void AssignmentChanged()
    {
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        // A vehicle destroyed since it was assigned is not written: a reference to it could not be found on the next load.
        if (Scribe.mode == LoadSaveMode.Saving && assigned is { Destroyed: true }) assigned = null;
        Scribe_References.Look(ref assigned, SavedKey);
    }
}

/// <summary>Whose place is whose, for one kind of place: on each map one vehicle to a place, and one place to a vehicle.</summary>
public static class AssignedPlaces<T> where T : CompPhobosAssignedPlace
{
    /// <summary>A faction's places on a map, from the map's own list (step S8: walking every colony building for it showed in a recording).</summary>
    public static IEnumerable<T> On(Map map, Faction? faction)
    {
        IReadOnlyList<T> places = MapRegistry<T>.On(map);
        for (int i = 0; i < places.Count; i++)
        {
            if (places[i].parent.Faction == faction) yield return places[i];
        }
    }

    /// <summary>This vehicle's place on a map, or null. The vehicle need not be there: an aircraft on its way home asks too.</summary>
    public static T? Of(VehiclePawn vehicle, Map? map, Faction? faction)
    {
        IReadOnlyList<T> places = MapRegistry<T>.On(map);
        for (int i = 0; i < places.Count; i++)
        {
            if (places[i].Assigned == vehicle && places[i].parent.Faction == faction) return places[i];
        }
        return null;
    }

    /// <summary>Keeps this place for a vehicle, taking it from any other place on the map first; null keeps it for nobody.</summary>
    public static void Assign(T place, VehiclePawn? vehicle)
    {
        if (vehicle != null)
        {
            foreach (T other in On(place.parent.Map, place.parent.Faction).ToList())
            {
                if (other != place && other.Assigned == vehicle) other.SetAssigned(null);
            }
        }
        place.SetAssigned(vehicle);
    }
}
