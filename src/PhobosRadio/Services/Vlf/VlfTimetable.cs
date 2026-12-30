using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Identity;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// One item on the colony's VLF timetable (Radio 0.496.0; docs/development/submarine-signals.md, VL9 and VL10): a broadcast to everyone of the colony's in reach,
/// or a letter to one place of its own. Saved.
/// </summary>
public sealed class VlfItem : IExposable
{
    public int id;
    public MailGrade grade;
    public string subject = "", words = "";
    /// <summary>The world object it is for, or 0 for everyone of the colony's in reach (a broadcast).</summary>
    public int toId;
    public string toLabel = "";
    public int sendsLeft;
    /// <summary>When it is next sent, and when it was posted, in absolute ticks.</summary>
    public long nextAt, postedAt;
    /// <summary>The places that have heard it, by world object id: each hears it once, though it is sent again.</summary>
    public List<int> heardBy = new();
    /// <summary>
    /// The sending a colonist was called to key it for, by <see cref="sendsLeft"/> (Radio 0.498.0, the owner's card vl-morse-key); -1 for none. A sending
    /// whose call came to nothing goes by tape the next hour.
    /// </summary>
    public int keyCalledFor = -1;
    /// <summary>
    /// A letter from home to one person aboard (Radio 0.533.0; PE26 of docs/development/strategic-submarine-people.md, slice sub-pe-s5), and who
    /// wrote it; null for a letter to the whole place, as the player's own. Only that person reads it, and may answer.
    /// </summary>
    public Pawn? forPawn, fromPawn;

    public bool Broadcast => toId == 0;

    /// <summary>Its size in bytes, as it goes on the air: subject and words.</summary>
    public int Bytes => VlfTimetable.BytesOf(subject, words);

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosVlf_Id");
        Scribe_Values.Look(ref grade, "PhobosVlf_Grade");
        Scribe_Values.Look(ref subject, "PhobosVlf_Subject", "");
        Scribe_Values.Look(ref words, "PhobosVlf_Words", "");
        Scribe_Values.Look(ref toId, "PhobosVlf_To");
        Scribe_Values.Look(ref toLabel, "PhobosVlf_ToLabel", "");
        Scribe_Values.Look(ref sendsLeft, "PhobosVlf_SendsLeft");
        Scribe_Values.Look(ref nextAt, "PhobosVlf_NextAt");
        Scribe_Values.Look(ref postedAt, "PhobosVlf_PostedAt");
        Scribe_Collections.Look(ref heardBy, "PhobosVlf_HeardBy", LookMode.Value);
        Scribe_Values.Look(ref keyCalledFor, "PhobosVlf_KeyCalledFor", -1);
        Scribe_References.Look(ref forPawn, "PhobosVlf_ForPawn", saveDestroyedThings: Persons.SavesDead(forPawn));
        Scribe_References.Look(ref fromPawn, "PhobosVlf_FromPawn", saveDestroyedThings: Persons.SavesDead(fromPawn));
        if (Scribe.mode == LoadSaveMode.PostLoadInit) heardBy ??= new List<int>();
    }
}

/// <summary>
/// The colony's VLF timetable (Radio 0.496.0, VL9 and VL10). Each item goes out <see cref="VlfFigures.sendsEach"/> times, <see cref="VlfFigures.hoursBetweenSends"/>
/// hours apart, Flash first, because nobody can say they missed it. <b>Anyone of the colony's with a receiver in reach hears it</b> (a broadcast), or the one
/// place it is for (a letter), and its people are glad of the word from home. <b>Nothing comes back</b>: no answer and no word that it arrived, so the
/// colony does not learn who heard it. Each station sends what fits in its hour on the air, at its fastest mode that reaches.
/// <para>Cost: nothing by the tick. Once a game hour, while something waits, one look at the stations and the listeners, and a sum for each station,
/// mode and listener (a few logarithms). With nothing waiting, one list's count.</para>
/// </summary>
public sealed class VlfTimetable : GameComponent
{
    /// <summary>The most items waiting at once [A]: a timetable, not an archive.</summary>
    public const int MostWaiting = 12;

    const double SecondsAnHour = 3600.0;

