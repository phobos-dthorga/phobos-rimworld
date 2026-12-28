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
    /// <summary>
    /// Which of the two began it (WA3, Framework 0.669.0): <see cref="a"/> always, for a war begun from tension; null for one carried across or kept as
    /// a truce.
    /// </summary>
    public Faction? starter;
    /// <summary>The pair's goodwill and standing before the war set it (WA3), given back at its peace (WA6); null where the war set none.</summary>
    public PhobosGoodwillBefore? before;
    /// <summary>
    /// A town's world-object ID to the faction that holds it against its owner in this war (WA5, Framework 0.671.0): kept on the war itself, so its
    /// peace settles its own towns (WA6). Read through <see cref="TownHolders"/>.
    /// </summary>
    public Dictionary<int, Faction> occupiers = new();
    /// <summary>Each side's quadrums in a row with most of the towns it holds in hard times (WA6, as a World War bloc's <see cref="PhobosBloc.hardRun"/>).</summary>
    public int hardRunA, hardRunB;
    /// <summary>When a town last changed hands in it, or -1 for never (WA6's still fronts).</summary>
    public int lastMoved = -1;
    /// <summary>
    /// The war score of a war with the colony (WA8, Framework 0.676.0): moved only by deeds, never by the days (the owner's card 5); above nothing the
    /// colony is ahead. Always 0 in a war between two other factions.
    /// </summary>
    public int score;
    /// <summary>When the foe last offered the colony peace (WA9), or -1: so the offer is told once until the score falls back.</summary>
    public int offered = -1;
    /// <summary>
    /// The colony's client states fighting in a war with the colony (WA11, Framework 0.694.0): each weighed when the war begins and at every quadrum's turn,
    /// by its loyalty and its reach to the foe. Only these stand on the colony's side of its fronts. Always empty in a war between two other factions.
    /// </summary>
    public List<Faction> joined = new();
    /// <summary>
    /// Clients whose own war with the foe was folded into this one when the colony joined it (WA11): they fight for their own towns, so they stay in
    /// <see cref="joined"/> whatever their loyalty.
    /// </summary>
    public List<Faction> defended = new();
    /// <summary>Whether its clients have been weighed once (WA11): the first weighing tells every client's answer, later ones only a change.</summary>
    public bool clientsWeighed;

    List<int>? occupierKeys;
    List<Faction>? occupierValues;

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

    /// <summary>Whether the colony is one of its two sides (WA7): its peace is made at the radio desk (WA9), never by weariness alone.</summary>
    public bool WithColony => a is { IsPlayer: true } || b is { IsPlayer: true };

    /// <summary>The colony's foe in a war with the colony, else null.</summary>
    public Faction? Foe => a is { IsPlayer: true } ? b : b is { IsPlayer: true } ? a : null;

    public void ExposeData()
    {
        Scribe_References.Look(ref a, "a");
        Scribe_References.Look(ref b, "b");
        Scribe_Values.Look(ref begun, "begun", -1);
        Scribe_Values.Look(ref cause, "cause", "");
        Scribe_Values.Look(ref ended, "ended", -1);
        Scribe_Values.Look(ref truceEnds, "truceEnds", -1);
        Scribe_References.Look(ref starter, "starter");
        Scribe_Deep.Look(ref before, "before");
        Scribe_Collections.Look(ref occupiers, "occupiers", LookMode.Value, LookMode.Reference, ref occupierKeys, ref occupierValues);
        Scribe_Values.Look(ref hardRunA, "hardRunA");
        Scribe_Values.Look(ref hardRunB, "hardRunB");
        Scribe_Values.Look(ref lastMoved, "lastMoved", -1);
        Scribe_Values.Look(ref score, "score");
        Scribe_Values.Look(ref offered, "offered", -1);
        Scribe_Collections.Look(ref joined, "joined", LookMode.Reference);
        Scribe_Collections.Look(ref defended, "defended", LookMode.Reference);
        Scribe_Values.Look(ref clientsWeighed, "clientsWeighed");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            joined ??= new List<Faction>();
            joined.RemoveAll(static f => f == null);
            defended ??= new List<Faction>();
            defended.RemoveAll(static f => f == null);
            occupiers ??= new Dictionary<int, Faction>();
            foreach (int town in occupiers.Where(static pair => pair.Value == null).Select(static pair => pair.Key).ToList()) occupiers.Remove(town);
        }
    }
}

