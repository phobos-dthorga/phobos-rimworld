using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Outposts;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Something that gives a far site electricity now: what it is, in words, and how much, in watts.</summary>
public readonly record struct SitePower(string Label, float Watts);

/// <summary>
/// What gives a place in the wilds electricity besides the generators standing in it (Radio 0.200.0; docs/development/remote-power.md): other mods' power grids. Power
/// lines of our own are not among them: what one brings depends on what these leave the place short of (<see cref="WorldObject_PhobosRadarSite.WantsFromLine"/>). Each source is asked about a place at most once every 250 ticks; one that throws is switched off with one warning.
/// </summary>
public static class SitePowers
{
    static readonly List<Func<WorldObject, IEnumerable<SitePower>>> sources = new() { PowerGridOutposts.For };

    public static void Register(Func<WorldObject, IEnumerable<SitePower>> source) => sources.Add(source);

    public static void Collect(WorldObject place, List<SitePower> into)
    {
        for (int i = sources.Count - 1; i >= 0; i--)
        {
            try
            {
                foreach (SitePower power in sources[i](place))
                    if (power.Watts > 0f) into.Add(power);
            }
            catch (Exception error)
            {
                RadioMod.Logger.Warn("A source of power for far sites failed and is switched off: " + error);
                sources.RemoveAt(i);
            }
        }
    }
}

/// <summary>
/// Vanilla Outposts Expanded: Power Grid's outposts as a far site's electricity (Radio 0.200.0): one with no outlet at a home, whose transmission towers reach the site, gives it what it makes, less
/// that mod's own loss over the distance. Found by name; nothing of theirs is changed, and one that feeds a home feeds nothing else. Two sites in reach of the same outpost share what it makes.
/// </summary>
internal static class PowerGridOutposts
{
    static readonly Type? Kind = Phobos.Framework.OptionalMods.IsActive(PackageId) ? AccessTools.TypeByName("VOEPowerGrid.Outpost_PowerGrid") : null;
    const string PackageId = "MrHydralisk.VOEPowerGrid";
    static readonly MethodInfo? Unused = Kind == null ? null : AccessTools.PropertyGetter(Kind, "isNotConnected");
    static readonly MethodInfo? Reach = Kind == null ? null : AccessTools.PropertyGetter(Kind, "PowerNetworkRange");
    static readonly MethodInfo? Makes = Kind == null ? null : AccessTools.PropertyGetter(Kind, "ProducedPower");
    static readonly OptionalTie Tie = new(PackageId, "its outposts give power to far radar sites", static () => new object?[] { Kind, Unused, Reach, Makes });

    public static IEnumerable<SitePower> For(WorldObject place)
    {
        if (!Tie.Works) yield break;
        foreach (WorldObject other in Find.WorldObjects.AllWorldObjects)
        {
            if (other is not Outpost || other.Faction != Faction.OfPlayer || !Kind!.IsInstanceOfType(other)) continue;
            float watts = Tie.Ask(() => From(other, place), 0f);
            if (watts <= 0f) continue;
            if (Seen.Wants("radio.radar-site-grid")) Seen.Note("radio.radar-site-grid", null, other.LabelCap + " to " + place.LabelCap + ", " + watts.ToString("0") + " W");
            yield return new SitePower(other.LabelCap, watts);
        }
    }

    static float From(WorldObject outpost, WorldObject place)
    {
        if (Unused!.Invoke(outpost, null) is not true || Reach!.Invoke(outpost, null) is not int reach || Makes!.Invoke(outpost, null) is not float makes) return 0f;
        float tiles = WorldPlaces.TilesApart(outpost.Tile, place.Tile);
        if (tiles > reach) return 0f;
        int sharing = 0;
        foreach (WorldObject_PhobosRadarSite site in OverHorizon.Sites)
            if (WorldPlaces.TilesApart(outpost.Tile, site.Tile) <= reach) sharing++;
        return makes * Mathf.Clamp01(1f - tiles / LossPerTiles / 100f) / Mathf.Max(1, sharing);
    }

    /// <summary>That mod loses one part in a hundred for so many tiles: 2, unless its own settings say otherwise.</summary>
    const float LossPerTiles = 2f;
}
