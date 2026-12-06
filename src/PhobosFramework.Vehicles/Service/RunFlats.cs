using System.Linq;
using Phobos.Framework.Defs;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Run-flat tyres (slice 31 of the 6 Dec 2026 round; FDP11 in docs/development/vehicle-fittings-depth.md): a vehicle whose upgrade tree has the
/// run-flat node fitted drives on a flat with far less drag (<see cref="Phobos.Framework.Vehicles.Rules.FlatTyreRule"/>). Any faction's
/// vehicle. Read by the drivetrain when it samples the ground, a few times a second at most while the vehicle moves.
/// </summary>
public static class RunFlats
{
    /// <summary>Whether the vehicle has run-flat tyres fitted.</summary>
    public static bool Fitted(VehiclePawn vehicle)
    {
        CompUpgradeTree? tree = vehicle.CompUpgradeTree;
        if (tree?.Props?.def?.nodes is not { } nodes) return false;
        string key = PhobosRulesDef.Current<PhobosKnockOutRulesDef>().runFlatNode;
        UpgradeNode? node = nodes.FirstOrDefault(n => n.key == key);
        return node != null && tree.NodeUnlocked(node);
    }

    /// <summary>The drag a flat adds on this vehicle, per share of wheels flat.</summary>
    public static double DragPerShare(VehiclePawn vehicle) =>
        Fitted(vehicle) ? PhobosRulesDef.Current<PhobosKnockOutRulesDef>().runFlatDrag : Phobos.Framework.Vehicles.Rules.FlatTyreRule.FlatDrag;
}
