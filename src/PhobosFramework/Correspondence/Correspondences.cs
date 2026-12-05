using System;
using System.Collections.Generic;
using Phobos.Framework.Debug;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Correspondence;

/// <summary>Two people who write to each other: one of the colony's, and somebody else. Saved; both are the game's own people.</summary>
public sealed class PhobosCorrespondence : IExposable
{
    /// <summary>Its number, for whatever is under way for it to be known by (Framework 0.470.0).</summary>
    public int id;
    public PhobosCorrespondenceDef? def;
    public Pawn? ours, other;
    /// <summary>Where the other lives and is written to, for somebody out in the world; null where nothing needs to know (Framework 0.470.0).</summary>
    public WorldObject? place;
    /// <summary>The other's name, for when the game has let them go.</summary>
    public string otherName = "?";
    /// <summary>How close they are, 0 to 1. Moved with <see cref="Correspondences.Closer"/>.</summary>
    public float trust;
    /// <summary>How many times something has gone there and come back, and when the last did, as a tick since the world began.</summary>
    public int exchanges;
    public long begunAt, lastAt = -1;
    /// <summary>When the worker is asked again (<see cref="PhobosCorrespondenceWorker.Due"/>), as such a tick; -1 for never.</summary>
    public long dueAt = -1;
    /// <summary>What was written of already, as the kind's own words for it, so that nothing is told twice.</summary>
    public HashSet<string> told = new();
    /// <summary>Whatever else the kind needs.</summary>
    public string data = "";
    /// <summary>The same in several parts, by names of the kind's own (Framework 0.470.0). Read and written with <see cref="Fact"/> and <see cref="When"/>.</summary>
    Dictionary<string, string> facts = new();
    /// <summary>The game was asked to keep the other alive for this, and has to be told when it is over.</summary>
    internal bool kept;

    /// <summary>What is kept under a name; "" for nothing.</summary>
    public string Fact(string name) => facts.TryGetValue(name, out string? text) ? text : "";

    public void SetFact(string name, string text)
    {
        if (text.Length == 0) facts.Remove(name);
        else facts[name] = text;
    }

    /// <summary>A moment kept under a name, as a tick since the world began; -1 for never.</summary>
    public long When(string name) => long.TryParse(Fact(name), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long at) ? at : -1;

    public void SetWhen(string name, long at) => SetFact(name, at < 0 ? "" : at.ToString(System.Globalization.CultureInfo.InvariantCulture));

    /// <summary>Days since a moment kept under a name; infinity for never.</summary>
    public double DaysSince(string name) => When(name) is >= 0 and var at ? (Find.TickManager.TicksAbs - at) / (double)GenDate.TicksPerDay : double.PositiveInfinity;

    /// <summary>Both are the colony's own, at this home or another.</summary>
    public bool BothOurs => other is { IsColonist: true };

    public int Stage => def == null ? 0 : CorrespondenceRule.Stage(trust, def.StagesFrom);

    /// <summary>What how close they are is called; "" for a kind with no stages.</summary>
    public string StageLabel => def is { stages.Count: > 0 } kind ? kind.stages[Stage].label : "";

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosPair_Id");
        Scribe_Defs.Look(ref def, "PhobosPair_Def");
        Scribe_References.Look(ref ours, "PhobosPair_Ours");
        Scribe_References.Look(ref other, "PhobosPair_Other");
        Scribe_Values.Look(ref otherName, "PhobosPair_OtherName", "?");
        Scribe_Values.Look(ref trust, "PhobosPair_Trust");
        Scribe_Values.Look(ref exchanges, "PhobosPair_Exchanges");
        Scribe_Values.Look(ref begunAt, "PhobosPair_BegunAt");
        Scribe_Values.Look(ref lastAt, "PhobosPair_LastAt", -1);
        Scribe_Values.Look(ref dueAt, "PhobosPair_DueAt", -1);
        Scribe_Collections.Look(ref told, "PhobosPair_Told", LookMode.Value);
        Scribe_Values.Look(ref data, "PhobosPair_Data", "");
        Scribe_Values.Look(ref kept, "PhobosPair_Kept");
        if (Scribe.mode == LoadSaveMode.Saving && place is { Destroyed: true }) place = null;
        Scribe_References.Look(ref place, "PhobosPair_Place");
        Scribe_Collections.Look(ref facts, "PhobosPair_Facts", LookMode.Value, LookMode.Value);
        told ??= new HashSet<string>();
        facts ??= new Dictionary<string, string>();
    }
}

