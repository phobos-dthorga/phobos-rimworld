using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Mail;

/// <summary>
/// The colony's mail (Framework 0.439.0; docs/development/radio-mail.md, slice 1): one list of messages for all its homes, kept until the player throws them away or the
/// limit lets the oldest go. <b>Any mod can post here</b>: make a <see cref="PhobosMessage"/> and hand it to <see cref="Deliver"/>. Nothing here knows how it travelled;
/// whoever carries mail decides whether and when it comes, and puts the postmarks on.
/// <para>How a message makes itself known is the owner's card of 4 Dec 2026 (<see cref="MailboxRule.Telling"/>), or what the player has chosen for that sender. The window it
/// is read in is whoever sets <see cref="Reader"/>; with none, a plain box shows it.</para>
/// <para>Cost: nothing while nothing comes. A kept message is words in a list. One coming in is a look through the senders, and through the messages only when the box is full.</para>
/// </summary>
public static class PhobosMail
{
    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Mail");

    static List<PhobosMessage> messages = new();
    static List<MailSender> senders = new();
    /// <summary>The pieces the colony sent, once done, the oldest first (Framework 0.505.0; MA40).</summary>
    static List<MailSent> sent = new();
    static int nextId = 1;
    static int toldFullTick = -99999;
    /// <summary>The player has been told once that old reports go by themselves (Framework 0.978.0; SI63). Saved.</summary>
    static bool toldReportsGo;

    // What the alert and the lamps ask every frame or so, counted again only when something has changed.
    static readonly Dictionary<MapParent, int> unreadAt = new();
    static readonly Dictionary<PhobosMailFolderDef, int> unreadIn = new();
    static int unread, unreadAnywhere, unreadInbox;
    static int counted = -1;

    /// <summary>Goes up whenever a message or what is settled about a sender changes: whoever shows them reads them again.</summary>
    public static int Version { get; private set; }

    /// <summary>Every message kept, the oldest first.</summary>
    public static IReadOnlyList<PhobosMessage> Messages => messages;

    public static IReadOnlyList<MailSender> Senders => senders;

    /// <summary>Every sent piece kept, the oldest first (Framework 0.505.0; MA40).</summary>
    public static IReadOnlyList<MailSent> Sent => sent;

    /// <summary>Opens the mail at a message, or at what is new with none given. Set by whoever has a window for it.</summary>
    public static Action<PhobosMessage?>? Reader { get; set; }

    internal static void Clear()
    {
        messages = new List<PhobosMessage>();
        senders = new List<MailSender>();
        sent = new List<MailSent>();
        nextId = 1;
        toldFullTick = -99999;
        toldReportsGo = false;
        // Framework 0.507.0 (MA13 to MA15): the ties between places and the promises made by mail are the mail's, and go with it.
        MailTies.Clear();
        MailPromises.Clear();
        Changed();
    }

