using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Grammar;

namespace Phobos.Radio.Services;

/// <summary>
/// The world writes to the colony (Radio 0.196.0; docs/development/radio-mail.md, ML29 to ML33 and ML35): towns, people it has met, and strangers. Each letter is handed in at a
/// town that talks to the colony and goes home from there by whatever carries mail; where nothing would, nobody writes. An answer is mail too, and <b>counts when it gets there</b>.
/// Silence costs nothing but that the same town writes less.
/// <para>Cost: one look a game hour at what is open, of which there are at most <see cref="MostOpen"/>, at each faction's leader, and two draws. When a letter is due, every few
/// days, one walk over the settlements, the way home from up to <see cref="MostTries"/> of them, and one run of the grammar.</para>
/// </summary>
public static class WorldPost
{
    const int MostOpen = 12, MostTries = 4;
    /// <summary>How long a letter may be on its way, and an occasion wait for somebody who can write, before it is let go, in days.</summary>
    internal const int LostDays = 30;
    const int OccasionDays = 4;

    static List<WorldAffair> affairs = new();
    static List<WorldOccasion> occasions = new();
    static Dictionary<int, int> unanswered = new(), said = new();
    static Dictionary<string, long> wrote = new();
    static Dictionary<int, string> leaders = new();
    static int nextId = 1, raids = -1;
    /// <summary>Who was to write when a day of HF was still being worked out: asked again at the next hour.</summary>
    static WorldWriter? again;
    static bool thinking;

    static long Now => Find.TickManager.TicksAbs;
    static RadioRulesDef Rules => RadioRulesDef.Current;

    /// <summary>What is open between the world and the colony, and what waits for something to come true (<see cref="WorldAffair.stage"/>). Never change it from here.</summary>
    public static IReadOnlyList<WorldAffair> Affairs => affairs;

