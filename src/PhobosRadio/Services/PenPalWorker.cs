using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Identity;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// One kind of friendship by letter (Radio 0.225.0; docs/development/radio-care-mail.md, CL36 to CL39). People take it up by themselves, with anybody in the world they have met or might have; they
/// write in their own time, at a desk, of what really happened to them, and what comes of it is the game's own: moods, opinions, gifts, visits, love by the game's rules, and somebody who asks to
/// come and stay.
/// <para>Another mod's kind gives its own words, figures and thoughts in a <see cref="PenPalExtension"/>, and can change whom people write to with a worker of its own (<see cref="Partners"/>).</para>
/// <para>
/// Cost: nothing while switched off, but what was agreed before. On: once a game hour for each home a look at the pairs (a few reads each), and by chance, about once in twenty days for each
/// colonist with room for another, one search for somebody to write to. Each letter is one run of the grammar and one look at the way it goes. At most four pairs an hour are asked what is due.
/// </para>
/// </summary>
public class PenPalWorker : PhobosCorrespondenceWorker
{
    /// <summary>What is kept with a pair, by name.</summary>
    internal const string WriteAt = "writeAt", Over = "over";
    private protected const string TurnIs = "turn", How = "how", Heard = "heard", Wrote = "wrote", Brought = "event";
    /// <summary>The last letter that came, by its number, for what reading it did (Radio 0.270.0, MA12).</summary>
    private protected const string LastLetter = "lastLetter";
    const string LoveIs = "love", Hurt = "hurt", Refused = "refused", Wants = "asks", OursWrote = "oursWrote", TheirsWrote = "theirsWrote";
    /// <summary>The moments something is due at, each asked about when its time has come.</summary>
    private protected const string StepAt = "stepAt", ReadAt = "readAt", NoteAt = "noteAt";
    const string VisitAt = "visitAt", JoinAt = "joinAt", AskUntil = "askUntil", PartAt = "partAt";
    /// <summary>When two lose touch, where the one of ours whose turn it is has still not written (Radio 0.255.0, PG14).</summary>
    const string QuietAt = "quietAt";
    /// <summary>Who was away with no body and has not explained it yet, and for how many days: "ours 12" or "theirs 12" (Radio 0.636.0, the owner's card sv2-kept-letters).</summary>
    const string Silence = "silence";
    /// <summary>The shortest silence anybody explains, and how long after waking they write, in days (authored).</summary>
    const double LeastSilence = 2.0, WakesAndWrites = 1.0;
    static readonly string[] silenceKeys = { "PhobosRadioPen_Silence1", "PhobosRadioPen_Silence2", "PhobosRadioPen_Silence3", "PhobosRadioPen_Silence4" };
    static readonly string[] Agenda = { StepAt, ReadAt, NoteAt, VisitAt, JoinAt, AskUntil, PartAt, QuietAt };
    /// <summary>Moments that are only looked back at.</summary>
    const string GiftAt = "giftAt", MeetAt = "meetAt", MetAt = "metAt", InvitedUntil = "invitedUntil";
    /// <summary>Days until two who have come to live at one home no longer count as writing to each other, days between two meetings that are felt, and days to wait where nothing takes a letter (authored).</summary>
    const double PartDays = 5.0, MeetDays = 10.0;
    private protected const double TryDays = 0.25;
    /// <summary>How often somebody who could write to people they know looks for a stranger all the same (authored).</summary>
    const float StrangerChance = 0.15f;

    private protected static long Now => Find.TickManager.TicksAbs;
    private protected static long In(double days) => Now + (long)(days * GenDate.TicksPerDay);

    PenPalExtension? rules;

    /// <summary>The figures, words and thoughts of this kind.</summary>
    protected internal PenPalExtension Rules => rules ??= Def.GetModExtension<PenPalExtension>() ?? new PenPalExtension();

    private protected static PenPalTurn TurnOf(PhobosCorrespondence pair) => Enum.TryParse(pair.Fact(TurnIs), out PenPalTurn turn) ? turn : PenPalTurn.Ours;
    static PenPalLove LoveOf(PhobosCorrespondence pair) => Enum.TryParse(pair.Fact(LoveIs), out PenPalLove love) ? love : PenPalLove.None;

    /// <summary>Whether two who write are sweethearts now, for the Ties tab (Radio 0.274.0).</summary>
    public static bool Sweethearts(PhobosCorrespondence pair) => LoveOf(pair) == PenPalLove.Sweethearts;
    static PenPalEvent EventOf(PhobosCorrespondence pair) => Enum.TryParse(pair.Fact(Brought), out PenPalEvent what) ? what : PenPalEvent.News;

    /// <summary>When the soonest of what is due is due.</summary>
    private protected static void Plan(PhobosCorrespondence pair)
    {
        long next = -1;
        foreach (string name in Agenda)
            if (pair.When(name) is >= 0 and var at && (next < 0 || at < next)) next = at;
        pair.dueAt = next;
    }

    private protected static void Set(PhobosCorrespondence pair, string name, double days)
    {
        pair.SetWhen(name, In(days));
        Plan(pair);
    }

    /// <summary>Whether a moment has come; it is asked about once.</summary>
    private protected static bool Came(PhobosCorrespondence pair, string name)
    {
        if (pair.When(name) is not (>= 0 and var at) || at > Now) return false;
        pair.SetWhen(name, -1);
        return true;
    }

    /// <summary>Whether two who write by this kind are friends: whom one would call by radio, and whose talks count for the letters.</summary>
    internal virtual bool AreFriends => true;

    /// <summary>Whether two of this kind lose touch when one of ours leaves a letter unwritten too long (Radio 0.255.0, PG14).</summary>
    private protected virtual bool LosesTouch => true;

    /// <summary>Whether the next letter is one of ours to write: the colony's one, or either of two who both live with us.</summary>
    static bool OursToWrite(PhobosCorrespondence pair) => TurnOf(pair) == PenPalTurn.Ours || pair.BothOurs && TurnOf(pair) == PenPalTurn.Theirs;

    /// <summary>Whoever of ours writes next.</summary>
    static Pawn? WriterOf(PhobosCorrespondence pair) => TurnOf(pair) == PenPalTurn.Ours ? pair.ours : pair.other;

    // ---- Who ----

    public override int MostFor(Pawn pawn) => PenPalRule.MostFor(Def.mostEach, Sociable(pawn));

    /// <summary>Somebody who likes talking, or is kind, has room for one more.</summary>
    static bool Sociable(Pawn pawn) => pawn.skills?.GetSkill(SkillDefOf.Social) is { TotallyDisabled: false, passion: not Passion.None } || pawn.story?.traits?.HasTrait(TraitDefOf.Kind) == true;

    private protected static float AgeOf(Pawn pawn) => pawn.ageTracker.AgeBiologicalYearsFloat;

