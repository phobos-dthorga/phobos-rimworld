using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// A war of ours between two factions (Framework 0.635.0; docs/development/client-states-wars-diplomacy.md, WW1): when it began, why, and, once it
/// ends, the end of its truce. Saved.
/// </summary>
public sealed class PhobosWar : IExposable
{
    public Faction? a, b;
    public int begun = -1;
    /// <summary>Why it began, as a plain word our code chooses (such as "carried" for a war carried across from RimPacts); never shown as it is.</summary>
    public string cause = "";
    /// <summary>When it ended, or -1 while it is fought.</summary>
    public int ended = -1;
    /// <summary>When the truce that ended it runs out, or -1 for none.</summary>
    public int truceEnds = -1;

    public PhobosWar() { }

    public PhobosWar(Faction a, Faction b, int begun, string cause)
    {
        this.a = a;
        this.b = b;
        this.begun = begun;
        this.cause = cause;
    }

    public bool Fought => ended < 0;

    public bool Between(Faction x, Faction y) => a == x && b == y || a == y && b == x;

    public void ExposeData()
    {
        Scribe_References.Look(ref a, "a");
        Scribe_References.Look(ref b, "b");
        Scribe_Values.Look(ref begun, "begun", -1);
        Scribe_Values.Look(ref cause, "cause", "");
        Scribe_Values.Look(ref ended, "ended", -1);
        Scribe_Values.Look(ref truceEnds, "truceEnds", -1);
    }
}

/// <summary>
/// One side of a World War (WW3): a named alliance of many, its leader (the core it formed round), its members, and the towns its members had when
/// it began, by world-object ID, against which its losses are measured (WW6). Saved.
/// </summary>
public sealed class PhobosBloc : IExposable
{
    /// <summary>Its name as players read it, written once when it forms (or carried from RimPacts).</summary>
    public string name = "";
    public Faction? leader;
    public List<Faction> members = new();
    public List<int> startingTowns = new();
    /// <summary>Quadrums in a row with most of its towns in hard times (WW6).</summary>
    public int hardRun;

    public bool Has(Faction faction) => members.Contains(faction);

    /// <summary>A bloc of the members given, led by the first, with the towns each has now as its starting towns (by who holds them, WW2).</summary>
    public static PhobosBloc Form(string name, Faction leader, IEnumerable<Faction> members)
    {
        var bloc = new PhobosBloc { name = name, leader = leader };
        bloc.members.Add(leader);
        foreach (Faction member in members)
            if (!bloc.members.Contains(member)) bloc.members.Add(member);
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (TownHolders.Of(town) is { } holder && bloc.members.Contains(holder)) bloc.startingTowns.Add(town.ID);
        return bloc;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref name, "name", "");
        Scribe_References.Look(ref leader, "leader");
        Scribe_Collections.Look(ref members, "members", LookMode.Reference);
        Scribe_Collections.Look(ref startingTowns, "startingTowns", LookMode.Value);
        Scribe_Values.Look(ref hardRun, "hardRun");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            members ??= new List<Faction>();
            members.RemoveAll(static each => each == null);
            startingTowns ??= new List<int>();
        }
    }
}

/// <summary>The goodwill of one pair of factions before a World War set it (WW8), to be given back at peace. Saved.</summary>
public sealed class PhobosGoodwillBefore : IExposable
{
    public Faction? a, b;
    public int goodwill;
    public FactionRelationKind kind = FactionRelationKind.Neutral;

    public PhobosGoodwillBefore() { }

    public PhobosGoodwillBefore(Faction a, Faction b, int goodwill, FactionRelationKind kind)
    {
        this.a = a;
        this.b = b;
        this.goodwill = goodwill;
        this.kind = kind;
    }

    public void ExposeData()
    {
        Scribe_References.Look(ref a, "a");
        Scribe_References.Look(ref b, "b");
        Scribe_Values.Look(ref goodwill, "goodwill");
        Scribe_Values.Look(ref kind, "kind", FactionRelationKind.Neutral);
    }
}

