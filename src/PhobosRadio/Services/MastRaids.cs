using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Raiders find a repeater mast or a radar site near their lands (Radio 0.37.0's losses; Radio 0.615.0: docs/development/world/storyteller-timers.md,
/// ST1, slice st-s2). <b>The storyteller picks when</b>: until then each mast rolled its own chance every game hour. It is an ordinary small threat any
/// storyteller may choose for a home, only while the setting is on and something worth raiding stands within reach of a hostile town. The nearer the
/// town, the likelier the event (<see cref="RelayMastRule.RaidShare"/>), and the likelier it is that mast they find.
/// <para>Cost: when a storyteller asks, a walk over the colony's masts and sites, and for each over the world's settlements.</para>
/// </summary>
public sealed class IncidentWorker_PhobosMastRaid : IncidentWorker
{
    /// <summary>A mast raiders could find, whose they are, how far their town is, and its share of the chance.</summary>
    readonly record struct Found(WorldObject_PhobosRelayMast Mast, Faction Raiders, double Tiles, double Share);

    static IEnumerable<Found> InReach()
    {
        if (!RelayMastLosses.On) yield break;
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is not WorldObject_PhobosRelayMast { Destroyed: false, WorthRaiding: true } mast) continue;
            double nearest = double.PositiveInfinity;
            Faction? raiders = null;
            foreach (Settlement town in Find.WorldObjects.Settlements)
            {
                if (town.Faction == null || !town.Faction.HostileTo(Faction.OfPlayer)) continue;
                double tiles = WorldPlaces.TilesApart(mast.Tile, town.Tile);
                if (tiles >= nearest) continue;
                nearest = tiles;
                raiders = town.Faction;
            }
            if (raiders != null && RelayMastRule.RaidShare(nearest) is > 0 and var share) yield return new Found(mast, raiders, nearest, share);
        }
    }

    protected override bool CanFireNowSub(IncidentParms parms) => parms.target is Map { IsPlayerHome: true } && InReach().Any();

    public override float ChanceFactorNow(IIncidentTarget target) => (float)RelayMastRule.RaidChance(InReach().Select(static mast => mast.Share));

    protected override bool TryExecuteWorker(IncidentParms parms)
    {
        if (!InReach().TryRandomElementByWeight(static mast => (float)mast.Share, out Found found)) return false;
        found.Mast.Raided(found.Raiders, found.Tiles);
        return true;
    }
}