/// <summary>What was chosen for one person and one kind, where it is not simply as the settings say. Saved.</summary>
public sealed class PhobosWritersChoice : IExposable
{
    public Pawn? pawn;
    public PhobosCorrespondenceDef? def;
    public WritersChoice choice;

    public void ExposeData()
    {
        Scribe_References.Look(ref pawn, "PhobosChoice_Pawn");
        Scribe_Defs.Look(ref def, "PhobosChoice_Def");
        Scribe_Values.Look(ref choice, "PhobosChoice_Choice");
    }
}

/// <summary>
/// Who writes to whom (Framework 0.467.0; docs/development/radio-care-mail.md, CL6 to CL8), for every kind of correspondence there is. How a letter travels is not known here.
/// <para>
/// Cost: nothing with none. With some, once a game hour at most <see cref="CorrespondenceRule.EachLook"/> pairs are looked at, in turn, however many there are: a few reads each.
/// </para>
/// </summary>
public static class Correspondences
{
    static GameComponent_PhobosCorrespondences? Kept => RememberedPart.Of<GameComponent_PhobosCorrespondences>(Current.Game);

    static long Now => Find.TickManager.TicksAbs;

    /// <summary>Goes up whenever a pair begins, changes or ends, for whoever shows them.</summary>
    public static int Version { get; private set; }

    public static IReadOnlyList<PhobosCorrespondence> All => Kept?.pairs ?? (IReadOnlyList<PhobosCorrespondence>)Array.Empty<PhobosCorrespondence>();

    /// <summary>
    /// The last pairs that ended, newest last, at most <see cref="PhobosPastCorrespondence.Kept"/> (Framework 0.472.0; docs/development/identity-cards.md,
    /// ID14): who, by number and name, since when and how many letters, so the Identity cards of the dead and the gone still say whom they wrote to.
    /// </summary>
    public static IReadOnlyList<PhobosPastCorrespondence> Past => Kept?.past ?? (IReadOnlyList<PhobosPastCorrespondence>)Array.Empty<PhobosPastCorrespondence>();

    /// <summary>Those two, in this kind, or null.</summary>
    public static PhobosCorrespondence? Between(PhobosCorrespondenceDef def, Pawn ours, Pawn other)
    {
        foreach (PhobosCorrespondence pair in All)
            if (pair.def == def && (pair.ours == ours && pair.other == other || def.mutual && pair.ours == other && pair.other == ours)) return pair;
        return null;
    }

    /// <summary>The pair of this number, or null where it is over (Framework 0.470.0).</summary>
    public static PhobosCorrespondence? WithId(int id)
    {
        foreach (PhobosCorrespondence pair in All)
            if (pair.id == id) return pair;
        return null;
    }

    /// <summary>
    /// How much writing the player wants, as a share of the usual (Framework 0.470.0): asked of whoever has a setting for it (<see cref="ShareFrom"/>), and counted in every kind whose Def
    /// says so (<see cref="PhobosCorrespondenceDef.followsShare"/>). Fewer than there are already ends none of them.
    /// </summary>
    public static float Share => ShareFrom?.Invoke() ?? 1f;

    /// <summary>Where the share comes from; set once, at start. The Radio Framework's setting does.</summary>
    public static Func<float>? ShareFrom { get; set; }

    static int Most(PhobosCorrespondenceDef def, int most) => def.followsShare ? CorrespondenceRule.Most(most, Share) : most;

    /// <summary>How many of this kind somebody may have now, and the whole colony; 0 for no limit.</summary>
    public static (int Each, int InAll) MostOf(PhobosCorrespondenceDef def, Pawn pawn) => (Most(def, def.Worker.MostFor(pawn)), Most(def, def.mostInAll));