/// <summary>
/// A treaty of the colony's kept as a record (Framework 0.658.0; docs/development/client-states-wars-diplomacy.md, MV4, the owner's card of 13 Dec 2026
/// "Kept as a record"): what it was, with whom, when it began and when it would have ended, and when it was recorded. Plain facts that decide nothing.
/// Saved, with no reference to the mod that made it, so it outlives that mod.
/// </summary>
public sealed class PhobosTreatyRecord : IExposable
{
    /// <summary>Its name as players read it, written once when recorded.</summary>
    public string label = "";
    /// <summary>The Def it was in the mod that made it, kept only to tell two of a kind apart; never looked up.</summary>
    public string kind = "";
    public Faction? faction;
    /// <summary>The faction's name when recorded, for a faction since gone.</summary>
    public string factionName = "";
    public int began = -1;
    /// <summary>When it would have ended, or -1 for never.</summary>
    public int ends = -1;
    public int recorded = -1;

    public void ExposeData()
    {
        Scribe_Values.Look(ref label, "label", "");
        Scribe_Values.Look(ref kind, "kind", "");
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref factionName, "factionName", "");
        Scribe_Values.Look(ref began, "began", -1);
        Scribe_Values.Look(ref ends, "ends", -1);
        Scribe_Values.Look(ref recorded, "recorded", -1);
    }
}

/// <summary>
/// A World War of ours (WW1 to WW3, WW8): its two blocs, when and why it began, the towns each side holds of the other's (WW2's occupations, read
/// through <see cref="TownHolders"/>), and the goodwill it set aside. Saved.
/// </summary>
public sealed class PhobosWorldWar : IExposable
{
    public PhobosBloc first = new(), second = new();
    public int begun = -1;
    public string cause = "";
    /// <summary>A town's world-object ID to the faction that holds it against its owner.</summary>
    public Dictionary<int, Faction> occupiers = new();
    public List<PhobosGoodwillBefore> before = new();
    /// <summary>When a town last changed hands in it (WW6's still fronts).</summary>
    public int lastMoved = -1;
    /// <summary>How it ended (WW7), once peace is made; the towns the colony holds then wait on the player's word, and the war is over.</summary>
    public WorldWarEnd end = WorldWarEnd.None;
    public int peaceMade = -1;

    /// <summary>Whether it is still fought: no peace made.</summary>
    public bool Fought => peaceMade < 0;

    List<int>? occupierKeys;
    List<Faction>? occupierValues;

    /// <summary>A faction's side: 1 the first bloc, 2 the second, 0 neither.</summary>
    public int SideOf(Faction faction) => first.Has(faction) ? 1 : second.Has(faction) ? 2 : 0;

    public PhobosBloc? BlocOf(Faction faction) => SideOf(faction) switch { 1 => first, 2 => second, _ => null };

    public bool Opposed(Faction a, Faction b) => Fought && WorldWarRule.Opposed(SideOf(a), SideOf(b));

    public void ExposeData()
    {
        Scribe_Deep.Look(ref first, "first");
        Scribe_Deep.Look(ref second, "second");
        Scribe_Values.Look(ref begun, "begun", -1);
        Scribe_Values.Look(ref cause, "cause", "");
        Scribe_Collections.Look(ref occupiers, "occupiers", LookMode.Value, LookMode.Reference, ref occupierKeys, ref occupierValues);
        Scribe_Collections.Look(ref before, "before", LookMode.Deep);
        Scribe_Values.Look(ref lastMoved, "lastMoved", -1);
        Scribe_Values.Look(ref end, "end", WorldWarEnd.None);
        Scribe_Values.Look(ref peaceMade, "peaceMade", -1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            first ??= new PhobosBloc();
            second ??= new PhobosBloc();
            occupiers ??= new Dictionary<int, Faction>();
            foreach (int town in occupiers.Where(static pair => pair.Value == null).Select(static pair => pair.Key).ToList()) occupiers.Remove(town);
            before ??= new List<PhobosGoodwillBefore>();
            before.RemoveAll(static each => each?.a == null || each.b == null);
        }
    }
}

