using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// How a war of ours between two factions stands (WA6), as measured: each side's weariness, the towns it holds and its cause answered, and how the
/// war would end now. Derived, never saved.
/// </summary>
public sealed class WarStand
{
    public PhobosWar war = null!;
    public WarSide a, b;
    /// <summary>The share of the foe's towns facing its own that each side holds.</summary>
    public double heldShareA, heldShareB;
    /// <summary>Quadrums since a town last changed hands in it.</summary>
    public int stillQuadrums;
    public WorldWarEnd end;
    public PeaceWay way;
}

/// <summary>
/// The end of wars of ours between two factions (Radio 0.463.0; docs/development/client-states-wars-diplomacy.md, slice 6, WA6, WA10): once a quadrum,
/// after the fronts, each side's weariness is measured as a World War bloc's (the towns of its own the foe holds, its quadrums of hard times, and the
/// foe's towns it holds), with the cause of the side that began it. A side past its line asks for peace and gives back what it holds; a side whose
/// cause is answered offers peace and keeps what it holds; a side with no towns is beaten; both worn out with still fronts stop where they stand.
/// Then goodwill from before the war comes back through the game's own thresholds, and a truce of 60 days holds. Never rolled.
/// <para>The colony's own wars end at the radio desk (WA9, step 5), so a war with the colony as a side is left to that; it is not ended here.</para>
/// <para>Cost [A]: once a quadrum, one pass over the world's towns, then for each war between two other factions a pass over its two sides' towns
/// and, for the foe's facing towns, over the pairs of the foe's towns and its own. Nothing per tick.</para>
/// </summary>
public static class WarPeace
{
    static WarFigures F => WarTensions.F;
    static WorldWarFigures W => WorldWarKeeper.F;

    /// <summary>Whether a war is ended here: fought, between two factions neither of which is the colony (whose wars end at the desk, WA9).</summary>
    static bool EndedHere(PhobosWar war) => war is { Fought: true, a: { IsPlayer: false }, b: { IsPlayer: false } };

