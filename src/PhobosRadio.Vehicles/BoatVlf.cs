using System.Collections.Generic;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// A trailed wire's figures (Radio 0.508.0; docs/development/submarine-signals.md, VL17), on its fitting: how deep the boat may be while it streams,
/// at what share of her best speed at most, and how far under the sea the wire itself floats. The defaults are the owner's card of 16 Dec 2026, "60 m, at a
/// third of her speed"; the float depth is authored [A]: a buoyant wire floats just under the surface.
/// </summary>
public class VlfWireExtension : DefModExtension
{
    public float deepestMetres = 60f;
    public float fastestSpeedShare = 1f / 3f;
    public float floatsAtMetres = 1f;
}

/// <summary>
/// A boat's VLF ears (Radio 0.508.0; docs/development/submarine-signals.md, VL6 and VL17; the owner's card vl-elf-when, "With the boat's first receiver").
/// A <b>VLF receiver</b> fitted in her receiver bay hears through a loop on her hull, so its aerial is as deep as she is; a <b>trailed wire</b> beside it
/// floats near the surface while she is no deeper than its figure and no faster than its share of her speed, so she hears from below her hull's own reach.
/// A receiver in a case in her hold is as deep as she is too. Her crew aboard read what comes.
/// <para>Cost: asked by the VLF timetable once a game hour while something waits, for each of the player's caravans: one look at each vehicle's fittings,
/// none for a caravan with no vehicle.</para>
/// </summary>
public static class BoatVlf
{
    /// <summary>What the receiver fitting grants (Vlf.xml in the vehicles' Defs).</summary>
    public const string ReceiverGrant = "RadioVlfReceiver";
    /// <summary>What the trailed wire grants.</summary>
    public const string WireGrant = "RadioVlfTrailedWire";

    /// <summary>What a caravan's boats say of its listening, or null for a caravan with no vehicle.</summary>
    public static VlfEar? Of(Caravan caravan)
    {
        if (caravan is not VehicleCaravan convoy || convoy.VehiclesListForReading is not { Count: > 0 } vehicles) return null;
        bool receiver = false;
        bool underWay = convoy.pather.MovingNow;
        double hull = 0.0;
        double best = double.PositiveInfinity;
        var aboard = new List<Pawn>();
        var hulls = new List<Thing>();
        foreach (VehiclePawn vehicle in vehicles)
        {
            aboard.AddRange(vehicle.AllPawnsAboard);
            double depth = DepthOf(vehicle, out CompPhobosSubmersible? boat);
            hull = System.Math.Max(hull, depth);
            if (!Feeds.Works(vehicle, ReceiverGrant)) continue;
            receiver = true;
            hulls.Add(vehicle);
            best = System.Math.Min(best, AerialDepth(vehicle, boat, depth, underWay));
        }
        // A case in the hold, with no receiver fitted, listens from inside the deepest hull: the caravan goes under whole.
        return new VlfEar(receiver, receiver ? best : hull, ListensUnderWay: receiver, aboard, hulls);
    }

    /// <summary>How deep a vehicle is now, in metres: nought on the surface or for a vehicle that cannot dive.</summary>
    public static double DepthOf(VehiclePawn vehicle, out CompPhobosSubmersible? boat)
    {
        boat = Submersibles.CompOf(vehicle);
        return boat is { Down: true } ? boat.DepthOf(boat.Rung) : 0.0;
    }

    /// <summary>Where a fitted receiver's aerial is: the wire's float depth while it streams, else her hull's own depth.</summary>
    static double AerialDepth(VehiclePawn vehicle, CompPhobosSubmersible? boat, double depth, bool underWay) =>
        depth > 0 && Streaming(vehicle, boat, depth, underWay) is { } wire ? System.Math.Min(depth, wire.floatsAtMetres) : depth;

    /// <summary>The trailed wire's figures where it is fitted, working and streaming now (no deeper than it reaches, no faster than it allows); else null.</summary>
    public static VlfWireExtension? Streaming(VehiclePawn vehicle, CompPhobosSubmersible? boat, double depth, bool underWay)
    {
        if (Wire(vehicle) is not { } wire || depth > wire.deepestMetres + 1e-6) return null;
        float share = underWay && boat != null ? boat.SpeedShare : 0f;
        return share <= wire.fastestSpeedShare + 1e-4f ? wire : null;
    }

    /// <summary>The fitted, working trailed wire's figures, or null.</summary>
    public static VlfWireExtension? Wire(VehiclePawn vehicle)
    {
        if (vehicle.GetComp<CompPhobosVehicleSystems>() is not { } systems || !Feeds.Works(systems, WireGrant)) return null;
        foreach (PhobosVehicleFittingDef fitting in systems.Fittings.FittedDefs())
            if (fitting.grants.Contains(WireGrant) && fitting.GetModExtension<VlfWireExtension>() is { } wire) return wire;
        return null;
    }
}

/// <summary>Registers the boats' VLF ears with the radio core (Radio 0.508.0).</summary>
[StaticConstructorOnStartup]
public static class BoatVlfStartup
{
    static BoatVlfStartup() => VlfEars.Register(BoatVlf.Of);
}