    internal static void ExposeData()
    {
        Scribe_Collections.Look(ref messages, "PhobosMailMessages", LookMode.Deep);
        Scribe_Collections.Look(ref senders, "PhobosMailSenders", LookMode.Deep);
        Scribe_Collections.Look(ref sent, "PhobosMailSent", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosMailNextId", 1);
        Scribe_Values.Look(ref toldReportsGo, "PhobosMailToldReportsGo");
        MailTies.ExposeData();
        MailPromises.ExposeData();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        messages ??= new List<PhobosMessage>();
        senders ??= new List<MailSender>();
        sent ??= new List<MailSent>();
        sent.RemoveAll(static record => record == null);
        messages.RemoveAll(message => message == null);
        senders.RemoveAll(sender => sender == null || sender.key.NullOrEmpty());
        Changed();
    }

    static void Changed() => Version++;

    /// <summary>
    /// Throws away copies that older versions put here (Framework 0.465.1): mail by radio could come many times over before Radio 0.220.1. Once for each game, when it is
    /// loaded; a mailbox without copies is left as it is.
    /// </summary>
    internal static void DropCopies()
    {
        if (messages.Count < 2) return;
        List<int> go = MailboxRule.Copies(messages.ConvertAll(static message => new MailCopy(SameOf(message), message.read, message.pinned)));
        if (go.Count == 0) return;
        var gone = go.Select(static index => messages[index]).ToHashSet();
        messages.RemoveAll(gone.Contains);
        foreach (PhobosMessage message in gone) Letter_PhobosMail.Drop(message);
        Changed();
        FrameworkMod.Logger.Info("Threw away " + gone.Count + " copies of letters that had come more than once; " + messages.Count + " letters are kept.");
    }

    /// <summary>
    /// Everything two copies of one letter share; "" for one with no postmarks, which nothing carried here. They were written and came in the same ticks, about the same, with
    /// the same thing or quest. Their words may differ, as each opening chose its greeting again; only among the colony's own reports, where one tick may bring several, do the words count.
    /// </summary>
    static string SameOf(PhobosMessage message)
    {
        if (message.marks.Count < 2) return "";
        bool ours = SenderOf(message.sender) is { ours: true };
        return string.Join("\n", message.sender, message.kind?.defName, message.home?.ID, message.arrivedAt, message.subject, message.data, message.thing?.ThingID,
            string.Join(";", message.marks.Select(static mark => mark.place + "@" + mark.at)), ours ? message.words : "");
    }

    // ---- What came of it, and what was sent (Framework 0.505.0; docs/development/radio-mail-answers.md, MA11, MA12, MA40, MA44) ----

    /// <summary>
    /// Adds what came of a letter, now or later. One added after it was read marks it in the list (MA12), and Sent's record of the piece it answers takes it too.
    /// Cost: a look over the sent records, when something happens.
    /// </summary>
    public static void AddResult(PhobosMessage message, MailResult result)
    {
        message.results.Add(result);
        if (message.read) message.newResults = true;
        if (message.piece != 0)
            foreach (MailSent record in sent)
                if (record.piece == message.piece && record.home == message.home) record.results.Add(result);
        Changed();
        if (Seen.Wants("framework.mail-result", null, result.kind?.defName)) Seen.Note("framework.mail-result", null, message.from + ": " + result.Line, result.kind?.defName);
    }

    /// <summary>The letter that answered a piece, while it is kept.</summary>
    public static PhobosMessage? AnswerTo(MailSent record) => record.piece == 0 ? null : messages.FindLast(message => message.piece == record.piece && message.home == record.home);

    /// <summary>
    /// Keeps a piece the colony sent, once it is done, with what came of it so far. The oldest records go first when they and the letters fill the mailbox, and before any
    /// letter does (<see cref="MailboxRule.SentToLetGo"/>).
    /// </summary>
    public static void KeepSent(MailSent record)
    {
        // What came of it went into its answer, where there is one: that answer's list is the whole of it.
        if (AnswerTo(record) is { } answer)
        {
            record.state = MailSentState.Answered;
            record.results = answer.results.ToList();
        }
        sent.Add(record);
        LetGoOfSent();
        Changed();
        if (Seen.Wants("framework.mail-sent", null, record.state.ToString())) Seen.Note("framework.mail-sent", null, record.what + " to " + record.to, record.state.ToString(),
            new[] { new KeyValuePair<string, double>("kept", sent.Count) });
    }

    static void LetGoOfSent()
    {
        int go = MailboxRule.SentToLetGo(sent.Count, messages.Count, FrameworkMod.Settings.mostMailKept);
        if (go > 0) sent.RemoveRange(0, go);
    }

    /// <summary>Takes the mark of something new off a letter, once it is opened.</summary>
    public static void SeenResults(PhobosMessage message)
    {
        if (!message.newResults) return;
        message.newResults = false;
        Changed();
    }

    // ---- Coming in ----

    /// <summary>
    /// Puts a message in the mail and tells the player, as its grade says or as they have chosen. False when it is not kept: its sender is blocked or set to be off, or the
    /// box is full. What it stands for has happened all the same, and is the caller's to do.
    /// </summary>
    /// <param name="letter">The letter it shows as where it shows as one, for a message that has one of its own (with choices in it); otherwise it gets a plain one.</param>
    /// <param name="loud">It tells the player as its grade says even from a quiet folder (Framework 0.465.0): for the few such messages that cannot wait to be found.</param>
    /// <param name="usual">How it tells the player where its sender has no choice of theirs, in place of its grade's way (Framework 0.646.0): a notice's kind's.</param>
    public static bool Deliver(PhobosMessage message, Func<Letter>? letter = null, bool loud = false, MailTelling? usual = null)
    {
        MailSender sender = SenderOf(message.sender, message.from);
        if (sender.blocked) return false;
        message.stranger = !sender.known && !messages.Any(other => other.sender == message.sender);
        message.grade = MailboxRule.GradeOf(message.grade, sender.known);
        message.told = MailboxRule.Telling(message.grade, sender.Telling ?? usual, message.kind?.folder is { quiet: true }, loud);
        if (message.told == MailTelling.Off) return false;
        if (!MakeRoom(message)) return false;
        message.arrivedAt = Find.TickManager.TicksAbs;
        // Framework 0.640.0 (computers kit, CK14): mail with a size is a file of its home's, and a full store may lose it, as its setting says.
        message.keepOnArrival = letter != null || loud;
        if (message.FileBits > 0 && message.home is { HasMap: true } at && !Computing.DataFiles.Arrive(at.Map, message)) return false;
        message.id = nextId++;
        messages.Add(message);
        LetGoOfSent();
        Changed();
        Tell(message, letter);
        // Framework 0.504.1 (MA5): a value that came empty leaves a hole in the words, such as "Our trader ()"; it is a fault of ours to chase.
        if (Logger.DebugEnabled && MailTextRule.Holes(message.words) is { Count: > 0 } holes)
            Logger.Debug("A letter from " + message.from + " (" + (message.kind?.defName ?? "no kind") + ") came with " + string.Join(", ", holes) + " in its words: " + message.subject);
        if (Seen.Wants("framework.mail-told", null, message.told.ToString())) Seen.Note("framework.mail-told", null, message.grade + ": " + message.from + ", " + message.subject, message.told.ToString());
        return true;
    }

    /// <summary>Lets go of what may go until there is room; whether the message may come in.</summary>
    static bool MakeRoom(PhobosMessage message)
    {
        int most = FrameworkMod.Settings.mostMailKept;
        if (messages.Count < most) return true;
        List<int> go = MailboxRule.ToLetGo(messages.Select(kept => new MailKept(kept.grade, kept.read, kept.pinned, kept.arrivedAt, kept.kind?.folder is { quiet: true })).ToList(), most);
        if (go.Count > 0)
        {
            var gone = go.Select(index => messages[index]).ToHashSet();
            messages.RemoveAll(gone.Contains);
            Changed();
            if (Seen.Wants("framework.mail-let-go")) Seen.Note("framework.mail-let-go", null, gone.Count + " of " + (messages.Count + gone.Count), null, new[] { new KeyValuePair<string, double>("kept", messages.Count) });
        }
        if (MailboxRule.Takes(message.grade, messages.Count, most)) return true;
        int now = Find.TickManager.TicksGame;
        if (now - toldFullTick < GenDate.TicksPerDay && now >= toldFullTick) return false;
        toldFullTick = now;
        Verse.Messages.Message("PhobosMail_Full".Translate(message.from.Named("FROM"), most.Named("MOST")), MessageTypeDefOf.NegativeEvent, historical: false);
        return false;
    }

    static void Tell(PhobosMessage message, Func<Letter>? letter)
    {
        switch (message.told)
        {
            case MailTelling.PopUp:
                PhobosMailDefOf.PhobosFramework_Mail.arriveSound?.PlayOneShotOnCamera();
                if (MailboxRule.MayPause(message.grade) && Prefs.AutomaticPauseMode >= AutomaticPauseMode.MajorThreat) Find.TickManager.Pause();
                Open(message);
                break;
            case MailTelling.Letter:
                Letter shown = letter?.Invoke() ?? Letter_PhobosMail.For(message);
                if (letter != null) message.choiceLetter = shown;
                Find.LetterStack.ReceiveLetter(shown);
                break;
            case MailTelling.Message:
                MailNotices.Line(message);
                break;
        }
    }

    // ---- Reading ----

    /// <summary>Opens the mail at a message, or at what is new.</summary>
    public static void Open(PhobosMessage? message = null)
    {
        message ??= FirstNew();
        if (Reader is { } reader)
        {
            reader(message);
            return;
        }
        if (message == null) return;
        Find.WindowStack.Add(new Dialog_MessageBox(message.words + (message.note.Length > 0 ? "\n\n" + message.note : ""), title: message.from + ": " + message.subject));
        SetRead(message);
    }

    /// <summary>The most urgent message not yet read, the oldest of those first; null with none.</summary>
    public static PhobosMessage? FirstNew()
    {
        PhobosMessage? first = null;
        foreach (PhobosMessage message in messages)
            if (!message.read && MailboxRule.Lit(message.told) && (first == null || message.grade > first.grade)) first = message;
        return first;
    }

    public static PhobosMessage? WithId(int id) => messages.FirstOrDefault(message => message.id == id);

    public static void SetRead(PhobosMessage message, bool read = true)
    {
        if (message.read == read) return;
        message.read = read;
        Changed();
        // Its letter has nothing more to say.
        if (read) Letter_PhobosMail.Drop(message);
    }

    public static void SetPinned(PhobosMessage message, bool pinned)
    {
        if (message.pinned == pinned) return;
        message.pinned = pinned;
        Changed();
    }

    /// <summary>Throws a message away.</summary>
    public static void Discard(PhobosMessage message)
    {
        if (!messages.Remove(message)) return;
        Changed();
        Letter_PhobosMail.Drop(message);
    }

    /// <summary>
    /// Lets go of all but the last few messages of one kind that share their <see cref="PhobosMessage.data"/> (Framework 0.470.0): for letters that go on and on between two people. Pinned
    /// ones stay. Returns how many went.
    /// </summary>
    public static int KeepLast(PhobosMailKindDef kind, string data, int most) => KeepLast(message => message.kind == kind && message.data == data, most);

    /// <summary>
    /// Lets go of all but the latest few reports of each of these kinds of notice (Framework 0.978.0; docs/development/signals-intelligence.md, SI63), read or not: reports nobody reads
    /// must never crowd letters out of the box. Pinned ones stay. The player is told the first time any go, and never again.
    /// </summary>
    /// <param name="keys">The kinds, by their senders' keys.</param>
    internal static void KeepLatestReports(IReadOnlyList<string> keys, int most)
    {
        if (messages.Count <= most) return;
        int gone = 0;
        foreach (string key in keys) gone += KeepLast(message => message.sender == key, most);
        if (gone == 0) return;
        if (Seen.Wants("framework.mail-reports-let-go"))
            Seen.Note("framework.mail-reports-let-go", null, gone + " of " + (messages.Count + gone), null, new[]
            {
                new KeyValuePair<string, double>("gone", gone), new KeyValuePair<string, double>("kept", messages.Count),
                // The most still kept of one kind, pinned ones apart: read back, so a limit that did not hold shows.
                new KeyValuePair<string, double>("left", keys.Max(key => messages.Count(message => message.sender == key && !message.pinned))),
            });
        if (toldReportsGo) return;
        toldReportsGo = true;
        Verse.Messages.Message("PhobosMail_ReportsGo".Translate(NoticeRule.KeptOfAKind.Named("MOST"), gone.Named("COUNT")), MessageTypeDefOf.NeutralEvent, historical: false);
    }

    static int KeepLast(Predicate<PhobosMessage> which, int most)
    {
        List<PhobosMessage> same = messages.FindAll(which);
        if (same.Count <= most) return 0;
        List<int> go = MailboxRule.BeforeTheLast(same.ConvertAll(static message => message.pinned), most);
        if (go.Count == 0) return 0;
        var gone = go.Select(index => same[index]).ToHashSet();
        messages.RemoveAll(gone.Contains);
        foreach (PhobosMessage message in gone) Letter_PhobosMail.Drop(message);
        Changed();
        return gone.Count;
    }

    // ---- Many at once (Framework 0.464.0): one change of the mail, however many it is done to ----

    /// <summary>Marks many messages read or new, by their numbers. Returns how many changed.</summary>
    public static int SetRead(IReadOnlyCollection<int> ids, bool read)
    {
        int done = 0;
        foreach (PhobosMessage message in messages)
        {
            if (message.read == read || !ids.Contains(message.id)) continue;
            message.read = read;
            if (read) Letter_PhobosMail.Drop(message);
            done++;
        }
        if (done > 0) Changed();
        return done;
    }

    /// <summary>Pins or unpins many messages, by their numbers. Returns how many changed.</summary>
    public static int SetPinned(IReadOnlyCollection<int> ids, bool pinned)
    {
        int done = 0;
        foreach (PhobosMessage message in messages)
        {
            if (message.pinned == pinned || !ids.Contains(message.id)) continue;
            message.pinned = pinned;
            done++;
        }
        if (done > 0) Changed();
        return done;
    }

    /// <summary>Throws many messages away, by their numbers. One that is pinned stays: a pin is a promise. Returns how many went.</summary>
    public static int Discard(IReadOnlyCollection<int> ids)
    {
        int done = 0;
        for (int i = messages.Count - 1; i >= 0; i--)
        {
            PhobosMessage message = messages[i];
            if (message.pinned || !ids.Contains(message.id)) continue;
            messages.RemoveAt(i);
            Letter_PhobosMail.Drop(message);
            done++;
        }
        if (done > 0) Changed();
        return done;
    }

    /// <summary>Of many messages by their numbers: how many there are, how many are pinned and how many of the rest are new. For what is asked before they are thrown away.</summary>
    public static (int All, int Pinned, int Unread) CountOf(IReadOnlyCollection<int> ids)
    {
        (int all, int pinned, int unread) = (0, 0, 0);
        foreach (PhobosMessage message in messages)
        {
            if (!ids.Contains(message.id)) continue;
            all++;
            if (message.pinned) pinned++;
            else if (!message.read) unread++;
        }
        return (all, pinned, unread);
    }

    /// <summary>How many messages are new in all the colony's mail; one whose sender is set to the inbox only does not count.</summary>
    public static int Unread
    {
        get
        {
            Count();
            return unread;
        }
    }

    /// <summary>
    /// How many messages of one folder are still to be read (Framework 0.465.0); null is the inbox. Every unread one counts here, quiet or not: it is the folder's own
    /// count, which the alert and the lamps never show. Counted with the others, only when the mail has changed.
    /// </summary>
    public static int UnreadIn(PhobosMailFolderDef? folder)
    {
        if (messages.Count == 0) return 0;
        Count();
        return folder == null ? unreadInbox : unreadIn.GetValueOrDefault(folder);
    }

    /// <summary>The same at one of the colony's places. What came for a place that is no more is everybody's.</summary>
    public static int UnreadAt(MapParent? home)
    {
        if (messages.Count == 0 || home == null) return 0;
        Count();
        return unreadAnywhere + unreadAt.GetValueOrDefault(home);
    }

    static void Count()
    {
        if (counted == Version) return;
        counted = Version;
        unreadAt.Clear();
        unreadIn.Clear();
        unread = unreadAnywhere = unreadInbox = 0;
        foreach (PhobosMessage message in messages)
        {
            if (message.read) continue;
            if (message.kind?.folder is { } folder) unreadIn[folder] = unreadIn.GetValueOrDefault(folder) + 1;
            else unreadInbox++;
            if (!MailboxRule.Lit(message.told)) continue;
            unread++;
            if (message.home is { Destroyed: false } home) unreadAt[home] = unreadAt.GetValueOrDefault(home) + 1;
            else unreadAnywhere++;
        }
    }

    // ---- Who writes ----

    /// <summary>The key of a place that writes.</summary>
    public static string KeyOf(WorldObject place) => "Place_" + place.ID;

    static MailSender SenderOf(string key, string name)
    {
        MailSender? sender = senders.FirstOrDefault(each => each.key == key);
        if (sender == null)
        {
            senders.Add(sender = new MailSender { key = key });
            Changed();
        }
        sender.name = name;
        return sender;
    }

    public static MailSender? SenderOf(string key)
    {
        foreach (MailSender sender in senders)
            if (sender.key == key) return sender;
        return null;
    }

    /// <summary>The colony knows them: it has written to them, works with them, or the player has let them in. Whoever was blocked no longer is.</summary>
    public static void Know(string key, string name)
    {
        MailSender sender = SenderOf(key, name);
        if (sender is { known: true, blocked: false }) return;
        sender.known = true;
        sender.blocked = false;
        Changed();
    }

    /// <summary>
    /// One of the colony's own writes reports (Framework 0.442.0): it is no stranger, and the player may choose how often. <paramref name="usual"/> is how often until they do.
    /// One the player has blocked stays blocked.
    /// </summary>
    public static MailSender KnowOurs(string key, string name, MailOften usual)
    {
        MailSender sender = SenderOf(key, name);
        bool news = sender.Usually(usual) || !sender.known;
        sender.known = true;
        if (news) Changed();
        return sender;
    }

    /// <summary>
    /// A kind of notice is a sender of the colony's own (Framework 0.646.0; docs/development/notices.md, NT2), with a row on the Senders page from the game's start,
    /// so the player may choose how loud it is before the first one comes. One the player has blocked stays blocked.
    /// </summary>
    public static MailSender KnowNotice(Notices.PhobosNoticeKindDef kind)
    {
        MailSender sender = SenderOf(kind.SenderKey, kind.LabelCap);
        if (sender is { known: true, ours: true }) return sender;
        (sender.known, sender.ours) = (true, true);
        Changed();
        return sender;
    }

    /// <summary>Every kind of notice has its row (at a game's start).</summary>
    public static void KnowNotices()
    {
        foreach (Notices.PhobosNoticeKindDef kind in DefDatabase<Notices.PhobosNoticeKindDef>.AllDefsListForReading) KnowNotice(kind);
    }

    public static void SetOften(MailSender sender, MailOften often)
    {
        if (sender.Often == often) return;
        sender.Often = often;
        Changed();
        if (Seen.Wants("framework.mail-often", null, often.ToString())) Seen.Note("framework.mail-often", null, sender.name, often.ToString());
    }

    /// <summary>Somebody who writes is no more and has no letters here: they need no row.</summary>
    public static void Forget(string key)
    {
        if (messages.Any(message => message.sender == key) || senders.RemoveAll(sender => sender.key == key && sender.Telling == null && !sender.blocked) == 0) return;
        Changed();
    }

    public static bool Blocked(string key) => SenderOf(key) is { blocked: true };

    /// <summary>Whether what they send is thrown away unread. What has come already stays.</summary>
    public static void SetBlocked(MailSender sender, bool blocked)
    {
        if (sender.blocked == blocked) return;
        sender.blocked = blocked;
        Changed();
        if (blocked && Seen.Wants("framework.mail-blocked")) Seen.Note("framework.mail-blocked", null, sender.name);
    }

    /// <summary>How all that somebody sends makes itself known from now on; null for as each message's grade says.</summary>
    public static void SetTelling(MailSender sender, MailTelling? telling)
    {
        if (sender.Telling == telling) return;
        sender.Telling = telling;
        Changed();
    }
}

/// <summary>Saves the colony's mail (Framework 0.439.0), and tidies an older save's once. Nothing is done in play.</summary>
public sealed class GameComponent_PhobosMail : GameComponent
{
    /// <summary>The reports of an older save have been looked over once in this game (Framework 0.978.0). Not saved: with nothing to tidy, a look costs next to nothing.</summary>
    [Unsaved] bool tidied;

