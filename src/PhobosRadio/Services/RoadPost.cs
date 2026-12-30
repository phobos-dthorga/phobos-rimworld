using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Identity;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A place that keeps the colony's mail, and when a copy of a letter would be there, in ticks since the year nought.</summary>
public sealed class RoadCopy : IExposable
{
    public WorldObject? place;
    public long due;

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving && place is { Destroyed: true }) place = null;
        Scribe_References.Look(ref place, "PhobosPlace");
        Scribe_Values.Look(ref due, "PhobosDue");
    }
}

/// <summary>A letter from home to somebody on the road, not yet read there (Radio 0.189.0; docs/development/radio-mail.md, ML12). Saved.</summary>
public sealed class RoadLetter : IExposable
{
    /// <summary>Whom it is for: the key of their track, and what that was called.</summary>
    public string key = "", name = "?";
    public MapParent? home;
    /// <summary>Who wrote it, and for whom of them it is first; null for all.</summary>
    public Pawn? writer, reader;
    public string signed = "", words = "";
    public long sentAt;
    /// <summary>It answers a letter from there, so it asks for none back.</summary>
    public bool IsAnswer;
    /// <summary>The places that keep a copy for them, and those not worked out yet.</summary>
    public List<RoadCopy> copies = new();
    public List<WorldObject> unsettled = new();

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            if (home is { Destroyed: true }) home = null;
            unsettled.RemoveAll(static place => place.Destroyed);
        }
        Scribe_Values.Look(ref key, "PhobosKey", "");
        Scribe_Values.Look(ref name, "PhobosName", "?");
        Scribe_References.Look(ref home, "PhobosHome");
        Scribe_References.Look(ref writer, "PhobosWriter", saveDestroyedThings: true);
        Scribe_References.Look(ref reader, "PhobosReader", saveDestroyedThings: true);
        Scribe_Values.Look(ref signed, "PhobosSigned", "");
        Scribe_Values.Look(ref words, "PhobosWords", "");
        Scribe_Values.Look(ref sentAt, "PhobosSentAt");
        Scribe_Values.Look(ref IsAnswer, "PhobosIsAnswer");
        Scribe_Collections.Look(ref copies, "PhobosCopies", LookMode.Deep);
        Scribe_Collections.Look(ref unsettled, "PhobosUnsettled", LookMode.Reference);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        copies ??= new List<RoadCopy>();
        unsettled ??= new List<WorldObject>();
        copies.RemoveAll(static copy => copy?.place == null);
        unsettled.RemoveAll(static place => place == null);
    }
}

/// <summary>
/// Mail to and from the road (Radio 0.189.0; docs/development/radio-mail.md, ML12, ML16 and ML20). At a halt somebody writes what has happened, as often as the player has chosen
/// under <b>Who writes</b>, and in the evening now and then somebody writes to whoever they miss. What is written goes home by the caravan's own radio once that gets through
/// clearly, or is left at the first place that keeps the colony's mail where they stop; what is written to them is read out over the same radio, or lies at each of those places.
/// <para>Cost: once a game hour a caravan, with <see cref="LastHeard"/>. What a report tells is put together only at a halt, at most once an hour until it is written.</para>
/// </summary>
public static class RoadPost
{
    /// <summary>The most letters one caravan carries unsent; the oldest go first [authored].</summary>
    const int MostWaiting = 8;
    /// <summary>Nobody reports on the first hours of a journey, unless something is wrong.</summary>
    const int FirstReportTicks = 6 * GenDate.TicksPerHour;
    /// <summary>Food for fewer days than this, and a tank emptier than this, is something wrong [authored].</summary>
    const float LowFoodDays = 1.5f, LowFuel = 0.12f;
    const int MostLines = 8;

    static List<RoadLetter> letters = new();

    static long Now => Find.TickManager.TicksAbs;