/// <summary>
/// The wars of ours (Framework 0.635.0; WW1): wars between two factions, the truces that ended them, and at most one World War. Saved. It decides
/// nothing by itself: the Radio Framework's war engine begins and ends wars, and stands down while RimPacts keeps its own (one system at a time).
/// <see cref="FactionWars"/> and <see cref="TownHolders"/> read it where RimPacts' lists cannot be read, and always once the move has carried RimPacts'
/// wars across (<see cref="CarriedFromRimPacts"/>, Framework 0.658.0, MV4): from then on ours is the one system, even while RimPacts is still loaded.
/// It also keeps the record of the colony's treaties the move carried (MV4).
/// <para>Cost: a question is a walk over a few dozen pairs at most, or two list look-ups for a World War; nothing ticks.</para>
/// </summary>
public sealed class GameComponent_PhobosWars : GameComponent
{
    static GameComponent_PhobosWars? instance;

    readonly Game game;
    List<PhobosWar> wars = new();
    PhobosWorldWar? worldWar;
    bool keeping, carried;
    List<PhobosTreatyRecord> treaties = new();

    public GameComponent_PhobosWars(Game game)
    {
        this.game = game;
        instance = this;
    }

    /// <summary>The store of the game being played, or null outside one.</summary>
    public static GameComponent_PhobosWars? Current
    {
        get
        {
            Game? now = Verse.Current.Game;
            if (now == null) return null;
            if (instance?.game != now) instance = now.GetComponent<GameComponent_PhobosWars>();
            return instance;
        }
    }

    /// <summary>
    /// Whether our list is the one that says who is at war: true once a war of ours has been begun or carried across, and for good after, as RimPacts'
    /// list is while it runs. Until then, being hostile is being at war.
    /// </summary>
    public bool Keeping => keeping;

    public IReadOnlyList<PhobosWar> Wars => wars;

    /// <summary>
    /// Whether the move off RimPacts has carried its wars into ours (MV4): ours then says who is at war and who holds a town, even while RimPacts is
    /// still loaded, and RimPacts' own lists, left empty by the move, are no longer read. For good once set.
    /// </summary>
    public bool CarriedFromRimPacts => carried;

    /// <summary>The colony's treaties kept as a record (MV4), the oldest first.</summary>
    public IReadOnlyList<PhobosTreatyRecord> Treaties => treaties;

    /// <summary>Marks RimPacts' wars as carried into ours (the move's, MV4): from now on ours is the list that counts.</summary>
    public void MarkCarriedFromRimPacts()
    {
        carried = true;
        keeping = true;
    }

    /// <summary>Adds a treaty to the record (MV4).</summary>
    public void Record(PhobosTreatyRecord treaty) => treaties.Add(treaty);

    public PhobosWorldWar? WorldWar => worldWar;

    /// <summary>Whether two factions are at war by our list: a war between them is fought, or they stand in opposing blocs of the World War.</summary>
    public bool AtWar(Faction a, Faction b)
    {
        if (a == b) return false;
        if (worldWar != null && worldWar.Opposed(a, b)) return true;
        for (int i = 0; i < wars.Count; i++)
            if (wars[i].Fought && wars[i].Between(a, b)) return true;
        return false;
    }

    /// <summary>Whether a truce holds between two factions now (WW7), so no war of ours may begin between them.</summary>
    public bool InTruce(Faction a, Faction b, int now)
    {
        for (int i = 0; i < wars.Count; i++)
            if (!wars[i].Fought && wars[i].Between(a, b) && WorldWarRule.TruceHolds(now, wars[i].truceEnds)) return true;
        return false;
    }

    /// <summary>Begins a war between two factions, or gives back the one already fought between them.</summary>
    public PhobosWar Begin(Faction a, Faction b, int now, string cause)
    {
        keeping = true;
        Prune(now);
        if (wars.FirstOrDefault(each => each.Fought && each.Between(a, b)) is { } fought) return fought;
        var war = new PhobosWar(a, b, now, cause);
        wars.Add(war);
        return war;
    }