    /// <summary>The world's towns of other factions, with their owner and who holds each now; the colony's own homes are never fought over.</summary>
    static List<(Settlement Town, Faction Owner, Faction Holder)> Towns()
    {
        var towns = new List<(Settlement, Faction, Faction)>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.Faction is { IsPlayer: false } owner && TownHolders.Of(town) is { } holder) towns.Add((town, owner, holder));
        return towns;
    }

    /// <summary>One side's counts: <paramref name="side"/> against <paramref name="foe"/>.</summary>
    sealed class Count
    {
        public int owned, held, hard, ownHeldByFoe, heldOfFoe, foeFacing, foeFacingHeld, lostNamed, lostBack;
    }

    static Count CountSide(List<(Settlement Town, Faction Owner, Faction Holder)> towns, Faction side, Faction foe, GameComponent_PhobosWars store)
    {
        var count = new Count();
        var mine = new List<Settlement>();
        var foes = new List<(Settlement Town, Faction Holder)>();
        foreach ((Settlement town, Faction owner, Faction holder) in towns)
        {
            if (owner == side)
            {
                count.owned++;
                if (holder == foe) count.ownHeldByFoe++;
            }
            if (holder == side)
            {
                count.held++;
                mine.Add(town);
                if (ClientStates.VerdictOf(town) < 0) count.hard++;
                if (owner == foe) count.heldOfFoe++;
            }
            if (owner == foe) foes.Add((town, holder));
        }
        // The foe's towns facing its own: within a front's reach of a town it holds (an occupied town faces itself).
        foreach ((Settlement town, Faction holder) in foes)
        {
            bool facing = false;
            for (int i = 0; i < mine.Count && !facing; i++) facing = WorldPlaces.TilesApart(town.Tile, mine[i].Tile) < W.frontTiles;
            if (!facing) continue;
            count.foeFacing++;
            if (holder == side) count.foeFacingHeld++;
        }
        // Old losses (WA2): towns it lost to the foe that still stand, and of those, how many it holds again.
        var named = new HashSet<int>();
        foreach (PhobosTownLoss loss in store.Losses)
            if (loss.loser == side && loss.taker == foe) named.Add(loss.town);
        foreach ((Settlement town, _, Faction holder) in towns)
        {
            if (!named.Contains(town.ID)) continue;
            count.lostNamed++;
            if (holder == side) count.lostBack++;
        }
        return count;
    }

    /// <summary>One side as the rule weighs it, with the hard-times run given (its run after this quadrum, or as it stood).</summary>
    static WarSide Side(Count mine, Count foes, int hardRun, bool began, TensionCause? cause) => new(
        new BlocWeariness(WorldWarRule.Share(mine.ownHeldByFoe, mine.owned), hardRun, WorldWarRule.Share(mine.heldOfFoe, foes.owned)),
        mine.held,
        began && WarTensionRule.CauseAnswered(cause, WorldWarRule.Share(mine.foeFacingHeld, mine.foeFacing), mine.lostNamed, mine.lostBack, mine.ownHeldByFoe, F));

    /// <summary>
    /// How a war stands now (WA6). Where <paramref name="turn"/> is true this is the quadrum's measure, and each side's run of hard times moves on by
    /// it; otherwise it is read as the runs stand.
    /// </summary>
    static WarStand Stand(PhobosWar war, List<(Settlement Town, Faction Owner, Faction Holder)> towns, GameComponent_PhobosWars store, int now, bool turn)
    {
        Faction a = war.a!, b = war.b!;
        Count ca = CountSide(towns, a, b, store), cb = CountSide(towns, b, a, store);
        if (turn)
        {
            war.hardRunA = WorldWarRule.HardRunAfter(war.hardRunA, WorldWarRule.Share(ca.hard, ca.held), W);
            war.hardRunB = WorldWarRule.HardRunAfter(war.hardRunB, WorldWarRule.Share(cb.hard, cb.held), W);
        }
        TensionCause? cause = WarTensionRule.CauseOf(war.cause);
        int since = war.lastMoved >= 0 ? war.lastMoved : System.Math.Max(0, war.begun);
        var stand = new WarStand
        {
            war = war,
            a = Side(ca, cb, war.hardRunA, war.starter == a, cause),
            b = Side(cb, ca, war.hardRunB, war.starter == b, cause),
            heldShareA = WorldWarRule.Share(ca.foeFacingHeld, ca.foeFacing),
            heldShareB = WorldWarRule.Share(cb.foeFacingHeld, cb.foeFacing),
            stillQuadrums = System.Math.Max(0, now - since) / GenDate.TicksPerQuadrum,
        };
        (stand.end, stand.way) = WarTensionRule.Ending(stand.a, stand.b, stand.stillQuadrums, W);
        return stand;
    }

    // ---- The quadrum's turn ----

    /// <summary>
    /// Once a quadrum, after the fronts (WA6): every war between two other factions measured, and each that is over ended with its terms. How many ended.
    /// </summary>
    internal static int Turn()
    {
        if (WorldWarKeeper.StandsDown || GameComponent_PhobosWars.Current is not { } store) return 0;
        List<PhobosWar> wars = store.Wars.Where(EndedHere).ToList();
        List<PhobosWar> colonys = store.Wars.Where(static war => war is { Fought: true, WithColony: true, a: not null, b: not null }).ToList();
        if (wars.Count == 0 && colonys.Count == 0) return 0;
        int now = Find.TickManager.TicksGame, ended = 0;
        var towns = Towns();
        // WA9 (Radio 0.468.0): the colony's wars end at the desk, but their sides wear on by the quadrum all the same.
        foreach (PhobosWar war in colonys) Stand(war, towns, store, now, turn: true);
        foreach (PhobosWar war in wars)
        {
            WarStand stand = Stand(war, towns, store, now, turn: true);
            if (stand.way == PeaceWay.None) continue;
            Peace(store, stand, now);
            ended++;
            towns = Towns();  // a peace hands towns over: the next war is measured on the world as it is now
        }
        return ended;
    }

    /// <summary>
    /// How much of its own towns each faction has lost in the worst of its wars between two factions (WA3's "losing", WA6): its towns the foe holds,
    /// out of its towns. Reads only. Empty where ours stands down.
    /// </summary>
    public static Dictionary<Faction, double> LostShares()
    {
        var lost = new Dictionary<Faction, double>();
        if (WorldWarKeeper.StandsDown || GameComponent_PhobosWars.Current is not { } store) return lost;
        List<PhobosWar> wars = store.Wars.Where(static war => war is { Fought: true, a: not null, b: not null }).ToList();
        if (wars.Count == 0) return lost;
        var towns = Towns();
        foreach (PhobosWar war in wars)
        {
            Faction a = war.a!, b = war.b!;
            int ownedA = 0, ownedB = 0, takenA = 0, takenB = 0;
            foreach ((_, Faction owner, Faction holder) in towns)
            {
                if (owner == a) { ownedA++; if (holder == b) takenA++; }
                else if (owner == b) { ownedB++; if (holder == a) takenB++; }
            }
            Keep(lost, a, WorldWarRule.Share(takenA, ownedA));
            Keep(lost, b, WorldWarRule.Share(takenB, ownedB));
        }
        return lost;
    }

    static void Keep(Dictionary<Faction, double> lost, Faction faction, double share)
    {
        if (!lost.TryGetValue(faction, out double had) || share > had) lost[faction] = share;
    }

    // ---- Peace (WA6, by WW7's rule) ----

    /// <summary>
    /// A war's peace (WA6): the side that won (the one that did not ask, or whose cause is answered, or that beat the other) keeps the towns it holds
    /// for good, and the other gives back what it holds; in a ceasefire each keeps what it holds. A town given back is no loss. Goodwill from before the
    /// war comes back, and a truce holds for <see cref="WarFigures.truceDays"/>. Told on the radio, in the gazette and by a notice.
    /// </summary>
    static void Peace(GameComponent_PhobosWars store, WarStand stand, int now, bool byHand = false)
    {
        PhobosWar war = stand.war;
        Faction a = war.a!, b = war.b!;
        var byId = Find.WorldObjects.Settlements.ToDictionary(static town => town.ID);
        int kept = 0, returned = 0;
        var beaten = new List<Faction>();
        foreach (KeyValuePair<int, Faction> held in war.occupiers.ToList())
        {
            if (!byId.TryGetValue(held.Key, out Settlement? town)) continue;
            int side = held.Value == a ? 1 : held.Value == b ? 2 : 0;
            if (held.Value.IsPlayer || !WorldWarRule.KeptByOccupier(side, stand.end))
            {
                returned++;
                continue;
            }
            war.occupiers.Remove(held.Key);
            if (WorldWarKeeper.Hand(town, held.Value) is { } gone) beaten.Add(gone);
            kept++;
        }
        bool restored = WarRelations.Restore(war, store.WorldWar);
        // The towns still on the war go back to their owners as it ends.
        store.End(war, now, F.truceDays * GenDate.TicksPerDay);
        Tell(stand, kept, returned, restored, beaten);
        string word = WarTensionRule.PeaceWord(stand.way), made = byHand ? "by hand" : word;
        if (Seen.Wants("radio.war-peace-made", null, made))
            Seen.Note("radio.war-peace-made", null, a.Name + " and " + b.Name + ": " + stand.end, made, new[]
            {
                new KeyValuePair<string, double>("lostA", stand.a.Weariness.Lost), new KeyValuePair<string, double>("lostB", stand.b.Weariness.Lost),
                new KeyValuePair<string, double>("hardA", stand.a.Weariness.HardRun), new KeyValuePair<string, double>("hardB", stand.b.Weariness.HardRun),
                new KeyValuePair<string, double>("heldShareA", stand.heldShareA), new KeyValuePair<string, double>("heldShareB", stand.heldShareB),
                new KeyValuePair<string, double>("still", stand.stillQuadrums),
            });
        if (Seen.Wants("radio.war-terms", null, word))
            Seen.Note("radio.war-terms", null, kept + " kept, " + returned + " given back" + (restored ? ", goodwill given back" : ""), word, new[]
            {
                new KeyValuePair<string, double>("kept", kept), new KeyValuePair<string, double>("returned", returned),
                new KeyValuePair<string, double>("restored", restored ? 1 : 0), new KeyValuePair<string, double>("truceDays", F.truceDays),
            });
    }

    /// <summary>A peace (WA10): a notice of the kind "war news", a line in the radio log's world news, and the gazette's war page.</summary>
    static void Tell(WarStand stand, int kept, int returned, bool restored, List<Faction> beaten)
    {
        PhobosWar war = stand.war;
        Faction a = war.a!, b = war.b!;
        Faction? winner = stand.end switch { WorldWarEnd.FirstWins => a, WorldWarEnd.SecondWins => b, _ => null };
        Faction? loser = winner == null ? null : winner == a ? b : a;
        string label, text, line;
        if (winner == null || loser == null)
        {
            label = "PhobosRadioWar_TruceLabel".Translate(a.Name.Named("FIRST"), b.Name.Named("SECOND")).Resolve();
            text = "PhobosRadioWar_TruceText".Translate(a.Name.Named("FIRST"), b.Name.Named("SECOND"), kept.Named("KEPT")).Resolve();
            line = "PhobosRadioWar_TruceLine".Translate(a.Name.Named("FIRST"), b.Name.Named("SECOND")).Resolve();
        }
        else
        {
            NamedArgument w = winner.Name.Named("WINNER"), l = loser.Name.Named("LOSER");
            switch (stand.way)
            {
                case PeaceWay.Offered:
                    string over = WarTensionRule.CauseOf(war.cause) is { } cause ? WarTensions.CauseWords(cause) : "";
                    label = "PhobosRadioWar_OfferedLabel".Translate(w, l).Resolve();
                    text = "PhobosRadioWar_OfferedText".Translate(w, l, over.Named("CAUSE")).Resolve();
                    break;
                case PeaceWay.Beaten:
                    label = "PhobosRadioWar_BeatenLabel".Translate(w, l).Resolve();
                    text = "PhobosRadioWar_PeaceBeatenText".Translate(w, l).Resolve();
                    break;
                default:
                    label = "PhobosRadioWar_AskedLabel".Translate(w, l).Resolve();
                    text = "PhobosRadioWar_AskedText".Translate(w, l).Resolve();
                    break;
            }
            text += " " + "PhobosRadioWar_TermsText".Translate(w, l, kept.Named("KEPT"), returned.Named("RETURNED")).Resolve();
            line = "PhobosRadioWar_PeaceLine".Translate(w, l).Resolve();
        }
        var all = new StringBuilder(text);
        all.AppendLine().AppendLine();
        if (restored) all.Append("PhobosRadioWar_GoodwillBack".Translate().Resolve()).Append(' ');
        all.Append("PhobosRadioWar_TruceDays".Translate(F.truceDays.Named("DAYS")).Resolve());
        foreach (Faction gone in beaten) all.AppendLine().AppendLine().Append("LetterFactionBaseDefeated_FactionDestroyed".Translate(gone.Name));
        Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WarNews, label, words: all.ToString());
        RadioLog.Add(RadioLogKind.World, line);
        if (winner != null && loser != null) Gazette.War(WarStage.Settled, winner.Name, loser.Name);
        else Gazette.War(WarStage.Ceasefire, a.Name, b.Name);
    }

    // ---- For testing and the war list ----

    /// <summary>The wars ended here (between two other factions) as they stand now, with how each would end. Reads only.</summary>
    public static List<WarStand> Stands()
    {
        if (WorldWarKeeper.StandsDown || GameComponent_PhobosWars.Current is not { } store) return new List<WarStand>();
        int now = Find.TickManager.TicksGame;
        var towns = Towns();
        return store.Wars.Where(EndedHere).Select(war => Stand(war, towns, store, now, turn: false)).ToList();
    }

    /// <summary>One side's weariness in a war as WA6 measures it, read as the war stands (Radio 0.468.0, for the colony's own wars, WA9). Reads only.</summary>
    internal static BlocWeariness? WearinessOf(PhobosWar war, Faction side)
    {
        if (WorldWarKeeper.StandsDown || GameComponent_PhobosWars.Current is not { } store || war.a == null || war.b == null) return null;
        WarStand stand = Stand(war, Towns(), store, Find.TickManager.TicksGame, turn: false);
        return side == war.a ? stand.a.Weariness : stand.b.Weariness;
    }

    /// <summary>A quadrum's weariness and peace now (the dev action's), as at the quadrum's turn. How many wars ended, or -1 where ours stands down.</summary>
    public static int TurnNow() => WorldWarKeeper.StandsDown || GameComponent_PhobosWars.Current == null ? -1 : Turn();

    /// <summary>
    /// Ends a war now (the dev action's): <paramref name="end"/> says which side wins (the other asked for peace), or a ceasefire, with its terms as a
    /// quadrum's peace would make them. False where the war is not one ended here.
    /// </summary>
    public static bool EndNow(PhobosWar war, WorldWarEnd end)
    {
        if (WorldWarKeeper.StandsDown || GameComponent_PhobosWars.Current is not { } store || !EndedHere(war)) return false;
        int now = Find.TickManager.TicksGame;
        WarStand stand = Stand(war, Towns(), store, now, turn: false);
        stand.end = end == WorldWarEnd.None ? WorldWarEnd.Ceasefire : end;
        stand.way = stand.end == WorldWarEnd.Ceasefire ? PeaceWay.Ceasefire : PeaceWay.Asked;
        Peace(store, stand, now, byHand: true);
        return true;
    }
}
