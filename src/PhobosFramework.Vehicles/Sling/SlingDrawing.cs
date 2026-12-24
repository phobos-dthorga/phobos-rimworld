using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What hangs from helicopters (Framework 0.99.0). A slung vehicle is held inside its helicopter's sling, so anything that lists vehicles
/// by place (the world map's tabs, the fleet board) must ask here to see it: a list of vehicles, each followed by its slung load.
/// </summary>
public static class SlingLoads
{
    /// <summary>The vehicle hanging from this one's sling, or null.</summary>
    public static VehiclePawn? Of(VehiclePawn? carrier) => carrier?.GetComp<CompPhobosSling>()?.Carried;

    /// <summary>How deep a vehicle within a vehicle is followed: a machine on the deck of a trailer behind a truck (a guard, authored).</summary>
    const int MostDeep = 16;

    /// <summary>The same vehicles, each followed by what it carries off the map: the load on its sling, what it tows along, and since
    /// Framework 0.905.0 (LL23) the vehicles in its holds or on its deck, and what those carry in turn.</summary>
    public static IEnumerable<VehiclePawn> WithLoads(IEnumerable<VehiclePawn> vehicles)
    {
        foreach (VehiclePawn vehicle in vehicles)
        {
            yield return vehicle;
            foreach (VehiclePawn carried in CarriedBy(vehicle)) yield return carried;
        }
    }

    public static bool CarriesAny(VehiclePawn vehicle)
    {
        foreach (VehiclePawn _ in CarriedBy(vehicle)) return true;
        return false;
    }

    /// <summary>What this vehicle carries off the map, and what that carries in turn.</summary>
    public static IEnumerable<VehiclePawn> CarriedBy(VehiclePawn vehicle, int deep = 0)
    {
        if (deep >= MostDeep) yield break;
        if (Of(vehicle) is { } load)
        {
            yield return load;
            foreach (VehiclePawn within in CarriedBy(load, deep + 1)) yield return within;
        }
        // A trailer or a towed vehicle taken along off the map by the hitch (Framework 0.104.0).
        if (CompPhobosHitch.TowedAlong(vehicle) is { } towed)
        {
            yield return towed;
            foreach (VehiclePawn within in CarriedBy(towed, deep + 1)) yield return within;
        }
        foreach (VehiclePawn held in VehicleHolds.Held(vehicle))
        {
            yield return held;
            foreach (VehiclePawn within in CarriedBy(held, deep + 1)) yield return within;
        }
    }

    /// <summary>The vehicle this one is slung under or aboard, or null when it stands, drives or is towed.</summary>
    public static VehiclePawn? CarrierOf(VehiclePawn vehicle) =>
        vehicle.ParentHolder is ThingComp { parent: VehiclePawn carrier } comp and not CompPhobosHitch ? carrier : null;

    /// <summary>The vehicles a world object itself holds: an aircraft in flight, or a convoy's.</summary>
    public static IEnumerable<VehiclePawn> CarriersIn(WorldObject? place) => place switch
    {
        AerialVehicleInFlight aircraft when aircraft.Vehicle != null => new[] { aircraft.Vehicle },
        VehicleCaravan convoy => convoy.VehiclesListForReading,
        _ => Enumerable.Empty<VehiclePawn>(),
    };
}

/// <summary>
/// The slung load in a helicopter's take-off and landing (Framework 0.99.0; the owner's report of 12 Nov 2026 that a lifted vehicle
/// "disappears into the aether"). Vehicle Framework draws the flying helicopter from a stand-in on the map; this draws what it carries
/// below it, with two strops, each frame the stand-in is drawn. Presentation only: where the load is and what a lift does are the sling
/// comp's. SlingRule.Hang places it.
/// </summary>
public static class SlingDrawing
{
    /// <summary>How far below the helicopter's picture the load hangs, in cells (authored).</summary>
    public const float StropCells = 3f;
    /// <summary>How far along the load, from its middle, each strop is made fast, as a share of its length (authored).</summary>
    const float StropSpread = 0.3f;
    const float StropWidth = 0.09f;
    /// <summary>Strops are not drawn until the hook is this far from the load, in cells: nothing to see before that.</summary>
    const float StropsFromCells = 0.6f;
    const string GuardKey = "A slung load in flight";

    static Material? stropMaterial;
    static Material Strop => stropMaterial ??= SolidColorMaterials.SimpleSolidColorMaterial(new Color(0.13f, 0.13f, 0.12f));