    /// <summary>
    /// Whom somebody of the colony's knows and could begin to write to (open to other mods' kinds): radio friends and friends from caravans, family and lovers out in the world, people who were here,
    /// and those at the colony's other homes who are dear to them. Whoever does not fit is left out afterwards. Asked seldom, and may search.
    /// </summary>
    protected virtual IEnumerable<PenPalPerson> Partners(Pawn ours, Map home)
    {
        if (RadioFriends.Of(ours) is { Friend: { } friend }) yield return new PenPalPerson(friend, "radio", 10f);
        if (RadioPenFriends.Of(ours) is { Friend: { } visitor }) yield return new PenPalPerson(visitor, "visitor", 10f);
        foreach (Pawn kin in ours.relations.RelatedPawns)
        {
            if (kin.Dead || kin.IsColonist || ours.GetMostImportantRelation(kin) is not { } relation) continue;
            bool lovers = LovePartnerRelationUtility.IsLovePartnerRelation(relation);
            if (lovers || relation.familyByBloodRelation) yield return new PenPalPerson(kin, lovers ? "partner" : "family", lovers ? 8f : 4f);
        }
        foreach (MetPerson met in PeopleMet.People)
            if (met.pawn is { } pawn) yield return new PenPalPerson(pawn, met.how, met.helper == ours ? 8f : 1f);
        foreach (MapParent other in SatelliteMail.Homes(home))
            foreach (Pawn pawn in other.Map.mapPawns.FreeColonistsSpawned)
                if (RoadLetters.Kin(ours, pawn) is not LetterKin.None and var kin) yield return new PenPalPerson(pawn, "ours", kin == LetterKin.Friend ? 4f : 8f);
    }

    /// <summary>Somebody who has answered a notice for friends by letter: one of the game's own people of a faction that can be written to, and made only where there is none.</summary>
    Pawn? Stranger(Pawn ours, Map home)
    {
        if (AgeOf(ours) < PenPalRule.LoveAge) return null;
        List<Faction> factions = Find.FactionManager.AllFactionsListForReading.Where(static faction => faction is { IsPlayer: false, Hidden: false, temporary: false, defeated: false, def.humanlikeFaction: true }).ToList();
        // Most answer from people the colony is at peace with; some from the others, where somebody between them passes letters on.
        if (!factions.TryRandomElementByWeight(static faction => faction.HostileTo(Faction.OfPlayer) ? 0.25f : 1f, out Faction faction) || !Reached(faction, home)) return null;
        // Looked for among a few of the world's people, however many the game keeps.
        Pawn? known = Find.WorldPawns.AllPawnsAlive.Where(pawn => pawn.Faction == faction && pawn.RaceProps.Humanlike && pawn.DevelopmentalStage.Adult()).Take(12).Where(pawn => Fits(ours, pawn, home, family: false, stranger: true)).RandomElementWithFallback();
        if (known != null || FactionDoctors.MakePerson(faction, null) is not { } made) return known;
        // Kept for as long as the two write, and not for ever.
        Find.WorldPawns.ForcefullyKeptPawns.Remove(made);
        return Fits(ours, made, home, family: false, stranger: true) ? made : null;
    }

    static bool Reached(Faction faction, Map home) => Find.WorldObjects.Settlements.Any(town => town.Faction is { IsPlayer: false } of && (of == faction || !of.HostileTo(faction)) && SpacePath.InView(town.Tile, home.Tile) && MailPlaces.Passes(town));

    /// <summary>Whether these two may begin, and letters could go between them.</summary>
    bool Fits(Pawn ours, Pawn other, Map home, bool family, bool stranger)
    {
        if (Persons.Same(other, ours) || Persons.LeftBehind(other) || other.Dead || other.Destroyed || !other.RaceProps.Humanlike || other.DevelopmentalStage.Baby() || other.relations == null || PenPals.Stopped(ours, other)) return false;
        if (!PenPalRule.Fits(AgeOf(ours), AgeOf(other), family, stranger)) return false;
        int oursAlready = 0;
        foreach ((PhobosCorrespondence pair, _) in PenPals.All)
        {
            if (pair.AreBoth(ours, other)) return false;
            if (pair.IsOther(other) && !pair.BothOurs) oursAlready++;
        }
        // A few of ours at most for each far person (PG14): the owner's colony had ten writing to one.
        if (!other.IsColonist && !PenPalRule.RoomForOneMore(oursAlready))
        {
            if (Seen.Wants("radio.pen-shared", ours)) Seen.Note("radio.pen-shared", ours, other.LabelShort, null, new[] { new KeyValuePair<string, double>("ours", oursAlready) });
            return false;
        }
        if (other.IsColonist) return RadioCarrier.HomeOf(other) is { } there && there != home && Correspondences.May(Def, other, outsider: false);
        return other.Faction is { IsPlayer: false, Hidden: false, temporary: false, defeated: false } faction && ComesHere.MayVisit(other) && !PawnUtility.IsFactionLeader(other) && !FactionDoctors.IsCounsellor(other)
            && PhobosMail.SenderOf(WorldPost.KeyOf(other)) is not { blocked: true } && Reached(faction, home);
    }

    /// <summary>Where somebody out in the world lives, as far as anybody can say: the nearest of their people's towns.</summary>
    private protected static Settlement? PlaceOf(Pawn far, Map home) => Find.WorldObjects.Settlements.Where(town => town.Faction == far.Faction).OrderBy(town => SpacePath.Apart(home.Tile, town.Tile)).FirstOrDefault();

    // ---- The look ----

    public override void Look(Map home)
    {
        foreach (PhobosCorrespondence pair in Correspondences.All.ToList())
        {
            if (pair.def != Def) continue;
            if (RadioCarrier.HomeOf(pair.ours) == home)
            {
                Together(pair, home);
                // Older saves, and pairs that came to be by another way: whoever is to write has a while, from now.
                if (LosesTouch && OursToWrite(pair) && pair.When(QuietAt) < 0) Set(pair, QuietAt, PenPalRule.QuietDays);
            }
            else if (pair.ours is { Spawned: false }) Calls(pair);
        }
        if (!SatelliteMail.HasStation(home)) return;
        List<Pawn> people = Persons.Once(home.mapPawns.FreeColonistsSpawned).Where(pawn => !pawn.DevelopmentalStage.Baby() && pawn.relations != null && Correspondences.May(Def, pawn, outsider: false) && Correspondences.HasRoom(Def, pawn)).ToList();
        if (Rand.Chance((float)PenPalRule.SeekChance(people.Count, Correspondences.Share))) Seek(people.RandomElement(), home);
    }

    /// <summary>One of the colony's looks for somebody to write to, and begins where there is somebody.</summary>
    internal virtual PhobosCorrespondence? Seek(Pawn ours, Map home)
    {
        bool outside = Correspondences.May(Def, ours, outsider: true);
        List<PenPalPerson> people = Partners(ours, home).Where(person => (outside || person.Pawn.IsColonist) && Fits(ours, person.Pawn, home, person.How is "family" or "partner", stranger: false)).ToList();
        if (outside && Rules.strangers && (people.Count == 0 || Rand.Chance(StrangerChance)) && Stranger(ours, home) is { } stranger) return Begin(ours, new PenPalPerson(stranger, "stranger", 1f), home);
        return people.Count == 0 ? null : Begin(ours, people.RandomElementByWeight(static person => Math.Max(0.01f, person.Weight)), home);
    }

