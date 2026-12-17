using System.Linq;
using LudeonTK;
using Phobos.Framework.Launch;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>
/// For trying a missile defence without waiting for an enemy to fire (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB20).
/// No faction of ours fires on the player in play (SB61 stays open); this one changes the running game, as its name says.
/// </summary>
public static class MissileDebugActions
{
    [DebugAction(DebugCategory.Name, "Missiles: a hostile missile at this colony", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void HostileMissileHere()
    {
        Map map = Find.CurrentMap;
        ThingDef? load = DefDatabase<ThingDef>.AllDefs.FirstOrDefault(static def => PhobosLaunchLoadExtension.Of(def) is { kind: LaunchLoadKind.Strike });
        if (load == null)
        {
            Log.Message(FrameworkMod.LogPrefix + " No strike missile is defined (a ThingDef with a strike PhobosLaunchLoadExtension).");
            return;
        }
        Settlement? from = Find.WorldObjects.Settlements
            .Where(town => town.Faction is { } faction && faction.HostileTo(Faction.OfPlayer) && WorldPlaces.SameLayer(town.Tile, map.Tile))
            .OrderBy(town => WorldPlaces.TilesApart(town.Tile, map.Tile)).FirstOrDefault();
        if (from == null)
        {
            Log.Message(FrameworkMod.LogPrefix + " No town of a hostile faction is on this map's layer of the world.");
            return;
        }
        WorldObject_PhobosMissile missile = WorldObject_PhobosMissile.Send(load, from.Tile, map.Tile, from.Faction, from.LabelCap);
        Log.Message(FrameworkMod.LogPrefix + $" A {load.label} from {from.LabelCap} ({from.Faction.Name}) is bound for this map: {missile.GroundKm:0} km, "
            + $"{(missile.Arrives - missile.Launched).ToStringTicksToPeriod()}.");
    }
}
