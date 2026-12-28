using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>A hostile town whose raids may come to a colony, as <see cref="RaidReach"/> lists it.</summary>
public readonly record struct RaidReachRow(Settlement Town, int People, string? Kind, float Tiles, float Heading, double Share, double Felt);

/// <summary>
/// Who can reach a colony (Framework 0.499.0; docs/development/location-matters-lessons.md, LM6, the idea from Location Matters by Black Phoenix): the
/// hostile towns whose raids may come to it, by the same rule that gives each raid its home town (<see cref="RaidHomeRule"/>, LM1), most likely
/// first, each with its share of its own faction's raids here and the losses it still feels (<see cref="TownLosses"/>, LM3). It informs only: the
/// storyteller still decides when a raid comes, who sends it and how large it is. Shown in the colony's tab on the world map, with a line to each
/// town while the tab is open (<see cref="WorldObjectComp_PhobosRaidReach"/>).
/// <para>LM1 has no reach limit, so neither has this: a far town sends few raids, and its share says so [A, changed from the row's ring].</para>
/// <para>Cost: nothing unless the tab is open; then one pass over the world's settlements for the colony shown, kept for the game hour or until
/// the number of settlements changes.</para>
/// </summary>
public static class RaidReach
{
    /// <summary>How many towns are listed at most [A].</summary>
    public const int MostRows = 12;

    static readonly List<RaidReachRow> rows = new();
    static readonly List<(Settlement Town, int People, float Tiles, double Weight)> all = new();
    static readonly Dictionary<Faction, double> totals = new();
    static int madeFor = -1, madeHour = -1, madeTowns = -1;
    static World? madeIn;
    static int openFor = -1, openFrame = -1;

    /// <summary>The hostile towns whose raids may come to this colony, most likely first; at most <see cref="MostRows"/>. Kept for the hour.</summary>
    public static IReadOnlyList<RaidReachRow> For(Settlement colony)
    {
        int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour, towns = Find.WorldObjects.Settlements.Count;
        if (colony.ID == madeFor && hour == madeHour && towns == madeTowns && madeIn == Find.World) return rows;
        (madeFor, madeHour, madeTowns, madeIn) = (colony.ID, hour, towns, Find.World);
        rows.Clear();
        all.Clear();
        totals.Clear();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Destroyed || town.Faction is not { IsPlayer: false, defeated: false } faction || !faction.HostileTo(Faction.OfPlayer)) continue;
            float tiles = WorldPlaces.TilesApart(colony.Tile, town.Tile);
            // The same people RaidHomes.Pick weighs a town by.
            int people = TownKinds.Of(town)?.People ?? RaidHomeRule.UnknownPeople;
            double weight = RaidHomeRule.Weight(new RaidHomeChoice(people, tiles));
            if (weight <= 0.0) continue;
            all.Add((town, people, tiles, weight));
            totals[faction] = (totals.TryGetValue(faction, out double sum) ? sum : 0.0) + weight;
        }
        all.Sort(static (a, b) => b.Weight.CompareTo(a.Weight));
        for (int i = 0; i < all.Count && rows.Count < MostRows; i++)
        {
            (Settlement town, int people, float tiles, double weight) = all[i];
            rows.Add(new RaidReachRow(town, people, TownKinds.Of(town)?.Def.label, tiles, Find.WorldGrid.GetHeadingFromTo(colony.Tile, town.Tile),
                RaidHomeRule.Share(weight, totals[town.Faction]), TownLosses.Felt(town)));
        }
        all.Clear();
        if (rows.Count > 0 && Seen.Wants("world.raid-reach", null))
            Seen.Note("world.raid-reach", null, colony.LabelCap + ": " + rows.Count + " towns, first " + rows[0].Town.LabelCap,
                null, new[] { new KeyValuePair<string, double>("towns", rows.Count) });
        return rows;
    }

    /// <summary>The tab was drawn for this colony this frame, so its lines are wanted.</summary>
    public static void TabShown(Settlement colony) => (openFor, openFrame) = (colony.ID, Time.frameCount);

    /// <summary>Whether the tab is open on this colony (drawn this frame or the one before).</summary>
    public static bool TabOpen(Settlement colony) => openFor == colony.ID && Time.frameCount - openFrame <= 1;
}

public class WorldObjectCompProperties_PhobosRaidReach : WorldObjectCompProperties
{
    public WorldObjectCompProperties_PhobosRaidReach() => compClass = typeof(WorldObjectComp_PhobosRaidReach);
}

/// <summary>
/// The lines from a colony to the towns whose raids may come to it, while its "Who may raid" tab is open (Framework 0.499.0, LM6): in each
/// faction's colour, fainter for a smaller share. Saves nothing and does nothing each tick; draws only for the selected colony with its tab open.
/// </summary>
public class WorldObjectComp_PhobosRaidReach : WorldObjectComp
{
    const float Width = 0.45f, Faintest = 0.35f;

    public override void PostDrawExtraSelectionOverlays()
    {
        if (parent is not Settlement { Faction.IsPlayer: true } colony || !RaidReach.TabOpen(colony)) return;
        Vector3 home = Find.WorldGrid.GetTileCenter(colony.Tile);
        foreach (RaidReachRow row in RaidReach.For(colony))
        {
            if (!WorldPlaces.SameLayer(colony.Tile, row.Town.Tile)) continue;
            Color colour = row.Town.Faction.Color;
            colour.a = Mathf.Lerp(Faintest, 1f, (float)row.Share);
            KitGlobe.Arc(home, Find.WorldGrid.GetTileCenter(row.Town.Tile), KitGlobe.LineMaterial(colour), Width);
        }
    }
}

/// <summary>Puts the tab and its lines on every kind of settlement; they show only on the player's own. Once, at start-up.</summary>
[StaticConstructorOnStartup]
public static class RaidReachStartup
{
    static RaidReachStartup()
    {
        InspectTabBase tab = InspectTabManager.GetSharedInstance(typeof(WITab_PhobosRaidReach));
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
        {
            if (def.worldObjectClass == null || !typeof(Settlement).IsAssignableFrom(def.worldObjectClass)) continue;
            if (!def.comps.Exists(static comp => comp is WorldObjectCompProperties_PhobosRaidReach)) def.comps.Add(new WorldObjectCompProperties_PhobosRaidReach());
            if (!(def.inspectorTabsResolved ??= new List<InspectTabBase>()).Contains(tab)) def.inspectorTabsResolved.Add(tab);
        }
    }
}
