using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// The game's own crash landing as a jolt of the ship (Framework 0.993.0; docs/development/secured-aboard.md, SA3): a gravship that comes down hard on one of
/// her thrusters. The game breaks what stands around it; this tells <see cref="ShipJolts"/> a blow of 6 g there, falling to 2 g at twenty cells, along the way
/// she flew, since what is loose carries on. With the letter, no sooner: she stands on the map by then. Its other bad landings are no jolt.
/// </summary>
public static class RoughLandingJolts
{
    /// <summary>The ship whose rough landing is being worked out this moment. Only between one patch and the next: never saved.</summary>
    static Gravship? landing;
    static Thing? dugIn;

    internal static void Begin(Gravship ship) => (landing, dugIn) = (ship, null);

    /// <summary>The letter of a landing points at the thruster that dug in.</summary>
    internal static void Told(LookTargets at)
    {
        if (landing != null && at?.TryGetPrimaryTarget() is { HasThing: true } target) dugIn = target.Thing;
    }

    internal static void End()
    {
        (Gravship? ship, Thing? thruster) = (landing, dugIn);
        (landing, dugIn) = (null, null);
        if (ship == null || thruster is not { Spawned: true }) return;
        Tell(thruster.Map, thruster.Position, ship.launchDirection.RotatedBy(ship.Rotation));
    }

    internal static void Tell(Map map, IntVec3 centre, IntVec3 way)
    {
        (int x, int z) = JoltRule.Step(way.x, way.z);
        ShipJolts.Tell(new ShipJolt(map, JoltCause.RoughLanding, new IntVec3(x, 0, z), cell => JoltRule.RoughLanding(cell.DistanceTo(centre)), JoltRule.CellsThrownLanding));
    }
}

/// <summary>Marks the ship whose rough landing is being worked out, and tells of the jolt once it has been. The prefix never skips the game's own work.</summary>
[HarmonyPatch(typeof(LandingOutcomeWorker_MinorGravshipCrash), nameof(LandingOutcomeWorker_MinorGravshipCrash.ApplyOutcome))]
public static class RoughLandingPatch
{
    static bool Prepare() => ModsConfig.OdysseyActive;

    public static void Prefix(Gravship gravship) => RoughLandingJolts.Begin(gravship);

    public static void Postfix() => RoughLandingJolts.End();
}

/// <summary>The game picks the thruster at random and keeps it to itself; its letter is where it says which. A postfix that only reads.</summary>
[HarmonyPatch(typeof(LandingOutcomeWorker), "SendStandardLetter")]
public static class RoughLandingLetterPatch
{
    static bool Prepare() => ModsConfig.OdysseyActive;

    public static void Postfix(LookTargets letterTarget) => RoughLandingJolts.Told(letterTarget);
}