/// <summary>What a faction did to the colony that gives it a cause for war (WA7), as the ledger of wrongs keeps it. Saved by name.</summary>
public enum PhobosWrongKind
{
    /// <summary>Its people came to fight on one of the colony's homes: a raid, a siege.</summary>
    Raid,
    /// <summary>Its people fell on the colony's people away from home: a caravan ambushed, a camp attacked.</summary>
    Caravan,
}

/// <summary>
/// A wrong done to the colony (Framework 0.676.0; docs/development/client-states-wars-diplomacy.md, WA7): who did it, what kind and when, kept a year,
/// so the colony may answer it with a war. The other causes (a client's town taken or held, a war on a client) are read from the world as it is,
/// so they are not kept here. Saved.
/// </summary>
public sealed class PhobosWrong : IExposable
{
    public Faction? faction;
    public PhobosWrongKind kind;
    public int tick = -1;

    public PhobosWrong() { }

    public PhobosWrong(Faction faction, PhobosWrongKind kind, int tick)
    {
        this.faction = faction;
        this.kind = kind;
        this.tick = tick;
    }

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref kind, "kind");
        Scribe_Values.Look(ref tick, "tick", -1);
    }
}

/// <summary>What the colony did to another faction that gives it a cause against the colony (FA12, FA15). Saved by name: never rename one.</summary>
public enum PhobosColonyWrongKind
{
    /// <summary>A caravan of the colony's fell on one of its parties on the road.</summary>
    PartyAttacked,
    /// <summary>A caravan of the colony's boarded one of its ships at sea and took her hold.</summary>
    ShipBoarded,
    /// <summary>The colony's air defence shot down its people on their way in, before they could land.</summary>
    ShotDown,
    /// <summary>Its town was attacked by the colony's people (Framework 0.714.0; FA36: spoiling a plan has a price).</summary>
    TownAttacked,
    /// <summary>A missile of the colony's struck a place of theirs, and they lay it to the colony (Framework 0.973.0; WM36).</summary>
    MissileStrike,
    /// <summary>The same with a nuclear warhead (Framework 0.973.0; WM36), kept five years.</summary>
    NuclearStrike,
    /// <summary>A boat of the colony's was caught under in their own water (Framework 0.974.0; WM25).</summary>
    BoatInWater,
}

/// <summary>
/// A wrong the colony did to another faction (Framework 0.701.0; FA12 and FA15 in docs/development/faction-attacks.md; the owner's card of 15 Dec
/// 2026, "A ledger of their own"): who was wronged, what kind, when and on which world tile, kept a year (a nuclear strike, five). The mirror of <see cref="PhobosWrong"/>,
/// which keeps what was done to the colony. It changes nothing in play by itself: a raid's letter reads it to name its cause. Saved.
/// </summary>
public sealed class PhobosColonyWrong : IExposable
{
    public Faction? faction;
    public PhobosColonyWrongKind kind;
    public int tick = -1;
    public PlanetTile tile = PlanetTile.Invalid;
    /// <summary>The place it was done to, as it was named then, for a place that may since be gone (Framework 0.973.0); empty where nothing names it.</summary>
    public string about = "";

    public PhobosColonyWrong() { }

    public PhobosColonyWrong(Faction faction, PhobosColonyWrongKind kind, PlanetTile tile, int tick, string about = "")
    {
        this.faction = faction;
        this.kind = kind;
        this.tile = tile;
        this.tick = tick;
        this.about = about;
    }

