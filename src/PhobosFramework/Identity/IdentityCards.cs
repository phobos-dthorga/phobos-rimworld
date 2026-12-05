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

    static GameComponent_PhobosIdentity? Kept => Current.Game?.GetComponent<GameComponent_PhobosIdentity>();

    /// <summary>Whether this person is the colony's own: a colonist, a slave, or one of them now dead.</summary>
    public static bool Ours(Pawn pawn) => pawn.Faction == Faction.OfPlayer;

    /// <summary>Whether this person's cards may be read: always for the colony's own, else once somebody has looked through their things.</summary>
    public static bool Readable(Pawn pawn) => Ours(pawn) || Searched(pawn);

    /// <summary>Whether somebody of the colony has looked through this stranger's things.</summary>
    public static bool Searched(Pawn pawn) => Kept?.searched.Contains(pawn.thingIDNumber) == true;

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
    public static void Search(Pawn pawn, Pawn? reader)
    {
        if (Kept is not { } kept || Ours(pawn) || !kept.searched.Add(pawn.thingIDNumber)) return;
        Changed();
        foreach (PhobosIdentityCardDef kind in Kinds)
            if (kind.strangersToo && !OthersCode.Rests(kind)) OthersCode.Run(kind, () => kind.Worker.FirstRead(pawn, reader));
        int count = For(pawn).Count;
        Messages.Message("PhobosIdentity_Read".Translate((reader?.LabelShort ?? "?").Named("READER"), pawn.LabelShort.Named("NAME"), count.Named("COUNT")),
            Spot(pawn) is { Spawned: true } spot ? new LookTargets(spot) : LookTargets.Invalid, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("framework.identity-searched", pawn, pawn.Dead ? "dead" : pawn.IsPrisonerOfColony ? "prisoner" : "alive"))
            Seen.Note("framework.identity-searched", pawn, count + " cards", pawn.Dead ? "dead" : pawn.IsPrisonerOfColony ? "prisoner" : "alive");
    }

    /// <summary>For testing: forgets that anybody looked through this person's things.</summary>
    internal static bool Forget(Pawn pawn)
    {
        bool had = Kept?.searched.Remove(pawn.thingIDNumber) == true;
        Changed();
        return had;
    }

    /// <summary>
    /// This person's cards, in order, the identity card first; empty where they may not be read. Kept while the same person is shown, for
    /// <see cref="FreshTicks"/> or until <see cref="Version"/> moves; the list is the service's own, read it and let it go.
    /// </summary>
    public static IReadOnlyList<IdentityCard> For(Pawn pawn)
    {
        int now = Find.TickManager?.TicksGame ?? 0;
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

/// <summary>Whose things the colony has looked through (Framework 0.472.0, ID12), by their ID numbers; saved with the game.</summary>
public sealed class GameComponent_PhobosIdentity : GameComponent
{
    internal HashSet<int> searched = new();

    public GameComponent_PhobosIdentity(Game game) => IdentityCards.Clear();

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref searched, "PhobosIdentitySearched", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) searched ??= new HashSet<int>();
    }
}

[DefOf]
public static class IdentityDefOf
{
    public static JobDef PhobosIdentity_ReadCards = null!;
    public static PhobosIdentityCardDef PhobosIdentity_Card = null!;
    public static PhobosIdentityCardDef PhobosIdentity_Letters = null!;

    static IdentityDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(IdentityDefOf));
}
