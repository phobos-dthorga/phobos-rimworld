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

    /// <summary>For the selected silo or boat (Framework 0.973.0; WM33): pick a town, and the log says who would see or hear a missile leave for it, and whom that town would
    /// lay it to. Changes nothing.</summary>
    [DebugAction(DebugCategory.Name, "Missiles: who would see the selected fire...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void WhoWouldSee() => PickTown((holder, town, load) =>
    {
        System.Collections.Generic.List<LaunchWitnesses.Witness> all = LaunchWitnesses.Of(load, holder.Tile, town.Tile, holder.Faction, holder);
        bool saw = all.Any(each => each.Faction == town.Faction), knows = town.Faction != null && Knowledge.KnownArms.HeldBy(holder.Faction).Any(each => Knowledge.KnownArms.Knows(town.Faction, each));
        Log.Message(FrameworkMod.LogPrefix + $" {holder.LabelCap} firing a {load.label} at {town.LabelCap}: "
            + (all.Count == 0 ? "nobody would see it leave" : string.Join("; ", all.Select(static each => each.Faction.Name + (each.Heard ? " would hear it from " : " would see it from ") + each.By)))
            + $". {town.Faction?.Name} would lay it to: {Rules.LaunchSightRule.Laid(saw, knows)}.");
    });

    /// <summary>For the selected silo or boat (WM33 to WM37): pick a load and a town, and the missile leaves now, whatever its reach. Changes the running game.</summary>
    [DebugAction(DebugCategory.Name, "Missiles: the selected strikes a town...", allowedGameStates = AllowedGameStates.PlayingOnMap)]
    public static void SelectedStrikes() => PickTown(static (holder, town, load) =>
    {
        WorldObject_PhobosMissile missile = WorldObject_PhobosMissile.Send(load, holder.Tile, town.Tile, holder.Faction, holder.LabelCap, holder);
        Log.Message(FrameworkMod.LogPrefix + $" A {load.label} left for {town.LabelCap}, seen by {missile.Witnesses.Count} factions; it lands in {missile.TicksLeft.ToStringTicksToPeriod()}.");
    });

    /// <summary>Asks for a kind of missile, then one of the twenty towns nearest the selected silo or boat.</summary>
    static void PickTown(System.Action<Thing, Settlement, ThingDef> then)
    {
        if (Find.Selector.SingleSelectedThing is not { } holder || Knowledge.KnownArms.Launchers(holder) == 0)
        {
            Log.Message(FrameworkMod.LogPrefix + " Select one silo or boat that takes strike missiles first.");
            return;
        }
        Find.WindowStack.Add(new Dialog_DebugOptionListLister(PhobosLaunchLoadExtension.AllOfKind(LaunchLoadKind.Strike).Select(load => new DebugMenuOption(load.label, DebugMenuOptionMode.Action, () =>
            Find.WindowStack.Add(new Dialog_DebugOptionListLister(Find.WorldObjects.Settlements
                .Where(town => town.Faction is { IsPlayer: false } && WorldPlaces.SameLayer(town.Tile, holder.Tile)).OrderBy(town => WorldPlaces.TilesApart(town.Tile, holder.Tile)).Take(20)
                .Select(town => new DebugMenuOption($"{town.LabelCap} ({town.Faction.Name}, {WorldPlaces.TilesApart(town.Tile, holder.Tile):0} tiles)", DebugMenuOptionMode.Action, () => then(holder, town, load)))))))));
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