    /// <summary>Whether somebody of the colony's, and the colony, has room for another of this kind.</summary>
    public static bool HasRoom(PhobosCorrespondenceDef def, Pawn ours)
    {
        int own = 0, all = 0;
        foreach (PhobosCorrespondence pair in All)
        {
            if (pair.def != def) continue;
            all++;
            if (pair.ours == ours || def.mutual && pair.other == ours) own++;
        }
        (int each, int inAll) = MostOf(def, ours);
        return CorrespondenceRule.MayBegin(false, own, each, all, inAll);
    }

    /// <summary>
    /// Those two, in this kind: as they are, or begun now. Null where one of them already has as many as may be, or the kind is faulty.
    /// </summary>
    /// <param name="keepOther">The other is somebody out in the world, and the game is asked to keep them until this ends.</param>
    public static PhobosCorrespondence? Begin(PhobosCorrespondenceDef def, Pawn ours, Pawn other, bool keepOther)
    {
        if (Between(def, ours, other) is { } known) return known;
        if (Kept is not { } kept || OthersCode.Rests(def)) return null;
        if (!HasRoom(def, ours) || def.mutual && other.IsColonist && !HasRoom(def, other)) return null;
        var begun = new PhobosCorrespondence
        {
            id = kept.nextId++, def = def, ours = ours, other = other, otherName = other.LabelShortCap, begunAt = Now, kept = keepOther && Find.WorldPawns.ForcefullyKeptPawns.Add(other),
        };
        kept.pairs.Add(begun);
        Version++;
        return begun;
    }

    /// <summary>They have come closer, or farther apart with a number below nought.</summary>
    public static void Closer(PhobosCorrespondence pair, float by)
    {
        pair.trust = CorrespondenceRule.Trust(pair.trust, by);
        Version++;
    }

    /// <summary>Something has gone there and come back: it is counted, and they are a little closer for it.</summary>
    public static void Exchanged(PhobosCorrespondence pair)
    {
        pair.exchanges++;
        pair.lastAt = Now;
        Closer(pair, pair.def?.trustEachTime ?? 0f);
    }

    /// <summary>It is over between them.</summary>
    public static void End(PhobosCorrespondence pair)
    {
        if (Kept is not { } kept || !kept.pairs.Remove(pair)) return;
        kept.past.Add(PhobosPastCorrespondence.Of(pair, Now));
        if (kept.past.Count > PhobosPastCorrespondence.Kept) kept.past.RemoveRange(0, kept.past.Count - PhobosPastCorrespondence.Kept);
        if (pair is { kept: true, other: { } other })
        {
            // Another pair may have the same one still.
            PhobosCorrespondence? heir = kept.pairs.Find(each => each.other == other);
            if (heir != null) heir.kept = true;
            else Find.WorldPawns.ForcefullyKeptPawns.Remove(other);
        }
        Version++;
        if (pair.def is { } def) Ask(def, () => def.Worker.Ended(pair));
    }

    /// <summary>
    /// One kind becomes another between the same two (Framework 0.470.0), as where friends fall out and go on writing all the same: what is between them, and what was told, stays. False
    /// where there is no room for another of that kind.
    /// </summary>
    public static bool Become(PhobosCorrespondence pair, PhobosCorrespondenceDef def)
    {
        if (pair.def == def) return true;
        if (pair.ours is not { } ours || OthersCode.Rests(def) || !HasRoom(def, ours) || def.mutual && pair is { BothOurs: true, other: { } other } && !HasRoom(def, other)) return false;
        pair.def = def;
        Version++;
        return true;
    }

    // ---- On the way (Framework 0.470.0; CL9) ----

    /// <summary>A carrier says that a letter has reached whoever it was for. False where there is no such pair any more: the letter is the carrier's to deal with.</summary>
    public static bool Arrived(int id, Mail.PhobosMessage? letter, bool fromOurs, Map? home)
    {
        if (WithId(id) is not { def: { } def } pair) return false;
        Ask(def, () => def.Worker.Arrived(pair, letter, fromOurs, home));
        return true;
    }

    /// <summary>A carrier says that a letter will not arrive.</summary>
    public static void Lost(int id, bool fromOurs)
    {
        if (WithId(id) is { def: { } def } pair) Ask(def, () => def.Worker.Lost(pair, fromOurs));
    }

