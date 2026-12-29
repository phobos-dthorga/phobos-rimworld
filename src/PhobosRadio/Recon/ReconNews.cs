using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Notices;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Recon;

/// <summary>
/// What the recon pictures found, told once (Radio 0.591.0; docs/development/signals-intelligence.md, SI56 to SI60). A reading with nothing new says nothing; what is new waits on its
/// place's marks, and what follows a thing on the move on its track, until the home's computers have finished or six hours have passed (<see cref="ReconNewsRule.Due"/>). Then it goes
/// out as one line and one report, with a line for each place. A thing heading for one of the colony's homes, and a town gathering for an attack, never wait here: they are told at once
/// (<see cref="ReconTracks"/>, <see cref="Phobos.Radio.Services.PlanSigns"/>).
/// <para><b>What is told is the difference since the last report</b>, not a list of what each picture said: a quick look and its whole picture, or light and radar, tell of a camp once,
/// and one that came and went between two reports is not told of at all.</para>
/// <para>What is saved: on each mark what its sense knows of the place, and, only while news waits, what was known at the last report. Cost: one flag read every 250 ticks. While news
/// waits, a walk over the marks and of that home's computers' queues.</para>
/// </summary>
public static class ReconNews
{
    /// <summary>Something may be waiting. A save may hold news: the first look finds it.</summary>
    static bool waiting = true;

    internal static void Clear() => waiting = true;

    /// <summary>There is news to tell, once its home's computers have finished.</summary>
    internal static void Waits() => waiting = true;

    // ---- What a reading taught ----

    /// <summary>
    /// A picture has been read, and its mark is about to be written: what the place's marks know is brought up to date, and what is new waits to be told. Returns what changed since
    /// before this reading, for the radio log; null at a place with no mark before.
    /// </summary>
    /// <param name="here">Every mark at the place, the picture's own among them, its lines still as they were.</param>
    /// <param name="with">The pictures read together with it by Picture fusion.</param>
    internal static ReconChange? Learn(ReconMark mark, List<ReconMark> here, bool first, ReconPicture picture, List<ReconThing> found, IReadOnlyList<ReconPicture>? with, double needs)
    {
        List<ReconPicture> read = (with ?? new List<ReconPicture>()).Prepend(picture).ToList();
        List<ReconThing> held = read.SelectMany(static one => one.seen).Select(static seen => seen.AsThing()).ToList();
        foreach (ReconMark one in here)
        {
            one.known ??= Remembered(one, held);
            one.told ??= one.known.ToList();
        }
        List<ReconThing> before = Known(here);
        List<(ReconSense Sense, double Sharpness)> pictures = read.Where(static one => one.sense != ReconSense.Signals).Select(static one => (one.sense, one.ReadSharpness)).ToList();
        ReconNewsRule.Read(here.ConvertAll(one => new ReconKnowing(one.sense, one.known!, one.taken > picture.taken)), picture.sense, found, held, pictures, needs);
        ReconChange change = ReconNewsRule.Between(before, Known(here));
        string by = picture.sense == ReconSense.Signals ? "log" : "picture";
        if (change.Gone.Count > 0 && Seen.Wants("radio.recon-gone", null, by))
            Seen.Note("radio.recon-gone", null, picture.place + ": " + Lines(change.Gone, state: false), by, new[]
            {
                // How plainly the pictures would have shown the faintest of them, against what the reader needs: 1 or more, or it was never theirs to say.
                new KeyValuePair<string, double>("shown", change.Gone.Min(thing => ReconNewsRule.Shown(thing, pictures)) / needs),
            });
        if (News(here).Any)
        {
            if (!here.Any(static one => one.news > 0)) mark.news = Find.TickManager.TicksGame;
            Waits();
        }
        else Settle(here, told: false);
        return first ? null : change;
    }

    /// <summary>
    /// What a mark from before 0.591.0 knows, which kept only its lines: whatever the pictures read now hold that its lines name. Anything else they name is left alone, since nothing
    /// says any more what it was: at worst one thing gone is not told of, once.
    /// </summary>
    static List<ReconThing> Remembered(ReconMark mark, List<ReconThing> held)
    {
        mark.toldOf |= mark.lines.Count > 0;
        string siege = "PhobosRadioRecon_Besieged".Translate().Resolve(), hard = "PhobosRadioRecon_HardTimes".Translate().Resolve();
        var known = new List<ReconThing>();
        foreach (ReconThing thing in held)
            if (thing.Name.Length > 0 && mark.lines.FirstOrDefault(line => line.Contains(thing.Name)) is { } line && !known.Any(thing.Same))
                known.Add(thing with { Siege = line.Contains(siege) ? ReconState.Yes : ReconState.Unknown, HardTimes = line.Contains(hard) ? ReconState.Yes : ReconState.Unknown });
        return known;
    }

    static List<ReconThing> Known(List<ReconMark> here) => ReconNewsRule.Union(here.Select(static one => one.known ?? new List<ReconThing>()));

