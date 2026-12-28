using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What one fitted upgrade does to a vehicle's guns: the keys of those it adds, and of those it takes off.</summary>
public readonly record struct FittedGuns(string Node, IReadOnlyList<string> Adds, IReadOnlyList<string> Removes);

/// <summary>
/// Which guns a vehicle's fitted upgrades should have mounted and never did (Framework 0.958.2; the owner's report of 28 Dec 2026: the
/// C-27J's gun kit, fitted with no cannon). Vehicle Framework mounts an upgrade's guns once, as the upgrade is fitted, and only saves them
/// after that; where that one moment failed, nothing ever tries again. A gun is owed when a fitted upgrade adds it, the vehicle does not
/// carry it, and no fitted upgrade takes that key off (an upgrade that swaps one gun for another). Game-free and tested.
/// </summary>
public static class FittedGunRule
{
    /// <summary>The guns owed, as the upgrade that adds each and the gun's key, in the upgrades' order; each key once.</summary>
    public static List<(string Node, string Gun)> Owed(IReadOnlyList<FittedGuns> fitted, ICollection<string> mounted)
    {
        var owed = new List<(string, string)>();
        HashSet<string>? seen = null;
        foreach (FittedGuns upgrade in fitted)
        {
            foreach (string gun in upgrade.Adds)
            {
                if (string.IsNullOrEmpty(gun) || mounted.Contains(gun) || TakenOff(fitted, gun)) continue;
                if (!(seen ??= new HashSet<string>()).Add(gun)) continue;
                owed.Add((upgrade.Node, gun));
            }
        }
        return owed;
    }

    static bool TakenOff(IReadOnlyList<FittedGuns> fitted, string gun)
    {
        foreach (FittedGuns upgrade in fitted)
        {
            foreach (string removed in upgrade.Removes)
            {
                if (removed == gun) return true;
            }
        }
        return false;
    }
}
