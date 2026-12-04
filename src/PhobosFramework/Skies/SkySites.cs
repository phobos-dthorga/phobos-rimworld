using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Skies;

/// <summary>
/// One place with air defence, as it is now: a town's missiles, or a radar station (Framework 0.458.0). Made as the list is, and never saved: a town's is drawn from its own number, and a station has its
/// own record (<see cref="SkyStation"/>).
/// </summary>
public sealed class SkySite
{
    public PhobosSkySiteDef Def { get; }
    public Settlement? Town { get; }
    public SkyStation? Station { get; }

    public SkySite(PhobosSkySiteDef def, Settlement town)
    {
        Def = def;
        Town = town;
    }

    public SkySite(SkyStation station)
    {
        Def = station.def;
        Station = station;
    }

    public Faction Faction => Town?.Faction ?? Station!.faction;

    public PlanetTile Tile => Town?.Tile ?? Station!.tile;

    /// <summary>The same number for the same site as long as it stands, for whatever remembers sites: a town's own, and a station's below zero.</summary>
    public int Key => Town?.ID ?? -Station!.id;

    /// <summary>Whether the player knows of it.</summary>
    public bool Known => Station?.known ?? WorldComponent_PhobosSkies.Current?.Knows(Town!) == true;

    /// <summary>Its place in the player's words: a town by name, a station by what it is near.</summary>
    public string Place => Town?.LabelCap ?? WorldPlaces.Describe(Tile);

    /// <summary>Whose it is, what it is and where: "Iron Pact's medium-range missiles at Harrow".</summary>
    public string Says => (Town != null ? "PhobosSky_SiteAtTown" : "PhobosSky_SiteAlone").Translate(Faction.Name.Named("FACTION"), Def.label.Named("SITE"), Place.Named("PLACE")).Resolve();

    /// <summary>What can be seen of it on the world map.</summary>
    public WorldObject? Object => (WorldObject?)Town ?? Station!.place;
}

/// <summary>What each town has, worked out from its own number (Framework 0.458.0): the same town has the same for as long as its owner and their level stay, and nothing is saved.</summary>
public static class SkyTowns
{
    /// <summary>A number of its own among what is drawn from a town's seed.</summary>
    const int Salt = 41;

    static List<PhobosSkySiteDef>? kinds;

    public static PhobosSkySiteDef? Of(Settlement town)
    {
        kinds ??= DefDatabase<PhobosSkySiteDef>.AllDefsListForReading.Where(static def => !def.Station).ToList();
        if (kinds.Count == 0 || town.Faction is not { IsPlayer: false, Hidden: false } faction || TownKinds.Of(town) is not { } kind) return null;
        double drawn = SeededPickRule.One(TownKinds.SeedOf(town), Salt, 10000) / 10000.0;
        foreach (PhobosSkySiteDef def in kinds)
        {
            if (!def.townSizes.Contains(kind.Size) || !def.Fits(faction)) continue;
            drawn -= def.townChance;
            if (drawn < 0.0) return def;
        }
        return null;
    }
}
