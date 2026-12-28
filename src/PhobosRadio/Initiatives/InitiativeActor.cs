using RimWorld;
using RimWorld.Planet;

namespace Phobos.Framework.Initiatives;

/// <summary>
/// Who takes a choice (Framework 0.820.0; slice 3 piece 2 of docs/development/world-industry-slice-3.md): an ID, a place, a faction and a purse. <b>A town
/// only, for now</b>; a camp or a client state can be one later with no new field, as the kit asks only for these.
/// </summary>
public readonly struct InitiativeActor
{
    /// <summary>The town that acts.</summary>
    public readonly Settlement Town;

    public InitiativeActor(Settlement town) => Town = town;

    /// <summary>Its ID, which the ledger keeps and its day of the quadrum is taken from.</summary>
    public int Id => Town.ID;

    /// <summary>Where it is.</summary>
    public PlanetTile Tile => Town.Tile;

    /// <summary>Whose it is.</summary>
    public Faction? Faction => Town.Faction;

    /// <summary>What it has put by for works, in silver (Framework 0.824.0): 0 where nobody keeps purses.</summary>
    public double Purse => TownPurses.Has(Town);

    /// <summary>Whether a town may act at all: standing, and another faction's that still stands, never the player's own.</summary>
    public static bool May(Settlement? town) => town is { Destroyed: false } && town.Faction is { IsPlayer: false, defeated: false };
}
