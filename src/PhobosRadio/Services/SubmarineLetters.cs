using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using Phobos.Framework.Settling;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One person of the colony's at sea, as their letters from home see them. Saved.</summary>
public sealed class SeaPerson : IExposable
{
    public Pawn? pawn;
    /// <summary>When their last letter was written, and when home last had word from them, in absolute ticks.</summary>
    public long lastLetterAt, lastWordAt;
    /// <summary>Their people who were already dead when they went to sea, or whose death they have been told of: never told again.</summary>
    public List<Pawn> knownDead = new();
    /// <summary>Bad news kept at the station until they are home (PE28).</summary>
    public List<string> held = new();
    /// <summary>Who they owe an answer, from letters read (PE29).</summary>
    public List<Pawn> answersTo = new();
    /// <summary>The game's own grief for a death at home, kept with the news until it is told (the owner's card pe-bad-news-thought).</summary>
    public List<Thought_Memory> grief = new();

    public void ExposeData()
    {
        Scribe_References.Look(ref pawn, "PhobosSeaMail_Pawn", saveDestroyedThings: Persons.SavesDead(pawn));
        Scribe_Values.Look(ref lastLetterAt, "PhobosSeaMail_LastLetter");
        Scribe_Values.Look(ref lastWordAt, "PhobosSeaMail_LastWord");
        Scribe_Collections.Look(ref knownDead, "PhobosSeaMail_KnownDead", LookMode.Reference);
        Scribe_Collections.Look(ref held, "PhobosSeaMail_Held", LookMode.Value);
        Scribe_Collections.Look(ref answersTo, "PhobosSeaMail_AnswersTo", LookMode.Reference);
        Scribe_Collections.Look(ref grief, "PhobosSeaMail_Grief", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            // A thought about someone whose record the game has let go since cannot be given: it is dropped.
            grief = grief?.Where(static t => t?.def != null && (t is not Thought_MemorySocial || t.otherPawn != null)).ToList() ?? new List<Thought_Memory>();
            knownDead = knownDead?.Where(static p => p != null).ToList() ?? new List<Pawn>();
            held ??= new List<string>();
            answersTo = answersTo?.Where(static p => p != null).ToList() ?? new List<Pawn>();
        }
    }
}

/// <summary>
/// Letters from home to the colony's people at sea, by the VLF timetable, and their answers (Radio 0.533.0; PE26 to PE30 of
/// docs/development/strategic-submarine-people.md, slice sub-pe-s5; the owner's cards pe-letters-from, "From what happened at home, and you may add one",
/// and pe-bad-news, "Held until she turns for home"). <b>Honest data</b>: a letter tells what the game's own records say happened at home since the last
/// one (its tales, and the deaths of those close), nothing invented; a quiet week brings "all well". Bad news is kept at the station until the person is
/// home. Each person's answers wait aboard until she sends the mail from periscope depth (<see cref="SendAnswers"/>); home feels the silence after two weeks.
/// Other factions' boats write and hear nothing (PE30): only the colony's listeners are looked at.
/// <para>Cost: once a game day, with the setting on, one look at the colony's VLF listeners (<see cref="VlfListeners.All"/>), and for each person at sea a
/// look at their relations and at the tales since their last letter (the game's list, read once a day for everyone). Nothing by the tick.</para>
/// </summary>
public sealed class SeaLetters : GameComponent
{
    /// <summary>The opinion from which someone at home counts as close enough to write [A]: the game's own line for a friend.</summary>
    public const int FriendOpinion = 20;
    /// <summary>The hour of the day the letters are written, so they do not all land on the day's first tick [A].</summary>
    const int HourOfDay = 6;

    List<SeaPerson> people = new();

    public SeaLetters(Game game) { }

    public static SeaLetters? Current => Phobos.Framework.Persistence.RememberedPart.Of<SeaLetters>(Verse.Current.Game);