    List<VlfItem> items = new();
    int nextId = 1;

    public VlfTimetable(Game game) { }

    public static VlfTimetable? Current => Verse.Current.Game?.GetComponent<VlfTimetable>();

    public static IReadOnlyList<VlfItem> Items => Current?.items ?? (IReadOnlyList<VlfItem>)System.Array.Empty<VlfItem>();

    public static bool Full => Items.Count >= MostWaiting;

    static VlfFigures F => RadioRulesDef.Current.vlf;

    /// <summary>A message's size on the air, in bytes (UTF-8).</summary>
    public static int BytesOf(string subject, string words) => Encoding.UTF8.GetByteCount(subject) + Encoding.UTF8.GetByteCount(words);

    /// <summary>Somebody lives in another body now: a letter is for them, or from them, there. One for somebody who has no body any more is not sent: nobody is there to hear it.</summary>
    internal static void Follow(PersonMove move)
    {
        Current?.items.RemoveAll(item => item.forPawn != null && Persons.After(move, item.forPawn) == null);
        foreach (VlfItem item in Items) (item.forPawn, item.fromPawn) = (Persons.After(move, item.forPawn), Persons.After(move, item.fromPawn));
    }

    // ---- Posting ----

    /// <summary>Why this cannot go on the timetable now, in words; or null.</summary>
    public static string? Refusal(CompVlfStation from, string subject, string words, VlfListener? to)
    {
        if (Current == null) return "PhobosVlf_NoGame".Translate();
        if (Full) return "PhobosVlf_TimetableFull".Translate(MostWaiting.Named("COUNT"));
        if (subject.Trim().Length == 0) return "PhobosVlf_NeedSubject".Translate();
        if (BytesOf(subject, words) > F.mostBytes) return "PhobosVlf_TooLong".Translate(F.mostBytes.Named("BYTES"));
        if (to != null && !Reaches(from, to)) return "PhobosVlf_ToSelf".Translate();
        return null;
    }

    /// <summary>Puts a broadcast (<paramref name="to"/> null) or a letter on the timetable, to go out at the next hour. Returns the refusal, or null once posted.</summary>
    public static string? Post(CompVlfStation from, MailGrade grade, string subject, string words, VlfListener? to) =>
        Post(from, grade, subject, words, to, null, null);

    /// <summary>A letter for one person aboard a place, from one of their people at home (slice sub-pe-s5); the rest as <see cref="Post(CompVlfStation, MailGrade, string, string, VlfListener?)"/>.</summary>
    public static string? Post(CompVlfStation from, MailGrade grade, string subject, string words, VlfListener? to, Pawn? forPawn, Pawn? fromPawn)
    {
        if (Refusal(from, subject, words, to) is { } why) return why;
        VlfTimetable timetable = Current!;
        var item = new VlfItem
        {
            id = timetable.nextId++, grade = grade, subject = subject.Trim(), words = words.Trim(), toId = to?.Id ?? 0, toLabel = to?.Label ?? "",
            sendsLeft = System.Math.Max(1, F.sendsEach), postedAt = Find.TickManager.TicksAbs, nextAt = Find.TickManager.TicksAbs,
            forPawn = forPawn, fromPawn = fromPawn,
        };
        timetable.items.Add(item);
        Messages.Message("PhobosVlf_Posted".Translate(item.subject.Named("SUBJECT"), item.sendsLeft.Named("COUNT"), F.hoursBetweenSends.Named("HOURS")),
            from.parent, MessageTypeDefOf.TaskCompletion, historical: false);
        return null;
    }