    // Vehicle Framework's build names Unity's types from another Unity version, so the compiler refuses its members that take or return a
    // Vector3, though at run time it is the one Vector3 (as OverlayPosition and VehiclePicture found). This one is called by name.
    static MethodInfo? trueCentre;
    static bool resolved;

    static void Resolve()
    {
        resolved = true;
        trueCentre = AccessTools.Method(typeof(VehiclePawn), "TrueCenter", new[] { typeof(IntVec3), typeof(float?) });
    }

    /// <summary>Draws the load of the helicopter this stand-in flies, if it has one. Guarded: it runs every frame (KitGuard).</summary>
    public static void Draw(VehicleSkyfaller flight)
    {
        VehiclePawn? helicopter = flight.vehicle;
        CompPhobosSling? sling = helicopter?.GetComp<CompPhobosSling>();
        Thing? load = sling?.Load;
        if (helicopter == null || sling == null || load == null || KitGuard.Resting(GuardKey)) return;
        try
        {
            if (!resolved) Resolve();
            Vector3 hook = ((Thing)flight).DrawPos;
            if (sling.pictureFlight != flight.thingIDNumber)
            {
                // The spot on the ground this flight left or comes down to: found once per flight, as Vehicle Framework finds it.
                sling.pictureGround = GroundUnder(helicopter, flight, hook.y);
                sling.pictureFlight = flight.thingIDNumber;
            }
            DrawBelow(load, hook, sling.pictureGround, sling.LiftedFrom);
        }
        catch (System.Exception e) { KitGuard.Report(GuardKey, e); }
    }

    /// <summary>
    /// The load of a helicopter that flies on the map by itself (the Hind, Framework 0.102.0), drawn from the sling's PostDraw while it is in
    /// the air. Such a helicopter is drawn where it is, its height shown by its climb (0 on the ground, 1 at cruise) rather than by distance
    /// up the screen, so the load is drawn hanging that share of the strops' length below it. Guarded: it runs every frame (KitGuard).
    /// </summary>
    public static void DrawUnderFlying(VehiclePawn helicopter, Thing load, Vector3? stood)
    {
        if (KitGuard.Resting(GuardKey)) return;
        try
        {
            Vector3 hook = ((Thing)helicopter).DrawPos;
            float height = OnMapFlight.Climb(helicopter) * StropCells;
            DrawBelow(load, hook, new Vector3(hook.x, hook.y, hook.z - height), stood);
        }
        catch (System.Exception e) { KitGuard.Report(GuardKey, e); }
    }

    /// <summary>The load and its strops under a hook drawn at <paramref name="hook"/>, the helicopter's spot on the ground being
    /// <paramref name="ground"/> (SlingRule.Hang places the load).</summary>
    static void DrawBelow(Thing load, Vector3 hook, Vector3 ground, Vector3? stood)
    {
        // A hull (Framework 0.197.0) is drawn as Vehicle Framework draws it standing: by the picture of the vehicle it was. After a load
        // that picture is gone until the hull next stands on a map; then nothing is drawn, and the hull is carried all the same.
        VehiclePawn? picture = load as VehiclePawn ?? (load as VehicleBuilding)?.vehicle;
        if (picture == null && load is VehicleBuilding) return;
        (double x, double z, double paidOut) = SlingRule.Hang(hook.x - ground.x, hook.z - ground.z, StropCells,
            stood.HasValue ? stood.Value.x - ground.x : null, stood.HasValue ? stood.Value.z - ground.z : null);

        // One layer below the helicopter, so its body and rotors cover the load as they would from above.
        var at = new Vector3(ground.x + (float)x, hook.y - Altitudes.AltInc, ground.z + (float)z);
        float length;
        if (picture != null)
        {
            // Framework 0.898.1 (LL17): a vehicle is drawn whole, with its fittings, its arm and its damage; a hull by its body alone.
            bool drawn = load is VehiclePawn ? CarriedLooks.Draw(picture, at, picture.FullRotation) : CarriedLooks.DrawBody(picture, at, new Rot8(load.Rotation));
            if (!drawn) return;
            length = picture.VehicleDef.Size.z;
        }
        else
        {
            // Framework 0.335.0 (EM21(b)): a packed building, a stack or a cargo net hangs as its own picture.
            load.Graphic?.Draw(at, load.Rotation, load);
            length = load.def.Size.z;
        }

        if (paidOut <= 0 || (hook - at).MagnitudeHorizontal() < StropsFromCells) return;
        float between = hook.y - Altitudes.AltInc / 2f;
        Vector3 along = load.Rotation.FacingCell.ToVector3() * (length * StropSpread);
        var from = new Vector3(hook.x, between, hook.z);
        var middle = new Vector3(at.x, between, at.z);
        DrawStrop(from, middle + along);
        DrawStrop(from, middle - along);
    }

