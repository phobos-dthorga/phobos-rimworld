using System;
using System.Collections;
using System.Reflection;
using RimWorld;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Who is at war with whom (Framework 0.461.0; docs/development/living-region.md, "no double wars"). The game knows only who is hostile, which is for good. Where RimPacts is installed it keeps a list of
/// real wars, that begin and end, and only those count; it is read by name, so nothing of ours needs it. Without it, once a war of ours has been begun
/// or carried across, our own list counts (<see cref="GameComponent_PhobosWars"/>, Framework 0.635.0, WW1): one system at a time. Otherwise hostile is at
/// war.
/// </summary>
public static class FactionWars
{
    const string Component = "RimPacts.WorldComponent_RimPacts";
    static bool prepared, failed;
    static PropertyInfo? wars;
    static FieldInfo? first, second;

    /// <summary>Whether another mod says who is at war, so that being hostile alone is not enough.</summary>
    public static bool Listed => List() != null || GameComponent_PhobosWars.Current?.Keeping == true;

    public static bool AtWar(Faction a, Faction b)
    {
        if (a == b) return false;
        if (List() is not { } list) return GameComponent_PhobosWars.Current is { Keeping: true } ours ? ours.AtWar(a, b) : a.HostileTo(b);
        foreach (object pair in list)
        {
            object? one = first!.GetValue(pair), other = second!.GetValue(pair);
            if (one == a && other == b || one == b && other == a) return true;
        }
        return false;
    }

    static IEnumerable? List()
    {
        if (failed || OptionalMods.TypeNamed(Component) is not { } type) return null;
        if (!prepared)
        {
            prepared = true;
            const BindingFlags fields = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            wars = type.GetProperty("Wars", fields);
            Type? pair = OptionalMods.TypeNamed("RimPacts.WarPair");
            first = pair?.GetField("a", fields);
            second = pair?.GetField("b", fields);
            if (wars == null || first == null || second == null)
            {
                failed = true;
                FrameworkMod.Logger.Warn("RimPacts' list of wars has changed, so whoever is hostile counts as at war.");
                return null;
            }
        }
        return OptionalMods.StaticMember(Component, "Instance").value is { } component ? wars!.GetValue(component) as IEnumerable : null;
    }
}