    // ---- By themselves (Framework 0.469.0; CL10 and CL35) ----

    static List<PhobosCorrespondenceDef>? byThemselves;

    /// <summary>The kinds people take up with nobody asking, every mod's.</summary>
    public static IReadOnlyList<PhobosCorrespondenceDef> ByThemselves => byThemselves ??= DefDatabase<PhobosCorrespondenceDef>.AllDefsListForReading.FindAll(static def => def.byThemselves);

    /// <summary>What was chosen for one person.</summary>
    public static WritersChoice ChoiceOf(PhobosCorrespondenceDef def, Pawn pawn)
    {
        if (Kept is { } kept)
            foreach (PhobosWritersChoice each in kept.choices)
                if (each.pawn == pawn && each.def == def) return each.choice;
        return WritersChoice.Follow;
    }

    public static void Choose(PhobosCorrespondenceDef def, Pawn pawn, WritersChoice choice)
    {
        if (Kept is not { } kept || ChoiceOf(def, pawn) == choice) return;
        kept.choices.RemoveAll(each => each.pawn == pawn && each.def == def);
        if (choice != WritersChoice.Follow) kept.choices.Add(new PhobosWritersChoice { pawn = pawn, def = def, choice = choice });
        Version++;
        if (Seen.Wants("framework.writers-choice", pawn, choice.ToString())) Seen.Note("framework.writers-choice", pawn, def.defName, choice.ToString());
    }

    /// <summary>Whether somebody may write by themself, or be written of with nobody asking: the kind's switch, and what was chosen for them.</summary>
    /// <param name="outsider">It would go to somebody who is not the colony's.</param>
    public static bool May(PhobosCorrespondenceDef def, Pawn pawn, bool outsider) => def.On && CorrespondenceRule.MayByThemselves(true, ChoiceOf(def, pawn), outsider);

    /// <summary>The look at each home, once a game hour: only for kinds that are switched on. How many workers were asked.</summary>
    internal static int LookAtHomes()
    {
        int asked = 0;
        foreach (PhobosCorrespondenceDef def in ByThemselves)
        {
            if (!def.On) continue;
            foreach (Map map in Find.Maps)
            {
                if (!map.IsPlayerHome) continue;
                asked++;
                Ask(def, () => def.Worker.Look(map));
            }
        }
        return asked;
    }

    /// <summary>Asks a kind's worker something. One that throws is named once, and its kind is left alone for the session.</summary>
    static void Ask(PhobosCorrespondenceDef def, Action what) => OthersCode.Run(def, what);

    internal static void Reset()
    {
        OthersCode.Clear();
        Version++;
    }

    /// <summary>
    /// Whoever the game was asked to keep is kept again when they are back out in the world: the game forgets that of everybody who comes to a map. A read for each pair, and no search.
    /// </summary>
    static void KeepOthers(GameComponent_PhobosCorrespondences kept)
    {
        foreach (PhobosCorrespondence pair in kept.pairs)
            if (pair is { kept: true, other: { Dead: false, Spawned: false } other } && Find.WorldPawns.Contains(other)) Find.WorldPawns.ForcefullyKeptPawns.Add(other);
    }

    /// <summary>The look each game hour, at a fixed few. How many were looked at.</summary>
    internal static int Look(GameComponent_PhobosCorrespondences kept)
    {
        KeepOthers(kept);
        List<PhobosCorrespondence>? now = null;
        foreach (int index in CorrespondenceRule.Turn(kept.pairs.Count, ref kept.next)) (now ??= new List<PhobosCorrespondence>()).Add(kept.pairs[index]);
        if (now == null) return 0;
        foreach (PhobosCorrespondence pair in now)
        {
            if (pair.def is not { } def || pair.ours is not { Dead: false, Discarded: false, Faction.IsPlayer: true } || pair.other is not { Dead: false, Discarded: false })
            {
                End(pair);
                continue;
            }
            Ask(def, () =>
            {
                if (def.Worker.Ends(pair)) End(pair);
                else if (pair.dueAt >= 0 && Now >= pair.dueAt)
                {
                    pair.dueAt = -1;
                    def.Worker.Due(pair);
                }
            });
        }
        return now.Count;
    }
}