    /// <summary>What changed at a place since the last report.</summary>
    static ReconChange News(List<ReconMark> here) => ReconNewsRule.Between(ReconNewsRule.Union(here.Select(static one => one.told ?? one.known ?? new List<ReconThing>())), Known(here));

    static void Settle(List<ReconMark> here, bool told)
    {
        foreach (ReconMark one in here)
        {
            (one.told, one.news) = (null, 0);
            one.toldOf |= told;
        }
    }

    // ---- In words ----

    /// <summary>A thing in words: what it is and whose, and with <paramref name="state"/> a siege or hard times it is known to be in.</summary>
    static string Words(ReconThing thing, bool state)
    {
        string text = Named(thing.Kind, thing.Name, thing.Faction);
        if (state && thing.Siege == ReconState.Yes) text += " " + "PhobosRadioRecon_Besieged".Translate().Resolve();
        if (state && thing.HardTimes == ReconState.Yes) text += " " + "PhobosRadioRecon_HardTimes".Translate().Resolve();
        return text;
    }

    /// <summary>What a thing is and whose, in words: "the town of Ashford (Blue Union)".</summary>
    internal static string Named(ReconSeenKind kind, string name, string faction)
    {
        string text = ("PhobosRadioRecon_Seen" + kind).Translate(name.Named("NAME")).Resolve();
        return faction.Length > 0 ? text + " " + "PhobosRadioRecon_Whose".Translate(faction.Named("FACTION")).Resolve() : text;
    }

    static string Lines(IEnumerable<ReconThing> things, bool state) => string.Join("; ", things.Select(thing => Words(thing, state)));

    static IEnumerable<string> States(ReconChange change)
    {
        foreach ((ReconThing before, ReconThing now) in change.States)
        {
            if (ReconNewsRule.Turned(before.Siege, now.Siege))
                yield return ("PhobosRadioRecon_Siege" + (now.Siege == ReconState.Yes ? "On" : "Over")).Translate(now.Name.Named("NAME")).Resolve();
            if (ReconNewsRule.Turned(before.HardTimes, now.HardTimes))
                yield return ("PhobosRadioRecon_Hard" + (now.HardTimes == ReconState.Yes ? "On" : "Over")).Translate(now.Name.Named("NAME")).Resolve();
        }
    }

    /// <summary>What changed since the last picture, for the radio log.</summary>
    internal static string Since(ReconChange change)
    {
        if (!change.Any) return "PhobosRadioRecon_ChangedNothing".Translate().Resolve();
        var words = new List<string>();
        if (change.Added.Count > 0) words.Add("PhobosRadioRecon_ChangedNew".Translate(Lines(change.Added, state: true).Named("LINES")).Resolve());
        if (change.Gone.Count > 0) words.Add("PhobosRadioRecon_ChangedGone".Translate(Lines(change.Gone, state: false).Named("LINES")).Resolve());
        words.AddRange(States(change));
        return string.Join(" ", words);
    }

    /// <summary>A place's line in the report.</summary>
    static string LineOf(ReconMark newest, ReconChange news, bool first)
    {
        string place = newest.place.CapitalizeFirst(), ago = (Find.TickManager.TicksGame - newest.taken).ToStringTicksToPeriod();
        if (first) return "PhobosRadioRecon_NewsFirstLine".Translate(place.Named("PLACE"), ago.Named("AGO"), Lines(news.Added, state: true).Named("LINES")).Resolve();
        var words = new List<string>();
        if (news.Added.Count > 0) words.Add("PhobosRadioRecon_NewsNew".Translate(Lines(news.Added, state: true).Named("LINES")).Resolve());
        if (news.Gone.Count > 0) words.Add("PhobosRadioRecon_NewsGone".Translate(Lines(news.Gone, state: false).Named("LINES")).Resolve());
        words.AddRange(States(news));
        return "PhobosRadioRecon_NewsPlaceLine".Translate(place.Named("PLACE"), ago.Named("AGO"), string.Join(" ", words).Named("CHANGES")).Resolve();
    }

    // ---- Telling it ----

    /// <summary>What waits to be told at one home: since when, the places, and the things on the move.</summary>
    sealed class Batch
    {
        public MapParent? home;
        public int since = int.MaxValue;
        public readonly List<List<ReconMark>> places = new();
        public readonly List<ReconTrack> tracks = new();
    }

    static List<Batch> Waiting()
    {
        var batches = new List<Batch>();
        Batch At(MapParent? home, int since)
        {
            home = home is { Destroyed: false } ? home : null;
            Batch? batch = batches.Find(one => one.home == home);
            if (batch == null) batches.Add(batch = new Batch { home = home });
            batch.since = System.Math.Min(batch.since, since);
            return batch;
        }
        foreach (List<ReconMark> here in ReconPictures.MarksByTile.Values)
        {
            int since = 0;
            foreach (ReconMark mark in here)
                if (mark.news > 0 && (since == 0 || mark.news < since)) since = mark.news;
            if (since > 0) At(here[0].home, since).places.Add(here);
        }
        foreach (ReconTrack track in ReconTracks.Tracks)
            if (track.untold > 0) At(track.home, track.untold).tracks.Add(track);
        return batches;
    }

