using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Loading a station again in flight (Framework 0.1014.0; docs/development/aircraft/vehicle-ac130u.md, GS38): the person in the seat the station names takes a
/// spare from her cargo and puts it in, one at a time, up to what the player ordered there. Any aircraft's station may ask for it (<see cref="StationSpec.reloadRole"/>).
/// <para>Cost: one look a second over her few stations, only while she flies over a map. Nothing is saved: one in hand as the game is saved is begun again.</para>
/// </summary>
public sealed partial class CompPhobosStores
{
    const int TicksPerSecond = 60;

    /// <summary>A longer break between two looks than this (she landed, or left the map) and the one in hand is begun again.</summary>
    const int ReloadBreakTicks = 150;

    // Not saved: after a load the one in hand is begun again.
    int reloadLooked = -9999;

    // One person loads one station at a time; used only within a look.
    static readonly HashSet<string> atWork = new();

    /// <summary>What should go into a station that is reloaded in flight, or null: it is not one, or holds all it should, or something else hangs there.</summary>
    static ThingDef? ReloadWants(StoreStation station) =>
        station.Spec?.reloadRole != null && station.Plan is { Store: { } store, Count: var wanted } && station.Count < wanted && (station.Store == null || station.Store == store) ? store : null;

    Thing? Spare(ThingDef store)
    {
        if (Vehicle.inventory?.innerContainer is not { } cargo) return null;
        for (int i = 0; i < cargo.Count; i++)
        {
            if (cargo[i].def == store) return cargo[i];
        }
        return null;
    }

    /// <summary>What stops a station that wants one from being loaded, as the end of its line's key, or null when nothing does.</summary>
    string? ReloadStops(StoreStation station) =>
        ReloadWants(station) is not { } store || Spare(store) == null ? "NoSpare" : SeatWork.Attended(Vehicle, station.Spec!.reloadRole!) ? null : "Nobody";

    /// <summary>The flight's look, once a second in the air.</summary>
    public void ReloadLook(int now)
    {
        bool fresh = now - reloadLooked > ReloadBreakTicks;
        reloadLooked = now;
        atWork.Clear();
        for (int i = 0; i < stations.Count; i++)
        {
            StoreStation station = stations[i];
            if (station.Spec is not { reloadRole: { } role } spec) continue;
            bool mayWork = ReloadStops(station) == null && atWork.Add(role);
            (station.ReloadDue, bool loaded) = StationReloadRule.Look(fresh ? -1 : station.ReloadDue, now, mayWork, Mathf.RoundToInt(spec.reloadSeconds * TicksPerSecond));
            if (loaded) LoadOne(station, spec);
        }
    }

    void LoadOne(StoreStation station, StationSpec spec)
    {
        if (ReloadWants(station) is not { } store || Spare(store) is not { } spare) return;
        ThingOwner cargo = Vehicle.inventory.innerContainer;
        if (ThingMoves.Transfer(cargo, spare, station.Held, 1) == 0) return;
        Changed();
        if (Seen.Wants("aircraft.station-reloaded", Vehicle, spec.key))
            Seen.Note("aircraft.station-reloaded", Vehicle, store.label, spec.key, new List<KeyValuePair<string, double>>
            {
                new("loaded", station.Count), new("ordered", station.Plan.Count), new("spares", cargo.TotalStackCountOfDef(store)), new("secondsEach", spec.reloadSeconds),
            });
    }

    /// <summary>In the air, a line for each station still short of what was ordered: who loads it and when the next is in, or what stops it. Null with none.</summary>
    string? ReloadLines()
    {
        if (!OnMapFlight.Airborne(Vehicle)) return null;
        string? lines = null;
        for (int i = 0; i < stations.Count; i++)
        {
            StoreStation station = stations[i];
            if (station.Spec is not { reloadRole: { } role } spec || ReloadWants(station) is not { } store) continue;
            string line = ("PhobosStores_Reload" + (ReloadStops(station) ?? "Next")).Translate(spec.label.CapitalizeFirst().Named("STATION"), station.Count.Named("COUNT"), station.Plan.Count.Named("ORDERED"),
                (SeatWork.Label(Vehicle, role) ?? role).Named("SEAT"), store.label.Named("STORE"), Vehicle.inventory.innerContainer.TotalStackCountOfDef(store).Named("SPARES"),
                SecondsLeft(station, spec).Named("SECONDS")).Resolve();
            lines = lines == null ? line : lines + "\n" + line;
        }
        return lines;
    }

    static int SecondsLeft(StoreStation station, StationSpec spec) =>
        station.ReloadDue < 0 ? Mathf.CeilToInt(spec.reloadSeconds) : Mathf.Max(1, Mathf.CeilToInt((station.ReloadDue - Find.TickManager.TicksGame) / (float)TicksPerSecond));
}