/// <summary>
/// A pair that ended (Framework 0.472.0, ID14): its kind, the two by number and name, and its dates and letters. It holds no person, so nobody is kept
/// in the world for it, and it costs a few numbers each.
/// </summary>
public sealed class PhobosPastCorrespondence : IExposable
{
    /// <summary>How many ended pairs are remembered (agent's figure).</summary>
    public const int Kept = 100;

    public PhobosCorrespondenceDef? def;
    public int oursId, otherId;
    public string oursName = "?", otherName = "?", stage = "";
    public int exchanges, placeTile = -1;
    public long begunAt, lastAt = -1, endedAt;

    public static PhobosPastCorrespondence Of(PhobosCorrespondence pair, long now) => new()
    {
        def = pair.def, oursId = pair.ours?.thingIDNumber ?? -1, otherId = pair.other?.thingIDNumber ?? -1, oursName = pair.ours?.LabelShortCap ?? "?",
        otherName = pair.other?.LabelShortCap ?? pair.otherName, stage = pair.StageLabel, exchanges = pair.exchanges,
        placeTile = pair.place?.Tile.tileId ?? -1, begunAt = pair.begunAt, lastAt = pair.lastAt, endedAt = now,
    };

    public void ExposeData()
    {
        Scribe_Defs.Look(ref def, "PhobosPast_Def");
        Scribe_Values.Look(ref oursId, "PhobosPast_Ours", -1);
        Scribe_Values.Look(ref otherId, "PhobosPast_Other", -1);
        Scribe_Values.Look(ref oursName, "PhobosPast_OursName", "?");
        Scribe_Values.Look(ref otherName, "PhobosPast_OtherName", "?");
        Scribe_Values.Look(ref stage, "PhobosPast_Stage", "");
        Scribe_Values.Look(ref exchanges, "PhobosPast_Exchanges");
        Scribe_Values.Look(ref placeTile, "PhobosPast_Place", -1);
        Scribe_Values.Look(ref begunAt, "PhobosPast_BegunAt");
        Scribe_Values.Look(ref lastAt, "PhobosPast_LastAt", -1);
        Scribe_Values.Look(ref endedAt, "PhobosPast_EndedAt");
    }
}

/// <summary>Keeps who writes to whom with the game, and looks at a few of them each game hour: a modulo a tick.</summary>
public sealed class GameComponent_PhobosCorrespondences : GameComponent
{
    internal List<PhobosCorrespondence> pairs = new();
    internal List<PhobosWritersChoice> choices = new();
    internal List<PhobosPastCorrespondence> past = new();
    internal int next, nextId = 1;

    public GameComponent_PhobosCorrespondences(Game game) => Correspondences.Reset();

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour != 611) return;
        if (pairs.Count > 0) Correspondences.Look(this);
        Correspondences.LookAtHomes();
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref pairs, "PhobosPairs", LookMode.Deep);
        Scribe_Values.Look(ref next, "PhobosPairs_Next");
        Scribe_Values.Look(ref nextId, "PhobosPairs_NextId", 1);
        if (Scribe.mode == LoadSaveMode.Saving) choices.RemoveAll(static each => each.pawn is not { Dead: false, Discarded: false });
        Scribe_Collections.Look(ref choices, "PhobosPairs_Choices", LookMode.Deep);
        // Framework 0.472.0: the pairs that ended, for the Identity cards.
        Scribe_Collections.Look(ref past, "PhobosPairs_Past", LookMode.Deep);
        pairs ??= new List<PhobosCorrespondence>();
        choices ??= new List<PhobosWritersChoice>();
        past ??= new List<PhobosPastCorrespondence>();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        // A kind whose mod is gone takes its pairs with it, and what was chosen for it.
        pairs.RemoveAll(static pair => pair?.def == null || pair.ours == null);
        past.RemoveAll(static each => each?.def == null);
        choices.RemoveAll(static each => each?.def == null || each.pawn == null);
        // Pairs from before Framework 0.470.0 have no number yet.
        foreach (PhobosCorrespondence pair in pairs)
            if (pair.id <= 0) pair.id = nextId++;
    }
}
