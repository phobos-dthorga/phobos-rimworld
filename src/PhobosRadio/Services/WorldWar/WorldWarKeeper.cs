using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What the colony chooses for a town it holds when a World War ends (WW7).</summary>
public enum WarTownChoice
{
    /// <summary>To the colony's nearest client state.</summary>
    Client,
    /// <summary>To the nearest ally of the colony's bloc.</summary>
    Ally,
    /// <summary>Back to its owner.</summary>
    Back,
}

/// <summary>
/// The war engine (Radio 0.422.0 and 0.425.0; docs/development/client-states-wars-diplomacy.md, WW1, WW3, WW5 to WW8, WW10): begins a World War of
/// ours on D'thorga Framework's saved list (<see cref="GameComponent_PhobosWars"/>), weighs its fronts and its blocs' weariness once a quadrum, and
/// makes its peace. How a war grows into a World War (WW4) comes after it. <b>It stands down while RimPacts is active</b>: one system at a time, so
/// ours never runs a war while RimPacts runs one.
/// <para>Cost: nothing ticks but a quadrum's turn: one pass over every pair of the towns the blocs hold (about 470 in the owner's world, so about
/// 220,000 distances, a few milliseconds), and relations once at each end of a war (about 150 pairs for 17 factions).</para>
/// </summary>
public static partial class WorldWarKeeper
{
    internal static WorldWarFigures F => RadioRulesDef.Current.worldWar;

    /// <summary>
    /// Whether ours stands down: RimPacts is active, and keeps the world's wars itself. Once the move off RimPacts has carried its wars into ours (MV4,
    /// Radio 0.449.0), ours runs even while RimPacts is still loaded, as RimPacts' lists are left empty: one system at a time, the one moved to.
    /// </summary>
    public static bool StandsDown => ClientStates.RimPactsActive && GameComponent_PhobosWars.Current?.CarriedFromRimPacts != true;

    static GameComponent_PhobosWars? Store => StandsDown ? null : GameComponent_PhobosWars.Current;

    /// <summary>The World War of ours, fought or waiting on the colony's word for its towns, or null.</summary>
    public static PhobosWorldWar? Current => Store?.WorldWar;

    /// <summary>The World War of ours being fought, or null.</summary>
    public static PhobosWorldWar? Fought => Current is { Fought: true } war ? war : null;

    // ---- Beginning (WW3, WW8, WW10) ----

    /// <summary>
    /// Two blocs drawn from the world's own ties round two leaders (WW3, WW4): each leader with every faction drawn to it and not to the other (the
    /// game's ally standing, or goodwill of <see cref="WorldWarFigures.drawnGoodwill"/>). One drawn to both, or to neither, stays out. The colony is
    /// placed by <paramref name="colonySide"/> (1, 2, or 0 to stay out), or, when it is null, drawn like any other (the dev action's); where it is
    /// on a side, its client states join with it (WW10).
    /// </summary>
    public static (PhobosBloc first, PhobosBloc second) DrawBlocs(Faction leaderA, Faction leaderB, string nameA, string nameB, int? colonySide = null)
    {
        var a = new List<Faction>();
        var b = new List<Faction>();
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
        {
            if (faction == leaderA || faction == leaderB || faction.defeated || faction.Hidden || ClientStates.Of(faction) != null) continue;
            if (faction.IsPlayer && colonySide != null) continue;
            int side = WorldWarRule.DrawnTo(DrawnTo(faction, leaderA), DrawnTo(faction, leaderB));
            if (side == 1) a.Add(faction);
            else if (side == 2) b.Add(faction);
        }
        Faction? player = Faction.OfPlayerSilentFail;
        if (player != null && colonySide is 1 or 2 && player != leaderA && player != leaderB) (colonySide == 1 ? a : b).Add(player);
        List<Faction>? colonys = player == null ? null : a.Contains(player) || leaderA == player ? a : b.Contains(player) || leaderB == player ? b : null;
        if (colonys != null)
        {
            foreach (ClientState client in ClientStates.All)
                if (client.faction is { defeated: false } faction && !colonys.Contains(faction)) colonys.Add(faction);
            // Radio 0.475.3 (the owner's card bh-foe-in-own-bloc, "Never"): a faction the colony is at war with in a war of ours goes to the
            // other bloc, never the colony's, so the World War does not make allies of foes still fighting.
            List<Faction> others = colonys == a ? b : a;
            foreach (Faction foe in colonys.Where(static f => !f.IsPlayer && ColonyWars.WarWith(f) != null).ToList())
            {
                colonys.Remove(foe);
                if (!others.Contains(foe)) others.Add(foe);
            }
        }
        return (PhobosBloc.Form(nameA, leaderA, a), PhobosBloc.Form(nameB, leaderB, b));
    }

