using Phobos.Framework.Rules;
using RimWorld;
using Phobos.Framework.Vehicles.Rules;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A searchlight (Framework 0.366.0; the vehicle standard's batch 4, the owner's card of 28 Nov 2026: "Also a helicopter searchlight"). The
/// searchlight fitting brings a load of its own with a <see cref="BeamSpec"/>; while that load runs (switched on, at night, with power) a pool of
/// the game's own light stands a few cells ahead of the aircraft's nose and follows it as it flies over the map, hovers or taxis, as a real
/// searchlight under a helicopter's nose lights the ground it looks at. What the light does is the game's: work in its pool goes at
/// daylight's pace, and under Combat Extended a shot at someone standing in it is aimed by its light (Combat Extended reads the light at the
/// target, CE_Utility.GetLightingShift).
///
/// Cost: as the headlights' beam (<see cref="Headlights"/>), whose rule and cadence it shares: nothing while it is out; while lit, a look every
/// <see cref="Headlights.LookInterval"/> ticks and a move only when the aircraft has reached another cell. Whether it burns is decided on the
/// rare tick, at the vehicle's events and when its switch is pressed. Derived state: nothing is saved, and a loaded game lights it again.
/// The player's own aircraft only: another faction's has no switch (the light tier keeps no electrics).
/// <para>Since slice 29 of the 6 Dec 2026 round (FDP9 in docs/development/vehicle-fittings-depth.md) a crew member can turn it onto a spot or a
/// person within its beam's <see cref="BeamSpec.aimReachCells"/>: the pool stands there, and follows the person, while anyone able is aboard
/// to work it; out of reach, or with nobody aboard, it shines ahead as before and keeps its aim for when it can. The aim is the player's
/// order of the moment and is not saved: a loaded game shines ahead.</para>
/// </summary>
public sealed class Searchlight
{
    /// <summary>The fitting's load, by name (Fittings.xml, PhobosFitting_Searchlight).</summary>
    public const string LoadName = "searchlight";

    readonly CompPhobosVehicleSystems comp;
    readonly VehicleLight light = new VehicleLight("searchlight");
    int lastLook = -Headlights.LookInterval;

    public Searchlight(CompPhobosVehicleSystems comp) => this.comp = comp;

    LocalTargetInfo aim = LocalTargetInfo.Invalid;

    /// <summary>Whether the fitted searchlight can be turned at all (its beam has a reach).</summary>
    public bool CanAim => Load?.beam is { aimReachCells: > 0f };

    /// <summary>Where it is turned, or invalid while it shines ahead.</summary>
    public LocalTargetInfo Aim => aim;

    /// <summary>Why nobody can turn it now, or null: someone able must be aboard.</summary>
    public string? AimRefusal()
    {
        if (!CanAim) return "PhobosSearchlight_AimNone".Translate().Resolve();
        return Crewed() ? null : "PhobosSearchlight_AimNoCrew".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve();
    }

