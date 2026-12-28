using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Where a pair stands as to war (WA3), as its window shows it.</summary>
public enum WarStanding
{
    /// <summary>Its tension is under the line the player chose.</summary>
    Below,
    /// <summary>Past the line, and the stronger side has hope: a war begins at the quadrum's turn.</summary>
    WouldBegin,
    /// <summary>Past the line, and neither side is a quarter stronger along their front.</summary>
    NoHope,
    /// <summary>Past the line, and the stronger side is losing a war it already fights.</summary>
    Losing,
    AtWar,
    Truce,
    /// <summary>Allies in a World War of ours, who fight no war between them while it lasts.</summary>
    Allied,
    /// <summary>A pair with the colony that would not declare on it: the colony's to declare, with a cause (WA7, Radio 0.468.0).</summary>
    Colony,
    /// <summary>A pair with the colony past the line, the other a quarter stronger: it warns, then declares at the next quadrum (WA7, card 3).</summary>
    Threat,
    /// <summary>A pair whose would-be starter is a client of the colony, which declares war only on the colony's order (WA11, Radio 0.480.0).</summary>
    Client,
    /// <summary>Their goodwill is held where it is (by a quest), so a war could not turn them hostile.</summary>
    Held,
    /// <summary>The setting "Wars may begin among the world's factions" is off.</summary>
    Off,
    /// <summary>A pair with the colony bound by a treaty that closes it to war (DS8, Radio 0.480.0): neither declares while it holds.</summary>
    Treaty,
    /// <summary>Past the line, and strong enough for hope but for the colony's deterrent, which the colony can tell they know of (WM9 and WM12, Radio 0.584.0).</summary>
    Deterred,
}

/// <summary>
/// One pair of neighbours' tension (WA1), as last measured: the two factions, the parts, how many of each one's towns face the other, how hungry
/// each side's facing towns are, the towns each lost to the other (faded, WA2), and each side's strength along their shared front (WW5's sum),
/// which hope is weighed on (WA3), with what else hope needs (no truce, no war being lost). Derived, never saved.
/// </summary>
public sealed class WarTension
{
    public Faction a = null!, b = null!;
    public TensionParts parts;
    public int facingA, facingB;
    /// <summary>The edges of border their land shares, touching and across wild land (TE17, Radio 0.496.0), or -1 where the land is not worked out.</summary>
    public int edges = -1;
    public double hardA, hardB;
    /// <summary>Towns each lost to the other, faded by age: <see cref="lostByA"/> are towns <see cref="a"/> lost.</summary>
    public double lostByA, lostByB;
    public double strengthA, strengthB;
    public bool differentFaiths, conquest;
    public int goodwill;
    /// <summary>Whether they are at war now, a truce holds, they stand together in a World War of ours, or their goodwill is held by a quest.</summary>
    public bool atWar, truce, allied, held;
    /// <summary>Whether each is losing a war it fights (WA3): a quarter of what its side began with lost.</summary>
    public bool losingA, losingB;

    public double Tension => parts.Total;

    /// <summary>Whether the colony is one of the two (card 3: other factions may come to war with it, behind a setting).</summary>
    public bool Colony => a.IsPlayer || b.IsPlayer;

    /// <summary>The colony's neighbour in a pair with the colony, else <see cref="a"/>.</summary>
    public Faction Other => a.IsPlayer ? b : a;

    /// <summary>The side stronger along their shared front.</summary>
    public Faction Stronger => strengthA >= strengthB ? a : b;

    public long Key => WorldWarRule.PairKey(a.loadID, b.loadID);

    /// <summary>
    /// Which side would begin their war (WA3): 1 for <see cref="a"/>, 2 for <see cref="b"/>, 0 for neither. Whether one is deterred (WM9) is asked now, not as the
    /// pair was measured: a boat found, or come home, deters nobody from that hour.
    /// </summary>
    public int Starter(WarFigures f) =>
        WouldStart(f) is var starter && starter != 0 && Deterrents.Holds(starter == 1 ? a : b, starter == 1 ? b : a)
            ? WarTensionRule.Starter(strengthA, strengthB, truce, losingA, losingB, f, deterredA: starter == 1, deterredB: starter == 2) : starter;