    /// <summary>Whether a faction is drawn to a leader's side (WW4).</summary>
    static bool DrawnTo(Faction faction, Faction leader) =>
        faction.RelationWith(leader, allowNull: true) is { } relation && WorldWarRule.Drawn(faction.GoodwillWith(leader), relation.kind == FactionRelationKind.Ally, F);

    /// <summary>
    /// Begins a World War of ours between two blocs and sets their relations once (WW8): hostile across, friendly within, each pair's figure before
    /// kept for the peace. Null where ours stands down, or one is already fought.
    /// </summary>
    public static PhobosWorldWar? Begin(PhobosBloc first, PhobosBloc second, string cause)
    {
        if (Store is not { } store || store.BeginWorldWar(first, second, Find.TickManager.TicksGame, cause) is not { } war) return null;
        WarRelations.Begin(war, F, OwnTies);
        return war;
    }

    /// <summary>A client and the colony, its patron, keep the ties that are their own: the war never sets them (WW10).</summary>
    static bool OwnTies(Faction a, Faction b) => a.IsPlayer && ClientStates.Of(b) != null || b.IsPlayer && ClientStates.Of(a) != null;

    // ---- A quadrum of war (WW5, WW6) ----

    /// <summary>
    /// A quadrum of the World War: its fronts weighed, then each bloc's weariness, and the peace where one is worn out. A member at other wars of
    /// ours brings to it only the share of its strength that faces it (WA4, Radio 0.459.0); the shares are measured now where none are given.
    /// </summary>
    internal static void Turn(WarShares? shares = null)
    {
        // A war at peace whose waiting towns are all gone (destroyed, or taken in another war) before the colony's word is over: only Settle ended one
        // before, so it stayed on the list and no World War could begin again.
        if (Store is { WorldWar: { Fought: false } done } finished)
        {
            var towns = new HashSet<int>(Find.WorldObjects.Settlements.Select(static town => town.ID));
            if (!done.occupiers.Any(held => held.Value.IsPlayer && towns.Contains(held.Key))) finished.EndWorldWar();
        }
        if (Store is not { } store || store.WorldWar is not { Fought: true } war) return;
        int now = Find.TickManager.TicksGame;
        int fell = Fronts(store, war, now, shares ?? WarFronts.Shares(store));
        if (fell > 0) war.lastMoved = now;
        WorldWarEnd end = Measure(war, now);
        if (end != WorldWarEnd.None) Peace(store, war, end, now);
    }