    // ---- Sending, once an hour ----

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour != 0) return;
        VlfWhistlers.Hourly();
        HfStorms.Hourly();
        if (items.Count == 0) return;
        Send(Find.TickManager.TicksAbs);
    }

    /// <summary>What each station has left of its hour on the air, in seconds: a scratch list for one hour's sending, not saved.</summary>
    readonly Dictionary<CompVlfStation, double> airLeft = new();
    /// <summary>The stations a colonist was called to key at this hour (F7): a scratch set, not saved.</summary>
    readonly HashSet<CompVlfStation> keyersCalled = new();

    void Send(long now)
    {
        List<CompVlfStation> stations = VlfStations.OnAir.ToList();
        if (stations.Count == 0) return;
        airLeft.Clear();
        // A game hour is 3,600 seconds of air for each station.
        foreach (CompVlfStation station in stations) airLeft[station] = SecondsAnHour;
        List<VlfListener>? listeners = null;
        // F7 (fault-read 16 Dec 2026): one keyer called to a station an hour. A second call there took the same colonist off the first, so one
        // keyer's call came to nothing though its message had said they were going; a second Morse item due at that station goes by tape.
        keyersCalled.Clear();
        // Flash first; then the oldest.
        foreach (VlfItem item in items.Where(item => item.nextAt <= now).OrderByDescending(static item => item.grade).ThenBy(static item => item.postedAt).ToList())
        {
            listeners ??= VlfListeners.All();
            if (Choose(item, stations, listeners) is not var (station, mode, seconds)) continue;
            airLeft[station] -= seconds;
            // Radio 0.498.0 (the owner's card vl-morse-key): Morse at a station with a key waits up to an hour for a colonist to key it; tape otherwise.
            if (VlfKey.Wants(station, mode, item) && !keyersCalled.Contains(station) && VlfKey.Call(station, item))
            {
                keyersCalled.Add(station);
                item.keyCalledFor = item.sendsLeft;
                item.nextAt = now + GenDate.TicksPerHour;
                continue;
            }
            Deliver(item, station, mode, seconds, listeners, null, now);
        }
    }

    /// <summary>A colonist has keyed an item by hand at a station: it goes out now, at their speed. False when it is gone or the station is off the air.</summary>
    public static bool Keyed(int itemId, CompVlfStation station, Pawn pawn, double wordsPerMinute)
    {
        if (Current is not { } timetable || timetable.items.FirstOrDefault(item => item.id == itemId) is not { } item || !station.OnAir) return false;
        // F7: only while the call is current. A keyer who comes late, after the hour's wait ran out and the tape sent it, sends nothing; until 16 Dec
        // 2026 they sent it a second time within the hour.
        if (item.keyCalledFor != item.sendsLeft) return false;
        if (station.Props.modes.FirstOrDefault(VlfKey.IsMorse) is not { } mode) return false;
        double seconds = Physics.VlfRule.AirSeconds(item.Bytes, Physics.VlfRule.MorseBitsPerSecond(wordsPerMinute));
        timetable.Deliver(item, station, mode, seconds, VlfListeners.All(), pawn, Find.TickManager.TicksAbs);
        if (Seen.Wants("radio.vlf-keyed", station.parent))
            Seen.Note("radio.vlf-keyed", station.parent, pawn.LabelShort, null, new[] { new KeyValuePair<string, double>("wpm", wordsPerMinute) });
        return true;
    }

    /// <summary>One sending of an item from a station by a mode, taped or keyed by <paramref name="keyer"/>: logged, heard by every listener it reaches, and taken off once sent its times.</summary>
    void Deliver(VlfItem item, CompVlfStation station, ModeDef mode, double seconds, List<VlfListener> listeners, Pawn? keyer, long now)
    {
        item.sendsLeft--;
        item.keyCalledFor = -1;
        item.nextAt = now + (long)F.hoursBetweenSends * GenDate.TicksPerHour;
        string to = item.Broadcast ? "PhobosVlf_ToEveryone".Translate().Resolve() : item.toLabel;
        int number = F.sendsEach - item.sendsLeft;
        RadioLog.Add(RadioLogKind.World, keyer == null
            ? "PhobosVlf_LogSent".Translate(station.parent.LabelCap.Named("STATION"), item.subject.Named("SUBJECT"), to.Named("TO"), mode.LabelCap.Named("MODE"),
                number.Named("NUMBER"), F.sendsEach.Named("COUNT")).Resolve()
            : "PhobosVlf_LogKeyed".Translate(keyer.LabelShort.Named("PAWN"), station.parent.LabelCap.Named("STATION"), item.subject.Named("SUBJECT"), to.Named("TO"),
                number.Named("NUMBER"), F.sendsEach.Named("COUNT")).Resolve());
        if (Seen.Wants("radio.vlf-sent", station.parent, mode.defName))
            Seen.Note("radio.vlf-sent", station.parent, item.Broadcast ? "broadcast" : "letter", mode.defName,
                new[] { new KeyValuePair<string, double>("seconds", seconds), new KeyValuePair<string, double>("bytes", item.Bytes) });
        foreach (VlfListener listener in listeners)
            if (For(item, listener) && listener.Listening && Reaches(station, listener) && !item.heardBy.Contains(listener.Id)
                && LinkBudgetService.Vlf(station, listener.Tile, mode) is { } heard && listener.DeepEnough(heard))
                Heard(item, listener, heard);
        if (item.sendsLeft <= 0) items.Remove(item);
    }

    static bool For(VlfItem item, VlfListener listener) => item.Broadcast || item.toId == listener.Id;

    /// <summary>
    /// Whether a station's sending can be heard by a listener at all: never at the station's own home, where nobody needs it sent (fault-read 16 Dec
    /// 2026, F4). The one test the choice of station and the delivery share: until then the choice took the listener's own station for a letter, as
    /// it is no distance away and has the most to spare, and the delivery then refused it, so every sending went out and none was heard.
    /// </summary>
    public static bool Reaches(CompVlfStation station, VlfListener listener) => listener.Map == null || listener.Map != station.parent.Map;

    /// <summary>
    /// The station and mode an item goes out by this hour, and its seconds on the air: for a letter, the fastest that reaches its place (or, where none does,
    /// the one with the most to spare, sent blind); for a broadcast, the farthest-reaching, as it is for everyone. Null where no station has the air time left.
    /// </summary>
    (CompVlfStation, ModeDef, double)? Choose(VlfItem item, List<CompVlfStation> stations, List<VlfListener> listeners)
    {
        VlfListener? to = item.Broadcast ? null : listeners.FirstOrDefault(listener => listener.Id == item.toId);
        return Pick(item.Bytes, to, stations, station => airLeft[station]);
    }

    /// <summary>
    /// The station and mode a message would go out by now if nothing else waited (fault-read 16 Dec 2026, F9: the send window shows it, as the
    /// timetable chooses among every station on the air, not only the one whose window is open); null with none on the air.
    /// </summary>
    public static (CompVlfStation Station, ModeDef Mode)? WouldSend(int bytes, VlfListener? to) =>
        Pick(bytes, to, VlfStations.OnAir.ToList(), static _ => SecondsAnHour) is var (station, mode, _) ? (station, mode) : null;

    /// <summary>The choice itself, for a message of <paramref name="bytes"/>, among stations with <paramref name="airLeft"/> seconds of their hour left.</summary>
    static (CompVlfStation, ModeDef, double)? Pick(int bytes, VlfListener? to, List<CompVlfStation> stations, System.Func<CompVlfStation, double> airLeft)
    {
        (CompVlfStation, ModeDef, double)? best = null;
        double bestScore = double.NegativeInfinity;
        foreach (CompVlfStation station in stations)
        {
            if (to != null && !Reaches(station, to)) continue;
            foreach (ModeDef mode in station.Props.modes)
            {
                double margin = to != null && LinkBudgetService.Vlf(station, to.Tile, mode) is { } heard ? Reached(to, heard)
                    : to == null ? LinkBudgetService.VlfReachKm(station, mode) : double.NegativeInfinity;
                double bps = LinkBudgetService.VlfBitsPerSecond(station.Props, mode, to != null ? System.Math.Max(0.0, margin) : 0.0);
                double seconds = Physics.VlfRule.AirSeconds(bytes, bps);
                if (seconds > airLeft(station)) continue;
                // A letter: reaching first, then speed; a broadcast: the reach.
                double score = to != null ? (margin >= 0 ? 1e6 + bps : margin) : margin;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = (station, mode, seconds);
                }
            }
        }
        return best;
    }

    /// <summary>
    /// What a letter has to spare at its listener, in dB, for the choice of station: below nought where its aerial is deeper than the station is heard
    /// (Radio 0.508.0, VL17), by the metres too deep at the sea's loss, so the station that comes nearest is chosen and the letter goes blind, as for one out of reach.
    /// </summary>
    static double Reached(VlfListener to, VlfHeard heard)
    {
        if (to.DeepEnough(heard) || !heard.Heard) return heard.MarginDb;
        return -System.Math.Max(1e-3, to.AerialDepthMetres - heard.DepthMetres);
    }

    /// <summary>A place of the colony's heard an item: its people are glad of the word from home. What was done stands under the radio log, never told back.</summary>
    static void Heard(VlfItem item, VlfListener listener, VlfHeard heard)
    {
        item.heardBy.Add(listener.Id);
        // Radio 0.508.0 (VL16): a boat that hears home by VLF is not silent.
        if (listener.Hulls is { Count: > 0 } hulls) GameComponent_PhobosHomeHeard.Current?.Heard(hulls);
        ThoughtDef thought = VlfDefOf.PhobosRadio_WordByVlf;
        int stage = item.Broadcast ? 0 : 1;
        if (item.forPawn != null)
        {
            // Slice sub-pe-s5: a letter for one person aboard is theirs alone, and they may answer it from periscope depth.
            if (listener.People.Contains(item.forPawn)) SeaLetters.Read(item.forPawn, item.fromPawn);
        }
        else
            foreach (Pawn pawn in listener.People.ToList())
                pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(ThoughtMaker.MakeThought(thought, stage));
        // Radio 0.508.0: a boat's ears (a fitted receiver, her crew aboard) are their own case, with how deep her aerial was.
        string kind = listener.Aboard != null && listener.ListensUnderWay ? "boat" : listener.Caravan != null ? "caravan" : "home";
        if (Seen.Wants("radio.vlf-heard", null, kind))
            Seen.Note("radio.vlf-heard", null, listener.Label, kind,
                new[] { new KeyValuePair<string, double>("marginDb", heard.MarginDb), new KeyValuePair<string, double>("km", heard.Km),
                    new KeyValuePair<string, double>("aerialMetres", listener.AerialDepthMetres) });
    }

    // ---- Words for the station ----

    /// <summary>A mode's speed as players read it: words a minute for Morse, bits a second for data.</summary>
    public static string SpeedText(CompProperties_VlfStation station, ModeDef mode) => mode.modem == null
        ? "PhobosVlf_SpeedWords".Translate(mode.wordsPerMinute.ToString("0").Named("WPM")).Resolve()
        : "PhobosVlf_SpeedBits".Translate(LinkBudgetService.VlfBitsPerSecond(station, mode, 0.0).ToString("0").Named("BPS")).Resolve();

    /// <summary>A time on the air in words: seconds, minutes or hours of the game's clock.</summary>
    public static string AirTimeText(double seconds)
    {
        if (double.IsInfinity(seconds) || double.IsNaN(seconds)) return "PhobosVlf_NeverOnAir".Translate();
        if (seconds < 60.0) return "PhobosVlf_Seconds".Translate(System.Math.Ceiling(seconds).ToString("0").Named("COUNT"));
        if (seconds < SecondsAnHour) return "PhobosVlf_Minutes".Translate(System.Math.Ceiling(seconds / 60.0).ToString("0").Named("COUNT"));
        return "PhobosVlf_Hours".Translate((seconds / SecondsAnHour).ToString("0.#").Named("COUNT"));
    }

    /// <summary>What waits on the timetable, for a station's inspect text.</summary>
    public static string WaitingText(CompVlfStation station)
    {
        IReadOnlyList<VlfItem> list = Items;
        if (list.Count == 0) return "PhobosVlf_NothingWaiting".Translate();
        long next = list.Min(static item => item.nextAt) - Find.TickManager.TicksAbs;
        return "PhobosVlf_Waiting".Translate(list.Count.Named("COUNT"), ((int)System.Math.Max(next, 0)).ToStringTicksToPeriod().Named("TIME"));
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref items, "PhobosVlf_Items", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosVlf_NextId", 1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) items = items?.Where(static item => item != null).ToList() ?? new List<VlfItem>();
    }
}

[DefOf]
public static class VlfDefOf
{
    public static ThoughtDef PhobosRadio_WordByVlf = null!;

    static VlfDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(VlfDefOf));
}