    public static void Clear()
    {
        letters = new List<RoadLetter>();
        RoadLetters.Clear();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref letters, "PhobosRadioRoadLetters", LookMode.Deep);
        RoadLetters.ExposeData();
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        letters ??= new List<RoadLetter>();
        letters.RemoveAll(static letter => letter == null);
    }

    /// <summary>Somebody lives in another body now: a letter is from them, or for them, there.</summary>
    internal static void Follow(PersonMove move)
    {
        foreach (RoadLetter letter in letters) (letter.writer, letter.reader) = (Persons.After(move, letter.writer), Persons.After(move, letter.reader));
    }

    /// <summary>The letters on their way to one of them.</summary>
    public static IEnumerable<RoadLetter> WaitingFor(HeardTrack track) => letters.Where(letter => letter.key == track.key);

    // ---- Each hour ----

    internal static void Pass(HeardTrack track, RoadNow road)
    {
        bool reads = road.People.Any(Able);
        if (reads && PhobosMail.SenderOf(track.key) is { } sender && !OwnPost.Unwanted(sender)) Report(track, road, sender.Often);
        if (reads) RoadLetters.Evening(track, road);
        Settle(track);
        if (road.Talks) ByRadio(track, road, reads);
        else if (!road.Moving && !road.Aloft && HolderAt(road.Tile) is { } place) AtPlace(track, road, place, reads);
    }

    /// <summary>Somebody who can hold a pencil.</summary>
    internal static bool Able(Pawn pawn) => !pawn.Dead && !pawn.Downed && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) && !pawn.InMentalState && !pawn.DevelopmentalStage.Baby();

    static WorldObject? HolderAt(PlanetTile tile)
    {
        foreach (WorldObject place in MailPlaces.Holders)
            if (!place.Destroyed && place.Tile == tile && MailPlaces.Passes(place)) return place;
        return null;
    }

    static void ByRadio(HeardTrack track, RoadNow road, bool reads)
    {
        PhobosMailWayDef way = road.Way ?? RadioMailDefOf.PhobosRadio_ByVoice;
        foreach (PhobosMessage message in Take(track))
        {
            MailEyes.Road(message, road, way);
            OwnPost.Deliver(message, road.Home!, way, road.Passed);
        }
        if (!reads) return;
        foreach (RoadLetter letter in WaitingFor(track).Where(static letter => letter.home is { Destroyed: false }).ToList()) Reads(letter, track, road, null);
    }

    static void AtPlace(HeardTrack track, RoadNow road, WorldObject place, bool reads)
    {
        Map? home = track.home is { HasMap: true } known && known.Map.IsPlayerHome ? known.Map : HomeReports.Main?.Map;
        if (track.waiting.Count > 0 && home != null && home.Parent != place)
        {
            List<PhobosMessage> left = Take(track);
            foreach (PhobosMessage message in left)
            {
                message.marks.Add(new MailPostmark(place.LabelCap, place.Tile, Now, RadioMailDefOf.PhobosRadio_ByHand));
                SatelliteMail.LeaveAt(message, place, home);
            }
            Messages.Message("PhobosRadioAway_Left".Translate(track.name.Named("NAME"), left.Count.Named("COUNT"), place.LabelCap.Named("PLACE")), road.At, MessageTypeDefOf.SilentInput, historical: false);
            if (Seen.Wants("radio.road-left", track.lead)) Seen.Note("radio.road-left", track.lead, track.name + " at " + place.LabelCap, null, new[] { new KeyValuePair<string, double>("letters", left.Count) });
        }
        if (!reads) return;
        foreach (RoadLetter letter in WaitingFor(track).Where(letter => letter.copies.Exists(copy => copy.place == place && copy.due <= Now)).ToList()) Reads(letter, track, road, place);
    }

    static List<PhobosMessage> Take(HeardTrack track)
    {
        List<PhobosMessage> all = track.waiting;
        track.waiting = new List<PhobosMessage>();
        if (all.Exists(static message => message.kind == RoadDefOf.PhobosRadio_RoadReport)) track.toldAt = Now;
        return all;
    }

    /// <summary>Puts something they have written with what waits to go home.</summary>
    internal static void Wrote(HeardTrack track, RoadNow road, PhobosMessage message)
    {
        message.place = road.At;
        // Radio 0.197.0: they carry a code book that a home of ours also has.
        message.isSealed = CodeBooks.OnRoad(road.At);
        message.marks.Add(new MailPostmark(WorldDistance.Where(road.Tile), road.Tile, Now));
        track.waiting.Add(message);
        if (track.waiting.Count > MostWaiting) track.waiting.RemoveAt(0);
    }

    // ---- What has happened (ML16) ----

    static int? DaysSince(long at) => at <= 0 ? null : MailReportRule.DaysBetween(at, Now, GenDate.TicksPerDay);

    static void Report(HeardTrack track, RoadNow road, MailOften often)
    {
        if (road.Moving || road.Aloft || DaysSince(track.reportedAt) is 0) return;
        // One not yet sent gives way to the next, which then tells of both.
        long from = track.toldAt > 0 ? track.toldAt : track.since;
        RoadState state = road.State((int)Math.Max(0, Find.TickManager.TicksGame - (Now - from)));
        (List<string> lines, string trouble) = Lines(road, state);
        if (trouble.Length == 0 && Now - track.since < FirstReportTicks) return;
        if (!MailReportRule.Due(often, DaysSince(track.reportedAt), DaysSince(track.troubleAt), trouble.Length > 0, trouble != track.trouble)) return;
        track.reportedAt = Now;
        if (trouble.Length > 0) track.troubleAt = Now;
        track.trouble = trouble;
        string subject = (state.Stuck != null ? "PhobosRadioAway_ReportStuck" : trouble.Length > 0 ? "PhobosRadioAway_ReportTrouble" : "PhobosRadioAway_ReportSubject")
            .Translate(track.name.Named("NAME"), WorldDistance.Where(road.Tile).Named("PLACE")).Resolve();
        Pawn writer = road.People.Where(Able).MaxBy(static pawn => pawn.skills?.GetSkill(SkillDefOf.Intellectual)?.Level ?? 0)!;
        track.waiting.RemoveAll(static message => message.kind == RoadDefOf.PhobosRadio_RoadReport);
        Wrote(track, road, OwnPost.From(new PhobosMessage(RoadDefOf.PhobosRadio_RoadReport, state.Stuck != null ? MailGrade.Immediate : trouble.Length > 0 ? MailGrade.Priority : MailGrade.Routine,
            subject, string.Join("\n", lines)) { signed = writer.LabelShort, kilobytes = OwnPost.ReportKilobytes, data = track.key }, track.key, track.name));
        string how = trouble.Length > 0 ? "trouble" : "ordinary";
        if (Seen.Wants("radio.road-report", track.lead, how)) Seen.Note("radio.road-report", track.lead, track.name + ": " + string.Join(" / ", lines), how);
    }

    /// <summary>What there is to tell, a line each, and what of it is wrong, as a mark that stays the same while the same things are wrong.</summary>
    static (List<string> Lines, string Trouble) Lines(RoadNow road, RoadState state)
    {
        var lines = new List<string>();
        var wrong = new StringBuilder();
        string where = WorldDistance.Where(road.Tile);
        lines.Add(state.Km > 0 ? "PhobosRadioAway_At".Translate(where.Named("PLACE"), WorldDistance.Text(state.Km).Named("KM")).Resolve() : "PhobosRadioAway_AtOnly".Translate(where.Named("PLACE")).Resolve());
        if (road.Going.Valid && road.Going != road.Tile && road.ExpectedAt > 0)
            lines.Add("PhobosRadioAway_Bound".Translate(WorldDistance.Where(road.Going).Named("PLACE"), LastHeard.DayAndHour(road.ExpectedAt, road.Tile).Named("TIME")).Resolve());
        if (state.Stuck != null)
        {
            lines.Add("PhobosRadioAway_Stuck".Translate(state.Stuck.Named("WHY")).Resolve());
            wrong.Append("stuck;");
        }
        if (state.Happened.Count == 0) lines.Add("PhobosRadioAway_Quiet".Translate().Resolve());
        lines.AddRange(state.Happened.Take(MostLines));
        if (state.Happened.Count > MostLines) lines.Add("PhobosRadioAway_AndMore".Translate((state.Happened.Count - MostLines).Named("COUNT")).Resolve());
        if (state.Wrong) wrong.Append("faults").Append(state.Happened.Count).Append(';');
        List<Pawn> hurt = road.People.Where(static pawn => pawn.Downed || HealthAIUtility.ShouldSeekMedicalRest(pawn)).ToList();
        if (hurt.Count > 0)
        {
            lines.Add((hurt.Count == 1 ? "PhobosRadioAway_HurtOne" : "PhobosRadioAway_Hurt").Translate(hurt.Select(static pawn => pawn.LabelShort).ToCommaList(useAnd: true).Named("NAMES")).Resolve());
            foreach (Pawn pawn in hurt) wrong.Append(pawn.thingIDNumber).Append(';');
        }
        else lines.Add("PhobosRadioAway_Well".Translate().Resolve());
        if (state.Fuel is { } fuel)
        {
            lines.Add("PhobosRadioAway_Fuel".Translate(fuel.ToStringPercent().Named("FUEL"), state.FuelOf.Named("VEHICLE")).Resolve());
            if (fuel < LowFuel) wrong.Append("fuel;");
        }
        if (road.At is Caravan caravan && DaysWorthOfFoodCalculator.ApproxDaysWorthOfFood(caravan) is < 100f and var days)
        {
            lines.Add("PhobosRadioAway_Food".Translate(days.ToString("0.#").Named("DAYS")).Resolve());
            if (days < LowFoodDays) wrong.Append("food;");
        }
        return (lines, wrong.ToString());
    }

    // ---- From home (ML12) ----

    /// <summary>Why a home cannot write to one of them now, or null.</summary>
    public static string? Refusal(HeardTrack track, Map home)
    {
        if (!SatelliteMail.HasStation(home)) return "PhobosRadioMail_NoStation".Translate().Resolve();
        if (track.people.Count == 0) return "PhobosRadioAway_NobodyReads".Translate(track.name.Named("NAME")).Resolve();
        if (WaitingFor(track).Any()) return "PhobosRadioAway_OneWaits".Translate(track.name.Named("NAME")).Resolve();
        if (track.writtenAt > 0 && track.writtenAt + (long)(RadioRulesDef.Current.roadLetterEveryDays * GenDate.TicksPerDay) - Now is > 0 and var wait)
            return "PhobosRadioAway_TooSoon".Translate(track.name.Named("NAME"), ((int)wait).ToStringTicksToPeriod().Named("TIME")).Resolve();
        return RoadLetters.WriterAt(home, track) == null ? "PhobosRadioAway_NobodyWrites".Translate(home.Parent.LabelCap.Named("HOME")).Resolve() : null;
    }

    /// <summary>Somebody at home sits down and writes to them: whoever there has most to do with one of them.</summary>
    public static void Write(HeardTrack track, Map home)
    {
        if (Refusal(track, home) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        (Pawn writer, Pawn? reader) = RoadLetters.WriterAt(home, track)!.Value;
        track.writtenAt = Now;
        RoadLetter letter = Post(track, home, writer, reader, RoadLetters.FromHome(writer, reader, track, home, answers: false));
        string text = "PhobosRadioAway_Written".Translate(writer.LabelShort.Named("WRITER"), track.name.Named("NAME"), Way(letter).Named("WAY")).Resolve();
        RadioLog.Add(RadioLogKind.Talk, text);
        Messages.Message(text, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.road-written", writer)) Seen.Note("radio.road-written", writer, text);
    }

    internal static RoadLetter Post(HeardTrack track, Map home, Pawn writer, Pawn? reader, string words)
    {
        var letter = new RoadLetter
        {
            key = track.key, name = track.name, home = home.Parent, writer = writer, reader = reader, signed = writer.LabelShort, words = words, sentAt = Now,
            unsettled = MailPlaces.Holders.Where(place => place != home.Parent).ToList(),
        };
        letters.Add(letter);
        Settle(track);
        LastHeard.Changed();
        return letter;
    }

    /// <summary>When a copy would be at each place that keeps mail: worked out once each, one whose day of HF is still being worked out at the next look.</summary>
    static void Settle(HeardTrack track)
    {
        foreach (RoadLetter letter in letters)
        {
            if (letter.key != track.key || letter.unsettled.Count == 0) continue;
            for (int i = letter.unsettled.Count - 1; i >= 0; i--)
            {
                WorldObject place = letter.unsettled[i];
                if (place.Destroyed || letter.home is not { Destroyed: false } home)
                {
                    letter.unsettled.RemoveAt(i);
                    continue;
                }
                (double? at, bool thinking) = MailSteps.Due(home, place, OwnPost.LetterKilobytes * 8000.0);
                // One that nothing reaches now is asked about again at the next hour.
                if (at is not { } due || thinking && due - Now > GenDate.TicksPerHour) continue;
                letter.copies.Add(new RoadCopy { place = place, due = (long)due });
                letter.unsettled.RemoveAt(i);
            }
        }
    }

    /// <summary>How a letter would reach them, in words.</summary>
    public static string Way(RoadLetter letter)
    {
        if (letter.copies.Count == 0) return "PhobosRadioAway_WayRadio".Translate().Resolve();
        return "PhobosRadioAway_WayBoth".Translate(letter.copies.OrderBy(static copy => copy.due)
            .Select(static copy => copy.due <= Now ? "PhobosRadioAway_CopyThere".Translate((copy.place?.LabelCap ?? "?").Named("PLACE")).Resolve()
                : "PhobosRadioAway_CopyDue".Translate((copy.place?.LabelCap ?? "?").Named("PLACE"), ((int)(copy.due - Now)).ToStringTicksToPeriod().Named("TIME")).Resolve()).ToCommaList(useAnd: true).Named("PLACES")).Resolve();
    }

    /// <summary>They have it: it is read out to all of them, and is worth most to whoever its writer is dear to.</summary>
    static void Reads(RoadLetter letter, HeardTrack track, RoadNow road, WorldObject? place)
    {
        letters.Remove(letter);
        int dear = 0, all = 0;
        foreach (Pawn pawn in road.People)
        {
            if (pawn.needs?.mood?.thoughts?.memories is not { } memories) continue;
            bool known = pawn == letter.reader || letter.writer != null && RoadLetters.Kin(pawn, letter.writer) != LetterKin.None;
            memories.TryGainMemory((Thought_Memory)ThoughtMaker.MakeThought(HomeDataDefOf.PhobosRadio_NewsFromHome, known ? 1 : 0));
            all++;
            if (known) dear++;
        }
        NamedArgument name = track.name.Named("NAME"), writer = letter.signed.Named("WRITER");
        string text = (place == null ? "PhobosRadioAway_ReadOut".Translate(name, writer) : "PhobosRadioAway_Fetched".Translate(name, writer, place.LabelCap.Named("PLACE"))).Resolve();
        RadioLog.Add(RadioLogKind.Talk, text);
        Messages.Message(text + (dear > 0 ? " " + "PhobosRadioAway_Dear".Translate(dear.Named("COUNT")).Resolve() : ""), road.At, MessageTypeDefOf.PositiveEvent, historical: false);
        // Somebody will want to answer what the player had written: not before the evening. An answer to an answer waits for its turn, or it would never end.
        if (!letter.IsAnswer) track.owes = letter.reader ?? road.People.FirstOrDefault(Able);
        LastHeard.Changed();
        string how = place == null ? "radio" : "fetched";
        if (Seen.Wants("radio.road-read", track.lead, how)) Seen.Note("radio.road-read", track.lead, text, how, new[] { new KeyValuePair<string, double>("people", all), new KeyValuePair<string, double>("dear", dear) });
    }

    // ---- Home again ----

    /// <summary>Their people are home, or with others: what they carried goes on with them. Nobody needs to read the report of somebody who can tell it.</summary>
    internal static void CameHome(HeardTrack track, Map? home)
    {
        letters.RemoveAll(letter => letter.key == track.key);
        if (home == null)
        {
            if (LastHeard.Tracks.FirstOrDefault(other => other.people.Exists(track.people.Contains)) is { } others)
                others.waiting.AddRange(track.waiting.Where(static message => message.kind == RoadDefOf.PhobosRadio_LetterHome));
            return;
        }
        // A letter from somebody who did not come home with the others is handed over.
        foreach (PhobosMessage message in track.waiting)
            if (message.kind == RoadDefOf.PhobosRadio_LetterHome && RoadLetters.WriterOf(message)?.MapHeld != home)
                OwnPost.Deliver(message, home, RadioMailDefOf.PhobosRadio_ByHand, Enumerable.Empty<(string, PlanetTile)>());
    }
}
