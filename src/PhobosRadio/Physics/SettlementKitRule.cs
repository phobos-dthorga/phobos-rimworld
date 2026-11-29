using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>One settlement radio kit as the rule weighs it: the tech levels it fits (the game's numbering), or the factions it names.</summary>
public readonly record struct SettlementKitChoice(int MinTech, int MaxTech, IReadOnlyCollection<string> Factions);

/// <summary>
/// Which kit a faction's settlements keep (life on the air RN32, Radio 0.77.0; docs/development/radio-life-on-the-air.md): a kit naming
/// the faction wins over one fitting its tech level, and among those that fit equally the first listed wins, so a modder's kit for one
/// faction never needs a priority. Game-free, for its tests.
/// </summary>
public static class SettlementKitRule
{
    /// <summary>The index of the chosen kit in <paramref name="kits"/>, or -1 when none fits (the faction keeps no radio).</summary>
    public static int Pick(int techLevel, string faction, IReadOnlyList<SettlementKitChoice> kits)
    {
        int byTech = -1;
        for (int i = 0; i < kits.Count; i++)
        {
            SettlementKitChoice kit = kits[i];
            if (kit.Factions.Count > 0)
            {
                if (Contains(kit.Factions, faction)) return i;
                continue;
            }
            if (byTech < 0 && techLevel >= kit.MinTech && techLevel <= kit.MaxTech) byTech = i;
        }
        return byTech;
    }

    private static bool Contains(IReadOnlyCollection<string> names, string name)
    {
        foreach (string each in names)
            if (each == name) return true;
        return false;
    }
}