    static bool On => RadioMod.Settings.seaLetters;

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerDay != HourOfDay * GenDate.TicksPerHour || !On) return;
        Day(Find.TickManager.TicksAbs);
    }

    /// <summary>Somebody lives in another body now: at sea, or one of those they write to.</summary>
    internal static void Follow(PersonMove move)
    {
        if (Current is not { } letters) return;
        foreach (SeaPerson person in letters.people)
        {
            person.pawn = Persons.After(move, person.pawn);
            Persons.Change(person.knownDead, move);
            Persons.Change(person.answersTo, move);
        }
    }

    void Day(long now)
    {
        var atSea = new Dictionary<Pawn, VlfListener>();
        foreach (VlfListener listener in VlfListeners.All())
        {
            if (listener.Map != null || listener.Hulls is not { Count: > 0 }) continue;
            foreach (Pawn pawn in listener.People)
                if (pawn.RaceProps.Humanlike && pawn.Faction == Faction.OfPlayer) atSea[pawn] = listener;
        }
        // Home again, or gone: kept news is told now, and the person is let go.
        foreach (SeaPerson person in people.ToList())
        {
            if (person.pawn is { } pawn && atSea.ContainsKey(pawn)) continue;
            if (person.pawn is { Dead: false, Spawned: true } home && home.Map.IsPlayerHome)
            {
                TellHeld(person, home);
                GiveGrief(person, home);
                people.Remove(person);
            }
            // Ashore somewhere else, they are not at sea, and what is kept waits until they are home; gone, it is let go.
            else if (person.pawn == null || person.pawn.Dead && !Persons.Outlives(person.pawn)) people.Remove(person);
        }
        List<Tale>? tales = null;
        foreach ((Pawn pawn, VlfListener listener) in atSea)
        {
            SeaPerson person = people.FirstOrDefault(p => p.pawn == pawn) ?? Start(pawn, now);
            NoWord(person, now);
            if (!SeaLetterRule.Due((now - person.lastLetterAt) / (double)GenDate.TicksPerDay)) continue;
            tales ??= Find.TaleManager.AllTalesListForReading.Where(t => t.date > now - (long)GenDate.TicksPerDay * 60).ToList();
            Write(person, listener, tales, now);
        }
    }

    SeaPerson Start(Pawn pawn, long now)
    {
        var person = new SeaPerson { pawn = pawn, lastLetterAt = now, lastWordAt = now };
        person.knownDead.AddRange(Close(pawn, alive: false));
        people.Add(person);
        return person;
    }

    /// <summary>Their people: family, lover or partner, and friends of the game's friend line or more, alive or dead.</summary>
    static IEnumerable<Pawn> Close(Pawn pawn, bool alive)
    {
        if (pawn.relations == null) yield break;
        foreach (Pawn other in pawn.relations.RelatedPawns.Concat(Friends(pawn)).Distinct())
            if (other != pawn && other.RaceProps.Humanlike && other.Dead != alive && (alive || !Persons.Outlives(other))) yield return other;
    }

    static IEnumerable<Pawn> Friends(Pawn pawn)
    {
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            foreach (Pawn other in map.mapPawns.FreeColonistsSpawned)
                if (other != pawn && pawn.relations.OpinionOf(other) >= FriendOpinion) yield return other;
        }
    }

    /// <summary>Their people at home who can write: alive, of the colony, on one of its home maps.</summary>
    static List<Pawn> Home(Pawn pawn) =>
        Close(pawn, alive: true).Where(static other => other.Spawned && other.Map.IsPlayerHome && other.IsColonist).ToList();

    void Write(SeaPerson person, VlfListener listener, List<Tale> tales, long now)
    {
        Pawn pawn = person.pawn!;
        List<Pawn> home = Home(pawn);
        if (home.Count == 0)
        {
            // Nobody at home to write: nothing is written from nothing (PE26).
            person.lastLetterAt = now;
            return;
        }
        Pawn from = home.OrderByDescending(other => pawn.relations.OpinionOf(other)).First();
        var news = new List<(SeaNews Kind, string Line)>();
        foreach (Tale tale in tales)
            if (tale.date > person.lastLetterAt && Kind(tale, pawn) is { } kind) news.Add((kind, Line(kind, tale)));
        foreach (Pawn dead in Close(pawn, alive: false).Where(dead => !person.knownDead.Contains(dead)).ToList())
        {
            person.knownDead.Add(dead);
            news.Add((SeaNews.Bad, "PhobosSeaMail_NewsDeath".Translate(dead.LabelShort.Named("NAME")).Resolve()));
        }
        foreach ((SeaNews kind, string line) in news.Where(static n => SeaLetterRule.Held(n.Kind)))
        {
            person.held.Add(line);
            if (Seen.Wants("radio.sea-letter-held", pawn)) Seen.Note("radio.sea-letter-held", pawn, line);
        }
        List<string> lines = news.Where(static n => !SeaLetterRule.Held(n.Kind)).GroupBy(static n => n.Kind)
            .OrderByDescending(static g => SeaLetterRule.Weight(g.Key)).Select(static g => g.First().Line).ToList();
        bool quiet = lines.Count == 0;
        if (quiet) lines.Add("PhobosSeaMail_AllWell".Translate().Resolve());
        string opening = "PhobosSeaMail_Opening".Translate(pawn.LabelShort.Named("NAME")).Resolve();
        string closing = "PhobosSeaMail_Closing".Translate(from.LabelShort.Named("FROM")).Resolve();
        string subject = "PhobosSeaMail_Subject".Translate(pawn.LabelShort.Named("NAME"), from.LabelShort.Named("FROM")).Resolve();
        List<string> fit = SeaLetterRule.Fit(opening + " " + closing, lines);
        string words = string.Join(" ", new[] { opening }.Concat(fit).Append(closing));
        while (fit.Count > 1 && VlfTimetable.BytesOf(subject, words) > RadioRulesDef.Current.vlf.mostBytes)
        {
            fit.RemoveAt(fit.Count - 1);
            words = string.Join(" ", new[] { opening }.Concat(fit).Append(closing));
        }
        if (VlfStations.OnAir.FirstOrDefault() is not { } station) return;
        if (VlfTimetable.Post(station, MailGrade.Routine, subject, words, listener, pawn, from) != null) return;
        person.lastLetterAt = now;
        string variant = quiet ? "quiet" : "news";
        if (Seen.Wants("radio.sea-letter", pawn, variant))
            Seen.Note("radio.sea-letter", pawn, words, variant, new[]
            {
                new KeyValuePair<string, double>("words", SeaLetterRule.Words(words)), new KeyValuePair<string, double>("items", quiet ? 0 : fit.Count),
            });
    }

    /// <summary>The kind of news a tale is for someone at sea, or null for one a letter does not tell.</summary>
    static SeaNews? Kind(Tale tale, Pawn atSea)
    {
        switch (tale.def.defName)
        {
            case "GaveBirth": return SeaNews.Birth;
            case "Marriage": return SeaNews.Wedding;
            case "BecameLover": return SeaNews.NewLovers;
            case "Raid":
            case "MajorThreat":
            case "KilledMajorThreat": return SeaNews.RaidLivedThrough;
            case "Recruited": return SeaNews.NewColonist;
            case "BondedWithAnimal":
            case "TamedAnimal": return SeaNews.Animal;
            case "CompletedLongConstructionProject":
            case "CompletedLongCraftingProject":
            case "FinishedResearchProject": return SeaNews.WorkDone;
            case "Breakup": return tale.Concerns(atSea) ? SeaNews.Bad : null;
            default: return null;
        }
    }

    static string Line(SeaNews kind, Tale tale) => kind == SeaNews.Bad
        ? "PhobosSeaMail_NewsBreakup".Translate().Resolve()
        : ("PhobosSeaMail_News" + kind).Translate().Resolve();

    /// <summary>Home feels the silence, after two weeks without word from them, more as it goes on (PE29).</summary>
    void NoWord(SeaPerson person, long now)
    {
        int stage = SeaLetterRule.NoWordStage((now - person.lastWordAt) / (double)GenDate.TicksPerDay);
        if (stage < 0) return;
        foreach (Pawn other in Home(person.pawn!))
            other.needs?.mood?.thoughts?.memories?.TryGainMemory(ThoughtMaker.MakeThought(SeaLetterDefOf.PhobosRadio_NoWordFromSea, stage));
        if (Seen.Wants("radio.sea-no-word", person.pawn, stage.ToString()))
            Seen.Note("radio.sea-no-word", person.pawn, null, stage.ToString(), new[] { new KeyValuePair<string, double>("stage", stage) });
    }

    /// <summary>Kept bad news, told now they are home: a letter for the player, who was told nothing either.</summary>
    static void TellHeld(SeaPerson person, Pawn home)
    {
        if (person.held.Count == 0) return;
        Find.LetterStack.ReceiveLetter("PhobosSeaMail_HeldLabel".Translate(home.LabelShort.Named("NAME")),
            "PhobosSeaMail_HeldText".Translate(home.LabelShort.Named("NAME"), string.Join("\n", person.held).Named("NEWS")),
            LetterDefOf.NeutralEvent, home);
        if (Seen.Wants("radio.sea-letter-told", home)) Seen.Note("radio.sea-letter-told", home, null, null,
            new[] { new KeyValuePair<string, double>("items", person.held.Count) });
        person.held.Clear();
    }

    /// <summary>
    /// Keeps the game's own thought about a death for someone at sea, when the death was not where they are (the owner's card pe-bad-news-thought,
    /// "Make it wait", 20 Dec 2026): it is given when the kept news is told. Called only while the game gives the thoughts for a death
    /// (<see cref="Patch_DeathThoughts_Wait"/>). Someone ashore, or with the dead, grieves at once, as in the game.
    /// </summary>
    public static bool KeepGrief(Pawn pawn, Thought_Memory thought, Pawn? other, Pawn victim)
    {
        if (!On || pawn.Spawned || pawn.Dead || Current is not { } letters) return false;
        SeaPerson? person = letters.people.FirstOrDefault(p => p.pawn == pawn);
        if (person == null || victim.Tile == pawn.Tile) return false;
        if (other != null) thought.otherPawn = other;
        person.grief.Add(thought);
        if (Seen.Wants("radio.sea-grief-kept", pawn)) Seen.Note("radio.sea-grief-kept", pawn, thought.def.defName);
        return true;
    }

    /// <summary>The kept grief, given now they are told: each thought begins now, as if just heard.</summary>
    static void GiveGrief(SeaPerson person, Pawn home)
    {
        if (person.grief.Count == 0) return;
        int count = person.grief.Count;
        foreach (Thought_Memory thought in person.grief)
            home.needs?.mood?.thoughts?.memories?.TryGainMemory(thought, thought.otherPawn);
        person.grief.Clear();
        if (Seen.Wants("radio.sea-grief-given", home)) Seen.Note("radio.sea-grief-given", home, null, null,
            new[] { new KeyValuePair<string, double>("thoughts", count) });
    }

    // ---- Read aboard, answered from periscope depth ----

    /// <summary>A letter for one person aboard is read: they are glad of it, and owe its writer an answer.</summary>
    public static void Read(Pawn pawn, Pawn? from)
    {
        HeldMemories.Give(pawn, SeaLetterDefOf.PhobosRadio_LetterAtSea);
        if (Current?.people.FirstOrDefault(p => p.pawn == pawn) is { } person && from != null && !person.answersTo.Contains(from)) person.answersTo.Add(from);
        if (Seen.Wants("radio.sea-letter-read", pawn)) Seen.Note("radio.sea-letter-read", pawn, from?.LabelShort);
    }

    /// <summary>How many answers wait among these people.</summary>
    public static int AnswersWaiting(IEnumerable<Pawn> aboard)
    {
        if (Current is not { } letters) return 0;
        var set = aboard.ToHashSet();
        return letters.people.Where(p => p.pawn != null && set.Contains(p.pawn)).Sum(static p => p.answersTo.Count);
    }

    /// <summary>
    /// The answers of these people go home (PE29): each writer still at home has word from them at sea, and home's silence starts again. The caller
    /// has said she can send (on the surface, or masts up at periscope depth). Returns how many went.
    /// </summary>
    public static int SendAnswers(IEnumerable<Pawn> aboard, string from)
    {
        if (Current is not { } letters) return 0;
        var set = aboard.ToHashSet();
        long now = Find.TickManager.TicksAbs;
        int sent = 0;
        foreach (SeaPerson person in letters.people.Where(p => p.pawn != null && set.Contains(p.pawn)))
        {
            foreach (Pawn writer in person.answersTo)
            {
                if (writer.Dead) continue;
                writer.needs?.mood?.thoughts?.memories?.TryGainMemory(ThoughtMaker.MakeThought(SeaLetterDefOf.PhobosRadio_WordFromSea, 0), person.pawn);
                sent++;
            }
            if (person.answersTo.Count > 0) person.lastWordAt = now;
            person.answersTo.Clear();
        }
        if (sent > 0)
        {
            RadioLog.Add(RadioLogKind.World, "PhobosSeaMail_LogSent".Translate(from.Named("FROM"), sent.Named("COUNT")).Resolve());
            if (Seen.Wants("radio.sea-mail-sent")) Seen.Note("radio.sea-mail-sent", null, from, null, new[] { new KeyValuePair<string, double>("answers", sent) });
        }
        return sent;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref people, "PhobosSeaMail_People", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) people = people?.Where(static p => p?.pawn != null).ToList() ?? new List<SeaPerson>();
    }
}

[DefOf]
public static class SeaLetterDefOf
{
    public static ThoughtDef PhobosRadio_LetterAtSea = null!;
    public static ThoughtDef PhobosRadio_WordFromSea = null!;
    public static ThoughtDef PhobosRadio_NoWordFromSea = null!;

    static SeaLetterDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SeaLetterDefOf));
}