    /// <summary>How long it is kept: a year, and five for a nuclear strike (WM36, the owner's card wm-strike-price).</summary>
    public int KeptTicks => kind == PhobosColonyWrongKind.NuclearStrike ? 5 * GenDate.TicksPerYear : GenDate.TicksPerYear;

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref kind, "kind");
        Scribe_Values.Look(ref tick, "tick", -1);
        Scribe_Values.Look(ref tile, "tile", PlanetTile.Invalid);
        Scribe_Values.Look(ref about, "about", "");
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
/// A town one faction lost to another (Framework 0.664.0; docs/development/client-states-wars-diplomacy.md, WA2): who lost it, who took it, which
/// town and when. Old losses fade over three years (<c>WarTensionRule.LossLeft</c>, in Signals and Society) and are then forgotten. Saved.
/// </summary>
public sealed class PhobosTownLoss : IExposable
{
    public Faction? loser, taker;
    /// <summary>The town's world-object ID.</summary>
    public int town = -1;
    public int tick = -1;

    public PhobosTownLoss() { }

    public PhobosTownLoss(Faction loser, Faction taker, int town, int tick)
    {
        this.loser = loser;
        this.taker = taker;
        this.town = town;
        this.tick = tick;
    }

    public bool Between(Faction x, Faction y) => loser == x && taker == y || loser == y && taker == x;

