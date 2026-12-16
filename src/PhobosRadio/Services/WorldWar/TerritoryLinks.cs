using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What Signals and Society tells the Framework's territory, and what it hears back (Radio 0.482.0; docs/development/territories.md, TE3 and TE13), once
/// at start-up: a town's people now from the living economy, a client state's town sized by its tier, and a faction's land grown or shrunk told in the
/// gazette and the radio log; and (Radio 0.496.0, TE17) how far across wild land the wars read two towns' land as facing; and (the passage treaty,
/// territories.md PA5) that a client state's land is free for the colony to cross.
/// </summary>
[StaticConstructorOnStartup]
public static class TerritoryLinks
{
    /// <summary>
    /// The size a client state's towns reach as, by tier, lowest first (TE3's "a client state's town by its tier as a town of that size"; the agent's
    /// choice [A]): a tribe a village, a realm and a state a town, a commonwealth a large town, a federation a city.
    /// </summary>
    static readonly TownSize[] TierSizes = { TownSize.Village, TownSize.Town, TownSize.Town, TownSize.LargeTown, TownSize.City };

    static TerritoryLinks()
    {
        Territory.PeopleNow = static town => LivingEconomy.PeopleOf(town);
        Territory.SizeOf = SizeOf;
        // TE17 (Radio 0.496.0): the land works out which towns face which, across as much wild land as the wars' figures say.
        Territory.FacingSteps = static () => WarTensions.F.frontWildSteps;
        Territory.Changed += Told;
        // PA5: the colony's caravans cross its own client states' land as their own, with no treaty.
        Crossing.AddFreeLand(static faction => ClientStates.Enabled && GameComponent_PhobosClients.Current?.Of(faction) != null);
    }

    static TownSize? SizeOf(Settlement town)
    {
        if (!ClientStates.Enabled || GameComponent_PhobosClients.Current?.Of(town.Faction) is not { } client) return null;
        return TierSizes[UnityEngine.Mathf.Clamp(client.tier, 0, TierSizes.Length - 1)];
    }

    /// <summary>TE13: a faction's land grown or shrunk by a tenth, told once in the gazette and the radio log's world news.</summary>
    static void Told(Faction faction, bool grew, WorldObject? town)
    {
        string name = faction.Name, place = town?.LabelCap ?? "";
        string line = town == null
            ? (grew ? "PhobosRadio_TerritoryGrewLogPlain" : "PhobosRadio_TerritoryShrankLogPlain").Translate(name.Named("FACTION")).Resolve()
            : (grew ? "PhobosRadio_TerritoryGrewLog" : "PhobosRadio_TerritoryShrankLog").Translate(name.Named("FACTION"), place.Named("TOWN")).Resolve();
        RadioLog.Add(RadioLogKind.World, line);
        Gazette.War(grew ? WarStage.LandGrew : WarStage.LandShrank, name, place);
    }
}