    /// <summary>The same with nobody deterred: who would have hope by strength alone.</summary>
    public int WouldStart(WarFigures f) => WarTensionRule.Starter(strengthA, strengthB, truce, losingA, losingB, f);

    /// <summary>The side a deterrent alone holds back from this war, or null.</summary>
    public Faction? HeldBack(WarFigures f) => WouldStart(f) is var starter && starter != 0 && Starter(f) == 0 ? starter == 1 ? a : b : null;
}

/// <summary>
/// Tension between neighbours (Radio 0.456.0; docs/development/client-states-wars-diplomacy.md, slice 6, WA1, WA2, WA10's first line): worked out
/// once a quadrum by the war engine for each pair of factions whose towns are within a front's reach of each other, from five facts the game holds,
/// never rolled. Past half, a pair's goodwill falls a little each quadrum and the radio and the gazette tell of the quarrel. Past the line the player
/// chose ("How warlike the world is", WA13), the stronger side, if it has hope, goes to war (Radio 0.458.0, WA3). Permanent enemies (pirates and the like) are left out (card 2), and a client is never a pair with its patron, nor with another
/// client of the colony.
/// <para>Cost [A]: once a quadrum, and when its window opens in a new quadrum, one pass over every pair of the world's towns held by a faction that
/// may be a pair (about 480 in the owner's world, so about 115,000 of the game's quick distances), then a handful of sums for each pair found (45 in
/// the owner's world). Nothing per tick.</para>
/// </summary>
public static class WarTensions
{
    internal static WarFigures F => RadioRulesDef.Current.wars;

    /// <summary>Whether pairs, fronts and borders are read from the land (TE17, Radio 0.496.0): the territory is worked out; else by distance.</summary>
    public static bool ByLand => Territory.FacingReady;

    static List<WarTension>? measured;
    static int measuredQuadrum = -1;
    static Game? measuredIn;

    /// <summary>The pairs as last measured this quadrum, the tensest first, measured now if not yet; empty where ours stands down.</summary>
    public static IReadOnlyList<WarTension> Now
    {
        get
        {
            if (WorldWarKeeper.StandsDown) return System.Array.Empty<WarTension>();
            int quadrum = GameComponent_PhobosEconomy.QuadrumNow;
            if (measured == null || measuredIn != Verse.Current.Game || measuredQuadrum != quadrum) Keep(Measure(Find.TickManager.TicksGame), quadrum);
            return measured!;
        }
    }

    static void Keep(List<WarTension> pairs, int quadrum) => (measured, measuredQuadrum, measuredIn) = (pairs, quadrum, Verse.Current.Game);

    /// <summary>The pair of two factions as last measured, or null where their towns do not meet.</summary>
    public static WarTension? Between(Faction x, Faction y) => Now.FirstOrDefault(pair => pair.a == x && pair.b == y || pair.a == y && pair.b == x);

    /// <summary>
    /// Whether a faction may be one of a pair at all: it has towns of its own to quarrel over, is not beaten or hidden, and has goodwill the game holds.
    /// </summary>
    static bool MayBePair(Faction faction) => !faction.defeated && !faction.Hidden && faction.HasGoodwill && (faction.IsPlayer || faction.def.humanlikeFaction);

    /// <summary>
    /// Whether two factions may be a pair (WA1): neither a permanent enemy of the other (card 2: they stay the game's hostility, which the game's own test
    /// says, leaving aside goodwill a quest holds for now), and never a client with its patron or with another client of the colony.
    /// </summary>
    static bool Pairable(Faction x, Faction y)
    {
        if (!x.CanChangeGoodwillFor(y, -1) && !QuestUtility.IsGoodwillLockedByQuest(x, y)) return false;
        bool clientX = ClientStates.Of(x) != null, clientY = ClientStates.Of(y) != null;
        return !(clientX && (clientY || y.IsPlayer) || clientY && x.IsPlayer);
    }

