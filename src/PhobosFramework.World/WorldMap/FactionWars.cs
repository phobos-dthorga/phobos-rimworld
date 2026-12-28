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
/// <para>
/// RimPacts' World War is not on its list of wars (Framework 0.651.0): it keeps one war between the two leaders and writes every other member's side in
/// <c>wwSideByFaction</c> (load ID to side 1 or 2), so two factions on opposite sides of it are at war too. Read in its build of 13 Dec 2026.
/// </para>
/// <para>
/// Once the move off RimPacts has carried its wars into ours (Framework 0.658.0, MV4), ours counts even while RimPacts is still loaded: the move
/// leaves RimPacts' lists empty, and one system at a time means the one the player moved to.
/// </para>
/// </summary>
public static class FactionWars
{
    const string Component = "RimPacts.WorldComponent_RimPacts";
    static bool prepared, failed;
    static PropertyInfo? wars;
    static FieldInfo? first, second, worldWar, sides;

    /// <summary>Whether another mod says who is at war, so that being hostile alone is not enough.</summary>
    public static bool Listed => GameComponent_PhobosWars.Current?.Keeping == true || List() != null;

    public static bool AtWar(Faction a, Faction b)
    {
        if (a == b) return false;
        if (GameComponent_PhobosWars.Current is { CarriedFromRimPacts: true } carried)
        {
            if (ModsConfigRimPacts() && Seen.Wants("framework.carried-wars-read")) Seen.Note("framework.carried-wars-read", null, a.Name + " and " + b.Name);
            return carried.AtWar(a, b);
        }
        if (List() is not { } list) return GameComponent_PhobosWars.Current is { Keeping: true } ours ? ours.AtWar(a, b) : a.HostileTo(b);
        foreach (object pair in list)
        {
            object? one = first!.GetValue(pair), other = second!.GetValue(pair);
            if (one == a && other == b || one == b && other == a) return true;
        }
        bool across = RimPactsWorldWarSide(a) is int side && RimPactsWorldWarSide(b) is int against && side != against;
        if (across && Seen.Wants("framework.rimpacts-bloc-war")) Seen.Note("framework.rimpacts-bloc-war", null, a.Name + " and " + b.Name);
        return across;
    }

    /// <summary>
    /// Which side of RimPacts' World War a faction is on, 1 or 2, or null when none is fought, the faction is in neither bloc, or the move has carried
    /// RimPacts' wars into ours.
    /// </summary>
    public static int? RimPactsWorldWarSide(Faction faction)
    {
        if (GameComponent_PhobosWars.Current?.CarriedFromRimPacts == true || List() == null || worldWar == null || sides == null || OptionalMods.StaticMember(Component, "Instance").value is not { } component) return null;
        if (worldWar.GetValue(component) is not true || sides.GetValue(component) is not IDictionary bySide) return null;
        return bySide.Contains(faction.loadID) && bySide[faction.loadID] is int side && side is 1 or 2 ? side : null;
    }

    /// <summary>Whether RimPacts is still loaded: what the note of ours being read after the move needs, to be evidence.</summary>
    static bool ModsConfigRimPacts() => OptionalMods.TypeNamed(Component) != null;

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
            worldWar = type.GetField("wwActive", fields);
            sides = type.GetField("wwSideByFaction", fields);
            if (worldWar == null || sides == null)
                FrameworkMod.Logger.Warn("RimPacts' World War has changed, so its blocs no longer count as at war; its list of wars still does.");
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