    /// <summary>The towns a bloc's member holds, with what the fronts weigh of each; the colony's own homes are never fronts.</summary>
    static List<(Settlement Town, Faction Holder, FrontTown Front)> FrontTowns(PhobosWorldWar war, WarShares shares)
    {
        var towns = new List<(Settlement, Faction, FrontTown)>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { IsPlayer: false } || TownHolders.Of(town) is not { } holder) continue;
            int side = war.SideOf(holder);
            if (side == 0) continue;
            int people = TownKinds.Of(town)?.People ?? 0;
            double strength = WorldWarRule.TownStrength(people, (int)holder.def.techLevel, ClientStates.VerdictOf(town), F) * shares.Of(holder, war);
            towns.Add((town, holder, new FrontTown(side, holder.loadID, strength, town.HasMap)));
        }
        return towns;
    }

    /// <summary>One quadrum's fronts (WW5): every fall weighed on the towns as they stood, then made. How many towns changed hands.</summary>
    static int Fronts(GameComponent_PhobosWars store, PhobosWorldWar war, int now, WarShares shares)
    {
        var towns = FrontTowns(war, shares);
        var fronts = towns.Select(static each => each.Front).ToList();
        // TE17 (Radio 0.496.0): where the land is worked out, a town is on a front only where its land faces the other bloc's; else by distance.
        bool byLand = WarTensions.ByLand;
        List<FrontFall> falls = WorldWarRule.Fronts(fronts, (a, b) => WorldPlaces.TilesApart(towns[a].Town.Tile, towns[b].Town.Tile),
            t => WorldSeasons.WinterOnDay(towns[t].Town.Tile, 0), F, out int onFronts, faces: byLand ? (a, b) => Territory.Faces(towns[a].Town, towns[b].Town) : null);
        var factions = Find.FactionManager.AllFactionsListForReading.ToDictionary(static f => f.loadID);
        foreach (FrontFall fall in falls)
        {
            Settlement town = towns[fall.Town].Town;
            if (!factions.TryGetValue(fall.Taker, out Faction? taker)) continue;
            // Taken back by its owner's own side, it is its owner's again; taken by the other, the taker holds it.
            store.Occupy(town, war.SideOf(town.Faction) == war.SideOf(taker) ? null : taker);
            if (Seen.Wants("radio.war-front-fell"))
                Seen.Note("radio.war-front-fell", null, town.LabelCap + " to " + taker.Name, null,
                    new[] { new KeyValuePair<string, double>("attack", fall.Attack), new KeyValuePair<string, double>("defence", fall.Defence) });
        }
        if (Seen.Wants("radio.war-fronts"))
            Seen.Note("radio.war-fronts", null, onFronts + " towns on fronts, " + falls.Count + " fell", null,
                new[] { new KeyValuePair<string, double>("fronts", onFronts), new KeyValuePair<string, double>("fell", falls.Count),
                    new KeyValuePair<string, double>("byLand", byLand ? 1 : 0) });
        return falls.Count;
    }

    /// <summary>Each bloc's weariness (WW6), its hardship counted on, and how the war stands.</summary>
    static WorldWarEnd Measure(PhobosWorldWar war, int now)
    {
        Dictionary<int, Faction?> holders = Holders();
        BlocWeariness first = Weariness(war.first, war.second, holders, war), second = Weariness(war.second, war.first, holders, war);
        int stillFor = (now - (war.lastMoved >= 0 ? war.lastMoved : war.begun)) / GenDate.TicksPerQuadrum;
        WorldWarEnd end = WorldWarRule.End(first, second, stillFor, F);
        if (Seen.Wants("radio.war-weariness"))
            Seen.Note("radio.war-weariness", null, war.first.name + " lost " + first.Lost.ToString("P0") + ", " + war.second.name + " lost " + second.Lost.ToString("P0"),
                end.ToString(), new[] { new KeyValuePair<string, double>("first", first.Lost), new KeyValuePair<string, double>("second", second.Lost) });
        return end;
    }

    /// <summary>Every town's holder now, by world-object ID.</summary>
    static Dictionary<int, Faction?> Holders()
    {
        var holders = new Dictionary<int, Faction?>();
        foreach (Settlement town in Find.WorldObjects.Settlements) holders[town.ID] = TownHolders.Of(town);
        return holders;
    }

    /// <summary>The share of a bloc's starting towns it has lost (WW6): a starting town gone from the map is counted lost, as it is no longer the bloc's.</summary>
    static double LostShare(PhobosBloc bloc, PhobosBloc other, Dictionary<int, Faction?> holders) => WorldWarRule.Share(
        bloc.startingTowns.Count(id => !holders.TryGetValue(id, out Faction? holder) || holder != null && other.Has(holder)), bloc.startingTowns.Count);

    /// <summary>
    /// How much of what each bloc of the World War of ours began with it has lost now, or null with none fought: what tells a faction losing it, which
    /// begins no other war (WA3). Reads only.
    /// </summary>
    public static (double First, double Second)? LostShares()
    {
        if (Fought is not { } war) return null;
        Dictionary<int, Faction?> holders = Holders();
        return (LostShare(war.first, war.second, holders), LostShare(war.second, war.first, holders));
    }

    static BlocWeariness Weariness(PhobosBloc bloc, PhobosBloc other, Dictionary<int, Faction?> holders, PhobosWorldWar war)
    {
        int taken = other.startingTowns.Count(id => holders.TryGetValue(id, out Faction? holder) && holder != null && bloc.Has(holder));
        int held = 0, hard = 0;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { IsPlayer: false } || !holders.TryGetValue(town.ID, out Faction? holder) || holder == null || !bloc.Has(holder)) continue;
            held++;
            if (ClientStates.VerdictOf(town) < 0) hard++;
        }
        bloc.hardRun = WorldWarRule.HardRunAfter(bloc.hardRun, WorldWarRule.Share(hard, held), F);
        return new BlocWeariness(LostShare(bloc, other, holders), bloc.hardRun, WorldWarRule.Share(taken, other.startingTowns.Count));
    }

    // ---- A battle the colony wins (WW5) ----

    /// <summary>The colony's bloc in the World War being fought, or null where it stands in neither.</summary>
    public static PhobosBloc? ColonySide => Fought is { } war && Faction.OfPlayerSilentFail is { } player ? war.BlocOf(player) : null;

    /// <summary>
    /// Whether the colony may hold a town it beat (WW5): a World War of ours is fought and the town's holder stands in the other bloc, or (Radio 0.468.0,
    /// WA4's last line) the colony fights a war of its own with the town's holder.
    /// </summary>
    public static bool MayHold(Settlement town) => ForWorldWar(town) || ColonyWars.WarFor(town) != null;

    /// <summary>Whether a town the colony beat would be held for its side of the World War of ours.</summary>
    static bool ForWorldWar(Settlement town) => Fought is { } war && Faction.OfPlayerSilentFail is { } player && TownHolders.Of(town) is { } holder && war.Opposed(player, holder);

    /// <summary>Who a town the colony beat is held for, as players read it: its side of the World War, or the colony itself in a war of its own.</summary>
    public static string HoldSide(Settlement town) => ForWorldWar(town) ? ColonySide?.name ?? "" : Faction.OfPlayer.Name;

    /// <summary>
    /// The colony holds a town it beat on its map (WW5): at once, as a front would; it is neither razed nor the colony's home, and at peace the colony
    /// says what becomes of it (WW7).
    /// </summary>
    public static bool Hold(Settlement town)
    {
        // WA4's last line (Radio 0.468.0): a foe's town in one of the colony's own wars is held in that war, and counts on its score.
        if (!ForWorldWar(town)) return ColonyWars.Hold(town);
        if (Store is not { } store) return false;
        store.Occupy(town, Faction.OfPlayer);
        Messages.Message("PhobosRadioWar_Held".Translate(town.LabelCap.Named("TOWN"), (ColonySide?.name ?? "").Named("SIDE")), town, MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.war-town-held")) Seen.Note("radio.war-town-held", null, town.LabelCap);
        return true;
    }

    // ---- Peace (WW7) ----

    /// <summary>
    /// The peace (WW7): the winners keep the towns they hold and the losers give theirs back (in a ceasefire each keeps what it holds); truces between
    /// the blocs' members; goodwill from before the war given back. A town the colony holds and would keep waits on the colony's word, in one window.
    /// </summary>
    static void Peace(GameComponent_PhobosWars store, PhobosWorldWar war, WorldWarEnd end, int now)
    {
        var towns = Find.WorldObjects.Settlements.ToDictionary(static town => town.ID);
        int kept = 0, returned = 0, waiting = 0;
        var defeated = new List<Faction>();
        foreach (KeyValuePair<int, Faction> held in war.occupiers.ToList())
        {
            if (!towns.TryGetValue(held.Key, out Settlement? town))
            {
                war.occupiers.Remove(held.Key);
                continue;
            }
            if (!WorldWarRule.KeptByOccupier(war.SideOf(held.Value), end))
            {
                war.occupiers.Remove(held.Key);
                returned++;
            }
            else if (held.Value.IsPlayer) waiting++;
            else
            {
                if (Hand(town, held.Value) is { } beaten) defeated.Add(beaten);
                war.occupiers.Remove(held.Key);
                kept++;
            }
        }
        // The World War's own pairs first, then each truce gives back what a war fought before it kept, the older figure, so it is the one that stays.
        int restored = WarRelations.Restore(war);
        // Radio 0.475.3 (the owner's card bh-colony-war-truce, "A close peace"): a war of the colony's with a foe in the other bloc ends through
        // the colony's own peace on close terms (towns back, goodwill back, a letter), not quietly with the truce below.
        ColonyWars.EndInWorldPeace(war);
        int truceTicks = F.truceDays * GenDate.TicksPerDay;
        foreach (Faction a in war.first.members.Where(static f => !f.defeated))
        foreach (Faction b in war.second.members.Where(static f => !f.defeated))
            store.Truce(a, b, now, truceTicks);
        war.end = end;
        war.peaceMade = now;
        Tell(war, end, kept, returned, waiting, defeated);
        if (waiting == 0) store.EndWorldWar();
        if (Seen.Wants("radio.war-peace", null, end.ToString()))
            Seen.Note("radio.war-peace", null, end + ": " + kept + " kept, " + returned + " given back, " + waiting + " for the colony", end.ToString(),
                new[] { new KeyValuePair<string, double>("kept", kept), new KeyValuePair<string, double>("returned", returned),
                    new KeyValuePair<string, double>("waiting", waiting), new KeyValuePair<string, double>("restored", restored) });
    }

    /// <summary>A town goes to a new owner for good. Its old owner, if it was its last town, is beaten, and given back.</summary>
    internal static Faction? Hand(Settlement town, Faction to)
    {
        if (town.Faction is not { } old || old == to) return null;
        town.SetFaction(to);
        if (town.Map is { } map)
            foreach (Thing thing in map.listerThings.AllThings.Where(t => t.Faction == old && t is not Pawn).ToList()) thing.SetFaction(to);
        ClientStates.Recolour(town);
        if (old.IsPlayer || old.defeated || Find.WorldObjects.Settlements.Any(s => s.Faction == old)) return null;
        old.defeated = true;
        return old;
    }

    static void Tell(PhobosWorldWar war, WorldWarEnd end, int kept, int returned, int waiting, List<Faction> defeated)
    {
        string label, text;
        PhobosBloc? winner = end switch { WorldWarEnd.FirstWins => war.first, WorldWarEnd.SecondWins => war.second, _ => null };
        PhobosBloc? loser = end switch { WorldWarEnd.FirstWins => war.second, WorldWarEnd.SecondWins => war.first, _ => null };
        int years = F.truceDays / GenDate.DaysPerYear;
        if (winner != null && loser != null)
        {
            label = "PhobosRadioWar_PeaceLabel".Translate(winner.name.Named("WINNER"));
            text = "PhobosRadioWar_PeaceText".Translate(loser.name.Named("LOSER"), winner.name.Named("WINNER"), kept.Named("KEPT"), returned.Named("RETURNED"),
                years.Named("YEARS"));
        }
        else
        {
            label = "PhobosRadioWar_CeasefireLabel".Translate();
            text = "PhobosRadioWar_CeasefireText".Translate(war.first.name.Named("FIRST"), war.second.name.Named("SECOND"), kept.Named("KEPT"), years.Named("YEARS"));
        }
        var all = new StringBuilder(text);
        foreach (Faction beaten in defeated) all.AppendLine().AppendLine().Append("LetterFactionBaseDefeated_FactionDestroyed".Translate(beaten.Name));
        if (waiting > 0)
        {
            all.AppendLine().AppendLine().Append("PhobosRadioWar_TownsWaiting".Translate(waiting.Named("COUNT")));
            var letter = (ChoiceLetter_PhobosWarTowns)LetterMaker.MakeLetter(WorldWarDefOf.PhobosRadio_WorldWarTowns);
            letter.Set(label, all.ToString());
            Find.LetterStack.ReceiveLetter(letter);
        }
        else Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WorldWarNews, label, words: all.ToString());
        RadioLog.Add(RadioLogKind.World, label);
        if (winner != null && loser != null) Gazette.War(WarStage.Peace, winner.name, loser.name);
        else Gazette.War(WarStage.Ceasefire, war.first.name, war.second.name);
    }

    // ---- The colony's towns at peace (WW7) ----

    /// <summary>The towns the colony holds that wait on its word, since the war's peace.</summary>
    public static List<Settlement> Waiting()
    {
        var ids = new HashSet<int>();
        if (Current is { Fought: false } world) ids.UnionWith(world.occupiers.Where(static held => held.Value.IsPlayer).Select(static held => held.Key));
        // WA9 (Radio 0.468.0): a war of the colony's own that it won keeps the towns it holds on the ended war until the colony's word.
        if (Store is { } store)
            foreach (PhobosWar war in store.Wars)
                if (!war.Fought) ids.UnionWith(war.occupiers.Where(static held => held.Value.IsPlayer).Select(static held => held.Key));
        return ids.Count == 0 ? new List<Settlement>() : Find.WorldObjects.Settlements.Where(town => ids.Contains(town.ID)).OrderBy(static t => t.Label).ToList();
    }

    // The towns' ids for AnyWaiting, kept between asks so the letter stack's every-frame ask makes nothing new. Never saved.
    static readonly HashSet<int> waitingIds = new();

    /// <summary>
    /// Whether any town waits on the colony's word: the same towns as <see cref="Waiting"/>, stopping at the first (fault-read of 16 Dec 2026, E4).
    /// The peace letter asks it every frame while it stands, so it makes no list and sorts nothing.
    /// </summary>
    public static bool AnyWaiting()
    {
        waitingIds.Clear();
        if (Current is { Fought: false } world)
            foreach (KeyValuePair<int, Faction> held in world.occupiers)
                if (held.Value.IsPlayer) waitingIds.Add(held.Key);
        if (Store is { } store)
            foreach (PhobosWar war in store.Wars)
                if (!war.Fought)
                    foreach (KeyValuePair<int, Faction> held in war.occupiers)
                        if (held.Value.IsPlayer) waitingIds.Add(held.Key);
        if (waitingIds.Count == 0) return false;
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (waitingIds.Contains(town.ID)) return true;
        return false;
    }

    /// <summary>The ally of the colony's bloc nearest a town, by its nearest town: never the colony or one of its clients.</summary>
    public static Faction? NearestAlly(Settlement town)
    {
        if (Current is not { } war || Faction.OfPlayerSilentFail is not { } player || war.BlocOf(player) is not { } bloc) return null;
        Faction? best = null;
        float nearest = float.MaxValue;
        foreach (Settlement other in Find.WorldObjects.Settlements)
        {
            if (other.Faction is not { IsPlayer: false, defeated: false } owner || !bloc.Has(owner) || ClientStates.Of(owner) != null) continue;
            float apart = WorldPlaces.TilesApart(other.Tile, town.Tile);
            if (apart < nearest) (best, nearest) = (owner, apart);
        }
        return best;
    }

    /// <summary>Why a choice cannot be made for a town now, or null.</summary>
    public static string? SettleRefusal(Settlement town, WarTownChoice choice) =>
        !Waiting().Contains(town) ? "PhobosRadioWar_TownNotWaiting".Translate(town.LabelCap.Named("TOWN")).Resolve()
        : town.HasMap ? "PhobosRadioClients_TownHasMap".Translate(town.LabelCap.Named("TOWN")).Resolve()
        : choice == WarTownChoice.Client && ClientStates.NearestClient(town) == null ? "PhobosRadioWar_NoClient".Translate().Resolve()
        : choice == WarTownChoice.Ally && NearestAlly(town) == null ? "PhobosRadioWar_NoAlly".Translate().Resolve()
        : null;

    /// <summary>The colony's word for a town it holds at peace. Once every town has had its word, the war is over and gone from the list.</summary>
    public static bool Settle(Settlement town, WarTownChoice choice)
    {
        if (SettleRefusal(town, choice) != null || Store is not { } store) return false;
        Faction? to = choice switch
        {
            WarTownChoice.Client => ClientStates.NearestClient(town)?.faction,
            WarTownChoice.Ally => NearestAlly(town),
            _ => null,
        };
        string old = town.Faction?.Name ?? "";
        if (to != null) Hand(town, to);
        store.WorldWar?.occupiers.Remove(town.ID);
        foreach (PhobosWar ended in store.Wars)
            if (!ended.Fought) ended.occupiers.Remove(town.ID);
        Messages.Message(to == null ? "PhobosRadioWar_TownBack".Translate(town.LabelCap.Named("TOWN"), old.Named("OWNER"))
            : "PhobosRadioWar_TownHanded".Translate(town.LabelCap.Named("TOWN"), to.Name.Named("TO")), town, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.war-town-settled", null, choice.ToString())) Seen.Note("radio.war-town-settled", null, town.LabelCap, choice.ToString());
        if (store.WorldWar is { Fought: false } world && !world.occupiers.Values.Any(static holder => holder.IsPlayer)) store.EndWorldWar();
        return true;
    }

    /// <summary>The colony's word for every waiting town at once; those that cannot take it (a map open, no client) are left waiting. How many were settled.</summary>
    public static int SettleAll(WarTownChoice choice) => Waiting().Count(town => SettleRefusal(town, choice) == null && Settle(town, choice));

    // ---- The move off RimPacts (MV5) ----

    /// <summary>
    /// "End it" in the move off RimPacts (MV5; slice 3's card 5, "A ceasefire; the player chooses theirs"): a client state's own towns held by the
    /// enemy go back to it first, as a ceasefire its side asks for; then the peace of a ceasefire on present lines, as any World War of ours ends:
    /// other occupied towns go to their occupiers, the colony's wait on its word in WW7's window, truces between the blocs, and goodwill from before
    /// the war given back. How many of the clients' towns went back.
    /// </summary>
    internal static int EndCarried(GameComponent_PhobosWars store, PhobosWorldWar war)
    {
        int back = 0;
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (store.OccupierOf(town) is { IsPlayer: false } && town.Faction is { } owner && ClientStates.Of(owner) != null)
            {
                store.Occupy(town, null, fell: false);
                back++;
            }
        Peace(store, war, WorldWarEnd.Ceasefire, Find.TickManager.TicksGame);
        return back;
    }

    // ---- For testing ----

    /// <summary>
    /// Ends the World War of ours with no terms, giving back each pair's goodwill from before it (WW8): the dev action's, to try relations alone.
    /// How many pairs were given back, or -1 with no war of ours.
    /// </summary>
    public static int EndWithoutTerms()
    {
        if (Store is not { WorldWar: { } war } store) return -1;
        int restored = WarRelations.Restore(war);
        store.EndWorldWar();
        return restored;
    }

    /// <summary>Ends the World War of ours at once with the end given, terms and all (the dev action's). False with no war of ours being fought.</summary>
    public static bool EndNow(WorldWarEnd end)
    {
        if (Store is not { WorldWar: { Fought: true } war } store) return false;
        Peace(store, war, end == WorldWarEnd.None ? WorldWarEnd.Ceasefire : end, Find.TickManager.TicksGame);
        return true;
    }

    /// <summary>A quadrum of the war now (the dev action's), as it would come at the quadrum's turn.</summary>
    public static bool TurnNow()
    {
        if (Fought == null) return false;
        Turn();
        return true;
    }
}

