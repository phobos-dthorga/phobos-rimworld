using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>
/// What a stretch that comes down does to whoever is near (Framework 0.894.0; from 0.457.0 the power lines' own): fires at the edge of a home where it ends, and what towns think of it. Whether it burns at all is
/// each line's to say.
/// </summary>
public static class WorldLineHarm
{
    /// <summary>The homes where any of these ends, each with the side it comes in from.</summary>
    public static List<(Map Home, Rot4 Side)> Homes(IReadOnlyCollection<WorldStretch> stretches) => Find.Maps
        .Where(map => map.IsPlayerHome && !map.IsPocketMap && stretches.Any(one => one.Touches(map.Tile)))
        .Select(home => (home, Rot4.FromAngleFlat(Find.WorldGrid.GetHeadingFromTo(home.Tile, stretches.First(one => one.Touches(home.Tile)).Other(home.Tile))))).ToList();

    /// <summary>Lights the edge of each home where burning line ends, unless it rains there. Returns what to say of each.</summary>
    public static IEnumerable<string> FiresAtHomes(IReadOnlyCollection<WorldStretch> burning, WorldLineTexts texts, int spots, float size)
    {
        foreach ((Map home, Rot4 side) in Homes(burning))
        {
            NamedArgument name = home.Parent.LabelCap.Named("HOME");
            if (home.weatherManager.RainRate > 0.1f) yield return texts.Of("FireRained", name);
            else if (Light(home, side, spots, size) > 0) yield return texts.Of("FireHome", name);
        }
    }

    static int Light(Map home, Rot4 side, int spots, float size)
    {
        int lit = 0;
        for (int i = 0; i < spots; i++)
            if (CellFinder.TryFindRandomEdgeCellWith(cell => !cell.Fogged(home) && FireUtility.ChanceToStartFireIn(cell, home) > 0f, home, side, 0f, out IntVec3 spot)
                && FireUtility.TryStartFireIn(spot, home, size, null)) lit++;
        return lit;
    }

    /// <summary>Leaves filth at the edge of each home where it ends. Returns the homes.</summary>
    public static List<Map> Spill(IReadOnlyCollection<WorldStretch> stretches, ThingDef filth, int spots)
    {
        var where = new List<Map>();
        foreach ((Map home, Rot4 side) in Homes(stretches))
        {
            bool any = false;
            for (int i = 0; i < spots; i++)
                any |= CellFinder.TryFindRandomEdgeCellWith(cell => !cell.Fogged(home) && cell.Standable(home), home, side, 0f, out IntVec3 spot) && FilthMaker.TryMakeFilth(spot, home, filth);
            if (any) where.Add(home);
        }
        return where;
    }

    /// <summary>The other factions' towns within so many tiles of any of these: who a line's harm, or its passing, is near enough to matter to.</summary>
    public static List<Settlement> TownsNear(IReadOnlyCollection<PlanetTile> tiles, float within) => tiles.Count == 0 ? new List<Settlement>() : Find.WorldObjects.Settlements
        .Where(town => town.Faction is { IsPlayer: false, defeated: false, Hidden: false } && tiles.Any(tile => WorldMap.WorldPlaces.TilesApart(tile, town.Tile) <= within)).ToList();

    /// <summary>These towns know whose it was. Each faction that is no enemy is told of once. Returns what to say of each; <paramref name="say"/> is given TOWN, FACTION and GOODWILL.</summary>
    public static IEnumerable<string> Anger(IEnumerable<Settlement> towns, int goodwill, HistoryEventDef why, Func<NamedArgument, NamedArgument, NamedArgument, string> say)
    {
        foreach (IGrouping<Faction, Settlement> whose in towns.Where(static town => !town.Faction.HostileTo(Faction.OfPlayer)).GroupBy(static town => town.Faction).ToList())
        {
            whose.Key.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: false, canSendHostilityLetter: true, why);
            yield return say(whose.First().LabelCap.Named("TOWN"), whose.Key.Name.Named("FACTION"), goodwill.ToStringWithSign().Named("GOODWILL"));
        }
    }
}