    // Made once for each game, new or loaded: nothing of another game's mail stays, even in a save from before this existed.
    public GameComponent_PhobosMail(Game game) => PhobosMail.Clear();

    public override void ExposeData() => PhobosMail.ExposeData();

    // Only now is everything loaded that a letter refers to.
    public override void FinalizeInit()
    {
        PhobosMail.DropCopies();
        PhobosMail.KnowNotices();
    }

    // Framework 0.507.0 (MA13): once a game hour, the promises made by mail are looked at; in the first, old reports go too (Framework 0.978.0, SI63). Nothing else ticks here.
    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour != 307) return;
        MailPromises.Hourly();
        if (tidied) return;
        tidied = true;
        MailNotices.Tidy();
    }
}

/// <summary>
/// The colony's mail as files of its homes (Framework 0.640.0; docs/development/computers-kit.md, CK13; the owner's card of 13 Dec 2026, "Mail and its
/// pictures"): every message with a size, kept at the home it came to. Deleting one to make room throws it away.
/// </summary>
public sealed class MailFiles : Computing.IDataFileSource
{
    public static readonly MailFiles Instance = new();

    public void FilesAt(Map home, List<Computing.IDataFile> into)
    {
        foreach (PhobosMessage message in PhobosMail.Messages)
            if (message.FileBits > 0 && message.home?.Map == home) into.Add(message);
    }

    public bool Drop(Computing.IDataFile file)
    {
        if (file is not PhobosMessage message || message.FileKeep) return false;
        PhobosMail.Discard(message);
        return true;
    }

    /// <summary>Its store's disk failed (Framework 0.661.0; CK37): a pinned letter is lost too, but one shown with choices of its own, or one that
    /// cannot wait to be read, never is.</summary>
    public bool Lose(Computing.IDataFile file)
    {
        if (file is not PhobosMessage message || message.KeptFromArrival) return false;
        PhobosMail.Discard(message);
        return true;
    }
}