/// <summary>
/// Turns the war engine (Radio 0.425.0, 0.428.0; WW4 to WW6): a quadrum's war, tension (WA1, Radio 0.456.0) and growth, and a prelude's end, checked
/// hourly. Saved: the quadrum last turned, the prelude of a World War to come with the colony's answer, and the pairs whose tension was past half at
/// the last measure, so a quarrel is told once.
/// </summary>
public sealed class GameComponent_PhobosWarEngine : GameComponent
{
    int quadrum = -1;
    internal WarPrelude? prelude;
    /// <summary>The pairs past half at the last measure (WA1), by <see cref="WorldWarRule.PairKey"/>.</summary>
    internal List<long> pastHalf = new();
    /// <summary>Whether tension has been measured in this game yet: the first measure tells nothing (WA10).</summary>
    internal bool tensionRead;
    /// <summary>Each town on a front of a war of ours that held pressed or cut off: its quadrums in a row so far (WA4), by world-object ID.</summary>
    internal Dictionary<int, int> sieges = new();
    /// <summary>The factions that warned the colony at the last quadrum's turn that they would declare war on it (WA7), by load ID, with when.</summary>
    internal Dictionary<int, int> warned = new();
    /// <summary>Words to factions about a war with the colony on their way by courier (WA7, WA9).</summary>
    internal List<ColonyWarWord> colonyWords = new();