    public void ExposeData()
    {
        Scribe_References.Look(ref loser, "loser");
        Scribe_References.Look(ref taker, "taker");
        Scribe_Values.Look(ref town, "town", -1);
        Scribe_Values.Look(ref tick, "tick", -1);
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
public sealed partial class GameComponent_PhobosWars : GameComponent
{
    static GameComponent_PhobosWars? instance;

    readonly Game game;
    List<PhobosWar> wars = new();
    PhobosWorldWar? worldWar;
    bool keeping, carried;
    List<PhobosTreatyRecord> treaties = new();
    List<PhobosTownLoss> losses = new();
    bool lossesSeeded;
    List<PhobosWrong> wrongs = new();
    List<PhobosColonyWrong> colonyWrongs = new();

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

    /// <summary>
    /// Ends a war, with a truce of the given ticks (0 for none). Towns it still holds go back to their owners, as no loss: its own peace settles
    /// them first (WA6), so any left are a war ended another way (a World War's truce between its blocs, a dev action).
    /// </summary>
    public void End(PhobosWar war, int now, int truceTicks) => End(war, now, truceTicks, keepColonys: false);

    /// <summary>
    /// Ends a war as above; with <paramref name="keepColonys"/> the towns the colony holds stay held on the ended war until the colony says what becomes
    /// of each (WA9, Framework 0.676.0, through WW7's window), and the war stays on the list while any does, past its truce.
    /// </summary>
    public void End(PhobosWar war, int now, int truceTicks, bool keepColonys)
    {
        foreach (int town in war.occupiers.Where(held => !keepColonys || !held.Value.IsPlayer).Select(static held => held.Key).ToList()) war.occupiers.Remove(town);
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

    /// <summary>
    /// The faction a war of ours has put in a town, or null (WW2, WA5; read through <see cref="TownHolders"/>): the World War's occupations, then each
    /// war's own. A town is held in one war at most (<see cref="Occupy"/>).
    /// </summary>
    public Faction? OccupierOf(Settlement town)
    {
        Faction? occupier;
        if (worldWar is { occupiers.Count: > 0 } world && world.occupiers.TryGetValue(town.ID, out occupier)) return occupier;
        for (int i = 0; i < wars.Count; i++)
            if (wars[i].occupiers.Count > 0 && wars[i].occupiers.TryGetValue(town.ID, out occupier)) return occupier;
        return null;
    }

    /// <summary>
    /// A town taken in a war, or given back to its owner (a null occupier, or its owner): in the World War where <paramref name="war"/> is null, else
    /// in that war of the list (Framework 0.671.0; before it, every occupation went on the World War, and none was kept with no World War fought). A
    /// town held in any other war is let go first, so one town has one holder. A change of holder this way is a fall in war, so the holder before has
    /// lost the town to the holder after (WA2). A town given back by agreement passes <paramref name="fell"/> false and is no loss.
    /// </summary>
    public void Occupy(Settlement town, Faction? occupier, bool fell = true, PhobosWar? war = null)
    {
        Dictionary<int, Faction>? into = war != null ? war.occupiers : worldWar?.occupiers;
        if (into == null) return;
        Faction? before = OccupierOf(town) ?? town.Faction;
        LetGo(town.ID);
        if (occupier != null && occupier != town.Faction) into[town.ID] = occupier;
        Faction? after = occupier ?? town.Faction;
        if (fell && before != null && after != null && before != after) NoteLoss(before, after, town.ID, Find.TickManager.TicksGame);
    }

    /// <summary>A town no longer held in any war.</summary>
    void LetGo(int town)
    {
        worldWar?.occupiers.Remove(town);
        for (int i = 0; i < wars.Count; i++) wars[i].occupiers.Remove(town);
    }

    /// <summary>
    /// Once at each load: a town an ordinary war took while a World War was fought, which Framework 0.668.0 to 0.670.x kept on the World War, goes to
    /// the war it was taken in (the fought war between its owner and its holder), where that war's peace settles it (WA6). A town whose owner and
    /// holder stand opposed in the World War stays the World War's. Changes nothing a second time. How many moved.
    /// </summary>
    public int SortOccupations()
    {
        if (worldWar is not { Fought: true, occupiers.Count: > 0 } world) return 0;
        var towns = Find.WorldObjects.Settlements.ToDictionary(static town => town.ID);
        int moved = 0;
        foreach (KeyValuePair<int, Faction> held in world.occupiers.ToList())
        {
            if (!towns.TryGetValue(held.Key, out Settlement? town) || town.Faction is not { } owner || world.Opposed(owner, held.Value)) continue;
            if (wars.FirstOrDefault(each => each.Fought && each.Between(owner, held.Value)) is not { } war) continue;
            world.occupiers.Remove(held.Key);
            war.occupiers[held.Key] = held.Value;
            moved++;
        }
        return moved;
    }

    // ---- Old losses (WA2) ----

    /// <summary>The towns lost between factions and not yet forgotten (WA2), the oldest first.</summary>
    public IReadOnlyList<PhobosTownLoss> Losses => losses;

    /// <summary>A town one faction lost to another, now.</summary>
    public void NoteLoss(Faction loser, Faction taker, int town, int now)
    {
        if (loser == taker) return;
        losses.Add(new PhobosTownLoss(loser, taker, town, now));
        if (Seen.Wants("framework.war-loss-noted")) Seen.Note("framework.war-loss-noted", null, loser.Name + " lost a town to " + taker.Name);
    }

    /// <summary>
    /// Once in a game, before old losses are first read: every town the World War of ours holds against its owner is a loss to its owner, dated now,
    /// as the day each fell was never kept. A save from before Framework 0.664.0 so carries its grudges; a town already on the ledger (one the move
    /// off RimPacts carried after this version) is not counted twice. How many were noted.
    /// </summary>
    public int SeedLosses(int now)
    {
        if (lossesSeeded) return 0;
        lossesSeeded = true;
        if (worldWar == null) return 0;
        var towns = Find.WorldObjects.Settlements.ToDictionary(static town => town.ID);
        var noted = new HashSet<int>(losses.Select(static each => each.town));
        int seeded = 0;
        foreach (KeyValuePair<int, Faction> held in worldWar.occupiers)
            if (!noted.Contains(held.Key) && towns.TryGetValue(held.Key, out Settlement? town) && town.Faction is { } owner && owner != held.Value)
            {
                losses.Add(new PhobosTownLoss(owner, held.Value, held.Key, now));
                seeded++;
            }
        return seeded;
    }

    /// <summary>Losses forgotten by now, by the rule given, are dropped, and those whose factions are gone.</summary>
    public void ForgetLosses(System.Func<PhobosTownLoss, bool> forgotten) =>
        losses.RemoveAll(each => each.loser == null || each.taker == null || forgotten(each));

    /// <summary>A truce between two factions until so many ticks from now (WW7), kept as a war that ended now.</summary>
    public void Truce(Faction a, Faction b, int now, int truceTicks)
    {
        keeping = true;
        // A war already fought between them ends with its goodwill from before given back, as its own peace would (it stayed at the war's figure before).
        // The colony's own war is left to its own peace's terms: since Radio 0.475.3 a World War's peace makes it a close one first (card bh-colony-war-truce).
        if (wars.FirstOrDefault(each => each.Fought && each.Between(a, b)) is { } fought)
        {
            if (!fought.WithColony) WarRelations.Restore(fought, null);
            End(fought, now, truceTicks);
        }
        else wars.Add(new PhobosWar(a, b, now, "truce") { ended = now, truceEnds = now + truceTicks });
    }

    /// <summary>Ended wars whose truce is over are forgotten; they decide nothing more. One still holding towns that wait on the colony's word stays,
    /// but a town no longer in the world waits on nothing: it is let go first (the fault-read of 16 Dec 2026, D6), or a won war whose town was
    /// destroyed would never be forgotten.</summary>
    void Prune(int now)
    {
        HashSet<int>? standing = null;
        foreach (PhobosWar war in wars)
        {
            if (war.Fought || war.occupiers.Count == 0) continue;
            standing ??= new HashSet<int>(Find.WorldObjects.Settlements.Where(static town => !town.Destroyed).Select(static town => town.ID));
            foreach (int town in war.occupiers.Keys.Where(id => !standing.Contains(id)).ToList()) war.occupiers.Remove(town);
        }
        wars.RemoveAll(each => each.a == null || each.b == null
            || !each.Fought && !WorldWarRule.TruceHolds(now, each.truceEnds) && each.occupiers.Count == 0);
    }

    /// <summary>The tick within each day the wars are pruned at, off the hour and off the plans' pass [A].</summary>
    const int PruneOffset = 2333;

    /// <summary>Once a day, the ended wars are pruned (D6): before, only a war beginning or ending pruned them. A date compared on every other tick.</summary>
    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now % GenDate.TicksPerDay == PruneOffset && wars.Count > 0) Prune(now);
    }

    // ---- Wrongs done to the colony (WA7) ----

    /// <summary>Raised when a new wrong is noted (Framework 0.694.0): the trust ledger books it (DS7), so it outlives the wrongs' one-year ledger.</summary>
    public static event System.Action<Faction, PhobosWrongKind>? WrongNoted;

    /// <summary>The wrongs done to the colony and not yet forgotten (WA7), the oldest first.</summary>
    public IReadOnlyList<PhobosWrong> Wrongs => wrongs;

    /// <summary>A wrong done to the colony now. One of the same kind by the same faction within a day is the same wrong (a raid's groups), kept once.</summary>
    public void NoteWrong(Faction faction, PhobosWrongKind kind, int now)
    {
        if (faction.IsPlayer) return;
        PhobosWrong? last = wrongs.LastOrDefault(each => each.faction == faction && each.kind == kind);
        if (last != null && now - last.tick < GenDate.TicksPerDay) return;
        wrongs.Add(new PhobosWrong(faction, kind, now));
        WrongNoted?.Invoke(faction, kind);
        if (Seen.Wants("framework.war-wrong-noted", null, kind.ToString()))
            Seen.Note("framework.war-wrong-noted", null, faction.Name + ": " + kind, kind.ToString());
    }

    /// <summary>Wrongs older than so many ticks are forgotten, and those whose faction is gone.</summary>
    public void ForgetWrongs(int now, int keptTicks) => wrongs.RemoveAll(each => each.faction == null || now - each.tick > keptTicks);

    // ---- Wrongs the colony did (FA12, FA15; Framework 0.701.0) ----

    /// <summary>
    /// The wrongs the colony did to other factions and not yet forgotten (<see cref="PhobosColonyWrong.KeptTicks"/>), the oldest first. The ledger forgets the older ones itself, here and when one is
    /// noted, so it needs no pass of its own and keeps nothing for a faction that is gone.
    /// </summary>
    public IReadOnlyList<PhobosColonyWrong> ColonyWrongs
    {
        get
        {
            ForgetColonyWrongs(Find.TickManager.TicksGame);
            return colonyWrongs;
        }
    }

    /// <summary>
    /// A wrong the colony did now (the owner's card, "A ledger of their own"). One of the same kind against the same faction within a day is the same
    /// wrong (the pods of one raid shot down), kept once, unless it was done to another place (<paramref name="about"/>). It changes nothing in play: trust, goodwill and the
    /// wars read nothing of it.
    /// </summary>
    public void NoteColonyWrong(Faction faction, PhobosColonyWrongKind kind, PlanetTile tile, int now, string about = "")
    {
        if (faction.IsPlayer) return;
        ForgetColonyWrongs(now);
        PhobosColonyWrong? last = colonyWrongs.LastOrDefault(each => each.faction == faction && each.kind == kind && each.about == about);
        if (last != null && now - last.tick < GenDate.TicksPerDay) return;
        colonyWrongs.Add(new PhobosColonyWrong(faction, kind, tile, now, about));
        if (Seen.Wants("framework.colony-wrong-noted", null, kind.ToString()))
            Seen.Note("framework.colony-wrong-noted", null, faction.Name + ": " + kind, kind.ToString());
    }

    void ForgetColonyWrongs(int now) => colonyWrongs.RemoveAll(each => each.faction == null || now - each.tick > each.KeptTicks);

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref keeping, "PhobosWars_Keeping");
        Scribe_Collections.Look(ref wars, "PhobosWars_Wars", LookMode.Deep);
        Scribe_Deep.Look(ref worldWar, "PhobosWars_WorldWar");
        Scribe_Values.Look(ref carried, "PhobosWars_CarriedFromRimPacts");
        Scribe_Collections.Look(ref treaties, "PhobosWars_Treaties", LookMode.Deep);
        Scribe_Collections.Look(ref losses, "PhobosWars_Losses", LookMode.Deep);
        Scribe_Values.Look(ref lossesSeeded, "PhobosWars_LossesSeeded");
        Scribe_Collections.Look(ref wrongs, "PhobosWars_Wrongs", LookMode.Deep);
        Scribe_Collections.Look(ref colonyWrongs, "PhobosWars_ColonyWrongs", LookMode.Deep);
        ExposeDiplomacy();
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            wrongs ??= new List<PhobosWrong>();
            wrongs.RemoveAll(static each => each?.faction == null);
            colonyWrongs ??= new List<PhobosColonyWrong>();
            colonyWrongs.RemoveAll(static each => each?.faction == null);
            losses ??= new List<PhobosTownLoss>();
            losses.RemoveAll(static each => each?.loser == null || each.taker == null);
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
    /// Sets a war's relations when it begins (WA3): both sides to <paramref name="goodwill"/>, keeping what they had for its peace, and the game's own
    /// thresholds then make them hostile. Never between the colony and another (the colony's wars set their own, WA7). Whether it moved.
    /// </summary>
    public static bool Declare(PhobosWar war, int goodwill)
    {
        if (war is not { a: { } a, b: { } b } || a.IsPlayer || b.IsPlayer || a.RelationWith(b, allowNull: true) is not { } relation) return false;
        int goal = System.Math.Clamp(goodwill, WorldWarRule.GoodwillLeast, WorldWarRule.GoodwillMost);
        if (goal == relation.baseGoodwill || !a.CanChangeGoodwillFor(b, goal - relation.baseGoodwill)) return false;
        war.before ??= new PhobosGoodwillBefore(a, b, relation.baseGoodwill, relation.kind);
        bool moved = Set(a, b, goal, null);
        Recalculate();
        return moved;
    }