    internal PhobosCorrespondence? Begin(Pawn ours, PenPalPerson with, Map home)
    {
        Pawn other = with.Pawn;
        if (Correspondences.Begin(Def, ours, other, keepOther: !other.IsColonist) is not { } pair) return null;
        pair.place = other.IsColonist ? null : PlaceOf(other, home);
        pair.SetFact(How, with.How);
        pair.SetWhen(WriteAt, Now);
        if (LosesTouch) Set(pair, QuietAt, PenPalRule.QuietDays);
        Correspondences.Closer(pair, PenPalRule.FirstTrust(with.How, RadioFriends.Of(ours) is { } held && held.Friend == other ? RadioFriends.Stage(held.Hours) : 0));
        if (Lovers(ours, other)) pair.SetFact(LoveIs, PenPalLove.Sweethearts.ToString());
        string text = (with.How == "stranger" ? "PhobosRadioPen_BeganStranger" : "PhobosRadioPen_Began").Translate(ours.LabelShortCap.Named("OURS"), pair.otherName.Named("OTHER"), WhereOf(pair).Named("PLACE")).Resolve();
        Messages.Message(text, ours, MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.Friend, text);
        if (Seen.Wants("radio.pen-began", ours, with.How)) Seen.Note("radio.pen-began", ours, pair.otherName + ", " + WhereOf(pair), with.How);
        return pair;
    }

    /// <summary>Where the other is, in words: their town and people, or the colony's other home.</summary>
    static string WhereOf(PhobosCorrespondence pair) => pair.BothOurs ? RadioCarrier.HomeOf(pair.other)?.Parent.LabelCap ?? "?"
        : pair.place is { Destroyed: false } place ? place.LabelCap + (pair.other?.Faction is { } faction ? ", " + faction.Name : "") : pair.other?.Faction?.Name ?? "?";

    // ---- One of the colony's writes ----

    /// <summary>Whether it is this one's turn, and they may and can. Cheap: whether anything would take the letter is asked by whoever sends them to write it.</summary>
    internal bool WritesNow(PhobosCorrespondence pair, Pawn writer)
    {
        if (pair.def != Def || pair is not { ours: { } ours, other: { } other } || pair.When(WriteAt) > Now) return false;
        PenPalTurn turn = TurnOf(pair);
        if (!(pair.IsOurs(writer) && turn == PenPalTurn.Ours) && !(pair.IsOther(writer) && pair.BothOurs && turn == PenPalTurn.Theirs)) return false;
        return !Near(ours, other) && Correspondences.May(Def, writer, outsider: !pair.BothOurs);
    }

    /// <summary>They are at one place now, and have no need of letters.</summary>
    private protected static bool Near(Pawn one, Pawn other) => one.MapHeld != null && one.MapHeld == other.MapHeld || one.GetCaravan() is { } caravan && caravan == other.GetCaravan();

    /// <summary>Whether something would take the letter now. Where nothing would, it is asked again only after some hours.</summary>
    internal bool WouldGo(PhobosCorrespondence pair, Pawn writer)
    {
        if (MailCarriers.For(pair, pair.IsOurs(writer), Rules.kilobytes, out _) != null) return true;
        pair.SetWhen(WriteAt, In(TryDays));
        return false;
    }

    /// <summary>It is written, and goes. False where nothing takes it after all: it is written again later.</summary>
    internal virtual bool Written(PhobosCorrespondence pair, Pawn writer)
    {
        if (!WritesNow(pair, writer) || pair is not { ours: { } ours, other: { } other } || Rules.words is not { } words) return false;
        bool fromOurs = pair.IsOurs(writer);
        Pawn reader = fromOurs ? other : ours;
        PenPalStory story = Loss(writer, pair.told) ?? PenPalLetters.StoryOf(writer, reader, Rules, pair.told);
        string text = PenPalLetters.Write(words, FactsOf(pair, writer, reader, fromOurs, story, PenPalEvent.News), PenPalLetters.Ours);
        // Radio 0.271.0: what went with the colony's last letter is thanked for first.
        string thanks = fromOurs ? "" : MailAnswers.GiftThanks(pair);
        if (thanks.Length > 0) text = thanks + " " + text;
        string silence = Explains(pair, fromOurs);
        if (silence.Length > 0) text = silence + "\n\n" + text;
        string heard = pair.Fact(Heard);
        // What its reader is told by it stands before it goes: a carrier may hand it over at once.
        pair.SetFact(Heard, story.Topic);
        if (!Sends(pair, Compose(pair, writer, reader, PenPalEvent.News, text), fromOurs))
        {
            pair.SetFact(Heard, heard);
            pair.SetWhen(WriteAt, In(TryDays));
            return false;
        }
        if (story.Mark.Length > 0) pair.told.Add(story.Mark);
        if (thanks.Length > 0) MailAnswers.Thanked(pair);
        if (silence.Length > 0) Explained(pair, writer);
        pair.SetFact(Wrote, text);
        pair.SetFact(fromOurs ? OursWrote : TheirsWrote, "yes");
        if (Seen.Wants("radio.pen-wrote", writer, story.Topic)) Seen.Note("radio.pen-wrote", writer, "to " + reader.LabelShort + ": " + text, story.Topic);
        return true;
    }

    /// <summary>Hands a letter to whatever takes it. Nothing has changed where nothing does.</summary>
    private protected static bool Sends(PhobosCorrespondence pair, PhobosMessage letter, bool fromOurs)
    {
        (string turn, long step) = (pair.Fact(TurnIs), pair.When(StepAt));
        pair.SetFact(TurnIs, PenPalRule.Sent(TurnOf(pair)).ToString());
        Set(pair, StepAt, PenPalRule.GiveUpDays);
        if (MailCarriers.Send(pair, letter, fromOurs))
        {
            pair.SetWhen(QuietAt, -1);
            Plan(pair);
            return true;
        }
        pair.SetFact(TurnIs, turn);
        pair.SetWhen(StepAt, step);
        Plan(pair);
        return false;
    }

    /// <summary>Somebody they lost lately, which they write of before anything else, once.</summary>
    static PenPalStory? Loss(Pawn writer, ICollection<string> told)
    {
        if (MindCare.WorstMemory(writer) is not { } worst || CareRulesDef.Current.SortOf(worst.def) != CareSort.Loss) return null;
        string mark = "loss:" + worst.def.defName + ":" + (worst.otherPawn is { } lost ? Persons.TextOf(lost) : "");
        return told.Contains(mark) ? null : new PenPalStory(PenPalStory.Loss, Whom: worst.otherPawn?.LabelShort ?? "", Mark: mark);
    }

    PenPalFacts FactsOf(PhobosCorrespondence pair, Pawn writer, Pawn reader, bool fromOurs, PenPalStory story, PenPalEvent what)
    {
        string heard = pair.Fact(Heard);
        WorldObject? at = RadioCarrier.HomeOf(writer)?.Parent ?? pair.place ?? RadioCarrier.HomeOf(reader)?.Parent;
        PenPalMood mood = MindCare.Low(writer) ? PenPalMood.Low : writer.needs?.mood is { CurLevel: > 0.7f } ? PenPalMood.Good : PenPalMood.Fair;
        string news = what == PenPalEvent.News && !fromOurs && at != null && writer.Faction is { IsPlayer: false } faction ? NewsOf(faction, at.Tile) : RadioWorldNews.Everyday().Text;
        return new PenPalFacts(reader.LabelShort, writer.LabelShortCap, at?.LabelCap ?? "?", at == null ? "" : PenPalLetters.SeasonAt(at.Tile), pair.Fact(How), pair.Fact(fromOurs ? OursWrote : TheirsWrote).Length == 0,
            Math.Min(pair.Stage, PenPalRule.Dearest), LoveOf(pair), mood, heard.Length == 0 ? "none" : heard, story, what, news);
    }

