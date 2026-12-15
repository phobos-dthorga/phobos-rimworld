using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// How much of each faction's strength each of its wars has (WA4): the towns of its that face that war's enemy, out of the towns facing every
/// enemy of all its wars, the World War of ours counted as one of them. Measured once a quadrum, before any front is weighed. Derived, never saved.
/// </summary>
public sealed class WarShares
{
    readonly Dictionary<(int Faction, object War), int> facing = new();
    readonly Dictionary<int, int> all = new();

    internal void Add(Faction holder, object war)
    {
        var key = (holder.loadID, war);
        facing[key] = facing.TryGetValue(key, out int had) ? had + 1 : 1;
        all[holder.loadID] = all.TryGetValue(holder.loadID, out int sum) ? sum + 1 : 1;
    }

    /// <summary>The share of a faction's strength a war has: a <see cref="PhobosWar"/> of the list, or the World War of ours.</summary>
    public double Of(Faction holder, object war) =>
        WarTensionRule.Share(facing.TryGetValue((holder.loadID, war), out int here) ? here : 0, all.TryGetValue(holder.loadID, out int sum) ? sum : 0);

    /// <summary>How many wars any faction fights at once, at most, by its facing towns: for the quadrum's note.</summary>
    internal int MostWars => facing.Keys.GroupBy(static key => key.Faction).Select(static each => each.Count()).DefaultIfEmpty(0).Max();
}

/// <summary>
/// Wars of ours between two factions, fought by fronts (Radio 0.459.0; docs/development/client-states-wars-diplomacy.md, slice 6, WA4, WA5): once a
/// quadrum, each war on our list is weighed by the World War's own rule (<see cref="WorldWarRule.Fronts"/>), its two sides each a faction with, where
/// it is the colony, its client states. A faction at several wars brings to each the share of its strength that faces it (<see cref="WarShares"/>).
/// A town that holds while pressed or cut off for two quadrums in a row is besieged, and its own strength counts less until it is relieved. A town
/// won is occupied until the peace, through <see cref="TownHolders"/>; nothing is razed. Wars carried across from RimPacts are on the list, so they
/// move too. Permanent enemies (pirates and the like) defend their towns but never take one (card 2). The colony's own homes are never fronts (WW5).
/// <para>Cost [A]: once a quadrum, one pass over the world's towns, then for each war on the list a pass over the pairs of its two sides' towns
/// (WW5's rule), twice: once for the shares and once for the fronts. Nothing per tick.</para>
/// </summary>
public static class WarFronts
{
    static WarFigures F => WarTensions.F;
    static WorldWarFigures Reach => WorldWarKeeper.F;

    /// <summary>
    /// Who stands with a war's side (WA4): the faction itself, and, where it is the colony, the client states fighting in that war (WA11, Radio 0.480.0;
    /// before it, every client stood with the colony in every war).
    /// </summary>
    static bool OnSide(Faction holder, Faction leader, PhobosWar war) => holder == leader || leader.IsPlayer && war.joined.Contains(holder);

    /// <summary>The wars fought on our list between two factions neither of which is beaten.</summary>
    static List<PhobosWar> Fought(GameComponent_PhobosWars store) =>
        store.Wars.Where(static war => war is { Fought: true, a: { defeated: false }, b: { defeated: false } }).ToList();