    /// <summary>
    /// Gives a war's pair back the goodwill and standing it had before the war set it (WA6, Framework 0.671.0), where the game lets it move, and
    /// forgets it; the game's own thresholds then say what they become. A war that set none (one carried across) leaves goodwill to the game, and so
    /// does a pair a World War of ours holds opposed, whose own peace gives theirs back. Never between the colony and another. Whether it moved.
    /// </summary>
    public static bool Restore(PhobosWar war, PhobosWorldWar? world)
    {
        if (war.before is not { } pair) return false;
        war.before = null;
        if (pair.a is not { defeated: false } a || pair.b is not { defeated: false } b || a.IsPlayer || b.IsPlayer) return false;
        if (world != null && world.Opposed(a, b) || a.RelationWith(b, allowNull: true) is not { } relation) return false;
        if (!a.CanChangeGoodwillFor(b, pair.goodwill - relation.baseGoodwill)) return false;
        bool moved = Set(a, b, pair.goodwill, pair.kind);
        Recalculate();
        return moved;
    }

    /// <summary>
    /// A war with the colony begins (WA7, Framework 0.676.0): the foe's goodwill with the colony falls to <paramref name="goodwill"/> through the game's own
    /// goodwill change, so its letters, quests and thresholds follow as for any other fall (vanilla precedence), and what it was is kept for the peace.
    /// Whether it moved. Never sets the figure directly, as <see cref="Declare(PhobosWar, int)"/> does between two other factions.
    /// </summary>
    public static bool DeclareWithColony(PhobosWar war, int goodwill)
    {
        if (war.Foe is not { } foe || Faction.OfPlayerSilentFail is not { } player || foe.RelationWith(player, allowNull: true) is not { } relation) return false;
        int change = System.Math.Clamp(goodwill, WorldWarRule.GoodwillLeast, WorldWarRule.GoodwillMost) - relation.baseGoodwill;
        war.before ??= new PhobosGoodwillBefore(foe, player, relation.baseGoodwill, relation.kind);
        return change < 0 && foe.CanChangeGoodwillFor(player, change) && foe.TryAffectGoodwillWith(player, change, canSendMessage: true, canSendHostilityLetter: true);
    }