    /// <summary>What is said where they live: now and then of trouble near them, where there is some; else everyday news.</summary>
    static string NewsOf(Faction faction, PlanetTile tile)
    {
        Pawn? nobody = null;
        return (Rand.Chance(0.3f) ? RadioFriends.FriendNews(ref nobody, faction, tile) : RadioWorldNews.Everyday()).Text;
    }

    PhobosMessage Compose(PhobosCorrespondence pair, Pawn writer, Pawn reader, PenPalEvent what, string words) =>
        Compose(pair, writer, ("PhobosRadioPen_Subject" + what).Translate(writer.LabelShortCap.Named("WRITER"), reader.LabelShort.Named("READER")).Resolve(), words);

    private protected PhobosMessage Compose(PhobosCorrespondence pair, Pawn writer, string subject, string words)
    {
        string key = WorldPost.KeyOf(writer);
        var letter = new PhobosMessage(Rules.mail, MailGrade.Routine, subject, words) { signed = writer.LabelShortCap }.Weigh();
        if (writer.IsColonist) return OwnPost.From(letter, key, writer.LabelShortCap);
        if (pair.place is { Destroyed: false } place) letter.From(place);
        (letter.sender, letter.from, letter.fromWhere) = (key, writer.LabelShortCap, WhereOf(pair));
        (letter.stamp, letter.stampColour) = (writer.Faction?.def, writer.Faction?.Color ?? Color.grey);
        // No stranger to the colony; but whoever the player has shut out stays out.
        if (PhobosMail.SenderOf(key) is not { blocked: true }) PhobosMail.Know(key, letter.from);
        return letter;
    }

    // ---- What is due ----

    public override void Due(PhobosCorrespondence pair)
    {
        if (Came(pair, ReadAt)) Reads(pair);
        if (Came(pair, VisitAt)) Visits(pair);
        if (Came(pair, JoinAt)) Joins(pair);
        if (Came(pair, AskUntil)) Answer(pair, yes: false, unsaid: true);
        if (Came(pair, StepAt)) Step(pair);
        if (Came(pair, QuietAt) && LosesTouch && OursToWrite(pair) && LoseTouch(pair)) return;
        if (Came(pair, PartAt) && pair is { ours: { } ours, other: { } other, BothOurs: true } && Near(ours, other))
        {
            pair.SetFact(Over, "together");
            Correspondences.End(pair);
            return;
        }
        Plan(pair);
    }

    void Step(PhobosCorrespondence pair)
    {
        if (TurnOf(pair) is PenPalTurn.OursOnTheWay or PenPalTurn.TheirsOnTheWay) WritesAgain(pair);
        else if (TurnOf(pair) == PenPalTurn.Theirs && !pair.BothOurs && !(Def.On && FarWrites(pair)))
            // Nothing takes it now; or it is switched off, and whoever is out there waits to write as well.
            Set(pair, StepAt, Def.On ? 2 * TryDays : 1.0);
    }

    /// <summary>What was under way will not arrive: whoever wrote it writes again.</summary>
    static void WritesAgain(PhobosCorrespondence pair)
    {
        PenPalTurn turn = PenPalRule.Lost(TurnOf(pair));
        pair.SetFact(TurnIs, turn.ToString());
        pair.SetWhen(WriteAt, Now);
        pair.SetWhen(StepAt, turn == PenPalTurn.Theirs && !pair.BothOurs ? In(TryDays) : -1);
        if (OursToWrite(pair) && pair.def?.Worker is PenPalWorker { LosesTouch: true }) pair.SetWhen(QuietAt, In(PenPalRule.QuietDays));
        Plan(pair);
    }

    public override void Lost(PhobosCorrespondence pair, bool fromOurs)
    {
        if (TurnOf(pair) == (fromOurs ? PenPalTurn.OursOnTheWay : PenPalTurn.TheirsOnTheWay)) WritesAgain(pair);
    }

    // ---- Somebody out in the world writes ----

    PenPalNow NowOf(PhobosCorrespondence pair, Pawn ours, Pawn other, Map home)
    {
        bool way = other.Faction is { } faction && !faction.HostileTo(Faction.OfPlayer) && ComesHere.MayVisit(other) && pair.place is { Destroyed: false } place
            && WorldPlaces.TilesApart(place.Tile, home.Tile) <= PenPalRule.VisitTiles && Find.WorldReachability.CanReach(place.Tile, home.Tile);
        bool asks = Rules.joins && pair.Fact(Wants).Length == 0 && ComesHere.MayStay(other) && AgeOf(other) >= PenPalRule.LoveAge;
        return new PenPalNow(Math.Min(pair.Stage, PenPalRule.Dearest), pair.Fact(Heard) == PenPalStory.Loss, pair.Fact(Hurt).Length > 0, way, asks, ours.relations.CompatibilityWith(other), pair.DaysSince(GiftAt), pair.DaysSince(MeetAt),
            PenPals.DaysSinceAsked);
    }

    /// <summary>They answer. False where nothing takes it now, or nobody is at home to have it.</summary>
    private protected virtual bool FarWrites(PhobosCorrespondence pair)
    {
        if (pair is not { ours: { } ours, other: { Spawned: false } other } || RadioCarrier.HomeOf(ours) is not { } home || Rules.words is not { } words) return false;
        if (pair.place is not { Destroyed: false } at || at.Faction != other.Faction) pair.place = PlaceOf(other, home);
        if (MailCarriers.For(pair, false, Rules.kilobytes, out _) == null) return false;
        PenPalEvent what = pair.Fact(Refused).Length > 0 ? PenPalEvent.Refused : PenPalRule.Event(NowOf(pair, ours, other, home), Rand.Value);
        // Nobody begins with a quarrel, and nothing comes where there is nothing to send.
        if (what == PenPalEvent.Gift && Rules.gifts.Count == 0 || what == PenPalEvent.Quarrel && pair.Fact(TheirsWrote).Length == 0) what = PenPalEvent.News;
        Grows(pair, ours, other);
        pair.SetFact(Brought, what.ToString());
        if (!Sends(pair, Compose(pair, other, ours, what, TheirWords(pair, ours, other, what, words)), false)) return false;
        pair.SetFact(Refused, "");
        pair.SetFact(TheirsWrote, "yes");
        if (Explains(pair, fromOurs: false).Length > 0) Explained(pair, other);
        return true;
    }

    // ---- Back from a stack (Radio 0.636.0) ----

    /// <summary>Whether whoever was away explains it. Two who cannot stand each other do not.</summary>
    private protected virtual bool ExplainsSilence => true;

    public override void Woke(PhobosCorrespondence pair, bool ours, long since)
    {
        double days = (Now - since) / (double)GenDate.TicksPerDay;
        if (!ExplainsSilence || days < LeastSilence) return;
        pair.SetFact(Silence, (ours ? "ours " : "theirs ") + ((int)Math.Round(days)).ToString(System.Globalization.CultureInfo.InvariantCulture));
        // Whoever was away writes first, unless a letter is on its way already: then it goes in their next.
        if (TurnOf(pair) is PenPalTurn.OursOnTheWay or PenPalTurn.TheirsOnTheWay) return;
        pair.SetFact(TurnIs, (ours ? PenPalTurn.Ours : PenPalTurn.Theirs).ToString());
        pair.SetWhen(WriteAt, In(WakesAndWrites));
        pair.SetWhen(StepAt, ours || pair.BothOurs ? -1 : In(WakesAndWrites));
        if (LosesTouch && OursToWrite(pair)) pair.SetWhen(QuietAt, In(PenPalRule.QuietDays));
        Plan(pair);
    }