    /// <summary>The world's towns and who holds each, leaving out the colony's own homes, which are never fronts.</summary>
    static List<(Settlement Town, Faction Holder)> Towns()
    {
        var towns = new List<(Settlement, Faction)>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.Faction is { IsPlayer: false } && TownHolders.Of(town) is { } holder) towns.Add((town, holder));
        return towns;
    }

    /// <summary>Each faction's share of its strength for each of its wars (WA4), the World War of ours among them.</summary>
    internal static WarShares Shares(GameComponent_PhobosWars store)
    {
        var shares = new WarShares();
        List<(Settlement Town, Faction Holder)> towns = Towns();
        foreach (PhobosWar war in Fought(store))
            CountFacing(towns, holder => OnSide(holder, war.a!, war) ? 1 : OnSide(holder, war.b!, war) ? 2 : 0, war, shares);
        if (store.WorldWar is { Fought: true } world) CountFacing(towns, world.SideOf, world, shares);
        return shares;
    }

    /// <summary>Counts, for one war, each town of either side that has a town of the other within a front's reach.</summary>
    static void CountFacing(List<(Settlement Town, Faction Holder)> towns, System.Func<Faction, int> sideOf, object war, WarShares shares)
    {
        var sided = new List<(Settlement Town, Faction Holder, int Side)>();
        foreach ((Settlement town, Faction holder) in towns)
            if (sideOf(holder) is int side and not 0) sided.Add((town, holder, side));
        for (int i = 0; i < sided.Count; i++)
        for (int j = 0; j < sided.Count; j++)
        {
            if (sided[i].Side == sided[j].Side || WorldPlaces.TilesApart(sided[i].Town.Tile, sided[j].Town.Tile) >= Reach.frontTiles) continue;
            shares.Add(sided[i].Holder, war);
            break;
        }
    }

    /// <summary>
    /// One quadrum of the wars on our list (WA4, WA5): every war's fronts weighed on the towns as they stood, then the falls made, the towns that held
    /// counted on towards a siege, and a town newly besieged told. How many towns changed hands.
    /// </summary>
    internal static int Turn(GameComponent_PhobosWarEngine engine, WarShares shares)
    {
        if (WorldWarKeeper.StandsDown || GameComponent_PhobosWars.Current is not { } store) return 0;
        List<PhobosWar> wars = Fought(store);
        if (wars.Count == 0)
        {
            engine.sieges.Clear();
            return 0;
        }
        List<(Settlement Town, Faction Holder)> towns = Towns();
        Dictionary<int, Faction> factions = Find.FactionManager.AllFactionsListForReading.ToDictionary(static f => f.loadID);
        var runs = new Dictionary<int, int>();
        int fell = 0, onFronts = 0, besieged = 0, weighed = 0;
        bool byLand = WarTensions.ByLand;
        foreach (PhobosWar war in wars)
        {
            Faction a = war.a!, b = war.b!;
            var sided = new List<(Settlement Town, Faction Holder)>();
            var fronts = new List<FrontTown>();
            foreach ((Settlement town, Faction holder) in towns)
            {
                int side = OnSide(holder, a, war) ? 1 : OnSide(holder, b, war) ? 2 : 0;
                if (side == 0) continue;
                bool underSiege = WarTensionRule.Besieged(engine.sieges.TryGetValue(town.ID, out int run) ? run : 0, F);
                double strength = WorldWarRule.TownStrength(TownKinds.Of(town)?.People ?? 0, (int)holder.def.techLevel, ClientStates.VerdictOf(town), Reach)
                    * shares.Of(holder, war) * WarTensionRule.SiegeStrength(underSiege, F);
                sided.Add((town, holder));
                fronts.Add(new FrontTown(side, holder.loadID, strength, town.HasMap));
            }
            if (!fronts.Any(static each => each.Side == 1) || !fronts.Any(static each => each.Side == 2)) continue;
            weighed++;
            var held = new List<FrontFall>();
            // TE17 (Radio 0.496.0): where the land is worked out, a town is on a front only where its land faces the foe's; else by distance.
            System.Func<int, int, bool>? faces = byLand ? (x, y) => Territory.Faces(sided[x].Town, sided[y].Town) : null;
            List<FrontFall> falls = WorldWarRule.Fronts(fronts, (x, y) => WorldPlaces.TilesApart(sided[x].Town.Tile, sided[y].Town.Tile),
                t => WorldSeasons.WinterOnDay(sided[t].Town.Tile, 0), Reach, out int here, held, faces);
            onFronts += here;
            foreach (FrontFall fall in falls)
            {
                Settlement town = sided[fall.Town].Town;
                // Card 2: a permanent enemy defends what it has, but takes nothing.
                if (!factions.TryGetValue(fall.Taker, out Faction? taker) || taker.def.permanentEnemy) continue;
                Faction leader = fronts[fall.Town].Side == 1 ? b : a, before = sided[fall.Town].Holder;
                // Taken back by its owner's own side, it is its owner's again; taken by the other, the taker holds it until the peace (WA5), in this
                // war's own occupations, which its peace settles (WA6).
                store.Occupy(town, OnSide(town.Faction, leader, war) ? null : taker, war: war);
                war.lastMoved = Find.TickManager.TicksGame;
                // WA8 (Radio 0.468.0): in a war with the colony, a town that changes hands is a deed on its score.
                if (war.WithColony) ColonyWars.Fell(war, town, before, taker);
                runs.Remove(town.ID);
                fell++;
                if (Seen.Wants("radio.war-ordinary-fell"))
                    Seen.Note("radio.war-ordinary-fell", null, town.LabelCap + " to " + taker.Name, null,
                        new[] { new KeyValuePair<string, double>("attack", fall.Attack), new KeyValuePair<string, double>("defence", fall.Defence) });
            }
            foreach (FrontFall hold in held)
            {
                Settlement town = sided[hold.Town].Town;
                if (falls.Any(each => sided[each.Town].Town == town)) continue;
                bool pressedOrCut = WarTensionRule.Pressed(hold.Attack, hold.Defence) || LivingEconomy.Besieged(town);
                int before = engine.sieges.TryGetValue(town.ID, out int run) ? run : 0;
                int after = WarTensionRule.SiegeRunAfter(before, pressedOrCut);
                if (after <= 0 || runs.TryGetValue(town.ID, out int counted) && counted >= after) continue;
                runs[town.ID] = after;
                if (!WarTensionRule.Besieged(after, F)) continue;
                besieged++;
                if (!WarTensionRule.Besieged(before, F)) TellBesieged(town, sided[hold.Town].Holder, fronts[hold.Town].Side == 1 ? b : a, hold);
            }
        }
        engine.sieges = runs;
        if (Seen.Wants("radio.war-ordinary-fronts"))
            Seen.Note("radio.war-ordinary-fronts", null, weighed + " wars weighed, " + onFronts + " towns on fronts, " + fell + " fell, " + besieged + " besieged", null, new[]
            {
                new KeyValuePair<string, double>("wars", weighed), new KeyValuePair<string, double>("fronts", onFronts), new KeyValuePair<string, double>("fell", fell),
                new KeyValuePair<string, double>("besieged", besieged), new KeyValuePair<string, double>("mostWars", shares.MostWars),
                new KeyValuePair<string, double>("byLand", byLand ? 1 : 0),
            });
        return fell;
    }

    /// <summary>A town newly besieged (WA10): a line in the radio log's world news, and the gazette's war page.</summary>
    static void TellBesieged(Settlement town, Faction holder, Faction enemy, FrontFall hold)
    {
        RadioLog.Add(RadioLogKind.World, "PhobosRadioWar_BesiegedLine".Translate(town.LabelCap.Named("TOWN"), holder.Name.Named("HOLDER"), enemy.Name.Named("ENEMY")).Resolve());
        Gazette.War(WarStage.Besieged, town.LabelCap, enemy.Name);
        if (Seen.Wants("radio.war-besieged"))
            Seen.Note("radio.war-besieged", null, town.LabelCap + " of " + holder.Name + " by " + enemy.Name, null,
                new[] { new KeyValuePair<string, double>("attack", hold.Attack), new KeyValuePair<string, double>("defence", hold.Defence) });
    }

    /// <summary>Whether a town is besieged now (WA4), for its card and the tensions window.</summary>
    public static bool IsBesieged(Settlement town) =>
        GameComponent_PhobosWarEngine.Current is { } engine && engine.sieges.TryGetValue(town.ID, out int run) && WarTensionRule.Besieged(run, F);

    // ---- For testing ----

    /// <summary>A quadrum of the wars on our list now (the dev action's): their fronts weighed and their sieges counted. How many towns fell, or -1.</summary>
    public static int TurnNow()
    {
        if (WorldWarKeeper.StandsDown || GameComponent_PhobosWarEngine.Current is not { } engine || GameComponent_PhobosWars.Current is not { } store) return -1;
        return Turn(engine, Shares(store));
    }
}