    sealed class Facing
    {
        public readonly Dictionary<int, float> nearA = new(), nearB = new();
    }

    /// <summary>Every pair of neighbours' tension now, the tensest first.</summary>
    internal static List<WarTension> Measure(int now)
    {
        var pairs = new List<WarTension>();
        if (WorldWarKeeper.StandsDown || GameComponent_PhobosWars.Current is not { } store) return pairs;
        WorldWarFigures reach = WorldWarKeeper.F;
        var towns = new List<(Settlement Town, Faction Holder)>();
        var may = new Dictionary<Faction, bool>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (TownHolders.Of(town) is not { } holder) continue;
            if (!may.TryGetValue(holder, out bool ok)) may[holder] = ok = MayBePair(holder);
            if (ok) towns.Add((town, holder));
        }
        // Which of each holder's towns face the other's, and the nearest of the other's to each.
        var met = new Dictionary<long, (Faction A, Faction B, Facing Facing)>();
        var pairable = new Dictionary<long, bool>();
        // TE17 (Radio 0.496.0): where the land is worked out, two towns face when their land does; else within a front's reach.
        bool byLand = ByLand;
        for (int i = 0; i < towns.Count; i++)
        for (int j = i + 1; j < towns.Count; j++)
        {
            Faction x = towns[i].Holder, y = towns[j].Holder;
            if (x == y) continue;
            float apart = WorldPlaces.TilesApart(towns[i].Town.Tile, towns[j].Town.Tile);
            if (byLand ? !Territory.Faces(towns[i].Town, towns[j].Town) : apart >= reach.frontTiles) continue;
            long key = WorldWarRule.PairKey(x.loadID, y.loadID);
            if (!pairable.TryGetValue(key, out bool ok)) pairable[key] = ok = Pairable(x, y);
            if (!ok) continue;
            if (!met.TryGetValue(key, out var pair)) met[key] = pair = x.loadID < y.loadID ? (x, y, new Facing()) : (y, x, new Facing());
            (int ofA, int ofB) = pair.A == x ? (i, j) : (j, i);
            pair.Facing.nearA[ofA] = pair.Facing.nearA.TryGetValue(ofA, out float hadA) ? System.Math.Min(hadA, apart) : apart;
            pair.Facing.nearB[ofB] = pair.Facing.nearB.TryGetValue(ofB, out float hadB) ? System.Math.Min(hadB, apart) : apart;
        }
        PhobosWorldWar? worldWar = store.WorldWar;
        (double First, double Second)? lostShares = met.Count > 0 ? WorldWarKeeper.LostShares() : null;
        Dictionary<Faction, double>? ordinaryLost = met.Count > 0 ? WarPeace.LostShares() : null;
        foreach ((Faction a, Faction b, Facing facing) in met.Values)
        {
            var pair = new WarTension { a = a, b = b, facingA = facing.nearA.Count, facingB = facing.nearB.Count, edges = byLand ? Territory.SharedBorder(a, b) : -1 };
            pair.atWar = FactionWars.AtWar(a, b);
            pair.truce = store.InTruce(a, b, now);
            pair.allied = worldWar is { Fought: true } && worldWar.SideOf(a) != 0 && worldWar.SideOf(a) == worldWar.SideOf(b);
            pair.held = QuestUtility.IsGoodwillLockedByQuest(a, b);
            pair.losingA = Losing(worldWar, lostShares, ordinaryLost, a);
            pair.losingB = Losing(worldWar, lostShares, ordinaryLost, b);
            (pair.hardA, pair.strengthA) = Side(towns, facing.nearA, reach);
            (pair.hardB, pair.strengthB) = Side(towns, facing.nearB, reach);
            foreach (PhobosTownLoss loss in store.Losses)
            {
                if (!loss.Between(a, b)) continue;
                double left = WarTensionRule.LossLeft(now - loss.tick, GenDate.TicksPerDay, F);
                if (loss.loser == a) pair.lostByA += left;
                else pair.lostByB += left;
            }
            Ideo? faithA = a.ideos?.PrimaryIdeo, faithB = b.ideos?.PrimaryIdeo;
            pair.differentFaiths = faithA != null && faithB != null && faithA != faithB;
            pair.conquest = Conquers(faithA) || Conquers(faithB);
            pair.goodwill = GoodwillBefore(worldWar, a, b) ?? a.GoodwillWith(b);
            // DS13 (Radio 0.480.0): a pair with the colony gains the pact part where the colony has a defence treaty or an alliance with the other's enemy.
            bool pact = (a.IsPlayer || b.IsPlayer) && Treaties.PactWithEnemyOf(a.IsPlayer ? b : a);
            // WM13 (Radio 0.584.0): and the arms part where the other knows of a missile boat of the colony's.
            double worry = pair.Colony ? Deterrents.Worry(a.IsPlayer ? a : b, pair.Other) : 0.0;
            pair.parts = WarTensionRule.Parts(pair.facingA + pair.facingB, pair.hardA, pair.hardB, pair.lostByA + pair.lostByB, pair.differentFaiths, pair.conquest,
                pair.goodwill, F, pact, pair.edges, worry);
            pairs.Add(pair);
        }
        pairs.Sort(static (x, y) => y.Tension.CompareTo(x.Tension));
        return pairs;
    }

    /// <summary>
    /// Whether a faction is losing a war it fights (WA3): its bloc of a World War of ours has lost a quarter of its starting towns, or (Radio 0.463.0,
    /// WA6) the foe in one of its wars on our list holds a quarter of its own towns.
    /// </summary>
    static bool Losing(PhobosWorldWar? war, (double First, double Second)? lost, Dictionary<Faction, double>? ordinary, Faction faction)
    {
        if (ordinary != null && ordinary.TryGetValue(faction, out double share) && WarTensionRule.Losing(share, F)) return true;
        if (war is not { Fought: true } || lost is not { } shares) return false;
        int side = war.SideOf(faction);
        return side != 0 && WarTensionRule.Losing(side == 1 ? shares.First : shares.Second, F);
    }

    /// <summary>One side's facing towns: the share in hard times by the economy's verdict, and their strength along the front (WW5's sum).</summary>
    static (double Hard, double Strength) Side(List<(Settlement Town, Faction Holder)> towns, Dictionary<int, float> near, WorldWarFigures reach)
    {
        int hard = 0;
        double strength = 0;
        foreach (KeyValuePair<int, float> each in near)
        {
            (Settlement town, Faction holder) = towns[each.Key];
            int verdict = ClientStates.VerdictOf(town);
            if (verdict < 0) hard++;
            strength += WorldWarRule.TownStrength(People(town), (int)holder.def.techLevel, verdict, reach) * WorldWarRule.Reach(each.Value, reach);
        }
        return (WorldWarRule.Share(hard, near.Count), strength);
    }

    /// <summary>A town's people: its kind's for another's town, and for one of the colony's homes the free colonists living there.</summary>
    static int People(Settlement town) => TownKinds.Of(town)?.People ?? (town.Faction is { IsPlayer: true } && town.Map is { } map ? map.mapPawns.FreeColonistsCount : 0);

    /// <summary>A faith of conquest (WA1): Supremacist or Raider, read from the faith's own memes, never its name.</summary>
    static bool Conquers(Ideo? faith) => faith != null && (faith.HasMeme(Supremacist) || faith.HasMeme(Raider));

    static MemeDef? Supremacist => supremacist ??= DefDatabase<MemeDef>.GetNamedSilentFail("Supremacist");
    static MemeDef? Raider => raider ??= DefDatabase<MemeDef>.GetNamedSilentFail("Raider");
    static MemeDef? supremacist, raider;

    /// <summary>A pair's goodwill from before a World War of ours set it (WW8), or null: the war's own hostility is not their quarrel.</summary>
    static int? GoodwillBefore(PhobosWorldWar? war, Faction a, Faction b)
    {
        if (war == null) return null;
        foreach (PhobosGoodwillBefore kept in war.before)
            if (kept.a == a && kept.b == b || kept.a == b && kept.b == a) return kept.goodwill;
        return null;
    }

    /// <summary>How warlike the world is (WA13), the player's choice.</summary>
    public static Warlike Warlike => RadioMod.Settings.warlike;

    /// <summary>The line a pair's tension must reach for a war to begin, by the player's choice.</summary>
    public static double Line => WarTensionRule.Line(Warlike, F);

    /// <summary>Where a pair stands as to war (WA3), by the setting as it is now.</summary>
    public static WarStanding StandingOf(WarTension pair)
    {
        if (pair.atWar) return WarStanding.AtWar;
        if (pair.truce) return WarStanding.Truce;
        if (pair.allied) return WarStanding.Allied;
        if (pair.Colony)
        {
            // DS8 (Radio 0.480.0): a treaty in force that binds no war closes the pair to declarations both ways.
            if (Treaties.NoWar(pair.a, pair.b)) return WarStanding.Treaty;
            // WA7 (Radio 0.468.0): the colony's neighbour past the line, with hope against it, warns and then declares, behind the setting (card 3).
            if (!WarTensionRule.PastLine(pair.Tension, Warlike, F) || !RadioMod.Settings.factionsMayDeclareOnColony || pair.held) return WarStanding.Colony;
            if (pair.Starter(F) == (pair.a.IsPlayer ? 2 : 1)) return WarStanding.Threat;
            return ToldHeldBack(pair) ? WarStanding.Deterred : WarStanding.Colony;
        }
        if (!WarTensionRule.PastLine(pair.Tension, Warlike, F)) return WarStanding.Below;
        if (!RadioMod.Settings.warsMayBegin) return WarStanding.Off;
        if (pair.held) return WarStanding.Held;
        // WA11 (Radio 0.480.0, DS4): a war may now begin against a client, as against any faction; but a client never begins one by itself, only on the
        // colony's order (DS5), so a pair whose starter would be the client waits as "a client".
        int starter = pair.Starter(F);
        if (starter != 0 && ClientWars.WaitsOnOrder(starter == 1 ? pair.a : pair.b)) return WarStanding.Client;
        if (starter != 0) return WarStanding.WouldBegin;
        if (ToldHeldBack(pair)) return WarStanding.Deterred;
        bool strongerLosing = pair.strengthA >= pair.strengthB ? pair.losingA : pair.losingB;
        return strongerLosing ? WarStanding.Losing : WarStanding.NoHope;
    }

    /// <summary>Whether the colony can tell that its deterrent, and nothing else, holds a side back from this war (WM12): never shown otherwise.</summary>
    static bool ToldHeldBack(WarTension pair) => pair.HeldBack(F) is { } held && Deterrents.Of(held, held == pair.a ? pair.b : pair.a).Told;

    // ---- The quadrum's turn (WA1, WA2, WA3, WA10) ----

    /// <summary>
    /// Once a quadrum: old losses seeded once and the forgotten dropped (WA2); every pair measured; a pair past half loses a little goodwill (never
    /// one at war, one whose goodwill a World War of ours set, or one with the colony: the colony's goodwill stays the game's), and a pair newly past
    /// half is told on the radio and in the gazette. The first measure in a save takes the pairs past half as they are, quietly, rather than telling
    /// every old quarrel at once. Then each pair past the line the player chose whose stronger side has hope goes to war (WA3), the tensest first.
    /// </summary>
    internal static void Turn(GameComponent_PhobosWarEngine engine)
    {
        if (WorldWarKeeper.StandsDown || GameComponent_PhobosWars.Current is not { } store) return;
        int now = Find.TickManager.TicksGame;
        store.SeedLosses(now);
        store.ForgetLosses(loss => WarTensionRule.LossForgotten(now - loss.tick, GenDate.TicksPerDay, F));
        List<WarTension> pairs = Measure(now);
        Keep(pairs, GameComponent_PhobosEconomy.QuadrumNow);
        bool quietly = !engine.tensionRead;
        engine.tensionRead = true;
        var past = new List<long>();
        int fell = 0, told = 0;
        foreach (WarTension pair in pairs)
        {
            if (!WarTensionRule.PastHalf(pair.Tension, F)) continue;
            past.Add(pair.Key);
            if (!pair.Colony && !FactionWars.AtWar(pair.a, pair.b) && GoodwillBefore(store.WorldWar, pair.a, pair.b) == null && WarRelations.Shift(pair.a, pair.b, -F.goodwillFall))
                fell++;
            if (quietly || engine.pastHalf.Contains(pair.Key)) continue;
            Tell(pair);
            told++;
        }
        engine.pastHalf = past;
        NoteHeldBack(pairs);
        int begun = Begin(store, pairs, now);
        // WA7 (Radio 0.468.0): a neighbour of the colony's past the line with hope warns, and one that warned last quadrum declares.
        int onColony = ColonyWars.Threats(engine, pairs);
        if (Seen.Wants("radio.war-tension"))
            Seen.Note("radio.war-tension", null, pairs.Count + " pairs meet, " + past.Count + " past half", quietly ? "first" : null, new[]
            {
                new KeyValuePair<string, double>("pairs", pairs.Count), new KeyValuePair<string, double>("pastHalf", past.Count),
                new KeyValuePair<string, double>("goodwillFell", fell), new KeyValuePair<string, double>("told", told),
                new KeyValuePair<string, double>("top", pairs.Count > 0 ? pairs[0].Tension : 0), new KeyValuePair<string, double>("begun", begun),
                new KeyValuePair<string, double>("onColony", onColony),
            });
    }

    /// <summary>For testing: each war that would have begun this quadrum but for a deterrent (WM9), with how many times the other's strength the side held back has.</summary>
    static void NoteHeldBack(List<WarTension> pairs)
    {
        foreach (WarTension pair in pairs)
        {
            if (pair.atWar || !WarTensionRule.PastLine(pair.Tension, Warlike, F) || pair.HeldBack(F) is not { } held) continue;
            Faction other = held == pair.a ? pair.b : pair.a;
            string on = pair.Colony ? "colony" : "client";
            if (Seen.Wants("radio.war-deterred", null, on))
                Seen.Note("radio.war-deterred", null, held.Name + " held back from " + other.Name, on, new[]
                {
                    new KeyValuePair<string, double>("hope", StrengthOf(pair, held) / System.Math.Max(0.001, StrengthOf(pair, other))),
                    new KeyValuePair<string, double>("needs", F.deterredHopeMargin),
                });
        }
    }

    /// <summary>
    /// Wars begun from tension (WA3): each pair that stands to begin one, the tensest first. The stronger side declares, over the largest part of
    /// their tension; their goodwill falls to a war's, and the game's own thresholds make them hostile. Told on the radio, in the gazette and by a
    /// notice. How many began.
    /// </summary>
    static int Begin(GameComponent_PhobosWars store, List<WarTension> pairs, int now)
    {
        if (!RadioMod.Settings.warsMayBegin)
        {
            if (Seen.Wants("radio.wars-off")) Seen.Note("radio.wars-off", null, "Wars may begin among the world's factions is off: no war begun");
            return 0;
        }
        int begun = 0;
        foreach (WarTension pair in pairs)
        {
            if (StandingOf(pair) != WarStanding.WouldBegin) continue;
            (Faction starter, Faction other) = pair.Starter(F) == 1 ? (pair.a, pair.b) : (pair.b, pair.a);
            if (!starter.CanChangeGoodwillFor(other, F.warGoodwill - starter.GoodwillWith(other))) continue;
            TensionCause cause = pair.parts.Cause;
            PhobosWar war = store.Begin(starter, other, now, WarTensionRule.CauseWord(cause));
            war.starter = starter;
            bool hostile = WarRelations.Declare(war, F.warGoodwill);
            pair.atWar = true;
            begun++;
            TellBegun(starter, other, cause, pair);
            // WA11 (DS4): a war on a client calls on the colony.
            if (ClientStates.Of(other) is { } client) ClientWars.CalledFor(client, starter);
            if (Seen.Wants("radio.war-declared", null, WarTensionRule.CauseWord(cause)))
                Seen.Note("radio.war-declared", null, starter.Name + " on " + other.Name + ", " + cause + (hostile ? "" : " (goodwill unmoved)"), WarTensionRule.CauseWord(cause),
                    new[]
                    {
                        new KeyValuePair<string, double>("tension", pair.Tension), new KeyValuePair<string, double>("line", Line),
                        new KeyValuePair<string, double>("hope", StrengthOf(pair, starter) / System.Math.Max(0.001, StrengthOf(pair, other))),
                    });
        }
        return begun;
    }

    static double StrengthOf(WarTension pair, Faction side) => side == pair.a ? pair.strengthA : pair.strengthB;

    /// <summary>A war begun (WA10): the radio log's world news, the gazette's war page, and a notice of the kind "war news".</summary>
    static void TellBegun(Faction starter, Faction other, TensionCause cause, WarTension pair)
    {
        string over = CauseWords(cause);
        string label = "PhobosRadioWar_DeclaredLabel".Translate(starter.Name.Named("FIRST"), other.Name.Named("SECOND")).Resolve();
        string words = "PhobosRadioWar_DeclaredText".Translate(starter.Name.Named("FIRST"), other.Name.Named("SECOND"), over.Named("CAUSE"),
            pair.Tension.ToString("0.00").Named("TENSION"), (pair.facingA + pair.facingB).Named("FACING")).Resolve();
        Phobos.Framework.Notices.PhobosNotices.Send(WorldWarDefOf.PhobosRadio_WarNews, label, words: words);
        RadioLog.Add(RadioLogKind.World, "PhobosRadioWar_DeclaredLine".Translate(starter.Name.Named("FIRST"), other.Name.Named("SECOND"), over.Named("CAUSE")).Resolve());
        Gazette.War(WarStage.Declared, starter.Name, other.Name);
    }

    /// <summary>A quarrel newly past half (WA10): a line in the radio log's world news, and the gazette's.</summary>
    static void Tell(WarTension pair)
    {
        string cause = CauseWords(pair.parts.Cause);
        string line = pair.Colony
            ? "PhobosRadioWar_TensionColony".Translate(pair.Other.Name.Named("FACTION"), cause.Named("CAUSE")).Resolve()
            : "PhobosRadioWar_TensionPair".Translate(pair.a.Name.Named("FIRST"), pair.b.Name.Named("SECOND"), cause.Named("CAUSE")).Resolve();
        RadioLog.Add(RadioLogKind.World, line);
        Gazette.War(WarStage.Tension, pair.a.Name, pair.b.Name);
        if (Seen.Wants("radio.war-tension-told", null, pair.Colony ? "colony" : "pair"))
            Seen.Note("radio.war-tension-told", null, pair.a.Name + " and " + pair.b.Name + ", " + pair.parts.Cause, pair.Colony ? "colony" : "pair",
                new[] { new KeyValuePair<string, double>("tension", pair.Tension) });
    }

    /// <summary>What a quarrel is over, as players read it.</summary>
    public static string CauseWords(TensionCause cause) => (cause switch
    {
        TensionCause.Losses => "PhobosRadioWar_CauseLosses".Translate(),
        TensionCause.Hunger => "PhobosRadioWar_CauseHunger".Translate(),
        TensionCause.Faith => "PhobosRadioWar_CauseFaith".Translate(),
        TensionCause.Goodwill => "PhobosRadioWar_CauseGoodwill".Translate(),
        TensionCause.Pact => "PhobosRadioWar_CausePact".Translate(),
        TensionCause.Arms => "PhobosRadioWar_CauseArms".Translate(),
        _ => "PhobosRadioWar_CauseBorder".Translate(),
    }).Resolve();

    // ---- For testing ----

    /// <summary>The quadrum's measure now, as it would come at the quadrum's turn, wars begun included (the dev action's). False where ours stands down.</summary>
    public static bool TurnNow()
    {
        if (WorldWarKeeper.StandsDown || GameComponent_PhobosWarEngine.Current is not { } engine) return false;
        Turn(engine);
        return true;
    }
}
