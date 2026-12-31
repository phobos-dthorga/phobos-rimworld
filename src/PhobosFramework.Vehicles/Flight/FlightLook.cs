using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Phobos.Framework.Rules;
using SmashTools;
using UnityEngine;
using Vehicles;
using Vehicles.Rendering;
using Verse;

namespace Phobos.VehicleSystems;

// How an aircraft on its wings looks from above (Framework 0.969.0; docs/development/aeroplane-flight.md, PF11): its picture a little
// narrower across its nose's line while it turns, as a wing seen from above when it leans, and a little larger with height.

/// <summary>
/// The look of the aircraft being drawn now. Vehicle Framework draws a vehicle's body, overlays and guns each as a mesh at a place and an
/// angle, with no size of its own to give; so while one of our aircraft that leans or has grown is drawn, each of those meshes goes through
/// <see cref="DrawMesh"/>, which moves it about the aircraft's centre by the one look (<see cref="WingFlightRule.Look"/>). Our own parts
/// (propellers, nacelles) ask <see cref="Apply"/>. Off, it draws exactly as before. Read and written on the main thread only, in the draw
/// phase; holds nothing between frames.
/// </summary>
public static class FlightLook
{
    static bool on;
    static Matrix4x4 look;
    static int meshes;
    static CompPhobosFlight? drawn;
    static float width = 1f, grow = 1f;

    /// <summary>Whether an aircraft is being drawn leaning or grown now.</summary>
    public static bool On => on;

    /// <summary>Begins the look of this aircraft, drawn about this centre; false, and nothing begun, where it is level and its own size.</summary>
    internal static bool Begin(CompPhobosFlight flight, in Vector3 centre)
    {
        on = false;
        width = flight.LeanWidth;
        grow = flight.Grow;
        if (width == 1f && grow == 1f) return false;
        WingLook figures = WingFlightRule.Look(flight.Heading, width, grow);
        float xx = (float)figures.XX, xz = (float)figures.XZ, zz = (float)figures.ZZ;
        // Each point's place east and north of the centre, turned by the look; its height is left alone, so nothing changes layer.
        Matrix4x4 matrix = Matrix4x4.identity;
        matrix.m00 = xx;
        matrix.m02 = xz;
        matrix.m20 = xz;
        matrix.m22 = zz;
        matrix.m03 = centre.x - (xx * centre.x + xz * centre.z);
        matrix.m23 = centre.z - (xz * centre.x + zz * centre.z);
        look = matrix;
        meshes = 0;
        drawn = flight;
        on = true;
        return true;
    }

    /// <summary>Begins the look of a vehicle that is only a little larger, about this centre (Framework 0.1052.0): a boat lifting off a dock's floor.</summary>
    internal static void BeginGrown(float grown, in Vector3 centre)
    {
        Matrix4x4 matrix = Matrix4x4.identity;
        matrix.m00 = matrix.m22 = grown;
        matrix.m03 = centre.x * (1f - grown);
        matrix.m23 = centre.z * (1f - grown);
        look = matrix;
        meshes = 0;
        drawn = null;
        on = true;
    }

    /// <summary>Ends it, and notes that it was seen: how wide, how much larger, and how many of its pictures went through the look.</summary>
    internal static void End()
    {
        if (!on) return;
        on = false;
        CompPhobosFlight? flight = drawn;
        drawn = null;
        if (flight == null) return;
        // Noted once it leans enough to be seen, and once it is as large as it gets: a first frame's sliver would prove little.
        if (width <= SeenLeaningBelow && Seen.Wants("aircraft.wing-look", flight.Vehicle, "leaning"))
        {
            Seen.Note("aircraft.wing-look", flight.Vehicle, flight.Vehicle.def.defName, "leaning", new List<KeyValuePair<string, double>>
            {
                new("width", width), new("least", WingFlightRule.LeanWidth(1, flight.Props.leanDegrees)), new("meshes", meshes),
            });
        }
        float most = 1f + flight.Props.GrowShare;
        if (grow > 1f && grow >= most - 0.002f && Seen.Wants("aircraft.wing-look", flight.Vehicle, "grown"))
        {
            Seen.Note("aircraft.wing-look", flight.Vehicle, flight.Vehicle.def.defName, "grown", new List<KeyValuePair<string, double>>
            {
                new("grow", grow), new("most", most), new("meshes", meshes),
            });
        }
    }

    // A picture this narrow or narrower is leaning for anyone to see: half of the C-27J's full lean.
    const float SeenLeaningBelow = 0.96f;