    /// <summary>What a letter begins with where its writer was away with no body: that they were silent, and why; "" otherwise. The same words until it has gone.</summary>
    static string Explains(PhobosCorrespondence pair, bool fromOurs)
    {
        string[] said = pair.Fact(Silence).Split(' ');
        if (said.Length != 2 || said[0] == "ours" != fromOurs || !int.TryParse(said[1], out int days)) return "";
        return silenceKeys[(pair.id + days) % silenceKeys.Length].Translate(days.Named("DAYS")).Resolve();
    }

    static void Explained(PhobosCorrespondence pair, Pawn writer)
    {
        if (Seen.Wants("radio.pen-silence", writer) && pair.Fact(Silence).Split(' ') is { Length: 2 } said && int.TryParse(said[1], out int days))
            Seen.Note("radio.pen-silence", writer, pair.Fact(Silence) + " days", values: new[] { new KeyValuePair<string, double>("days", days) });
        pair.SetFact(Silence, "");
    }

    string TheirWords(PhobosCorrespondence pair, Pawn ours, Pawn other, PenPalEvent what, RulePackDef words) =>
        WithOurs(pair, ours, (Explains(pair, fromOurs: false) is { Length: > 0 } silence ? silence + "\n\n" : "") + PenPalLetters.Write(words, FactsOf(pair, other, ours, false, new PenPalStory(PenPalStory.Quiet), what), PenPalLetters.Theirs));

    /// <summary>Their letter, and under it the one it answers, so that one message holds both.</summary>
    private protected static string WithOurs(PhobosCorrespondence pair, Pawn ours, string text)
    {
        string wrote = pair.Fact(Wrote);
        return wrote.Length == 0 ? text : text + "\n\n" + "PhobosRadioPen_Quoted".Translate(ours.LabelShortCap.Named("OURS")).Resolve() + "\n" + wrote;
    }

    // ---- More than friends (CL39) ----

    /// <summary>Whether these two may be more than friends: our own rule first (both 18 or more, and no counsellor), and then whatever the game says.</summary>
    internal static bool MayLove(Pawn one, Pawn other)
    {
        if (!PenPalRule.MayLove(AgeOf(one), AgeOf(other), Counsels(one, other)) || !one.DevelopmentalStage.Adult() || !other.DevelopmentalStage.Adult()) return false;
        foreach (PawnRelationDef relation in one.GetRelations(other))
            if (relation.familyByBloodRelation) return false;
        return Free(one, other) && Free(other, one) && RelationsUtility.RomanceEligible(one, initiator: false, forOpinionExplanation: true) && RelationsUtility.RomanceEligible(other, initiator: false, forOpinionExplanation: true);
    }

    /// <summary>Whether they are the game's own couple already, and both grown up by our own rule.</summary>
    static bool Lovers(Pawn one, Pawn other) => AgeOf(one) >= PenPalRule.LoveAge && AgeOf(other) >= PenPalRule.LoveAge && LovePartnerRelationUtility.LovePartnerRelationExists(one, other);

    /// <summary>Whether one of them answers, or has answered, for the other's mind.</summary>
    static bool Counsels(Pawn one, Pawn other)
    {
        PhobosCorrespondenceDef counselling = CareDefOf.PhobosRadio_Counselling;
        return Correspondences.Between(counselling, one, other) != null || Correspondences.Between(counselling, other, one) != null || FactionDoctors.IsCounsellor(one) || FactionDoctors.IsCounsellor(other);
    }

    /// <summary>Whoever has a partner already falls for nobody else by letter, unless what they believe in has room for more than one.</summary>
    static bool Free(Pawn pawn, Pawn other) => LovePartnerRelationUtility.ExistingLovePartner(pawn, allowDead: false) is not { } partner || partner == other
        || pawn.Ideo != null && new HistoryEvent(pawn.GetHistoryEventForLoveRelationCountPlusOne(), pawn.Named(HistoryEventArgsNames.Doer)).DoerWillingToDo();

    /// <summary>One more letter between two who may love: by the game's own chance between them, the smaller of the two ways.</summary>
    void Grows(PhobosCorrespondence pair, Pawn ours, Pawn other)
    {
        PenPalLove was = LoveOf(pair);
        bool already = Lovers(ours, other), may = !already && Rules.love && MayLove(ours, other);
        double chance = may ? Math.Min(InteractionWorker_RomanceAttempt.SuccessChance(ours, other), InteractionWorker_RomanceAttempt.SuccessChance(other, ours)) : 0.0;
        PenPalLove now = already ? PenPalLove.Sweethearts : PenPalRule.Love(was, may, pair.Stage, chance, Rand.Value);
        if (now == was) return;
        pair.SetFact(LoveIs, now.ToString());
        if (now > was && Seen.Wants("radio.pen-love", ours, now.ToString())) Seen.Note("radio.pen-love", ours, pair.otherName, now.ToString(), new[] { new KeyValuePair<string, double>("chance", chance) });
    }

    // ---- It is there ----

    public override void Arrived(PhobosCorrespondence pair, PhobosMessage? letter, bool fromOurs, Map? home)
    {
        pair.SetFact(TurnIs, PenPalRule.Read(fromOurs).ToString());
        pair.SetWhen(StepAt, -1);
        if (letter == null || home == null)
        {
            // Out there, somebody has it. They answer in their own time.
            Set(pair, StepAt, AnswerIn);
            return;
        }
        double answer = AnswerIn;
        pair.SetWhen(WriteAt, In(answer));
        if (LosesTouch) pair.SetWhen(QuietAt, In(answer + PenPalRule.QuietDays));
        PenPalEvent what = pair.BothOurs ? PenPalEvent.News : EventOf(pair);
        Correspondences.Exchanged(pair);
        Brings(pair, letter, what, home);
        // Radio 0.302.0 (MA45): a game by mail carries its moves.
        GamesByMail.Move(pair, letter, fromOurs, home);
        bool kept = PhobosMail.Deliver(letter, loud: what == PenPalEvent.Joins);
        // Radio 0.270.0 (MA12): what reading it does is added under it, when it is read.
        pair.SetFact(LastLetter, kept ? letter.id.ToString(System.Globalization.CultureInfo.InvariantCulture) : "");
        if (what == PenPalEvent.Joins)
        {
            // Thrown away unread, it is answered by nobody, and they do not ask again.
            pair.SetFact(Wants, kept ? letter.id.ToString() : "unread");
            if (!kept) pair.SetWhen(AskUntil, -1);
        }
        if (Rules.mail is { } mail) PhobosMail.KeepLast(mail, letter.data, PenPalRule.LettersKept);
        if (Seen.Wants("radio.pen-letter", pair.ours, what.ToString()))
            Seen.Note("radio.pen-letter", pair.ours, letter.from + ", " + pair.StageLabel + ": " + letter.words + " (" + MailRoutes.Text(letter.marks) + ")", what.ToString(), new[] { new KeyValuePair<string, double>("trust", pair.trust) });
        pair.SetFact(Brought, what.ToString());
        // What ours answer is what it brought; between two of our own it is what was told.
        if (!pair.BothOurs) pair.SetFact(Heard, what.ToString().ToLowerInvariant());
        Reads(pair);
        Plan(pair);
    }