    /// <summary>One strop or line from a hook to what it holds.</summary>
    internal static void DrawStrop(Vector3 from, Vector3 to) => GenDraw.DrawLineBetween(from, to, Strop, StropWidth);

    static Vector3 GroundUnder(VehiclePawn helicopter, VehicleSkyfaller flight, float altitude)
    {
        if (trueCentre?.Invoke(helicopter, new object?[] { flight.Position, (float?)altitude }) is Vector3 found) return found;
        return GenThing.TrueCenter(flight.Position, flight.Rotation, helicopter.VehicleDef.Size, altitude);
    }
}

/// <summary>
/// The line on the world map that says what an aircraft in flight, or a convoy's helicopter, carries on its sling (Framework 0.99.0).
/// Presentation only. Added to Vehicle Framework's two world objects by patch.
/// </summary>
public class WorldObjectComp_PhobosSling : WorldObjectComp
{
    const string GuardKey = "A slung load's line on the world map";

    public override string? CompInspectStringExtra()
    {
        // Guarded: the game asks for this every frame while the thing is selected (KitGuard).
        if (KitGuard.Resting(GuardKey)) return KitGuard.FallbackText;
        try { return InspectLine(); }
        catch (System.Exception e) { KitGuard.Report(GuardKey, e); return null; }
    }

    /// <summary>Emergency release over the world map (sling slice 2): on our helicopter in flight carrying a load. It asks first, since the
    /// load falls and becomes a wreck; a disabled button says why.</summary>
    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (parent is not AerialVehicleInFlight aircraft || aircraft.Vehicle is not { } helicopter || helicopter.Faction != Faction.OfPlayer) yield break;
        if (helicopter.GetComp<CompPhobosSling>() is not { Load: { } load } sling) yield break;
        var release = new Command_Action
        {
            defaultLabel = "PhobosSling_ReleaseGizmo".Translate(),
            defaultDesc = (load is VehicleBuilding ? "PhobosSling_ReleaseHullGizmoDesc" : "PhobosSling_ReleaseGizmoDesc").Translate(load.LabelShort.Named("LOAD")),
            icon = SystemIcons.For("Phobos/VehicleSystems/Sling/Release"),
            action = () => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                load is VehiclePawn riding
                    ? "PhobosSling_ReleaseConfirm".Translate(load.LabelShort.Named("LOAD"), riding.AllPawnsAboard.Count().Named("PEOPLE"))
                    : "PhobosSling_ReleaseHullConfirm".Translate(load.LabelShort.Named("LOAD")),
                () => sling.ReleaseInFlight(PhobosSlingWreck.TileUnder(aircraft.Tile, ((WorldObject)aircraft).DrawPos)), destructive: true)),
        };
        if (sling.ReleaseRefusal() is { } refusal) release.Disable(refusal);
        yield return release;
    }

    string? InspectLine()
    {
        StringBuilder? lines = null;
        foreach (VehiclePawn carrier in SlingLoads.CarriersIn(parent))
        {
            if (CompPhobosHitch.TowedAlong(carrier) is { } towed)
            {
                lines ??= new StringBuilder();
                if (lines.Length > 0) lines.AppendLine();
                lines.Append("PhobosHitch_WorldTowing".Translate(carrier.LabelShort.Named("TRACTOR"), towed.LabelShort.Named("TRAILER"),
                    carrier.GetComp<CompPhobosHitch>()!.TowedKilograms.ToString("N0").Named("WEIGHT")).Resolve());
            }
            if (carrier.GetComp<CompPhobosSling>()?.Load is not { } load) continue;
            lines ??= new StringBuilder();
            if (lines.Length > 0) lines.AppendLine();
            lines.Append("PhobosSling_WorldCarrying".Translate(carrier.LabelShort.Named("HELICOPTER"), load.LabelShort.Named("LOAD"),
                CompPhobosSling.KilogramsOf(load).ToString("N0").Named("WEIGHT")).Resolve());
            if (parent is AerialVehicleInFlight && carrier.GetComp<CompPhobosSling>() is { SlungFlightNow: true })
            {
                (double speed, double fuelPerTick) = SlungFlight.Factors;
                lines.AppendLine();
                lines.Append("PhobosSling_WorldSlowFlight".Translate(((float)speed).ToStringPercent().Named("SPEED"),
                    ((float)(fuelPerTick / speed)).ToString("0.##").Named("FUEL")).Resolve());
            }
        }
        return lines?.ToString();
    }
}