    /// <summary>Ends a war, with a truce of the given ticks (0 for none).</summary>
    public void End(PhobosWar war, int now, int truceTicks)
    {
        war.ended = now;
        war.truceEnds = truceTicks > 0 ? now + truceTicks : -1;
        Prune(now);
    }

    /// <summary>Begins the World War of the two blocs given. There is only ever one: null while one is fought.</summary>
    public PhobosWorldWar? BeginWorldWar(PhobosBloc first, PhobosBloc second, int now, string cause)
    {
        if (worldWar != null) return null;
        keeping = true;
        worldWar = new PhobosWorldWar { first = first, second = second, begun = now, cause = cause };
        return worldWar;
    }

    /// <summary>Ends the World War: its occupations end with it (the war engine settles who keeps what first, WW7) and it is gone from the list.</summary>
    public void EndWorldWar() => worldWar = null;

    /// <summary>The faction a World War of ours has put in a town, or null (WW2; read through <see cref="TownHolders"/>).</summary>
    public Faction? OccupierOf(Settlement town) =>
        worldWar is { occupiers.Count: > 0 } war && war.occupiers.TryGetValue(town.ID, out Faction? occupier) ? occupier : null;

    /// <summary>A town taken in the World War, or given back to its owner (a null occupier, or its owner).</summary>
    public void Occupy(Settlement town, Faction? occupier)
    {
        if (worldWar == null) return;
        if (occupier == null || occupier == town.Faction) worldWar.occupiers.Remove(town.ID);
        else worldWar.occupiers[town.ID] = occupier;
    }

    /// <summary>A truce between two factions until so many ticks from now (WW7), kept as a war that ended now.</summary>
    public void Truce(Faction a, Faction b, int now, int truceTicks)
    {
        keeping = true;
        if (wars.FirstOrDefault(each => each.Fought && each.Between(a, b)) is { } fought) End(fought, now, truceTicks);
        else wars.Add(new PhobosWar(a, b, now, "truce") { ended = now, truceEnds = now + truceTicks });
    }

    /// <summary>Ended wars whose truce is over are forgotten; they decide nothing more.</summary>
    void Prune(int now) => wars.RemoveAll(each => each.a == null || each.b == null || !each.Fought && !WorldWarRule.TruceHolds(now, each.truceEnds));

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref keeping, "PhobosWars_Keeping");
        Scribe_Collections.Look(ref wars, "PhobosWars_Wars", LookMode.Deep);
        Scribe_Deep.Look(ref worldWar, "PhobosWars_WorldWar");
        Scribe_Values.Look(ref carried, "PhobosWars_CarriedFromRimPacts");
        Scribe_Collections.Look(ref treaties, "PhobosWars_Treaties", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            treaties ??= new List<PhobosTreatyRecord>();
            treaties.RemoveAll(static each => each == null);
            wars ??= new List<PhobosWar>();
            wars.RemoveAll(static each => each?.a == null || each.b == null);
        }
    }
}

