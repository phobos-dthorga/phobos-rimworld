using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Vehicles.Rules;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A comp that lays pictures over its vehicle's body, and can show them while another vehicle carries it (Framework 0.898.1). Called only
/// from <see cref="CarriedLooks.Draw"/>, on the main thread, each frame the carried vehicle is drawn.
/// </summary>
public interface ICarriedLook
{
    /// <summary>
    /// Lays its pictures if this carry has not shown them yet, and sets any that move. The vehicle is not on a map: read none, and change
    /// nothing but pictures. Leaving the map takes the pictures off, as standing on one again lays them afresh.
    /// </summary>
    /// <param name="facing">The way the vehicle is drawn, which may not be the way it last stood.</param>
    /// <returns>How many pictures of its own are shown.</returns>
    int DrawCarried(Rot8 facing);
}

/// <summary>
/// Draws a vehicle that another one carries (Framework 0.898.1; docs/development/vehicle-low-loader.md, LL17): on a sling, on a water drop
/// run, or on a trailer's deck. A vehicle that leaves the map loses the pictures our comps lay over its body, so it was drawn bare: an
/// excavator as its tracks alone, a truck without its fittings or its damage. This is the one way to draw it whole, and
/// <see cref="Shown"/> the one test for "may its pictures be laid now". Presentation only.
/// <para>Never call a held vehicle's comps' PostDraw instead: Vehicle Framework's fuel comp reads the map there.</para>
/// </summary>
public static class CarriedLooks
{
    // Vehicle Framework's build names Unity's types from another Unity version, so the compiler refuses its members that take a Vector3,
    // though at run time it is the one Vector3 (as OverlayPosition and VehiclePicture found). It is called by name.
    static MethodInfo? drawAt;
    static bool resolved;
    static readonly object[] arguments = new object[3];

    /// <summary>The carried vehicle being drawn at this moment. Set only inside <see cref="Draw"/>.</summary>
    static VehiclePawn? drawing;

    /// <summary>Whether a vehicle's pictures may be laid now: it stands on a map, or its carrier is drawing it.</summary>
    public static bool Shown(VehiclePawn vehicle) => CarriedRule.Shown(vehicle.Spawned, vehicle == drawing);

    /// <summary>Whether a comp must lay its pictures for this carry now; <paramref name="laid"/> is its own note that it has.</summary>
    public static bool LayNow(VehiclePawn vehicle, bool laid) => CarriedRule.LayNow(vehicle.Spawned, vehicle == drawing, laid);

    /// <summary>
    /// Draws a carried vehicle whole at a place and facing: its fittings, its working arm drawn in, its damage. False when Vehicle Framework's
    /// drawing call could not be found.
    /// </summary>
    /// <param name="turned">Degrees it is turned beyond its facing, as Vehicle Framework turns a towed trailer between its eight facings.</param>
    public static bool Draw(VehiclePawn vehicle, Vector3 at, Rot8 facing, float turned = 0f)
    {
        if (vehicle.Spawned) return DrawBody(vehicle, at, facing, turned);
        VehiclePawn? before = drawing;
        drawing = vehicle;
        try
        {
            int pictures = 0;
            List<ThingComp> comps = vehicle.AllComps;
            for (int i = 0; i < comps.Count; i++)
            {
                if (comps[i] is ICarriedLook look) pictures += look.DrawCarried(facing);
            }
            bool drawn = DrawBody(vehicle, at, facing, turned);
            // Seen in play (row 3142): a carried vehicle drawn with its pictures on, counted from what Vehicle Framework holds for it.
            if (drawn && pictures > 0 && Seen.Wants("vehicles.carried-look", vehicle))
            {
                Seen.Note("vehicles.carried-look", vehicle, vehicle.def.defName, values: new KeyValuePair<string, double>[]
                {
                    new("laid", pictures), new("held", vehicle.DrawTracker?.overlayRenderer?.ExtraOverlays.Count ?? 0),
                });
            }
            return drawn;
        }
        finally { drawing = before; }
    }

    /// <summary>Draws a vehicle as Vehicle Framework alone would: for the picture of a wrecked hull, which has no comps at work.</summary>
    public static bool DrawBody(VehiclePawn vehicle, Vector3 at, Rot8 facing, float turned = 0f)
    {
        if (!resolved)
        {
            resolved = true;
            drawAt = AccessTools.Method(typeof(VehiclePawn), "DrawAt", new[] { typeof(Vector3).MakeByRefType(), typeof(Rot8), typeof(float) });
            if (drawAt == null) VehicleSystemsMod.Logger.Warn("A vehicle's drawing call could not be found, so a carried vehicle is not drawn. It is carried as before.");
        }
        if (drawAt == null) return false;
        arguments[0] = at;
        arguments[1] = facing;
        arguments[2] = turned;
        drawAt.Invoke(vehicle, arguments);
        return true;
    }
}