    public GameComponent_PhobosWarEngine(Game game)
    {
        // A game made or loaded holds none of the last game's raids, so no raid aim may still wait for their lords (fault-read of 16 Dec 2026, E11).
        RaidAims.Forget();
    }

    /// <summary>Found once and remembered (fault-read of 16 Dec 2026, E1): asked from a settlement's defeat check and the letter stack.</summary>
    public static GameComponent_PhobosWarEngine? Current => Phobos.Framework.Persistence.RememberedPart.Of<GameComponent_PhobosWarEngine>(Verse.Current.Game);

    /// <summary>A save moved off RimPacts, loaded with RimPacts switched off (MV7): noted once, with what our war list holds, as the move's evidence.</summary>
    public override void FinalizeInit()
    {
        if (!WorldWarKeeper.StandsDown && GameComponent_PhobosWars.Current is { } store)
        {
            // WA6: towns an ordinary war took while a World War was fought, kept on the World War by Radio 0.459.0 to 0.462.x, go to their own war.
            int sorted = store.SortOccupations();
            if (sorted > 0 && Seen.Wants("radio.war-occupations-sorted"))
                Seen.Note("radio.war-occupations-sorted", null, sorted + " towns moved to the war they were taken in", null,
                    new[] { new KeyValuePair<string, double>("moved", sorted) });
            // WA2: a save from before Radio 0.456.0 carries its grudges from the towns its World War holds, before tension is first read.
            store.SeedLosses(Find.TickManager.TicksGame);
        }
        if (!Seen.Wants("radio.rimpacts-gone") || ClientStates.RimPactsActive || GameComponent_PhobosWars.Current is not { CarriedFromRimPacts: true } wars) return;
        Seen.Note("radio.rimpacts-gone", null, wars.Wars.Count + " wars and truces, " + (wars.WorldWar != null ? "a World War" : "no World War"), null, new[]
        {
            new KeyValuePair<string, double>("clients", ClientStates.All.Count), new KeyValuePair<string, double>("treaties", wars.Treaties.Count),
        });
    }

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour != 47 || WorldWarKeeper.StandsDown) return;
        if (prelude != null && Find.TickManager.TicksGame >= prelude.ends) WorldWarKeeper.PreludeEnds(this);
        ColonyWars.Hourly(this);
        int now = GameComponent_PhobosEconomy.QuadrumNow;
        if (quadrum < 0) quadrum = now;
        else if (now != quadrum)
        {
            quadrum = now;
            // WA11 (Radio 0.480.0): who of the colony's clients fights in each of its wars this quadrum, before the shares and fronts read it.
            ClientWars.Turn();
            // WA4: every war's share of each faction's strength, measured once on the towns as they stand, for the World War and the wars on the list.
            WarShares? shares = GameComponent_PhobosWars.Current is { } store ? WarFronts.Shares(store) : null;
            WorldWarKeeper.Turn(shares);
            if (shares != null) WarFronts.Turn(this, shares);
            // WA6: after the fronts, so a fall this quadrum counts; before tension, so a peace's truce is seen by this quadrum's beginnings.
            WarPeace.Turn();
            // WA9 (Radio 0.468.0): the colony's own wars: a foe beaten, or one far behind offering peace.
            ColonyWars.Turn();
            WarTensions.Turn(this);
            WorldWarKeeper.Grow(this);
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref quadrum, "PhobosWarEngine_Quadrum", -1);
        Scribe_Deep.Look(ref prelude, "PhobosWarEngine_Prelude");
        Scribe_Collections.Look(ref pastHalf, "PhobosWarEngine_PastHalf", LookMode.Value);
        Scribe_Values.Look(ref tensionRead, "PhobosWarEngine_TensionRead");
        Scribe_Collections.Look(ref sieges, "PhobosWarEngine_Sieges", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref warned, "PhobosWarEngine_Warned", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref colonyWords, "PhobosWarEngine_ColonyWords", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        warned ??= new Dictionary<int, int>();
        colonyWords ??= new List<ColonyWarWord>();
        colonyWords.RemoveAll(static word => word?.foe == null);
        if (prelude is { a: null } or { b: null }) prelude = null;
        pastHalf ??= new List<long>();
        sieges ??= new Dictionary<int, int>();
    }
}