/// <summary>
/// Relations through a World War (Framework 0.635.0; WW8): set once when it begins, hostile across the blocs and friendly within, each pair's figure
/// before kept and given back at peace. Never pinned day by day, so what happens between allies during the war still moves their goodwill.
/// <para>A pair the game would not let change (a permanent enemy, a faction without goodwill, goodwill a quest holds, the colony attacking a town of
/// theirs) is left as it is, and nothing of it is kept. The game's own thresholds then say who is hostile or an ally, and the game is told of each
/// change, so prisoners and guests follow it, with no letter: the war engine tells the player in its own words.</para>
/// <para>Cost: once at each end, over the pairs of the blocs' members (about 150 for 17 factions).</para>
/// </summary>
public static class WarRelations
{
    /// <summary>Sets the war's relations; <paramref name="leave"/> names pairs to leave alone (a client and its patron, whose ties are its own). How many pairs changed.</summary>
    public static int Begin(PhobosWorldWar war, WorldWarFigures figures, System.Func<Faction, Faction, bool>? leave = null)
    {
        List<Faction> all = war.first.members.Concat(war.second.members).Where(static each => !each.defeated).Distinct().ToList();
        var kept = new HashSet<long>(war.before.Where(static each => each.a != null && each.b != null).Select(static each => WorldWarRule.PairKey(each.a!.loadID, each.b!.loadID)));
        int changed = 0;
        for (int i = 0; i < all.Count; i++)
        {
            for (int j = i + 1; j < all.Count; j++)
            {
                Faction a = all[i], b = all[j];
                if (WorldWarRule.Goal(war.SideOf(a), war.SideOf(b), figures) is not { } goal || leave?.Invoke(a, b) == true) continue;
                if (a.RelationWith(b, allowNull: true) is not { } relation || relation.baseGoodwill == goal || !a.CanChangeGoodwillFor(b, goal - relation.baseGoodwill)) continue;
                if (kept.Add(WorldWarRule.PairKey(a.loadID, b.loadID))) war.before.Add(new PhobosGoodwillBefore(a, b, relation.baseGoodwill, relation.kind));
                if (Set(a, b, goal, null)) changed++;
            }
        }
        Recalculate();
        if (Seen.Wants("framework.war-relations-set"))
            Seen.Note("framework.war-relations-set", null, changed + " pairs set, " + war.before.Count + " kept", values: new[] { new KeyValuePair<string, double>("pairs", changed) });
        return changed;
    }

    /// <summary>Gives every kept pair back the goodwill and standing it had before the war, and forgets them. How many pairs were given back.</summary>
    public static int Restore(PhobosWorldWar war)
    {
        int restored = 0;
        foreach (PhobosGoodwillBefore pair in war.before)
        {
            if (pair.a is not { defeated: false } a || pair.b is not { defeated: false } b || a.RelationWith(b, allowNull: true) is not { } relation) continue;
            if (!a.CanChangeGoodwillFor(b, pair.goodwill - relation.baseGoodwill)) continue;
            if (Set(a, b, pair.goodwill, pair.kind)) restored++;
        }
        int kept = war.before.Count;
        war.before.Clear();
        Recalculate();
        if (Seen.Wants("framework.war-relations-restored"))
            Seen.Note("framework.war-relations-restored", null, restored + " of " + kept + " pairs given back",
                values: new[] { new KeyValuePair<string, double>("pairs", restored), new KeyValuePair<string, double>("kept", kept) });
        return restored;
    }

    /// <summary>
    /// Sets both sides of a pair to one goodwill, starting from the standing given (or the one it has), and lets the game's own thresholds decide what
    /// it becomes; the game is told of every change.
    /// </summary>
    static bool Set(Faction a, Faction b, int goodwill, FactionRelationKind? from)
    {
        if (a.RelationWith(b, allowNull: true) is not { } ab || b.RelationWith(a, allowNull: true) is not { } ba) return false;
        FactionRelationKind wasA = ab.kind, wasB = ba.kind;
        if (from is { } start) ab.kind = start;
        ab.baseGoodwill = System.Math.Clamp(goodwill, WorldWarRule.GoodwillLeast, WorldWarRule.GoodwillMost);
        ab.CheckKindThresholds(a, false, null, GlobalTargetInfo.Invalid, out _);
        if (from.HasValue && ab.kind == from && ab.kind != wasA) a.Notify_RelationKindChanged(b, wasA, false, null, GlobalTargetInfo.Invalid, out _);
        ba.baseGoodwill = ab.baseGoodwill;
        ba.kind = ab.kind;
        if (ba.kind != wasB) b.Notify_RelationKindChanged(a, wasB, false, null, GlobalTargetInfo.Invalid, out _);
        return true;
    }

    /// <summary>The game keeps the most goodwill each faction may have with the colony; it is worked out again after relations change.</summary>
    static void Recalculate() => Find.GoodwillSituationManager?.RecalculateAll(false);
}