    /// <summary>
    /// A war with the colony ends (WA9): the foe's goodwill with the colony goes back to what it was before the war, through the game's own goodwill change,
    /// where the game lets it move, and the figure kept is forgotten. Whether it moved.
    /// </summary>
    public static bool RestoreWithColony(PhobosWar war)
    {
        if (war.before is not { } pair) return false;
        war.before = null;
        if (war.Foe is not { defeated: false } foe || Faction.OfPlayerSilentFail is not { } player || foe.RelationWith(player, allowNull: true) is not { } relation) return false;
        int change = pair.goodwill - relation.baseGoodwill;
        return change != 0 && foe.CanChangeGoodwillFor(player, change) && foe.TryAffectGoodwillWith(player, change, canSendMessage: true, canSendHostilityLetter: false);
    }

    /// <summary>
    /// Moves a pair's goodwill by so much (WA1: a quarrel past half), both sides alike, where the game would let it move; the game's own thresholds
    /// then say whether they turn hostile. Never between the colony and another: the game's own goodwill changes are the colony's. Whether it moved.
    /// </summary>
    public static bool Shift(Faction a, Faction b, int by)
    {
        if (by == 0 || a.IsPlayer || b.IsPlayer || a.RelationWith(b, allowNull: true) is not { } relation || !a.CanChangeGoodwillFor(b, by)) return false;
        int goal = System.Math.Clamp(relation.baseGoodwill + by, WorldWarRule.GoodwillLeast, WorldWarRule.GoodwillMost);
        return goal != relation.baseGoodwill && Set(a, b, goal, null);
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