    public static void Clear()
    {
        affairs = new List<WorldAffair>();
        occasions = new List<WorldOccasion>();
        unanswered = new Dictionary<int, int>();
        said = new Dictionary<int, int>();
        wrote = new Dictionary<string, long>();
        leaders = new Dictionary<int, string>();
        (nextId, raids, again) = (1, -1, null);
        MailBudget.Clear();
        PeopleMet.Clear();
        LastLetters.Clear();
        LongAffairs.Clear();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref affairs, "PhobosRadioWorldAffairs", LookMode.Deep);
        Scribe_Collections.Look(ref occasions, "PhobosRadioWorldOccasions", LookMode.Deep);
        Scribe_Collections.Look(ref unanswered, "PhobosRadioWorldUnanswered", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref said, "PhobosRadioWorldLines", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref wrote, "PhobosRadioWorldWrote", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref leaders, "PhobosRadioWorldLeaders", LookMode.Value, LookMode.Value);
        Scribe_Values.Look(ref nextId, "PhobosRadioWorldNextId", 1);
        Scribe_Values.Look(ref raids, "PhobosRadioWorldRaids", -1);
        // Radio 0.582.0 (RW28): one budget for every home's unasked mail, where a day between two of the world's letters was kept here before.
        MailBudget.ExposeData();
        PeopleMet.ExposeData();
        LastLetters.ExposeData();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        affairs ??= new List<WorldAffair>();
        occasions ??= new List<WorldOccasion>();
        unanswered ??= new Dictionary<int, int>();
        said ??= new Dictionary<int, int>();
        wrote ??= new Dictionary<string, long>();
        leaders ??= new Dictionary<int, string>();
        affairs.RemoveAll(static affair => affair?.def == null);
        occasions.RemoveAll(static occasion => occasion?.def == null);
    }

    /// <summary>Somebody lives in another body now: whoever wrote, and whoever it is to or about, is the same person there.</summary>
    internal static void Follow(PersonMove move)
    {
        foreach (WorldAffair affair in affairs) (affair.pawn, affair.dear) = (Persons.After(move, affair.pawn), Persons.After(move, affair.dear));
    }

    // ---- Once a game hour ----

    internal static void Hourly()
    {
        foreach (WorldAffair affair in affairs.ToList())
            if (affair.def is { } def) OthersCode.Run(def, () => Move(affair));
        Watch();
        LongAffairs.Daily();
        // What waits for something to come true holds nobody else's letter up (Radio 0.588.0).
        int open = 0;
        foreach (WorldAffair affair in affairs)
            if (affair.stage != LongStage.Waits) open++;
        if (open >= MostOpen || Home() is not { } home) return;
        PeopleMet.Hourly(home);
        LastLetters.Hourly(home);
        Occasions();
        bool town = Rand.Chance((float)WorldPostRule.HourlyChance(Rules.worldTownDays));
        bool stranger = RadioMod.Settings.strangersWrite && Rand.Chance((float)WorldPostRule.HourlyChance(Rules.worldStrangerDays));
        WorldWriter? from = again ?? (town ? WorldWriter.Town : stranger ? WorldWriter.Stranger : null);
        again = null;
        if (from is not { } writer) return;
        // Whoever would write while the box has had its share waits until there is room (RW28).
        if (MailBudget.Room(home.Parent)) Draw(writer, home);
        else again = writer;
    }

    /// <summary>A home whose station can take mail in; null with none, and then nobody writes.</summary>
    static Map? Home()
    {
        Map? found = null;
        int seen = 0;
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && SatelliteMail.HasStation(map) && Rand.Chance(1f / ++seen)) found = map;
        return found;
    }

    static void Move(WorldAffair affair)
    {
        WorldLetterWorker worker = affair.def!.Worker;
        // Looked at once a day, and at once when something happens (LongAffairs).
        if (affair.stage == LongStage.Waits) return;
        if (!affair.came)
        {
            if (Now - affair.wroteAt > LostDays * GenDate.TicksPerDay) Close(affair);
            return;
        }
        if (affair.HomeMap == null)
        {
            if (SatelliteMail.HomeOf(affair.home) is not { } elsewhere) return;
            affair.home = elsewhere.Parent;
        }
        if (affair.stage == LongStage.True)
        {
            LongAffairs.Comes(affair);
            return;
        }
        worker.Hour(affair);
        if (affair.dueAt > 0 && Now >= affair.dueAt)
        {
            affair.dueAt = 0;
            worker.Due(affair);
        }
        if (affair.until > 0 && Now >= affair.until && affair.answer.Length == 0)
        {
            affair.until = 0;
            if (worker.Minds && affair.town is { } town) unanswered[town.ID] = unanswered.GetValueOrDefault(town.ID) + 1;
            worker.Lapsed(affair);
        }
        // Nothing more can come of it, unless something of the world's comes true.
        if (affair is { came: true, dueAt: 0, until: 0 } && (affair.answer.Length == 0 || affair.answerSent) && !worker.Keeps(affair) && !LongAffairs.Waits(affair)) Close(affair);
    }

    internal static void Close(WorldAffair affair)
    {
        affairs.Remove(affair);
        if (affair.def is { } def) OthersCode.Run(def, () => def.Worker.Over(affair));
        PeopleMet.Over(affair);
        if (affair.def is { from: WorldWriter.Stranger }) PhobosMail.Forget(affair.sender);
    }

    // ---- What has happened ----

    /// <summary>What towns write about by themselves: a raid on a home of the colony's, and a new leader of their own.</summary>
    static void Watch()
    {
        int now = Find.StoryWatcher.statsRecord.numRaidsEnemy;
        if (raids >= 0 && now > raids)
            foreach (Map map in Find.Maps)
                if (map.IsPlayerHome && map.StoryState.lastRaidFaction is { IsPlayer: false, Hidden: false } enemy && GenHostility.AnyHostileActiveThreatToPlayer(map))
                {
                    Happened(WorldDefOf.PhobosRadio_TownAlive, map.Parent, null, enemy.Name);
                    break;
                }
        raids = now;
        foreach (Faction faction in Find.FactionManager.AllFactionsListForReading)
        {
            if (faction.IsPlayer || faction.Hidden || faction.temporary || faction.leader is not { } leader) continue;
            if (!leaders.TryGetValue(faction.loadID, out string? was)) leaders[faction.loadID] = NameOf(leader);
            else if (!was.StartsWith(Persons.Of(leader) + "|"))
            {
                leaders[faction.loadID] = NameOf(leader);
                string old = was.Substring(was.IndexOf('|') + 1);
                // Radio 0.588.0 (RW50): somebody the colony has written with for a year writes to say so themselves.
                if (!FriendsWhoLead.Rose(faction, leader, old)) Happened(WorldDefOf.PhobosRadio_TownLeader, null, faction, old);
                LongAffairs.Look(LongDefOf.PhobosRadio_FactLeads);
            }
        }
    }

    static string NameOf(Pawn leader) => Persons.Of(leader) + "|" + leader.LabelShort;

    /// <summary>
    /// Something has happened, and somebody will write about it in a day or so, if anybody can. One of a kind waits at a time. <paramref name="home"/>: where it goes, or null for any home;
    /// <paramref name="faction"/>: whose town writes, or null for any; <paramref name="word"/>: what its worker finds in <see cref="WorldAffair.say"/> under "word". Open to other mods since Radio 0.227.0.
    /// </summary>
    public static void Happened(WorldLetterDef def, MapParent? home = null, Faction? faction = null, string word = "")
    {
        if (occasions.Any(other => other.def == def)) return;
        occasions.Add(new WorldOccasion { def = def, home = home, faction = faction, word = word, at = Now + (long)(Rand.Range(0.6f, 2f) * GenDate.TicksPerDay) });
    }

    static void Occasions()
    {
        for (int i = occasions.Count - 1; i >= 0; i--)
        {
            WorldOccasion occasion = occasions[i];
            if (Now < occasion.at) continue;
            Map? home = occasion.home is { HasMap: true } there && SatelliteMail.HasStation(there.Map) ? there.Map : Home();
            bool written = home != null && MailBudget.Room(home.Parent) && Write(occasion.def!, home, occasion.faction, occasion.word);
            if (written || Now - occasion.at > OccasionDays * GenDate.TicksPerDay) occasions.RemoveAt(i);
        }
    }

    // ---- Somebody writes ----

    static bool Drawn(WorldLetterDef def, WorldWriter from) => def.weight > 0f && !OthersCode.Rests(def) && (def.from == from || from == WorldWriter.Town && def.Worker is WorldLetterKin)
        && (!wrote.TryGetValue(def.defName, out long last) || last > Now || Now - last >= def.everyDays * GenDate.TicksPerDay);

    static void Draw(WorldWriter from, Map home)
    {
        List<WorldLetterDef> defs = DefDatabase<WorldLetterDef>.AllDefsListForReading.Where(def => Drawn(def, from)).ToList();
        for (int tries = 0; tries < MostTries && defs.Count > 0; tries++)
        {
            WorldLetterDef def = defs.RandomElementByWeight(static def => def.weight);
            defs.Remove(def);
            if (Write(def, home)) return;
            if (!thinking) continue;
            again = from;
            return;
        }
    }

    /// <summary>
    /// Somebody writes this to a home now, from a town that can send it: of <paramref name="faction"/>, or of any. False where nobody can, or has reason to. <paramref name="word"/> is what its
    /// worker finds in <see cref="WorldAffair.say"/> under "word". Open to other mods since Radio 0.227.0; <see cref="Happened"/> is kinder, as it waits a day and tries again. It takes the home's share
    /// of unasked mail whether there is room or not (Radio 0.582.0): for a letter that can wait, ask <see cref="MailBudget.Room"/> first, as <see cref="Happened"/> does.
    /// </summary>
    public static bool Write(WorldLetterDef def, Map home, Faction? faction = null, string word = "") => WriteOf(def, home, faction, word, null, null);

    /// <summary>The same from one town and no other (Radio 0.588.0). False where it can't send it now.</summary>
    public static bool WriteFrom(WorldLetterDef def, Map home, Settlement town, string word = "") => WriteOf(def, home, null, word, null, null, town);

    /// <summary>The same by somebody the colony has met, or about a town that is gone; or because of an older matter that something has come of.</summary>
    internal static bool WriteOf(WorldLetterDef def, Map home, Faction? faction, string word, MetPerson? met, PenTown? gone, Settlement? only = null, WorldAffair? before = null)
    {
        thinking = false;
        foreach (Settlement town in only == null ? Towns(home, faction, def.kilobytes) : Takes(only, home, def.kilobytes) ? new[] { only } : Enumerable.Empty<Settlement>())
        {
            WorldAffair affair = Begin(def, home, town, word, met, gone);
            if (before != null) (affair.before, affair.firstData, affair.firstSubject, affair.firstAt) = (before, before.firstData, before.firstSubject, before.firstAt);
            if (!OthersCode.Ask(def, () => def.Worker.Begin(affair), false)) continue;
            if (Unwanted(affair) || !OthersCode.Ask(def, () => Send(affair, "r_subject", "r_letter"), false)) return false;
            affairs.Add(affair);
            wrote[def.defName] = Now;
            MailBudget.Wrote(home.Parent);
            return true;
        }
        return false;
    }

    static WorldAffair Begin(WorldLetterDef def, Map home, Settlement town, string word, MetPerson? met, PenTown? gone)
    {
        var affair = new WorldAffair
        {
            id = nextId++, def = def, home = home.Parent, town = town, townName = town.LabelCap, honest = Honest(def, town, home), silver = def.silver.max > 0 ? WorldPostRule.Round(def.silver.RandomInRange) : 0,
            topic = met?.how ?? (def.topics.Count > 0 ? def.topics.RandomElement() : ""), pawn = met?.pawn, dear = met?.helper, sender = PhobosMail.KeyOf(town),
            whose = town.Faction,
        };
        affair.writer = def.from == WorldWriter.Stranger ? NameFor(town.Faction) : met?.pawn?.LabelShortCap ?? JointResearchers.Of(town).Name;
        if (def.from == WorldWriter.Stranger) affair.sender = "PhobosStranger_" + affair.id;
        else if (met?.pawn is { } pawn) affair.sender = KeyOf(pawn);
        if (word.Length > 0) affair.say["word"] = word;
        if (gone != null) LastLetters.Tell(affair, gone);
        if (def.things.Count > 0)
        {
            ThingDefCountRangeClass thing = def.things.RandomElement();
            (affair.thing, affair.count) = (thing.thingDef, thing.countRange.RandomInRange);
        }
        return affair;
    }

    /// <summary>
    /// Whether what a letter says is so (Radio 0.582.0, RW35): by the town it is handed in at, where it says which kinds of town have what it promises. One that names none has nothing in the game to go
    /// by, which is the one reason a chance is still drawn for it.
    /// </summary>
    static bool Honest(WorldLetterDef def, Settlement town, Map home)
    {
        if (def.trueFrom.Count == 0) return def.trueChance >= 1f || Rand.Chance(def.trueChance);
        TownFacts facts = FactsOf(town, home.Tile);
        return def.trueFrom.Any(trait => trait.Of(facts));
    }

    /// <summary>What is so of a town now, for a letter handed in there.</summary>
    public static TownFacts FactsOf(Settlement town, PlanetTile home)
    {
        EconomyVerdict verdict = LivingEconomy.Of(town)?.run.Verdict ?? EconomyVerdict.Normal;
        bool hard = verdict == EconomyVerdict.Recession || LivingEconomy.Besieged(town) || TownLosses.Felt(town) > 0.0;
        return new TownFacts((int)(TownKinds.Of(town)?.Size ?? TownSize.Village), verdict == EconomyVerdict.Boom, hard, SpacePath.Apart(home, town.Tile), MailedAdvice.DoctorOf(town));
    }

    /// <summary>What the postmark could have told, once it is known that nothing in a letter was so: the town, and what kind of town it is.</summary>
    internal static string Postmark(WorldAffair affair) => affair.def?.trueFrom.Count > 0 && affair.town is { } town && TownKinds.Of(town) is { } kind
        ? " " + "PhobosRadioWorldPost_Postmark".Translate(town.LabelCap.Named("TOWN"), kind.Def.label.Named("KIND")).Resolve() : "";

    /// <summary>The same for all that one person writes, whether they lived here once or not.</summary>
    public static string KeyOf(Pawn pawn) => KeyOf(Persons.Of(pawn));

    /// <summary>The same by a person's number, for one a record holds: never by whoever is awake in the body it holds.</summary>
    public static string KeyOf(int person) => "PhobosPerson_" + person;

    /// <summary>A name such as a faction's people have.</summary>
    public static string NameFor(Faction? faction)
    {
        CultureDef? culture = faction?.ideos?.PrimaryCulture ?? faction?.def.allowedCultures?.FirstOrDefault();
        Name name = PawnBioAndNameGenerator.GenerateFullPawnName(ThingDefOf.Human, primaryCulture: culture, gender: Rand.Bool ? Gender.Female : Gender.Male, forceNoNick: true);
        return name is NameTriple { First.Length: > 0, Last.Length: > 0 } full ? full.First + " " + full.Last : name.ToStringShort;
    }

    static bool Unwanted(WorldAffair affair) => PhobosMail.SenderOf(affair.sender) is { } sender && OwnPost.Unwanted(sender);

    /// <summary>The towns a letter could be written from or handed in at, whoever is likeliest first. The way home is worked out only for each whose turn comes, and few do.</summary>
    static IEnumerable<Settlement> Towns(Map home, Faction? faction, float kilobytes)
    {
        var towns = new List<(Settlement Town, float Weight)>();
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction is not { IsPlayer: false } of || faction != null && of != faction || !SpacePath.InView(town.Tile, home.Tile) || !MailPlaces.Passes(town)) continue;
            bool known = PhobosMail.SenderOf(PhobosMail.KeyOf(town)) is { known: true };
            towns.Add((town, (float)WorldPostRule.Weight(SpacePath.Apart(home.Tile, town.Tile), known, unanswered.GetValueOrDefault(town.ID))));
        }
        for (int tries = 0; tries < MostTries && towns.Count > 0; tries++)
        {
            (Settlement Town, float Weight) next = towns.RandomElementByWeight(static each => each.Weight);
            towns.Remove(next);
            (double? at, bool unsettled) = MailSteps.Due(next.Town, home.Parent, kilobytes * 8000.0);
            if (at != null) yield return next.Town;
            else thinking |= unsettled;
        }
    }

    /// <summary>One of its letters is written, and handed in. False where nothing takes it home now.</summary>
    static bool Send(WorldAffair affair, string subject, string letter)
    {
        if (affair is not { def: { } def, town: { Destroyed: false } } || affair.HomeMap is not { } home || def.Worker.HandedInAt(affair) is not { } at || !Takes(at, home, def.kilobytes)) return false;
        HandIn(Compose(affair, subject, letter), at, home);
        return true;
    }

    /// <summary>Whether a town takes a letter in, and something would carry it home from there.</summary>
    internal static bool Takes(Settlement at, Map home, float kilobytes) => !at.Destroyed && MailPlaces.Passes(at) && MailSteps.Due(at, home.Parent, kilobytes * 8000.0).At != null;

    internal static void HandIn(PhobosMessage message, Settlement at, Map home)
    {
        message.marks.Add(new MailPostmark(at.LabelCap, at.Tile, Now, message.marks.Count > 0 ? RadioMailDefOf.PhobosRadio_ByHand : null));
        SatelliteMail.LeaveAt(message, at, home);
    }

    /// <summary>
    /// Its town writes about it besides, and the letter itself stands as it did (Radio 0.197.0). False where nothing takes it now: it is tried again whenever its worker likes.
    /// </summary>
    public static bool Aside(WorldAffair affair, string subject, string letter)
    {
        if (affair is not { def: { } def, town: { } town } || affair.HomeMap is not { } home || !Takes(town, home, def.kilobytes)) return false;
        HandIn(new PhobosMessage(def.kind, def.grade, Words(affair, subject).CapitalizeFirst(), Words(affair, letter))
        {
            signed = JointResearchers.Of(town).Name, data = affair.id + ":" + AsideMark, isSealed = CodeBooks.Between(town, home.Parent),
        }.From(town), town, home);
        return true;
    }

    const string AsideMark = "besides";

    /// <summary>What a town has written about lately in one kind of letter, as far as it is still remembered (Radio 0.590.0): so that it does not tell the same twice running.</summary>
    internal static List<string> TopicsFrom(WorldLetterDef def, Settlement town) => affairs.Where(affair => affair.def == def && affair.town == town && affair.letters > 0).Select(static affair => affair.topic).ToList();

    public static WorldAffair? WithId(int id) => affairs.Find(affair => affair.id == id);

    static PhobosMessage Compose(WorldAffair affair, string subject, string letter)
    {
        WorldLetterDef def = affair.def!;
        Settlement town = affair.town!;
        affair.letters++;
        string about = Words(affair, subject).CapitalizeFirst(), words = Words(affair, letter);
        (affair.came, affair.wroteAt, affair.answer, affair.answerSent, affair.until, affair.dueAt) = (false, Now, "", false, 0, 0);
        PhobosMessage message = new PhobosMessage(def.kind, def.grade, about, words) { signed = affair.writer, kilobytes = def.kilobytes, data = DataOf(affair) }.From(town);
        // Radio 0.197.0 (ML28): a stranger has no code book of anybody's.
        message.isSealed = def.from != WorldWriter.Stranger && CodeBooks.Between(town, affair.home);
        if (affair.sender != message.sender)
        {
            (message.sender, message.from) = (affair.sender, affair.writer);
            bool stranger = def.from == WorldWriter.Stranger;
            message.fromWhere = (stranger ? "PhobosRadioWorldPost_HandedInAt" : "PhobosRadioWorldPost_LivesAt").Translate(town.Label.Named("TOWN")).Resolve();
            // A stranger lives anywhere; the colony has met the others.
            if (stranger) message.place = null;
            else PhobosMail.Know(affair.sender, affair.writer);
        }
        def.Worker.Dress(affair, message);
        return message.Weigh(def.attachedKilobytes);
    }

    static string DataOf(WorldAffair affair) => affair.id + ":" + affair.letters;

    /// <summary>
    /// They write about the same again; an hour later if nothing takes it now, and not at all after many days of that. Whether it is written. <paramref name="subject"/> and <paramref name="letter"/>
    /// are the parts of its words it begins with, such as r_endsubject and r_end. The letter before it can be answered no more. Where nobody here did anything about the last, this one is unasked too,
    /// and waits for room (Radio 0.582.0, RW28).
    /// </summary>
    public static bool WriteAgain(WorldAffair affair, string subject, string letter)
    {
        // What has waited for something to come true was written long ago, and nobody here expects it (Radio 0.588.0).
        bool late = affair.stage == LongStage.True;
        if (Unwanted(affair) || affair.town is not { Destroyed: false } || !late && Now - affair.wroteAt > 2 * LostDays * GenDate.TicksPerDay) return false;
        bool unasked = late || affair.answer.Length == 0 && affair.paid == 0 && affair.outcome is "" or "gone" or "missed";
        if ((!unasked || MailBudget.Room(affair.home)) && Send(affair, subject, letter))
        {
            if (unasked) MailBudget.Wrote(affair.home);
            return true;
        }
        // One that waits is tried again every hour as it is.
        if (!late) affair.dueAt = Now + GenDate.TicksPerHour;
        return false;
    }

    // ---- It comes ----

    /// <summary>What a letter is about, while something can still come of it and it is the last one written.</summary>
    public static WorldAffair? Of(PhobosMessage message)
    {
        if (affairs.Count == 0 || message.kind?.Worker is not UI.RadioMailWorld || message.data.Split(':') is not [{ } first, { } second] || !int.TryParse(first, out int id)) return null;
        return affairs.Find(affair => affair.id == id && affair.letters.ToString() == second);
    }

    /// <summary>A letter of the world's has come to a home, and is about to be put in the mail: what it brings is here.</summary>
    internal static void Came(PhobosMessage message, Map home)
    {
        if (message.data.EndsWith(":" + AsideMark) && message.kind?.Worker is UI.RadioMailWorld && int.TryParse(message.data.Split(':')[0], out int besides) && WithId(besides) is { } about) OthersCode.Run(about.def!, () => about.def!.Worker.AsideCame(about, message));
        if (Of(message) is not { def: { } def } affair) return;
        affair.came = true;
        affair.home = home.Parent;
        if (affair.firstAt == 0) (affair.firstData, affair.firstSubject, affair.firstAt) = (message.data, message.subject, Now);
        OthersCode.Run(def, () =>
        {
            if (def.answerDays > 0f && def.Worker.Asks(affair)) affair.until = Now + (long)(def.answerDays * GenDate.TicksPerDay);
            def.Worker.Came(affair, message, home);
        });
        LongAffairs.Told(affair, message);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioWorldPost_Log".Translate(message.from.Named("FROM"), message.fromWhere.Named("WHERE"), message.subject.Named("SUBJECT")).Resolve());
        if (Seen.Wants("radio.world-letter", null, def.defName)) Seen.Note("radio.world-letter", null, message.from + ", " + message.subject + ": " + message.words, def.defName);
        // Test row 1982: a town below wrote to a home in orbit (Radio 0.249.0).
        if (SpacePath.InSpace(home.Tile) && Seen.Wants("radio.world-letter-orbit")) Seen.Note("radio.world-letter-orbit", null, message.from + ", " + message.fromWhere + " to " + home.Parent.LabelCap);
    }

    /// <summary>Its letter was thrown away unread: nobody here will ever answer it.</summary>
    internal static void Unread(PhobosMessage message)
    {
        if (Of(message) is { } affair) Close(affair);
    }

    // ---- Answers ----

    /// <summary>What the player can do about a letter, while anything can be.</summary>
    public static IEnumerable<MailAction> Choices(PhobosMessage message) => Of(message) is { came: true, HomeMap: { } home, def: { } def } affair
        ? OthersCode.Ask(def, () => affair.Open || def.Worker.Stands(affair) ? def.Worker.Choices(affair, message, home).ToList() : new List<MailAction>(), new List<MailAction>()) : Enumerable.Empty<MailAction>();

    /// <summary>Why an answer cannot go to a town from a home now, or null.</summary>
    public static string? AnswerRefusal(Map home, Settlement? to) => to is not { Destroyed: false } ? "PhobosRadioWorldPost_TownGone".Translate().Resolve()
        : SatelliteMail.SizedRefusal(WorldDefOf.PhobosRadio_WorldAnswer, home, to, WorldDefOf.PhobosRadio_WorldAnswer.requestKilobytes, 0f);

    /// <summary>
    /// Sends an answer, with silver where it has any. What comes of it is settled when it is there, by the worker's Answered, which is given <paramref name="choice"/>: a word of your own with no colon
    /// in it. Nothing is done twice.
    /// </summary>
    public static void Answer(WorldAffair affair, string choice, Settlement? to = null, int silver = 0)
    {
        to ??= affair.town;
        if (!affair.Open || affair.HomeMap is not { } home || AnswerRefusal(home, to) != null || silver > 0 && RadioParley.Silver(home, silver) != null) return;
        if (SatelliteMail.SendSized(WorldDefOf.PhobosRadio_WorldAnswer, home, to!, WorldDefOf.PhobosRadio_WorldAnswer.requestKilobytes, 0f) is not { } item) return;
        item.data = affair.id + ":" + choice;
        if (silver > 0)
        {
            TradeUtility.LaunchSilver(home, silver);
            affair.paid += silver;
        }
        (affair.answer, affair.until) = (choice, 0);
        if (silver > 0 && LetterOf(affair) is { } letter) PhobosMail.AddResult(letter, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Silver, -silver, to!.LabelCap, to));
        Note(affair, (silver > 0 ? "PhobosRadioWorldPost_AnsweredSilver".Translate(silver.Named("SILVER")) : "PhobosRadioWorldPost_Answered".Translate()).Resolve());
        Messages.Message("PhobosRadioWorldPost_Sent".Translate(to!.LabelCap.Named("TOWN")), new GlobalTargetInfo(to), MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>An answer is there.</summary>
    internal static void Reached(SatelliteMailItem item)
    {
        if (AffairOf(item) is { } affair) Reached(affair);
    }

    /// <summary>The letter whose answer is being settled now, so that what its worker does is written under it (Radio 0.266.0, MA11); null between answers.</summary>
    static PhobosMessage? settling;

    static void Reached(WorldAffair affair)
    {
        affair.answerSent = true;
        if (affair.town is { } town) unanswered.Remove(town.ID);
        if (Seen.Wants("radio.world-answer", null, affair.def!.defName)) Seen.Note("radio.world-answer", null, affair.answer + " to " + affair.writer + ", " + affair.townName, affair.def.defName);
        Under(affair, () => OthersCode.Run(affair.def!, () => affair.def!.Worker.Answered(affair, affair.answer)));
    }

    /// <summary>What is done to goodwill meanwhile is written under this matter's last letter (Radio 0.588.0: for what an answer does, and for a letter that is opened).</summary>
    internal static void Under(WorldAffair affair, System.Action what)
    {
        settling = LetterOf(affair);
        try
        {
            what();
        }
        finally
        {
            settling = null;
        }
    }

    /// <summary>An answer was lost on the way or called back: the question stands again for some days.</summary>
    internal static void AnswerLost(SatelliteMailItem item)
    {
        if (AffairOf(item) is not { } affair) return;
        (affair.answer, affair.until) = ("", Now + 3 * GenDate.TicksPerDay);
        Note(affair, "PhobosRadioWorldPost_AnswerLost".Translate().Resolve());
    }

    static WorldAffair? AffairOf(SatelliteMailItem item) =>
        item.data.Split(':') is [{ } first, { } choice] && int.TryParse(first, out int id) ? affairs.Find(affair => affair.id == id && affair.answer == choice && !affair.answerSent) : null;

    /// <summary>Its last letter, while the player keeps it.</summary>
    internal static PhobosMessage? LetterOf(WorldAffair affair) => LetterOf(DataOf(affair));

    /// <summary>The letter of the world's with this mark, while the player keeps it.</summary>
    internal static PhobosMessage? LetterOf(string data) => data.Length == 0 ? null : PhobosMail.Messages.LastOrDefault(message => message.data == data && message.kind?.Worker is UI.RadioMailWorld);

    /// <summary>Says beside its letter what has come of it.</summary>
    public static void Note(WorldAffair affair, string text)
    {
        if (LetterOf(affair) is { } message) message.note = message.note.Length == 0 ? text : message.note + "\n\n" + text;
    }

    // ---- What its workers use ----

    /// <summary>Goodwill that mail has brought or lost; what is over the limit is remembered as a favour.</summary>
    public static void Goodwill(Faction? faction, int goodwill)
    {
        if (faction is not { IsPlayer: false } || goodwill == 0 || !faction.CanChangeGoodwillFor(Faction.OfPlayer, goodwill)) return;
        // Radio 0.266.0 (MA11): under the letter being answered, what of it was goodwill and what a favour.
        int over = goodwill > 0 ? System.Math.Max(0, RadioFavours.OverFor(faction, goodwill)) : 0;
        if (goodwill > 0) RadioFavours.Thank(faction, goodwill, WorldDefOf.PhobosRadio_WorldMail);
        else faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: true, canSendHostilityLetter: true, reason: WorldDefOf.PhobosRadio_WorldMail);
        if (settling == null) return;
        if (goodwill - over != 0) PhobosMail.AddResult(settling, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Goodwill, goodwill - over, faction.Name));
        if (over > 0) PhobosMail.AddResult(settling, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Favour, over, faction.Name));
    }

    /// <summary>Everybody at a home feels it.</summary>
    public static void Everybody(Map? home, ThoughtDef? thought)
    {
        if (home == null || thought == null) return;
        // From a copy: what a thought brings about may ask the game for the same list, which fills it afresh.
        foreach (Pawn pawn in home.mapPawns.FreeColonistsSpawned.ToList()) pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(thought);
    }

    /// <summary>What came with a letter is set down where traders' goods land. [Simplification: whoever carried it is not seen.]</summary>
    public static Thing? Bring(Map home, ThingDef def, int count)
    {
        var things = new List<Thing>();
        for (int left = count; left > 0;)
        {
            Thing thing = ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
            left -= thing.stackCount = Mathf.Min(left, def.stackLimit);
            things.Add(thing);
        }
        if (things.Count > 0) DropPodUtility.DropThingsNear(DropCellFinder.TradeDropSpot(home), home, things, canRoofPunch: false, forbid: false);
        return things.FirstOrDefault();
    }

    /// <summary>So many of something, in words.</summary>
    public static string Amount(ThingDef? thing, int count) => count + " " + (thing?.label ?? "?");

    // ---- At a town, by hand ----

    static IEnumerable<(WorldAffair Affair, WorldLetterAsks Asks)> WantedAt(Settlement town)
    {
        foreach (WorldAffair affair in affairs)
            if (affair.town == town && affair.thing != null && affair.def!.Worker is WorldLetterAsks asks && asks.Wants(affair)) yield return (affair, asks);
    }

    /// <summary>What a caravan that stands at a town can hand over there, where a letter asked for it.</summary>
    internal static IEnumerable<Gizmo> Gizmos(WorldObject place, Caravan caravan)
    {
        if (affairs.Count == 0 || place is not Settlement town || !caravan.IsPlayerControlled || CaravanVisitUtility.SettlementVisitedNow(caravan) != town) yield break;
        foreach ((WorldAffair affair, WorldLetterAsks asks) in WantedAt(town))
        {
            ThingDef thing = affair.thing!;
            int has = CaravanInventoryUtility.AllInventoryItems(caravan).Where(item => item.def == thing).Sum(static item => item.stackCount);
            var give = new Command_Action
            {
                defaultLabel = "PhobosRadioWorldPost_HandOver".Translate(Amount(thing, affair.count).Named("GOODS")),
                defaultDesc = "PhobosRadioWorldPost_HandOverDesc".Translate(affair.writer.Named("WRITER"), affair.townName.Named("TOWN"), Amount(thing, affair.count).Named("GOODS")),
                icon = thing.uiIcon, iconAngle = thing.uiIconAngle, defaultIconColor = thing.uiIconColor,
                action = () => HandOver(affair, asks, caravan),
            };
            int wanted = asks.Remaining(affair);
            if (has < wanted && !(asks.TakesPart && has > 0)) give.Disable("PhobosRadioWorldPost_HandOverFew".Translate(Amount(thing, affair.count).Named("GOODS"), has.Named("HAVE")).Resolve());
            yield return give;
        }
    }

    static void HandOver(WorldAffair affair, WorldLetterAsks asks, Caravan caravan)
    {
        if (!affairs.Contains(affair) || !asks.Wants(affair) || !OthersCode.Ask(affair.def!, () => asks.Takes(affair, caravan), false)) return;
        int wanted = asks.Remaining(affair), left = wanted;
        foreach (Thing thing in CaravanInventoryUtility.TakeThings(caravan, thing =>
        {
            int take = thing.def == affair.thing ? Mathf.Min(left, thing.stackCount) : 0;
            left -= take;
            return take;
        })) thing.Destroy();
        // Radio 0.340.0 (MD3): how many were really handed over, for a letter that takes a part.
        affair.say[TownOrders.FactHanded] = (wanted - left).ToString(System.Globalization.CultureInfo.InvariantCulture);
        OthersCode.Run(affair.def!, () => asks.Brought(affair, caravan));
    }

    /// <summary>What reaches a town as a gift, with what somebody there asked for in it: the gift is theirs as any other, and this is thanked for besides.</summary>
    internal static void FromGift(List<ActiveTransporterInfo> pods, Settlement town)
    {
        if (affairs.Count == 0 || town == null || pods == null) return;
        foreach ((WorldAffair affair, WorldLetterAsks asks) in WantedAt(town).ToList())
            if (pods.Sum(pod => pod.innerContainer.Where(item => item.def == affair.thing).Sum(static item => item.stackCount)) >= affair.count) OthersCode.Run(affair.def!, () => asks.Brought(affair, null));
    }

    // ---- Words ----

    /// <summary>A part of its words, put together by the game's grammar from what is so. "" where it has none.</summary>
    public static string Words(WorldAffair affair, string root)
    {
        if (affair is not { def: { words: { } words } }) return "";
        // One that has waited may be of a town that is no more (Radio 0.588.0).
        Settlement? town = affair.town;
        GrammarRequest request = default;
        request.Includes.Add(WorldDefOf.PhobosRadio_WorldLetter);
        request.Includes.Add(words);
        var facts = new HashSet<string>();
        void Fact(string name, string? text)
        {
            if (!text.NullOrEmpty() && facts.Add(name)) request.Rules.Add(new Rule_String(name, text));
        }
        // What its worker has told goes first: a town that is no more is not the one its letter was handed in at.
        foreach (KeyValuePair<string, string> each in affair.say) Fact(each.Key, each.Value);
        Fact("writer", affair.writer);
        Fact("home", affair.home?.Label ?? "?");
        Fact("town", town?.Label ?? affair.townName);
        Fact("faction", (town?.Faction ?? affair.whose)?.Name ?? "?");
        Fact("season", (town != null ? GenLocalDate.Season(town.Tile) : affair.home is { } home ? GenLocalDate.Season(home.Tile) : Season.Spring).Label());
        request.Constants["topic"] = affair.topic;
        request.Constants["outcome"] = affair.outcome;
        request.Constants["friend"] = town?.Faction is { } faction && faction.PlayerGoodwill >= FriendGoodwill ? "true" : "false";
        request.Constants["helped"] = affair.say.ContainsKey("helper") ? "true" : "false";
        request.customizer = new JointLetters.Least(said, facts);
        return GrammarResolver.Resolve(root, request, "PhobosRadio world letter").Trim();
    }

    /// <summary>The goodwill from which a town writes as a friend does.</summary>
    const int FriendGoodwill = 40;

    // ---- Testing ----

    static List<Settlement> Nearest(Map home) => Find.WorldObjects.Settlements.Where(town => town.Faction is { IsPlayer: false, Hidden: false } && SpacePath.InView(town.Tile, home.Tile))
        .OrderByDescending(static town => MailPlaces.Passes(town)).ThenBy(town => SpacePath.Apart(home.Tile, town.Tile)).Take(12).ToList();

    /// <summary>For testing: one of every letter comes to a home now, from the towns nearest it. What came, in words.</summary>
    internal static string OneOfEach(Map home) =>
        string.Join("\n", DefDatabase<WorldLetterDef>.AllDefsListForReading.Select(def => "  " + def.defName + ": " + (Sample(def, home) is { } affair ? ComesNow(affair, home) : "nobody could write it")));

    /// <summary>For testing: one letter comes to a home now. What came, in words.</summary>
    internal static string OneNow(WorldLetterDef def, Map home, System.Action<WorldAffair>? with = null)
    {
        if (Sample(def, home) is not { } affair) return "nobody could write it";
        with?.Invoke(affair);
        return ComesNow(affair, home) + ", " + affair.townName;
    }

    static WorldAffair? Sample(WorldLetterDef def, Map home)
    {
        List<Settlement> towns = Nearest(home);
        bool needsMet = def.from == WorldWriter.Met && def.Worker is not WorldLetterKin;
        foreach (Settlement town in towns)
        {
            MetPerson? met = needsMet ? PeopleMet.Sample(home, town) : null;
            if (needsMet && met == null) continue;
            WorldAffair affair = Begin(def, home, town, "Somebody", met, def.Worker is WorldLetterLast ? LastLetters.Sample(towns.LastOrDefault(other => other != town)) : null);
            if (def.Worker.Begin(affair)) return affair;
        }
        return null;
    }

    static string ComesNow(WorldAffair affair, Map home)
    {
        PhobosMessage message = Compose(affair, "r_subject", "r_letter");
        message.marks.AddRange(MailRoutes.Straight(affair.def!.Worker.HandedInAt(affair) ?? affair.town!, home.Parent, RadioMailDefOf.PhobosRadio_ByHF, Now - 7 * GenDate.TicksPerHour, Now));
        affairs.Add(affair);
        OwnPost.Deliver(message, home);
        return message.subject;
    }

    /// <summary>For testing: answers count now, and what is to come of anything comes at once; its letters still have to travel. How many matters are open.</summary>
    internal static int MoveOn()
    {
        foreach (WorldAffair affair in affairs.ToList())
        {
            if (!affair.came || affair.stage == LongStage.Waits) continue;
            if (affair.answer.Length > 0 && !affair.answerSent) Reached(affair);
            if (affair.dueAt > 0) affair.dueAt = Now;
            Move(affair);
        }
        return affairs.Count;
    }

    /// <summary>For testing: some words of every letter, for the log.</summary>
    internal static string Samples(Map home)
    {
        var text = new System.Text.StringBuilder();
        foreach (WorldLetterDef def in DefDatabase<WorldLetterDef>.AllDefsListForReading)
            if (Sample(def, home) is { } affair)
                text.AppendLine("--- " + def.defName + (affair.topic.Length > 0 ? ", " + affair.topic : "")).AppendLine(Words(affair, "r_subject")).AppendLine(Words(affair, "r_letter")).AppendLine();
        return text.ToString();
    }
}

/// <summary>An answer of the colony's to one of the world's letters.</summary>
public sealed class SatelliteMailWorldAnswer : SatelliteMailWorker
{
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => WorldPost.Reached(item);
    public override void Lost(SatelliteMailItem item) => WorldPost.AnswerLost(item);
}

[DefOf]
public static class WorldDefOf
{
    public static SatelliteMailDef PhobosRadio_WorldAnswer = null!;
    public static RulePackDef PhobosRadio_WorldLetter = null!;
    public static HistoryEventDef PhobosRadio_WorldMail = null!;
    public static WorldLetterDef PhobosRadio_TownAlive = null!;
    public static WorldLetterDef PhobosRadio_TownLeader = null!;
    public static WorldLetterDef PhobosRadio_TownThanks = null!;
    public static WorldLetterDef PhobosRadio_LastLetter = null!;
    public static WorldLetterDef PhobosRadio_TownMeeting = null!;
    public static WorldLetterDef PhobosRadio_TownRadarNoise = null!;
    public static ThoughtDef PhobosRadio_KindnessRemembered = null!;

    static WorldDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(WorldDefOf));
}
