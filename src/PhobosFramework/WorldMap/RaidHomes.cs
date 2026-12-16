using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// A raid's home town (Framework 0.476.0; docs/development/location-matters-lessons.md, LM1, the idea from Location Matters by Black Phoenix):
/// which of the raiding faction's towns it set out from, by <see cref="RaidHomeRule"/> over the towns' people (<see cref="TownKinds"/>) and how
/// far each is from the colony. It changes nothing about the raid: the storyteller has already chosen when it comes, who sends it and how
/// large it is (src/AGENTS.md: the storyteller is never overridden). The raid letter names the town, and the Radio Framework's radar takes its
/// bearing from it (LM2).
/// <para>A raid is known by its own <see cref="IncidentParms"/> while it lives; a raid one of our mods holds keeps its home in its saved record
/// (<see cref="PhobosHeldRaid"/>), so the town announced is the town it comes from, across a save and load. Quest raids, raids of a faction
/// with no town on the colony's layer of the world, and raids not on a map get none.</para>
/// <para>Cost: once per raid, one pass over the world's settlements; nothing per tick and nothing saved of its own.</para>
/// </summary>
public static class RaidHomes
{
    static readonly ConditionalWeakTable<IncidentParms, Settlement> homes = new();
    static readonly List<Settlement> towns = new();
    static readonly List<RaidHomeChoice> choices = new();

    /// <summary>The home a raid has been given, or null. Never chooses one.</summary>
    public static Settlement? Known(IncidentParms? parms) =>
        parms != null && homes.TryGetValue(parms, out Settlement? home) && home is { Destroyed: false } && home.Faction == parms.faction ? home : null;

    /// <summary>A raid's home town: the one it was given, else one chosen now and kept with it. Null when it can have none.</summary>
    public static Settlement? For(IncidentParms? parms)
    {
        if (parms == null) return null;
        if (Known(parms) is { } known) return known;
        if (parms.quest != null || parms.faction is not { IsPlayer: false } faction || parms.target is not Map map) return null;
        // Framework 0.710.0 (FA3): a ripe plan of this faction's against this home becomes the raid, and its town is the raid's home.
        if (Operations.AttackPlans.CallOn(parms, faction, map) is { } planned)
        {
            homes.AddOrUpdate(parms, planned);
            return planned;
        }
        int seed = Gen.HashCombineInt(Gen.HashCombineInt(map.Tile.tileId, faction.loadID), Find.TickManager.TicksGame);
        if (Pick(map.Tile, faction, seed) is not { } home) return null;
        homes.AddOrUpdate(parms, home);
        if (Seen.Wants("world.raid-home", null, faction.Name))
            Seen.Note("world.raid-home", null, faction.Name + " from " + home.LabelCap + ", " + WorldPlaces.TilesApart(map.Tile, home.Tile).ToString("0") + " tiles", faction.Name);
        return home;
    }

    /// <summary>Gives a raid the home it was announced with (a held raid let go after a save and load). Nothing when there is none.</summary>
    public static void Keep(IncidentParms? parms, Settlement? home)
    {
        if (parms == null || home == null || home.Destroyed) return;
        homes.AddOrUpdate(parms, home);
    }

    /// <summary>Takes a raid's home away again: its faction was put back, so the home it was given may not be its town any more. The plan it
    /// was linked to goes with it (the fault-read of 16 Dec 2026, D1: a look ahead puts back what it chose).</summary>
    public static void Forget(IncidentParms? parms)
    {
        if (parms == null) return;
        homes.Remove(parms);
        Operations.AttackPlans.Forget(parms);
    }

    /// <summary>
    /// The raid really comes, its people made (the fault-read of 16 Dec 2026, D1): its home is asked now if nothing asked before, and a ripe plan
    /// it became is struck. A raid that failed to come lets its plan go, still ripe. Never the game's own test run.
    /// </summary>
    internal static void Landed(IncidentParms? parms, bool came)
    {
        if (parms == null) return;
        if (!came)
        {
            Operations.AttackPlans.Forget(parms);
            return;
        }
        For(parms);
        Operations.AttackPlans.Struck(parms);
    }

    /// <summary>One of the faction's towns on the colony's layer of the world, by its people and how near it is; null when it has none there.</summary>
    public static Settlement? Pick(PlanetTile colony, Faction faction, int seed)
    {
        towns.Clear();
        choices.Clear();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction != faction || town.Destroyed) continue;
            float apart = WorldPlaces.TilesApart(colony, town.Tile);
            if (float.IsInfinity(apart)) continue;
            towns.Add(town);
            choices.Add(new RaidHomeChoice(TownKinds.Of(town)?.People ?? RaidHomeRule.UnknownPeople, apart));
        }
        int at = RaidHomeRule.Pick(seed, choices);
        Settlement? home = at < 0 ? null : towns[at];
        towns.Clear();
        return home;
    }

    /// <summary>The raid letter's line naming where the raid came from, or null when it has no home (Framework 0.476.0, LM1).</summary>
    public static string? LetterLine(IncidentParms? parms)
    {
        if (For(parms) is not { } home || parms!.target is not Map map) return null;
        float apart = WorldPlaces.TilesApart(map.Tile, home.Tile);
        string where = apart < 0.5f || float.IsInfinity(apart)
            ? "PhobosRaidHome_LetterNear".Translate(home.LabelCap.Named("TOWN")).Resolve()
            : "PhobosRaidHome_Letter".Translate(home.LabelCap.Named("TOWN"), WorldPlaces.DistanceText(apart).Named("DISTANCE"),
                WorldPlaces.Compass(Find.WorldGrid.GetHeadingFromTo(map.Tile, home.Tile)).Named("DIRECTION")).Resolve();
        if (Seen.Wants("world.raid-home-letter", null)) Seen.Note("world.raid-home-letter", null, where);
        return where;
    }
}