    private protected double AnswerIn => PenPalRule.AnswerDays(Rules.answerDays.min, Rules.answerDays.max, Rand.Value, 1f);

    /// <summary>What comes with a letter or of it is settled, and said beside it in plain words.</summary>
    void Brings(PhobosCorrespondence pair, PhobosMessage letter, PenPalEvent what, Map home)
    {
        NamedArgument other = pair.otherName.Named("OTHER"), ours = (pair.ours?.LabelShortCap ?? "?").Named("OURS");
        switch (what)
        {
            case PenPalEvent.Gift when Rules.gifts.Count > 0:
                pair.SetWhen(GiftAt, Now);
                ThingDefCountRangeClass gift = Rules.gifts.RandomElement();
                int count = gift.countRange.RandomInRange;
                letter.thing = WorldPost.Bring(home, gift.thingDef, count);
                // Radio 0.270.0 (MA11): what came with it is a result, no longer a note.
                letter.results.Add(new MailResult(RadioResultDefOf.PhobosRadioResult_Came, count, WorldPost.Amount(gift.thingDef, count), home.Parent, count));
                break;
            case PenPalEvent.Invites:
                pair.SetWhen(MeetAt, Now);
                pair.SetWhen(InvitedUntil, In(Rules.invitedDays));
                letter.note = "PhobosRadioPen_NoteInvites".Translate(ours, (pair.place?.LabelCap ?? "?").Named("PLACE"), ((int)Rules.invitedDays).Named("DAYS")).Resolve();
                break;
            case PenPalEvent.Visits:
                pair.SetWhen(MeetAt, Now);
                pair.SetWhen(VisitAt, In(Rules.visitDays.RandomInRange));
                letter.note = "PhobosRadioPen_NoteVisits".Translate(other, Mathf.CeilToInt(Rules.visitDays.max).Named("DAYS")).Resolve();
                break;
            case PenPalEvent.Joins when pair.other is { } asks:
                PenPals.Asked();
                pair.SetWhen(AskUntil, In(Rules.askedDays));
                IEnumerable<string> best = asks.skills?.skills.Where(static skill => !skill.TotallyDisabled).OrderByDescending(static skill => skill.Level).Take(3).Select(static skill => skill.def.label + " " + skill.Level) ?? Enumerable.Empty<string>();
                letter.note = "PhobosRadioPen_NoteJoins".Translate(other, asks.ageTracker.AgeBiologicalYears.Named("AGE"), best.ToCommaList().Named("SKILLS"), ((int)Rules.askedDays).Named("DAYS")).Resolve();
                break;
            case PenPalEvent.Parts:
                letter.note = "PhobosRadioPen_NoteParts".Translate(other, ours).Resolve();
                break;
        }
        letter.results.Add(new MailResult(PhobosMailResultDefOf.PhobosMailResult_Trust, pair.Stage,
            "PhobosRadioPen_ResultStage".Translate(ours, other, StandText(pair).Named("STAGE"), pair.exchanges.Named("COUNT")).Resolve(), pair.place));
    }

    // ---- It is read ----

    /// <summary>Whoever it is for reads it: at once at home, and when they are back where they are away.</summary>
    private protected virtual void Reads(PhobosCorrespondence pair)
    {
        if (pair is not { ours: { } ours, other: { } other }) return;
        (Pawn reader, Pawn writer) = pair.BothOurs && TurnOf(pair) == PenPalTurn.Theirs ? (other, ours) : (ours, other);
        if (pair.OneIsBorrowed || RadioCarrier.HomeOf(reader) == null)
        {
            pair.SetWhen(ReadAt, In(TryDays));
            return;
        }
        PenPalEvent what = EventOf(pair);
        PhobosMessage? read = int.TryParse(pair.Fact(LastLetter), out int id) ? PhobosMail.WithId(id) : null;
        if (what is PenPalEvent.Quarrel or PenPalEvent.Parts) Feels(reader, Rules.quarrelThought, what == PenPalEvent.Parts ? 1 : 0, writer, read);
        else
        {
            Feels(reader, Rules.letterThought, PenPalRule.MoodStage(pair.Stage, LoveOf(pair)), writer, read);
            if (what == PenPalEvent.Comfort) Feels(reader, Rules.comfortThought, 0, writer, read);
            Feels(reader, Rules.opinionThought, 0, writer, read);
            Feels(writer, Rules.opinionThought, 0, reader, read);
            if (!pair.BothOurs) RadioFriends.Wrote(reader, writer, PenPalRule.HoursPerLetter);
        }
        switch (what)
        {
            case PenPalEvent.Quarrel:
                pair.SetFact(Hurt, "yes");
                Correspondences.Closer(pair, -PenPalRule.QuarrelTrust);
                Feels(reader, Rules.quarrelOpinion, 0, writer);
                Feels(writer, Rules.quarrelOpinion, 0, reader);
                break;
            case PenPalEvent.MakesUp:
                pair.SetFact(Hurt, "");
                Forgives(reader, writer);
                Forgives(writer, reader);
                break;
            case PenPalEvent.Parts when !GoesOnAs(pair, reader):
                pair.SetFact(Over, "parted");
                Correspondences.End(pair);
                break;
        }
    }

    /// <summary>Some who have said that they will not write again cannot leave it at that: from then on they write to have the last word (CL40).</summary>
    bool GoesOnAs(PhobosCorrespondence pair, Pawn reader)
    {
        if (Rules.fallsTo is not { Worker: PenPalWorker worker } def || pair.Stage < 1 || !Rand.Chance(PenPalRule.LastWordChance) || !Correspondences.May(def, reader, outsider: !pair.BothOurs) || !Correspondences.Become(pair, def)) return false;
        worker.Takes(pair);
        return true;
    }

    internal void Takes(PhobosCorrespondence pair) => Taken(pair);

    /// <summary>Two who wrote by another kind write by this one from now on.</summary>
    private protected virtual void Taken(PhobosCorrespondence pair)
    {
        pair.SetFact(Brought, "");
        pair.SetFact(Hurt, "");
        pair.SetFact(Heard, "");
    }

