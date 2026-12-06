namespace Phobos.VehicleSystems;

/// <summary>
/// The setting flags D'thorga Vehicles' patches for Transport Helicopters read, for the Chinook, Caracal and Griffon (Framework 0.398.0; the Griffon from 0.491.1; the owner's answer of
/// 1 Dec 2026: whose hook and searchlight each helicopter carries is the player's choice, ours only by default;
/// docs/development/transport-helicopters.md). Each flag is on when that side's part should go. The names are stable once players have them.
/// </summary>
public static class TransportHeliFlags
{
    public const string PackageId = "potemkinvillager.transporthelicopters";
    public const string DropOurHook = "PhobosVehicleSystems.transportHeliDropOurHook";
    public const string DropTheirHook = "PhobosVehicleSystems.transportHeliDropTheirHook";
    public const string DropOurSearchlight = "PhobosVehicleSystems.transportHeliDropOurSearchlight";
    public const string DropTheirSearchlight = "PhobosVehicleSystems.transportHeliDropTheirSearchlight";
}
