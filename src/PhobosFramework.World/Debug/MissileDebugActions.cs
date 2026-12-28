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
/// No faction of ours fires on the player in play (SB61 stays open); these change the running game, as their names say. The decoy's (Framework
/// 0.766.0, TB19) sends a decoy and a missile together from the same town, the decoy first, so a battery with two interceptors spends both on it.
/// </summary>
public static class MissileDebugActions
{
    [DebugAction(DebugCategory.Name, "Missiles: a hostile missile at this colony", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void HostileMissileHere()
    {
        if (StrikeLoad(decoy: false) is { } load && HostileTown(Find.CurrentMap) is { } from) Send(load, from, Find.CurrentMap);
    }

    [DebugAction(DebugCategory.Name, "Missiles: a hostile decoy and missile at this colony", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void HostileDecoyAndMissileHere()
    {
        Map map = Find.CurrentMap;
        if (StrikeLoad(decoy: true) is not { } decoy || StrikeLoad(decoy: false) is not { } load || HostileTown(map) is not { } from) return;
        Send(decoy, from, map);
        Send(load, from, map);
    }

    /// <summary>The first strike load of the kind asked for, or null, said in the log.</summary>
    static ThingDef? StrikeLoad(bool decoy)
    {
        ThingDef? load = DefDatabase<ThingDef>.AllDefs.FirstOrDefault(def => PhobosLaunchLoadExtension.Of(def) is { kind: LaunchLoadKind.Strike } figures
            && figures.warhead == WarheadKind.Decoy == decoy);
        if (load == null)
            Log.Message(FrameworkMod.LogPrefix + (decoy ? " No decoy is defined (a strike PhobosLaunchLoadExtension with warhead Decoy)."
                : " No strike missile is defined (a ThingDef with a strike PhobosLaunchLoadExtension)."));
        return load;
    }

    /// <summary>The nearest town of a hostile faction on this map's layer, or null, said in the log.</summary>
    static Settlement? HostileTown(Map map)
    {
        Settlement? from = Find.WorldObjects.Settlements
            .Where(town => town.Faction is { } faction && faction.HostileTo(Faction.OfPlayer) && WorldPlaces.SameLayer(town.Tile, map.Tile))
            .OrderBy(town => WorldPlaces.TilesApart(town.Tile, map.Tile)).FirstOrDefault();
        if (from == null) Log.Message(FrameworkMod.LogPrefix + " No town of a hostile faction is on this map's layer of the world.");
        return from;
    }

    static void Send(ThingDef load, Settlement from, Map map)
    {
        WorldObject_PhobosMissile missile = WorldObject_PhobosMissile.Send(load, from.Tile, map.Tile, from.Faction, from.LabelCap);
        Log.Message(FrameworkMod.LogPrefix + $" A {load.label} from {from.LabelCap} ({from.Faction.Name}) is bound for this map: {missile.GroundKm:0} km, "
            + $"{(missile.Arrives - missile.Launched).ToStringTicksToPeriod()}.");
    }
}
