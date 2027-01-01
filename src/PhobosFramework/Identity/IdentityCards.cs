using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Identity;

/// <summary>
/// A person's Identity cards (Framework 0.472.0; docs/development/identity-cards.md): whose cards may be read, the cards themselves, and looking
/// through a stranger's things. The colony's own people show theirs at once; anybody else's are read only once somebody of the colony has looked
/// through their things, on a body, a prisoner, somebody lying hurt or a guest (the owner's card of 5 Dec 2026, "After a search"). Nothing is
/// carried as an item (the owner's card of the same day, "Tab only").
/// <para>Cost: nothing per tick. The cards are gathered when the tab is open, at most once each <see cref="FreshTicks"/> for the person shown, or
/// when something read changes; who was looked through is a set of numbers, saved with the game.</para>
/// </summary>
public static class IdentityCards
{
    /// <summary>How long gathered cards stay as they are while the tab is open, in ticks (a game hour; agent's figure).</summary>
    public const int FreshTicks = GenDate.TicksPerHour;
    /// <summary>How long looking through somebody's things takes, in ticks (3 seconds at normal speed; agent's figure).</summary>
    public const int SearchTicks = 180;

    static IReadOnlyList<PhobosIdentityCardDef>? kinds;
    static Pawn? gatheredFor;
    static int gatheredAt = -1, gatheredVersion = -1;
    static readonly List<IdentityCard> gathered = new();

    /// <summary>Raised whenever what a card reads may have changed (a search, a licence issued), so an open tab gathers again.</summary>
    public static int Version { get; private set; }

    /// <summary>Something a card reads has changed: an open tab gathers its cards again.</summary>
    public static void Changed() => Version++;

    static IReadOnlyList<PhobosIdentityCardDef> Kinds => kinds ??= DefDatabase<PhobosIdentityCardDef>.AllDefsListForReading.OrderBy(static def => def.order).ToList();

    static bool? othersAdd;

    /// <summary>
    /// Whether the tab has anything to offer (Framework 0.889.0; the owner's card fwc-buttons, 24 Dec 2026: hidden until something uses it): another mod
    /// adds a kind of card or a kind of correspondence, or this game already holds something of the tab's, such as effects marked or kept, or a
    /// copy of a person. The mods are looked at once; the game's own lists are only counted.
    /// </summary>
    public static bool InUse => (othersAdd ??= DefDatabase<Correspondence.PhobosCorrespondenceDef>.DefCount > 0
        || DefDatabase<PhobosIdentityCardDef>.AllDefsListForReading.Any(static def => def.modContentPack != FrameworkMod.Instance?.Content)) || Kept is { Any: true };

    internal static GameComponent_PhobosIdentity? Kept => Phobos.Framework.Persistence.RememberedPart.Of<GameComponent_PhobosIdentity>(Current.Game);

    /// <summary>Whether this person is the colony's own: a colonist, a slave, or one of them now dead.</summary>
    public static bool Ours(Pawn pawn) => pawn.Faction == Faction.OfPlayer;

    /// <summary>Whether this person's cards may be read: always for the colony's own, else once somebody has looked through their things.</summary>
    public static bool Readable(Pawn pawn) => Ours(pawn) || Searched(pawn);

    /// <summary>Whether somebody of the colony has looked through this stranger's things: known in whatever body they are, and a body lying in the grass has
    /// had its pockets emptied, whoever it was.</summary>
    public static bool Searched(Pawn pawn) => Kept is { } kept && (kept.searched.Contains(Persons.Of(pawn)) || pawn.Dead && kept.searched.Contains(pawn.thingIDNumber));

    /// <summary>
    /// Whether somebody may look through this person's things now, and if not, why not (in words for the player). A stranger may be looked through
    /// when dead, lying hurt, a prisoner, or not hostile to the colony.
    /// </summary>
    public static AcceptanceReport MaySearch(Pawn pawn)
    {
        if (!pawn.RaceProps.Humanlike) return false;
        if (Readable(pawn)) return "PhobosIdentity_AlreadyRead".Translate(pawn.LabelShort.Named("NAME")).Resolve();
        if (pawn.Dead || pawn.Downed || pawn.IsPrisonerOfColony || !pawn.HostileTo(Faction.OfPlayer)) return true;
        return "PhobosIdentity_NotNow".Translate(pawn.LabelShort.Named("NAME")).Resolve();
    }

