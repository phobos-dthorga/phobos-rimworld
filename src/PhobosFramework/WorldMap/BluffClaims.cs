using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Whom a bluff on guard claims to be (Framework 0.697.0; moved here from the vehicles' guard bluff, RD36, so that an enemy calling the colony can claim the same way:
/// docs/development/air-zones-and-identification.md, EB1; the owner's card: "Best plausible faction"). Shared by a crew of the player's bluffing an enemy's site and an
/// enemy's raid bluffing the colony. The same world gives the same pick.
/// <para>Cost: one pass over the factions and the world's towns a pick; callers keep the pick.</para>
/// </summary>
public static class BluffClaims
{
    /// <summary>How far on a faction's air defence, or its liars, are, by its tech level.</summary>
    public static BluffAgainst Against(Faction faction) => faction.def.techLevel switch
    {
        >= TechLevel.Ultra => BluffAgainst.Ultra,
        TechLevel.Spacer => BluffAgainst.Spacer,
        _ => BluffAgainst.Industrial,
    };

    /// <summary>Whether a faction has radios to lie with at all: industrial or above (EB1: tribal and medieval factions never call).</summary>
    public static bool HasRadios(Faction faction) => faction.def.techLevel >= TechLevel.Industrial;

    /// <summary>A faction the listener would not shoot at and that flies aircraft at all: not hostile to it, industrial or above, and still in the world.</summary>
    public static bool Plausible(Faction faction, Faction listener) =>
        faction != listener && !faction.IsPlayer && !faction.Hidden && !faction.defeated && !faction.temporary && HasRadios(faction) && !faction.HostileTo(listener);

    /// <summary>
    /// The best faction to claim before <paramref name="listener"/>: one with flights in the sky near <paramref name="here"/> first (as <paramref name="fliesNear"/> says), then
    /// the one whose nearest town is closest, then the oldest (agent's default order). <paramref name="liar"/>, when given, is never claimed. Null where none fits.
    /// </summary>
    public static Faction? Pick(Faction listener, PlanetTile here, Func<Faction, PlanetTile, bool>? fliesNear, Faction? liar = null)
    {
        var nearest = new Dictionary<Faction, float>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { } owner || owner == liar || !Plausible(owner, listener) || !WorldPlaces.SameLayer(town.Tile, here)) continue;
            float tiles = Find.WorldGrid.ApproxDistanceInTiles(town.Tile, here);
            if (!nearest.TryGetValue(owner, out float best) || tiles < best) nearest[owner] = tiles;
        }
        Faction? pick = null;
        bool pickFlies = false;
        float pickTiles = float.MaxValue;
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
        {
            if (faction == liar || !Plausible(faction, listener)) continue;
            bool flies = fliesNear?.Invoke(faction, here) ?? false;
            float tiles = nearest.TryGetValue(faction, out float t) ? t : float.MaxValue;
            bool better = pick == null || flies && !pickFlies || flies == pickFlies && (tiles < pickTiles || tiles == pickTiles && faction.loadID < pick.loadID);
            if (!better) continue;
            pick = faction;
            pickFlies = flies;
            pickTiles = tiles;
        }
        return pick;
    }
}