/// <summary>
/// The peace's question for the towns the colony holds (WW7): stands while any waits, and opens the window that lists them all. It cannot be
/// dismissed with a right click, since the towns would only wait. Presentation only: the work is <see cref="WorldWarKeeper.Settle"/>.
/// </summary>
public class ChoiceLetter_PhobosWarTowns : ChoiceLetter_PhobosOffer
{
    public void Set(string label, string text)
    {
        Label = label;
        Text = text;
    }

    public override bool CanDismissWithRightClick => false;

    protected override bool StillOpen => WorldWarKeeper.AnyWaiting();

    protected override IEnumerable<DiaOption> Answers
    {
        get { yield return Answer("PhobosRadioWar_Decide".Translate(), () => KitWindowOpen(), keepsLetter: true); }
    }

    static void KitWindowOpen() => KitWindow.Open(new Phobos.Radio.UI.Dialog_PhobosWarTowns());
}

[DefOf]
public static class WorldWarDefOf
{
    public static LetterDef PhobosRadio_WorldWarTowns = null!;
    public static LetterDef PhobosRadio_WorldWarPrelude = null!;
    public static Phobos.Framework.Notices.PhobosNoticeKindDef PhobosRadio_WorldWarNews = null!;
    /// <summary>A war of ours begun between two of the world's factions (WA3, Radio 0.458.0).</summary>
    public static Phobos.Framework.Notices.PhobosNoticeKindDef PhobosRadio_WarNews = null!;

    static WorldWarDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(WorldWarDefOf));
}