    /// <summary>The thing somebody walks to, to look through a person's things: them, or their body.</summary>
    public static Thing? Spot(Pawn pawn) => pawn.Dead ? pawn.Corpse : pawn;

    /// <summary>
    /// Sends the nearest of the colony who is free and able to look through this person's things, and says who went; or says why nobody can. The
    /// tab's button asks this.
    /// </summary>
    public static void Order(Pawn pawn)
    {
        AcceptanceReport may = MaySearch(pawn);
        if (!may.Accepted || Spot(pawn) is not { Spawned: true } spot)
        {
            Messages.Message(may.Reason.NullOrEmpty() ? "PhobosIdentity_NotNow".Translate(pawn.LabelShort.Named("NAME")).Resolve() : may.Reason, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Pawn? reader = spot.Map.mapPawns.FreeColonistsSpawned
            .Where(each => !each.Downed && !each.Drafted && each.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) && each.CanReserveAndReach(spot, PathEndMode.Touch, Danger.Some))
            .OrderBy(each => each.Position.DistanceToSquared(spot.Position)).FirstOrDefault();
        if (reader == null)
        {
            Messages.Message("PhobosIdentity_NobodyFree".Translate(pawn.LabelShort.Named("NAME")), spot, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Send(reader, pawn);
        Messages.Message("PhobosIdentity_Sent".Translate(reader.LabelShort.Named("READER"), pawn.LabelShort.Named("NAME")), reader, MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>Gives <paramref name="reader"/> the job of looking through this person's things, as the player's order.</summary>
    public static void Send(Pawn reader, Pawn pawn)
    {
        if (Spot(pawn) is not { } spot) return;
        reader.jobs.TryTakeOrderedJob(JobMaker.MakeJob(IdentityDefOf.PhobosIdentity_ReadCards, spot), JobTag.Misc);
    }

    /// <summary>
    /// <paramref name="reader"/> has looked through this stranger's things: their cards may be read from now on, and each kind of card says what
    /// it makes of them, once (ID13, ID14). Said in a message.
    /// </summary>
    public static void Search(Pawn pawn, Pawn? reader) => Search(pawn, reader, quiet: false);

    /// <summary>As <see cref="Search(Pawn, Pawn)"/>; <paramref name="quiet"/> says nothing of the reading itself, as when a stranger's effects are kept
    /// (Framework 0.473.0, KS2), though each kind still says what it makes of them.</summary>
    internal static void Search(Pawn pawn, Pawn? reader, bool quiet)
    {
        if (Kept is not { } kept || Ours(pawn) || !kept.searched.Add(Persons.Of(pawn))) return;
        Changed();
        foreach (PhobosIdentityCardDef kind in Kinds)
            if (kind.strangersToo && !OthersCode.Rests(kind)) OthersCode.Run(kind, () => kind.Worker.FirstRead(pawn, reader));
        int count = For(pawn).Count;
        if (!quiet) Messages.Message("PhobosIdentity_Read".Translate((reader?.LabelShort ?? "?").Named("READER"), pawn.LabelShort.Named("NAME"), count.Named("COUNT")),
            Spot(pawn) is { Spawned: true } spot ? new LookTargets(spot) : LookTargets.Invalid, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("framework.identity-searched", pawn, pawn.Dead ? "dead" : pawn.IsPrisonerOfColony ? "prisoner" : "alive"))
            Seen.Note("framework.identity-searched", pawn, count + " cards", pawn.Dead ? "dead" : pawn.IsPrisonerOfColony ? "prisoner" : "alive");
    }

    /// <summary>For testing: forgets that anybody looked through this person's things.</summary>
    internal static bool Forget(Pawn pawn)
    {
        bool had = Kept?.searched.Remove(Persons.Of(pawn)) == true;
        Changed();
        return had;
    }

    /// <summary>
    /// This person's cards, in order, the identity card first; empty where they may not be read. Kept while the same person is shown, for
    /// <see cref="FreshTicks"/> or until <see cref="Version"/> moves; the list is the service's own, read it and let it go.
    /// </summary>
    public static IReadOnlyList<IdentityCard> For(Pawn pawn)
    {
        int now = GameNow.Ticks();
        if (pawn == gatheredFor && gatheredVersion == Version && now - gatheredAt < FreshTicks) return gathered;
        gathered.Clear();
        gatheredFor = pawn;
        gatheredAt = now;
        gatheredVersion = Version;
        if (!Readable(pawn)) return gathered;
        bool ours = Ours(pawn);
        foreach (PhobosIdentityCardDef kind in Kinds)
        {
            if (!ours && !kind.strangersToo || OthersCode.Rests(kind)) continue;
            List<IdentityCard> found = OthersCode.Ask(kind, () =>
            {
                var whole = new List<IdentityCard>();
                kind.Worker.Cards(pawn, ours, whole);
                return whole;
            }, new List<IdentityCard>());
            foreach (IdentityCard card in found)
            {
                card.Def = kind;
                gathered.Add(card);
            }
        }
        // The identity card's back ends with the other cards, each with the day it was issued where it has one (ID6).
        foreach (IdentityCard card in gathered)
        {
            if (!card.Def.listsOtherCards) continue;
            foreach (IdentityCard other in gathered)
            {
                if (other == card || other.Empty) continue;
                string value = other.IssuedAt >= 0
                    ? "PhobosIdentity_Issued".Translate(DateAt(other.IssuedAt, other.Tile.Valid ? other.Tile : pawn.Tile).Named("DATE")).Resolve()
                    : other.Headline;
                card.Back.Add(new IdentityLine(other.Title, value));
            }
        }
        if (Seen.Wants("framework.identity-cards", pawn, ours ? "ours" : "stranger"))
            Seen.Note("framework.identity-cards", pawn, string.Join(", ", gathered.Select(static card => card.Def.defName)), ours ? "ours" : "stranger");
        return gathered;
    }

    /// <summary>A day as the game writes it, by the calendar at that place; at no place, by the calendar at the world's prime meridian.</summary>
    public static string DateAt(long absTicks, RimWorld.Planet.PlanetTile tile) =>
        GenDate.DateFullStringAt(absTicks, tile.Valid && Find.WorldGrid != null ? Find.WorldGrid.LongLatOf(tile) : UnityEngine.Vector2.zero);

    /// <summary>Lets the gathered cards go, as when a game is left or loaded.</summary>
    internal static void Clear()
    {
        gathered.Clear();
        gatheredFor = null;
        gatheredAt = -1;
        Version++;
    }
}

/// <summary>
/// What the Identity cards keep with the game, all by ID numbers, never a reference to a person: whose things the colony has looked through
/// (Framework 0.472.0, ID12); whose effects are to be kept, and whose have been (0.473.0, KS1 to KS3); when each copy of a person was made, and who
/// has papers of their own (DU1, DU4); and how much goodwill sending effects home has moved with each faction this year (KS7).
/// <para>Cost: <see cref="GameComponentTick"/> returns at once unless effects wait to be put down or a copy was just made, each for one tick.</para>
/// </summary>
public sealed class GameComponent_PhobosIdentity : GameComponent
{
    internal HashSet<int> searched = new();
    internal HashSet<int> marked = new();
    internal HashSet<int> kept = new();
    internal Dictionary<int, long> copiedAt = new();
    internal Dictionary<int, long> ownPapers = new();
    internal Dictionary<string, int> returned = new();
    /// <summary>Which person is in which body, where a mind has moved (Framework 0.1032.0); asked through <see cref="Persons"/>.</summary>
    internal readonly PersonTable persons = new();
    /// <summary>Which set of copies a person is of, where the body they are in does not say it (<see cref="Duplicates.SetOf"/>).</summary>
    internal Dictionary<int, int> copySets = new();
    /// <summary>Framework 0.1065.0, each by a person's number: the name of somebody whose death is not told while their mind is kept; the places that wait for somebody
    /// with no body, apart by semicolons; what was chosen for their care; and whose mind a copied mind that has never woken is a copy of.</summary>
    internal Dictionary<int, string> owed = new();
    internal Dictionary<int, string> places = new();
    internal Dictionary<int, string> care = new();
    internal Dictionary<int, int> copiesAsleep = new();
    // Not saved: far body to the body whoever borrows it lives in, and the body each person was last moved to.
    internal readonly Dictionary<int, Pawn> awayFrom = new();
    internal readonly Dictionary<int, Pawn> lastBody = new();

    /// <summary>Whether this game holds anything of the Identity tab's.</summary>
    internal bool Any => searched.Count > 0 || marked.Count > 0 || kept.Count > 0 || copiedAt.Count > 0 || ownPapers.Count > 0;

    // Not saved: each lasts a tick, or the length of a bill's job (made again when a loaded job's toils are).
    internal readonly List<(Thing Item, Map Map, IntVec3 At)> drops = new();
    internal readonly List<(Pawn Original, Pawn Copy)> copies = new();
    internal readonly Dictionary<int, (string How, bool Keep)> billBodies = new();
    internal readonly List<(Pawn Body, System.Action IfGone)> deaths = new();

    public GameComponent_PhobosIdentity(Game game) => IdentityCards.Clear();

    public override void GameComponentTick()
    {
        if (deaths.Count > 0) Persons.SettleDeaths(this);
        if (Persons.Waits(this) && Find.TickManager.TicksGame % GenDate.TicksPerHour == 347) Persons.LookForLost(this);
        if (drops.Count == 0 && copies.Count == 0) return;
        Keepsakes.PutDown(this);
        Duplicates.Settle(this);
    }

    public override void StartedNewGame() => Persons.Loaded();

    public override void LoadedGame() => Persons.Loaded();

    /// <summary>A death while the game is paused is told at once, not in the middle of the next save.</summary>
    public override void GameComponentUpdate()
    {
        if (deaths.Count > 0) Persons.SettleDeaths(this);
    }

    public override void ExposeData()
    {
        // A death that waits is told before the game is saved, for what it does cannot be.
        if (Scribe.mode == LoadSaveMode.Saving) Persons.SettleDeaths(this);
        Scribe_Collections.Look(ref searched, "PhobosIdentitySearched", LookMode.Value);
        Scribe_Collections.Look(ref marked, "PhobosIdentityKeepMarked", LookMode.Value);
        Scribe_Collections.Look(ref kept, "PhobosIdentityKept", LookMode.Value);
        Scribe_Collections.Look(ref copiedAt, "PhobosIdentityCopiedAt", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref ownPapers, "PhobosIdentityOwnPapers", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref returned, "PhobosIdentityReturned", LookMode.Value, LookMode.Value);
        persons.Expose();
        Persons.Look(ref copySets, "PhobosIdentityCopySets");
        Persons.Look(ref owed, "PhobosPersonsOwed");
        Persons.Look(ref places, "PhobosPersonsPlaces");
        Persons.Look(ref care, "PhobosPersonsCare");
        Persons.Look(ref copiesAsleep, "PhobosIdentityCopiesAsleep");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        searched ??= new HashSet<int>();
        marked ??= new HashSet<int>();
        kept ??= new HashSet<int>();
        copiedAt ??= new Dictionary<int, long>();
        ownPapers ??= new Dictionary<int, long>();
        returned ??= new Dictionary<string, int>();
    }
}

[DefOf]
public static class IdentityDefOf
{
    public static JobDef PhobosIdentity_ReadCards = null!;
    public static PhobosIdentityCardDef PhobosIdentity_Card = null!;
    public static PhobosIdentityCardDef PhobosIdentity_Letters = null!;
    public static ThingDef PhobosIdentity_Effects = null!;
    public static JobDef PhobosIdentity_TakeEffects = null!;
    public static ThoughtDef PhobosIdentity_HasKeepsake = null!;
    public static ThoughtDef PhobosIdentity_OwnPapers = null!;
    public static ThoughtDef PhobosIdentity_SawMyPapers = null!;
    public static ThoughtDef PhobosIdentity_LostMyself = null!;
    public static HistoryEventDef PhobosIdentity_EffectsReturned = null!;

    static IdentityDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(IdentityDefOf));
}