    /// <summary>Tells what waits, home by home, once it is due. Called each 250 ticks, after the work-ups have queued themselves.</summary>
    public static void Look()
    {
        if (!waiting) return;
        List<Batch> batches = Waiting();
        waiting = batches.Count > 0;
        foreach (Batch batch in batches)
        {
            bool reading = batch.home?.Map is { } map && (ReconWorkUps.Queued(map).Count > 0 || ReconPictures.BeingRead(map));
            if (ReconNewsRule.Due(Hours(batch), reading)) Tell(batch, reading);
        }
    }

    /// <summary>For testing: what waits is told now, at every home. How many reports.</summary>
    internal static int TellNow()
    {
        List<Batch> batches = Waiting();
        foreach (Batch batch in batches) Tell(batch, held: false);
        return batches.Count;
    }

    static double Hours(Batch batch) => (Find.TickManager.TicksGame - batch.since) / (double)GenDate.TicksPerHour;

    static void Tell(Batch batch, bool held)
    {
        double hours = Hours(batch);
        var lines = new List<(int Threat, bool First, string Line)>();
        var places = new List<NoticePlace>();
        List<(List<ReconMark> Here, ReconChange News)> changes = batch.places.ConvertAll(static here => (here, News(here)));
        // A thing on the move is told of once: by its track where it is followed, else only at the last place it was pictured.
        HashSet<int> followed = ReconTracks.Tracks.Where(static track => !TrackRule.Over(track.HoursSince, track.HoursToArrive)).Select(static track => track.thing).ToHashSet();
        var lastAt = new Dictionary<int, int>();
        foreach ((List<ReconMark> here, ReconChange news) in changes)
            foreach (ReconThing thing in news.Added)
                if (thing.Mover > 0) lastAt[thing.Mover] = System.Math.Max(lastAt.GetValueOrDefault(thing.Mover), here[0].taken);
        foreach ((List<ReconMark> here, ReconChange news) in changes)
        {
            bool first = !here.Any(static one => one.toldOf);
            Settle(here, told: news.Any);
            news.Added.RemoveAll(thing => thing.Mover > 0 && (followed.Contains(thing.Mover) || lastAt[thing.Mover] > here[0].taken));
            if (!news.Any) continue;
            // The marks at a place are newest first: it is called what the newest picture called it.
            lines.Add((news.Added.Concat(news.States.Select(static one => one.Now)).Select(static thing => ReconRule.Threat(thing.Kind, ReconPictures.Hostile(thing.Faction))).DefaultIfEmpty(int.MaxValue).Min(),
                first, LineOf(here[0], news, first)));
            places.Add(new NoticePlace(here[0].tile, here[0].place));
        }
        // The weightiest first: a fight, then what is hostile, then the rest; and of those, what changed before what was seen for the first time.
        List<string> told = lines.OrderBy(static line => line.Threat).ThenBy(static line => line.First).ThenBy(static line => line.Line).Select(static line => line.Line).ToList();
        int movers = 0;
        foreach (ReconTrack track in batch.tracks)
        {
            track.untold = 0;
            // One that has got where it was going, or was lost sight of, since: where it was heading is no news now.
            if (TrackRule.Over(track.HoursSince, track.HoursToArrive)) continue;
            told.Add(ReconTracks.Words(track));
            places.Add(new NoticePlace(track.last, track.label));
            movers++;
        }
        if (told.Count == 0) return;
        int read = 0;
        foreach (ReconMark mark in ReconPictures.Marks)
        {
            if (mark.home != batch.home && !(batch.home == null && mark.home is { Destroyed: true })) continue;
            read += mark.reads;
            mark.reads = 0;
        }
        int seen = lines.Count(static line => line.First), changed = lines.Count - seen;
        string headline = NoticeRule.Headline(Count("PhobosRadioRecon_NewsRead", read), new[]
        {
            (changed, Count("PhobosRadioRecon_NewsChanges", changed)), (seen, Count("PhobosRadioRecon_NewsFirst", seen)), (movers, Count("PhobosRadioRecon_NewsMovers", movers)),
        });
        PhobosNotices.Gathered(ReconDefOf.PhobosRadio_ReconWorkUps, headline, told, places, home: batch.home);
        string how = held ? "held" : "finished";
        int queued = batch.home?.Map is { } map ? ReconWorkUps.Queued(map).Count : 0;
        if (Seen.Wants("radio.recon-told", null, how))
            Seen.Note("radio.recon-told", null, headline, how, new[]
            {
                new KeyValuePair<string, double>("read", read), new KeyValuePair<string, double>("changed", changed), new KeyValuePair<string, double>("first", seen),
                new KeyValuePair<string, double>("movers", movers), new KeyValuePair<string, double>("lines", told.Count), new KeyValuePair<string, double>("hours", hours),
                new KeyValuePair<string, double>("queued", queued),
            });
    }

    static string Count(string key, int count) => NoticeRule.KeyFor(key, count).Translate(count.Named("COUNT")).Resolve();
}