    /// <summary>Stands in for the game's own mesh draw in Vehicle Framework's three draws: the same call while no look is on.</summary>
    public static void DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Material material, int layer)
    {
        if (!on)
        {
            Graphics.DrawMesh(mesh, position, rotation, material, layer);
            return;
        }
        meshes++;
        Graphics.DrawMesh(mesh, look * Matrix4x4.TRS(position, rotation, Vector3.one), material, layer);
    }

    /// <summary>A part's own placing, with the look of the aircraft being drawn; unchanged while none is on.</summary>
    public static Matrix4x4 Apply(Matrix4x4 own)
    {
        if (!on) return own;
        meshes++;
        return look * own;
    }
}

/// <summary>
/// Begins and ends an aircraft's look round the draw of everything Vehicle Framework draws of it (body, overlays, guns, and the propellers and
/// nacelles we add to its list). A prefix and a postfix, neither changing what the original does; the prefix puts any look left on by a draw
/// that threw away first, so a fault in one frame never skews the next vehicle drawn. It acts in the draw phase only: the phase before it runs
/// off the main thread. Two empty checks for a vehicle that is neither an aircraft of ours in the air nor a boat lifting in a dock.
/// </summary>
[HarmonyPatch(typeof(VehicleDrawTracker), nameof(VehicleDrawTracker.DynamicDrawPhaseAt),
    new[] { typeof(DrawPhase), typeof(Vector3), typeof(Rot8), typeof(float) },
    new[] { ArgumentType.Normal, ArgumentType.Ref, ArgumentType.Normal, ArgumentType.Normal })]
public static class Patch_VehicleDrawTracker_DynamicDrawPhaseAt_FlightLook
{
    public static void Prefix(VehiclePawn ___vehicle, DrawPhase phase, in Vector3 drawLoc)
    {
        if (phase != DrawPhase.Draw) return;
        if (FlightLook.On) FlightLook.End();
        if (HullLift.Of(___vehicle) is var lifted && lifted > 1f)
        {
            FlightLook.BeginGrown(lifted, in drawLoc);
            return;
        }
        if (!FlightRegistry.Any || FlightRegistry.Get(___vehicle) is not { } flight) return;
        FlightLook.Begin(flight, in drawLoc);
    }

    public static void Postfix(DrawPhase phase)
    {
        if (phase == DrawPhase.Draw && FlightLook.On) FlightLook.End();
    }
}

/// <summary>
/// Vehicle Framework's draws of a vehicle's body, of an overlay and of a gun each end in the game's mesh draw at a place and an angle; here
/// that one call becomes <see cref="FlightLook.DrawMesh"/>, which is the same call unless an aircraft of ours is being drawn leaning or grown.
/// A transpiler, because the place and angle are worked out and kept inside Vehicle Framework and nothing else there can carry a size. It
/// changes nothing else in the three methods, and where an update of Vehicle Framework has no such call left in one, that method is left as
/// it is and the log says so once.
/// </summary>
[HarmonyPatch]
public static class Patch_VehicleDraws_FlightLook
{
    static readonly MethodInfo GameDraw = AccessTools.Method(typeof(Graphics), nameof(Graphics.DrawMesh),
        new[] { typeof(Mesh), typeof(Vector3), typeof(Quaternion), typeof(Material), typeof(int) });

    static readonly MethodInfo OurDraw = AccessTools.Method(typeof(FlightLook), nameof(FlightLook.DrawMesh));

    static IEnumerable<MethodBase> TargetMethods()
    {
        if (AccessTools.Method("Vehicles.Rendering.VehicleRenderer:Draw") is { } body) yield return body;
        if (AccessTools.Method("Vehicles.GraphicOverlay:Draw") is { } overlay) yield return overlay;
        if (AccessTools.Method("Vehicles.VehicleTurret:Draw") is { } gun) yield return gun;
    }

    static bool Prepare() => GameDraw != null && AccessTools.Method("Vehicles.Rendering.VehicleRenderer:Draw") != null;

    public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        int swapped = 0;
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.Calls(GameDraw))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = OurDraw;
                swapped++;
            }
            yield return instruction;
        }
        if (swapped == 0)
        {
            VehicleSystemsMod.Logger.Warn("Vehicle Framework's " + original.DeclaringType?.Name + "." + original.Name
                + " no longer draws as it did; an aircraft's lean and growth are not drawn on that part.");
        }
    }
}