    /// <param name="letter">The letter that did it: its mood or opinion is added under it as a result (Radio 0.270.0, MA11 and MA12).</param>
    private protected static void Feels(Pawn pawn, ThoughtDef? thought, int stage, Pawn about, PhobosMessage? letter = null)
    {
        if (thought == null || pawn.needs?.mood?.thoughts?.memories is not { } memories) return;
        int at = Math.Clamp(stage, 0, thought.stages.Count - 1);
        memories.TryGainMemory(ThoughtMaker.MakeThought(thought, at), about);
        if (letter == null || at < 0 || thought.stages[at] is not { } felt) return;
        if (felt.baseMoodEffect != 0f)
            PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Mood, felt.baseMoodEffect, pawn.LabelShortCap, pawn.MapHeld?.Parent, 1, thought.durationDays));
        else if (felt.baseOpinionOffset != 0f)
            PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Opinion, felt.baseOpinionOffset,
                "PhobosRadioPen_ResultOpinion".Translate(pawn.LabelShortCap.Named("WHO"), about.LabelShortCap.Named("OF")).Resolve(), pawn.MapHeld?.Parent));
    }

    void Forgives(Pawn pawn, Pawn other)
    {
        if (Rules.quarrelOpinion != null) pawn.needs?.mood?.thoughts?.memories?.RemoveMemoriesOfDefWhereOtherPawnIs(Rules.quarrelOpinion, other);
    }

    // ---- They lose touch (PG14) ----

    /// <summary>
    /// One of ours has left a letter unwritten for <see cref="PenPalRule.QuietDays"/>, and the two lose touch: the pair ends, so it no longer
    /// holds a place another could have. Never while the writer is away from home: then it is asked again after some hours. True where it ended.
    /// </summary>
    bool LoseTouch(PhobosCorrespondence pair)
    {
        if (WriterOf(pair) is not { } writer || pair.OneIsBorrowed || RadioCarrier.HomeOf(writer) == null)
        {
            Set(pair, QuietAt, TryDays);
            return false;
        }
        string text = "PhobosRadioPen_LostTouch".Translate(writer.LabelShortCap.Named("OURS"), (pair.IsOurs(writer) ? pair.otherName : pair.ours?.LabelShort ?? "?").Named("OTHER"),
            ((int)PenPalRule.QuietDays).Named("DAYS")).Resolve();
        RadioLog.Add(RadioLogKind.Friend, text);
        if (Seen.Wants("radio.pen-over", writer, "quiet")) Seen.Note("radio.pen-over", writer, pair.otherName, "quiet");
        pair.SetFact(Over, "quiet");
        Correspondences.End(pair);
        return true;
    }

    // ---- They meet (CL38, CL39) ----

    /// <summary>Whether the two are at this home now: then they have met, and two who both live here have no more need of letters.</summary>
    void Together(PhobosCorrespondence pair, Map home)
    {
        if (pair is not { ours: { Spawned: true } ours, other: { Spawned: true } other } || other.Map != home) return;
        Meets(pair, ours, other);
        if (pair.BothOurs && pair.When(PartAt) < 0) Set(pair, PartAt, PartDays);
    }

    /// <summary>Whether one of the colony's has come with a caravan to the town their friend lives in.</summary>
    void Calls(PhobosCorrespondence pair)
    {
        if (pair is { ours: { } ours, other: { Dead: false } other, BothOurs: false, place: Settlement { Destroyed: false } town } && town.Faction == other.Faction && ours.GetCaravan() is { IsPlayerControlled: true } caravan
            && caravan.Tile == town.Tile && CaravanVisitUtility.SettlementVisitedNow(caravan) == town && ComesHere.MayVisit(other)) Meets(pair, ours, other);
    }

    /// <summary>They see each other, which is worth more than any letter; and two sweethearts are lovers from then on, as the game has them.</summary>
    void Meets(PhobosCorrespondence pair, Pawn ours, Pawn other)
    {
        if (pair.DaysSince(MetAt) < MeetDays) return;
        bool expected = pair.When(InvitedUntil) >= Now || pair.DaysSince(MeetAt) < MeetDays;
        pair.SetWhen(MetAt, Now);
        pair.SetWhen(InvitedUntil, -1);
        foreach ((Pawn one, Pawn two) in new[] { (ours, other), (other, ours) })
        {
            Feels(one, Rules.metThought, expected ? 1 : 0, two);
            Feels(one, Rules.opinionThought, 0, two);
        }
        Correspondences.Closer(pair, PenPalRule.MeetingTrust);
        bool lovers = Rules.love && LoveOf(pair) == PenPalLove.Sweethearts && !LovePartnerRelationUtility.LovePartnerRelationExists(ours, other) && MayLove(ours, other);
        if (lovers) BecomeLovers(ours, other);
        string text = (lovers ? "PhobosRadioPen_MetLovers" : "PhobosRadioPen_Met").Translate(ours.LabelShortCap.Named("OURS"), pair.otherName.Named("OTHER")).Resolve();
        if (lovers) Find.LetterStack.ReceiveLetter("PhobosRadioPen_MetLoversLabel".Translate(ours.LabelShortCap.Named("OURS"), pair.otherName.Named("OTHER")), text, LetterDefOf.PositiveEvent, new LookTargets(ours, other));
        else Messages.Message(text, new LookTargets(ours, other), MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.Friend, text);
        string variant = lovers ? "lovers" : expected ? "expected" : "by chance";
        if (Seen.Wants("radio.pen-met", ours, variant)) Seen.Note("radio.pen-met", ours, pair.otherName, variant);
    }

    static void BecomeLovers(Pawn one, Pawn other)
    {
        one.relations.TryRemoveDirectRelation(PawnRelationDefOf.ExLover, other);
        one.relations.AddDirectRelation(PawnRelationDefOf.Lover, other);
        TaleRecorder.RecordTale(TaleDefOf.BecameLover, one, other);
        if (one is { Spawned: true, IsColonist: true } && other is { Spawned: true, IsColonist: true }) LovePartnerRelationUtility.TryToShareBed(one, other);
    }

    /// <summary>The day has come that they said they would be here. Put off while it is dangerous here, or no weather to travel in; after many days of that they stay at home.</summary>
    void Visits(PhobosCorrespondence pair)
    {
        if (pair is not { ours: { } ours, other: { } other } || pair.DaysSince(MeetAt) > PenPalRule.VisitDays / 2 || other.Faction is not { } faction || faction.HostileTo(Faction.OfPlayer) || !ComesHere.MayVisit(other)) return;
        if (RadioCarrier.HomeOf(ours) is not { } home || home.dangerWatcher.DangerRating != StoryDanger.None || !other.SafeTemperatureRange().Includes(home.mapTemperature.OutdoorTemp)
            || !ComesHere.ToVisit(other, home, Rules.visitHours * GenDate.TicksPerHour))
        {
            pair.SetWhen(VisitAt, In(2 * TryDays));
            return;
        }
        string text = "PhobosRadioPen_Visiting".Translate(pair.otherName.Named("OTHER"), ours.LabelShort.Named("OURS")).Resolve();
        Messages.Message(text, other, MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.Friend, text);
        if (Seen.Wants("radio.pen-visit", other)) Seen.Note("radio.pen-visit", other, ours.LabelShort);
    }

    // ---- They ask to stay (CL38) ----

    /// <summary>Whether a letter is the one that still waits for an answer.</summary>
    internal static bool Waits(PhobosCorrespondence pair, PhobosMessage letter) => pair.When(AskUntil) >= Now && pair.Fact(Wants) == letter.id.ToString();

    /// <summary>They are told whether they may come. A no costs nothing but their being sad for it; said by nobody, it is a no all the same.</summary>
    internal void Answer(PhobosCorrespondence pair, bool yes, bool unsaid = false)
    {
        pair.SetWhen(AskUntil, -1);
        pair.SetFact(Wants, yes ? "yes" : "no");
        if (yes) pair.SetWhen(JoinAt, In(Rules.joinDays.RandomInRange));
        else if (!unsaid) pair.SetFact(Refused, "yes");
        Plan(pair);
        if (unsaid) return;
        string text = yes ? "PhobosRadioPen_JoinsYes".Translate(pair.otherName.Named("OTHER"), Mathf.CeilToInt(Rules.joinDays.max).Named("DAYS")).Resolve() : "PhobosRadioPen_JoinsNo".Translate(pair.otherName.Named("OTHER")).Resolve();
        Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.Friend, text);
    }

    void Joins(PhobosCorrespondence pair)
    {
        if (pair is not { ours: { } ours, other: { } other } || other.IsColonist) return;
        // They may be here on a visit just now, or a quest may want them: they come when they can.
        if (!ComesHere.MayStay(other) || (RadioCarrier.HomeOf(ours) ?? Find.AnyPlayerHomeMap) is not { } home || !ComesHere.ToStay(other, home))
        {
            pair.SetWhen(JoinAt, In(TryDays));
            return;
        }
        string text = "PhobosRadioPen_Joined".Translate(pair.otherName.Named("OTHER"), ours.LabelShort.Named("OURS")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadioPen_JoinedLabel".Translate(pair.otherName.Named("OTHER")), text, LetterDefOf.PositiveEvent, new LookTargets(other));
        RadioLog.Add(RadioLogKind.Friend, text);
        if (Seen.Wants("radio.pen-joined", other)) Seen.Note("radio.pen-joined", other, ours.LabelShort);
    }

    // ---- It is over ----

    public override void Ended(PhobosCorrespondence pair)
    {
        if (pair is not { ours: { } ours, other: { } other, BothOurs: false } || pair.Fact(Over).Length > 0) return;
        if (other.Dead && !ours.Dead) Mourns(pair, ours, other);
        else if (ours.Dead && !other.Dead && pair.Stage >= 1) Condoles(pair, ours, other);
    }

    /// <summary>Word comes that somebody's friend is dead. Whoever tells of the same one already, by radio or by a caravan, is not said twice; nor is a grief given twice.</summary>
    void Mourns(PhobosCorrespondence pair, Pawn ours, Pawn other)
    {
        if (RadioFriends.Of(ours)?.Friend == other || RadioPenFriends.Of(ours)?.Friend == other) return;
        if (ours.needs?.mood?.thoughts?.memories is { } memories && !memories.Memories.Any(memory => memory.otherPawn == other && CareRulesDef.Current.SortOf(memory.def) == CareSort.Loss))
            Feels(ours, Rules.lostThought, LoveOf(pair) == PenPalLove.Sweethearts ? 1 : 0, other);
        string text = "PhobosRadioPen_Died".Translate(ours.LabelShortCap.Named("OURS"), pair.otherName.Named("OTHER"), WhereOf(pair).Named("PLACE")).Resolve();
        Messages.Message(text, ours.Spawned ? new LookTargets(ours) : LookTargets.Invalid, MessageTypeDefOf.NegativeEvent, historical: false);
        RadioLog.Add(RadioLogKind.Friend, text);
        if (Seen.Wants("radio.pen-over", ours, "died")) Seen.Note("radio.pen-over", ours, pair.otherName, "died");
        // Radio 0.319.0 (MA56): their town asks the colony to the funeral.
        Invitations.Funeral(other, pair.otherName);
    }

    /// <summary>They have heard that their friend here is dead, and write once more, to whoever is left.</summary>
    void Condoles(PhobosCorrespondence pair, Pawn ours, Pawn other)
    {
        if (Rules.words is not { } words || Find.Maps.Find(static map => map.IsPlayerHome && SatelliteMail.HasStation(map)) is not { } home) return;
        if (RadioCarrier.Through(other, pair.place, home).Find(town => WorldPost.Takes(town, home, Rules.kilobytes)) is not { } by) return;
        string text = PenPalLetters.Write(words, FactsOf(pair, other, ours, false, new PenPalStory(PenPalStory.Quiet), PenPalEvent.Comfort), PenPalLetters.Condoles);
        PhobosMessage letter = Compose(pair, other, ours, PenPalEvent.Comfort, text);
        letter.subject = "PhobosRadioPen_SubjectCondoles".Translate(ours.LabelShort.Named("READER")).Resolve();
        WorldPost.HandIn(letter, by, home);
        if (Seen.Wants("radio.pen-over", null, "condoles")) Seen.Note("radio.pen-over", null, pair.otherName + " of " + ours.LabelShort + ": " + text, "condoles");
    }

    // ---- Shown ----

    /// <summary>How it stands between two, in a word or two.</summary>
    internal static string StandText(PhobosCorrespondence pair) => LoveOf(pair) == PenPalLove.Sweethearts ? "PhobosRadioPen_Sweethearts".Translate().Resolve() : pair.StageLabel;

    public override string Doing(Map home)
    {
        if (!SatelliteMail.HasStation(home)) return "PhobosRadioPen_DoingNoStation".Translate().Resolve();
        int pairs = 0, ways = 0, toWrite = 0;
        foreach (PhobosCorrespondence pair in Correspondences.All)
        {
            if (pair.def != Def || RadioCarrier.HomeOf(pair.ours) != home && RadioCarrier.HomeOf(pair.other) != home) continue;
            pairs++;
            if (TurnOf(pair) is PenPalTurn.OursOnTheWay or PenPalTurn.TheirsOnTheWay) ways++;
            else if (TurnOf(pair) == PenPalTurn.Ours && pair.When(WriteAt) <= Now) toWrite++;
        }
        return pairs == 0 ? "PhobosRadioPen_DoingNobody".Translate().Resolve() : "PhobosRadioPen_Doing".Translate(pairs.Named("PAIRS"), ways.Named("WAYS"), toWrite.Named("WRITE")).Resolve();
    }

    // ---- Testing ----

    /// <summary>For testing: a letter from them, as if it had just come the whole way, bringing this.</summary>
    internal string ComesNow(PhobosCorrespondence pair, PenPalEvent what, Map home)
    {
        if (pair is not { ours: { } ours, other: { } other } || Rules.words is not { } words) return "Nobody writes.";
        Grows(pair, ours, other);
        pair.SetFact(Brought, what.ToString());
        PhobosMessage letter = Compose(pair, other, ours, what, TheirWords(pair, ours, other, what, words));
        letter.data = RadioCarrier.DataOf(pair);
        letter.To(home.Parent);
        Arrived(pair, letter, false, home);
        return pair.otherName + " to " + ours.LabelShort + ": " + what + ", " + StandText(pair) + ".";
    }

    /// <summary>For testing: they are as close as can be, and sweethearts where they may be.</summary>
    internal static string CloserNow(PhobosCorrespondence pair)
    {
        if (pair is not { ours: { } ours, other: { } other }) return "Nobody.";
        Correspondences.Closer(pair, 1f);
        bool may = MayLove(ours, other);
        if (may) pair.SetFact(LoveIs, PenPalLove.Sweethearts.ToString());
        return ours.LabelShort + " and " + pair.otherName + ": " + StandText(pair) + (may ? "" : " (friends only)");
    }

    /// <summary>For testing: whatever waits for its time has waited long enough.</summary>
    internal static void Hurry(PhobosCorrespondence pair)
    {
        foreach (string name in Agenda)
            if (name != AskUntil && pair.When(name) > Now) pair.SetWhen(name, Now);
        pair.SetWhen(WriteAt, Now);
        Plan(pair);
    }
}