    bool Crewed()
    {
        foreach (Pawn pawn in comp.Vehicle.AllPawnsAboard)
            if (!pawn.Dead && !pawn.Downed && pawn.Awake() && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)) return true;
        return false;
    }

    /// <summary>Turns it onto a spot or a person (the player's order): it says what it did, and why not where it cannot.</summary>
    public void AimAt(LocalTargetInfo target)
    {
        if (AimRefusal() is { } why)
        {
            Messages.Message(why, comp.Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        float reach = Load!.beam!.aimReachCells;
        if (!target.IsValid || target.Cell.DistanceTo(comp.Vehicle.Position) > reach)
        {
            Messages.Message("PhobosSearchlight_AimTooFar".Translate(((int)reach).Named("CELLS")).Resolve(), comp.Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        aim = target;
        Messages.Message("PhobosSearchlight_Aimed".Translate(comp.Vehicle.LabelShort.Named("VEHICLE"), (target.Thing?.LabelShort ?? "PhobosSearchlight_ASpot".Translate().Resolve()).Named("TARGET")).Resolve(),
            comp.Vehicle, MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("vehicles.searchlight-aimed", comp.Vehicle))
            Seen.Note("vehicles.searchlight-aimed", comp.Vehicle, target.Thing?.LabelShort ?? target.Cell.ToString(), target.HasThing ? "person" : "spot",
                new[] { new System.Collections.Generic.KeyValuePair<string, double>("cells", target.Cell.DistanceTo(comp.Vehicle.Position)) });
        lastLook = -Headlights.LookInterval;
        if (light.Lit) Place();
    }

    /// <summary>Back to shining ahead.</summary>
    public void ClearAim()
    {
        aim = LocalTargetInfo.Invalid;
        Messages.Message("PhobosSearchlight_Ahead".Translate(comp.Vehicle.LabelShort.Named("VEHICLE")).Resolve(), comp.Vehicle, MessageTypeDefOf.SilentInput, historical: false);
        if (light.Lit) Place();
    }

    /// <summary>The cell it is turned onto now, or null while it shines ahead: the aim, within reach, with someone aboard to work it. A person
    /// gone from the map, or dead, ends the aim.</summary>
    IntVec3? Aimed(VehiclePawn vehicle, Map map, BeamSpec beam)
    {
        if (!aim.IsValid || beam.aimReachCells <= 0f) return null;
        if (aim.HasThing && (aim.Thing.Destroyed || !aim.Thing.Spawned || aim.Thing.Map != map || aim.Thing is Pawn { Dead: true }))
        {
            aim = LocalTargetInfo.Invalid;
            return null;
        }
        IntVec3 cell = aim.Cell;
        if (!cell.InBounds(map) || cell.DistanceTo(vehicle.Position) > beam.aimReachCells || !Crewed()) return null;
        return cell;
    }

    /// <summary>Whether the searchlight's pool is on the map now.</summary>
    public bool Lit => light.Lit;

    /// <summary>The fitted searchlight's load, while one is fitted and casts a beam; null otherwise.</summary>
    ElectricalLoadSpec? Load => comp.LoadNamed(LoadName) is { beam: not null } load ? load : null;

    bool ShouldBurn()
    {
        VehiclePawn vehicle = comp.Vehicle;
        return comp.Tier == DetailTier.Full && VehicleSystemsMod.Settings.headlightBeams && vehicle is { Spawned: true }
            && Load is { } load && comp.LoadActive(load.name);
    }

    /// <summary>Lights, moves or puts out the pool as the switch, the hour and the power say. On the rare tick, at events and at the switch.</summary>
    public void Update()
    {
        if (!ShouldBurn())
        {
            PutOut();
            return;
        }
        bool wasLit = light.Lit;
        Place();
        if (!wasLit && light.Lit && Seen.Wants("vehicles.searchlight-lit", comp.Vehicle))
        {
            Seen.Note("vehicles.searchlight-lit", comp.Vehicle, light.Cell.ToString(), OnMapFlight.Airborne(comp.Vehicle) ? "airborne" : "on the ground");
        }
    }

    /// <summary>Every tick: nothing while out; while lit, a look every few ticks, and a move only when the aircraft reached another cell.</summary>
    public void Tick()
    {
        if (!light.Lit) return;
        int now = Find.TickManager.TicksGame;
        if (!HeadlightRule.Due(lastLook, now, Headlights.LookInterval)) return;
        lastLook = now;
        Place();
    }

    void Place()
    {
        VehiclePawn vehicle = comp.Vehicle;
        if (Load?.beam is not { } beam || vehicle.Map is not { } map)
        {
            PutOut();
            return;
        }
        IntVec3 cell;
        if (Aimed(vehicle, map, beam) is { } aimed) cell = aimed;
        else
        {
            double heading = CompPhobosHitch.VehicleHeading(vehicle);
            IntVec3 at = vehicle.Position;
            (int x, int z) = HeadlightRule.BeamCell(at.x + 0.5, at.z + 0.5, heading, vehicle.VehicleDef.Size.z / 2.0, beam.ahead);
            cell = new IntVec3(x, 0, z).ClampInsideMap(map);
        }
        // Dimmed with the battery's voltage while the generator cannot carry every load, as the headlights are.
        light.Place(vehicle, map, cell, beam.radius, beam.colour * (beam.brightness * comp.LampShare));
    }

    /// <summary>Takes the pool off the map: switched off, out of power, by day, or the aircraft left the map.</summary>
    public void PutOut() => light.PutOut();
}
