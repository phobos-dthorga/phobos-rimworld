using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.Grammar;

namespace Phobos.Radio.Services;

/// <summary>What somebody is to somebody, for a letter's words and for what it is worth to them.</summary>
public enum LetterKin { None, Friend, Family, Partner }

/// <summary>
/// Letters in somebody's own hand (Radio 0.189.0; docs/development/radio-mail.md, ML20): from a convoy, a camp or a town they are lent to, to whoever at home they miss, and back.
/// Put together by the game's grammar from a shared rule pack and the writer's own manner (<see cref="LetterMannerDef"/>, chosen by their traits), and fed what is really so:
/// where they are, who is with them, whether they are cold, hungry or hurt. A line comes back only when every other that fits has been used as often.
/// <para>Reading one lifts the reader for some days, family most; the reader then answers by themself, and that answer lifts the writer when it reaches them.</para>
/// <para>Cost: in the evening hours a look through a caravan's people once an hour, and one run of the grammar a letter.</para>
/// </summary>
public static class RoadLetters
{
    const int FirstHour = 18, LastHour = 22;
    const int LongDays = 8;

    static long wroteAt;
    static Dictionary<int, long> wrote = new();
    static Dictionary<int, int> said = new();

    static long Now => Find.TickManager.TicksAbs;

    public static void Clear()
    {
        wroteAt = 0;
        wrote = new Dictionary<int, long>();
        said = new Dictionary<int, int>();
    }

    public static void ExposeData()
    {
        Scribe_Values.Look(ref wroteAt, "PhobosRadioLetterWroteAt");
        Scribe_Collections.Look(ref wrote, "PhobosRadioLetterWriters", LookMode.Value, LookMode.Value);
        Scribe_Collections.Look(ref said, "PhobosRadioLetterLines", LookMode.Value, LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        wrote ??= new Dictionary<int, long>();
        said ??= new Dictionary<int, int>();
    }

    // ---- Who to whom ----

    /// <summary>What <paramref name="other"/> is to <paramref name="pawn"/>.</summary>
    public static LetterKin Kin(Pawn pawn, Pawn other)
    {
        if (pawn == other || pawn.relations == null) return LetterKin.None;
        if (pawn.GetMostImportantRelation(other) is { } relation)
        {
            if (LovePartnerRelationUtility.IsLovePartnerRelation(relation)) return LetterKin.Partner;
            if (relation.familyByBloodRelation) return LetterKin.Family;
        }
        return pawn.relations.OpinionOf(other) >= Pawn_RelationsTracker.FriendOpinionThreshold ? LetterKin.Friend : LetterKin.None;
    }

    /// <summary>Whoever at any home of the colony's somebody would write to first; null where nobody there is dear to them.</summary>
    static (Pawn Reader, Map Home)? ReaderFor(Pawn writer)
    {
        (Pawn, Map)? best = null;
        (int, int) most = default;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
            {
                LetterKin kin = Kin(writer, pawn);
                if (kin == LetterKin.None || pawn.DevelopmentalStage.Baby()) continue;
                (int, int) now = ((int)kin, writer.relations.OpinionOf(pawn));
                if (best != null && now.CompareTo(most) <= 0) continue;
                (best, most) = ((pawn, map), now);
            }
        }
        return best;
    }

    /// <summary>Who at a home would write to somebody on the road, and to whom of them: whoever has most to do with one of them, or else anybody, to all.</summary>
    public static (Pawn Writer, Pawn? Reader)? WriterAt(Map home, HeardTrack track)
    {
        (Pawn, Pawn?)? best = null;
        (int, int) most = default;
        foreach (Pawn writer in home.mapPawns.FreeColonistsSpawned)
        {
            if (!RoadPost.Able(writer)) continue;
            best ??= (writer, null);
            foreach (Pawn reader in track.people)
            {
                if (reader.Dead) continue;
                LetterKin kin = Kin(writer, reader);
                if (kin == LetterKin.None) continue;
                (int, int) now = ((int)kin, writer.relations.OpinionOf(reader));
                if (now.CompareTo(most) <= 0) continue;
                (best, most) = ((writer, reader), now);
            }
        }
        return best;
    }

    static bool MayWrite(Pawn pawn) => RoadPost.Able(pawn) && pawn.IsFreeNonSlaveColonist && pawn.needs?.mood != null
        && (!wrote.TryGetValue(pawn.thingIDNumber, out long last) || last > Now || Now - last >= RadioRulesDef.Current.roadLetterPersonDays * GenDate.TicksPerDay);

    static bool ColonyMayWrite => wroteAt <= 0 || wroteAt > Now || Now - wroteAt >= RadioRulesDef.Current.roadLetterEveryDays * GenDate.TicksPerDay;

    static bool IsEvening(PlanetTile tile) => GenDate.HourOfDay(Now, Find.WorldGrid.LongLatOf(tile).x) is >= FirstHour and <= LastHour;

    // ---- Writing home ----

    /// <summary>An evening hour at rest: now and then somebody writes; whoever has a letter to answer does it at once.</summary>
    internal static void Evening(HeardTrack track, RoadNow road)
    {
        if (!road.Resting || road.Aloft || !IsEvening(road.Tile)) return;
        Pawn? writer = null;
        if (track.owes is { } owes)
        {
            track.owes = null;
            if (road.People.Contains(owes) && RoadPost.Able(owes) && owes.IsFreeNonSlaveColonist) writer = owes;
        }
        if (writer == null)
        {
            if (!ColonyMayWrite || Now - track.since < GenDate.TicksPerDay || !Rand.Chance(RadioRulesDef.Current.roadLetterChance)) return;
            writer = road.People.Where(MayWrite).InRandomOrder().OrderByDescending(static pawn => ReaderFor(pawn) != null).FirstOrDefault();
        }
        if (writer != null) Write(track, road, writer);
    }

    /// <summary>Somebody away writes home, whatever the hour.</summary>
    internal static bool Write(HeardTrack track, RoadNow road, Pawn writer)
    {
        (Pawn Reader, Map Home)? to = ReaderFor(writer);
        if ((to?.Home ?? HomeReports.Main?.Map) is not { } home) return false;
        var facts = new LetterFacts(writer, to?.Reader, home, road.Tile)
        {
            Away = Now - track.since, Companion = road.People.Where(other => other != writer).RandomElementWithFallback()?.LabelShort, Vehicle = road.Lead?.LabelNoCount, Camp = road.At is not Caravan,
            Hungry = writer.needs?.food is { } food && food.CurCategory >= HungerCategory.UrgentlyHungry,
        };
        if (Compose(facts) is not { } message) return false;
        Noted(writer);
        RoadPost.Wrote(track, road, message);
        string kin = facts.Kin.ToString();
        if (Seen.Wants("radio.letter-home", writer, kin)) Seen.Note("radio.letter-home", writer, message.words, kin);
        return true;
    }

    static void Noted(Pawn writer)
    {
        wroteAt = Now;
        wrote[writer.thingIDNumber] = Now;
    }

    /// <summary>
    /// Colonists lent to another faction for a task write too (ML20), from that faction's town nearest home, if it talks to the colony and anything at all carries mail between the
    /// two. Asked once an hour in the evening at home.
    /// </summary>
    internal static void Lent()
    {
        if (!ColonyMayWrite || HomeReports.Main is not { HasMap: true } main || !IsEvening(main.Tile)) return;
        foreach (Quest quest in Find.QuestManager.QuestsListForReading)
        {
            if (quest.State != QuestState.Ongoing) continue;
            foreach (QuestPart part in quest.PartsListForReading)
            {
                if (part is not QuestPart_LendColonistsToFaction { State: QuestPartState.Enabled, lendColonistsToFaction: { } faction } lent || lent.LentColonistsListForReading.Count == 0) continue;
                if (!Rand.Chance(RadioRulesDef.Current.roadLetterChance)) continue;
                Pawn? writer = lent.LentColonistsListForReading.OfType<Pawn>().Where(MayWrite).RandomElementWithFallback();
                Settlement? town = Find.WorldObjects.Settlements.Where(town => town.Faction == faction && WorldPlaces.SameLayer(town.Tile, main.Tile))
                    .OrderBy(town => Find.WorldGrid.ApproxDistanceInTiles(main.Tile, town.Tile)).FirstOrDefault();
                if (writer != null && town != null && FromTown(writer, town)) return;
            }
        }
    }

    static bool FromTown(Pawn writer, Settlement town)
    {
        (Pawn Reader, Map Home)? to = ReaderFor(writer);
        if (!MailPlaces.Passes(town) || (to?.Home ?? HomeReports.Main?.Map) is not { } home || MailSteps.Due(town, home.Parent, OwnPost.LetterKilobytes * 8000.0).At == null) return false;
        if (Compose(new LetterFacts(writer, to?.Reader, home, town.Tile) { Town = town.LabelCap }) is not { } message) return false;
        Noted(writer);
        message.place = town;
        message.marks.Add(new MailPostmark(town.LabelCap, town.Tile, Now));
        SatelliteMail.LeaveAt(message, town, home);
        if (Seen.Wants("radio.letter-lent", writer)) Seen.Note("radio.letter-lent", writer, message.words);
        return true;
    }

    static PhobosMessage? Compose(LetterFacts facts)
    {
        string key = "PhobosPerson_" + facts.Writer.thingIDNumber, name = facts.Writer.LabelShortCap;
        if (PhobosMail.SenderOf(key) is not { } sender) PhobosMail.Know(key, name);
        else if (OwnPost.Unwanted(sender)) return null;
        string words = Words("r_home", facts);
        if (words.Length == 0) return null;
        string subject = facts.Reader == null ? "PhobosRadioAway_LetterAll".Translate().Resolve() : "PhobosRadioAway_LetterTo".Translate(facts.Reader.LabelShortCap.Named("READER")).Resolve();
        return OwnPost.From(new PhobosMessage(RoadDefOf.PhobosRadio_LetterHome, MailGrade.Routine, subject, words)
        {
            signed = facts.Writer.LabelShort, kilobytes = OwnPost.LetterKilobytes, data = facts.Writer.thingIDNumber + ":" + (facts.Reader?.thingIDNumber ?? 0),
        }, key, name);
    }

    // ---- Reading ----

    static Pawn? ById(int id) => id == 0 ? null : PawnsFinder.AllMapsWorldAndTemporary_Alive.FirstOrDefault(pawn => pawn.thingIDNumber == id);

    static (Pawn? Writer, Pawn? Reader) People(PhobosMessage message) =>
        message.data.Split(':') is [{ } first, { } second] && int.TryParse(first, out int writer) && int.TryParse(second, out int reader) ? (ById(writer), ById(reader)) : (null, null);

    /// <summary>Whoever of the colony's wrote a letter home, while the game still knows them.</summary>
    public static Pawn? WriterOf(PhobosMessage message) => People(message).Writer;

    /// <summary>A letter from somebody away is read at home: by whoever it is for, or out to everybody. Whoever it was for writes back.</summary>
    internal static void Read(PhobosMessage message, Map home)
    {
        (Pawn? writer, Pawn? reader) = People(message);
        if (reader is { Dead: false } && reader.MapHeld is { IsPlayerHome: true } at)
        {
            LetterKin kin = writer == null ? LetterKin.Friend : Kin(reader, writer);
            Glad(reader, kin >= LetterKin.Family ? 2 : 1);
            message.note = "PhobosRadioAway_GladOne".Translate(reader.LabelShortCap.Named("READER")).Resolve();
            if (writer != null && LastHeard.Of(writer) is { } track && RoadPost.Able(reader))
            {
                RoadPost.Post(track, at, reader, writer, FromHome(reader, writer, track, at, answers: true)).IsAnswer = true;
                message.note += " " + "PhobosRadioAway_Answers".Translate(reader.LabelShortCap.Named("READER")).Resolve();
            }
            if (Seen.Wants("radio.letter-read", reader, kin.ToString())) Seen.Note("radio.letter-read", reader, "from " + message.from, kin.ToString());
            return;
        }
        int glad = 0;
        foreach (Pawn pawn in home.mapPawns.FreeColonistsSpawned)
        {
            if (pawn == writer) continue;
            Glad(pawn, 0);
            glad++;
        }
        message.note = "PhobosRadioAway_GladAll".Translate(home.Parent.LabelCap.Named("HOME"), glad.Named("COUNT")).Resolve();
        if (Seen.Wants("radio.letter-read", null, "all")) Seen.Note("radio.letter-read", null, "from " + message.from, "all");
    }

    static void Glad(Pawn pawn, int stage) => pawn.needs?.mood?.thoughts?.memories?.TryGainMemory((Thought_Memory)ThoughtMaker.MakeThought(RoadDefOf.PhobosRadio_LetterFromAway, stage));

    // ---- Words ----

    /// <summary>A letter from somebody at home to the road.</summary>
    internal static string FromHome(Pawn writer, Pawn? reader, HeardTrack track, Map home, bool answers) =>
        Words("r_road", new LetterFacts(writer, reader, home, home.Tile) { Away = Now - track.since, Answers = answers, Crew = track.name });

    sealed class LetterFacts
    {
        public readonly Pawn Writer;
        public readonly Pawn? Reader;
        public readonly Map Home;
        public readonly PlanetTile At;
        public readonly LetterKin Kin;
        public long Away;
        public string? Companion, Vehicle, Town, Crew;
        public bool Camp, Hungry, Answers;

        public LetterFacts(Pawn writer, Pawn? reader, Map home, PlanetTile at)
        {
            (Writer, Reader, Home, At) = (writer, reader, home, at);
            Kin = reader == null ? LetterKin.None : RoadLetters.Kin(writer, reader);
        }
    }

    static LetterMannerDef? MannerOf(Pawn writer)
    {
        // One person keeps to one manner of those that fit.
        Rand.PushState(writer.thingIDNumber);
        try
        {
            return DefDatabase<LetterMannerDef>.AllDefsListForReading.RandomElementByWeightWithFallback(manner => OthersCode.Ask(manner!, () => manner!.WeightFor(writer), 0f));
        }
        finally
        {
            Rand.PopState();
        }
    }

    static string Words(string root, LetterFacts of, LetterMannerDef? manner = null)
    {
        manner ??= MannerOf(of.Writer);
        if (manner?.words is not { } words) return "";
        GrammarRequest request = default;
        request.Includes.Add(RoadDefOf.PhobosRadio_OwnLetter);
        request.Includes.Add(words);
        var facts = new HashSet<string>();
        void Fact(string name, string? text)
        {
            if (!text.NullOrEmpty() && facts.Add(name)) request.Rules.Add(new Rule_String(name, text));
        }
        void Says(string name, bool is_) => request.Constants[name] = is_ ? "true" : "false";
        int days = (int)(of.Away / GenDate.TicksPerDay);
        Fact("writer", of.Writer.LabelShort);
        Fact("reader", of.Reader?.LabelShort ?? of.Crew);
        Fact("home", of.Home.Parent.Label);
        Fact("place", WorldDistance.Where(of.At));
        Fact("companion", of.Companion);
        Fact("vehicle", of.Vehicle);
        Fact("town", of.Town);
        Fact("days", days.ToString());
        Fact("weather", of.Home.weatherManager?.curWeather?.label);
        float warmth = GenTemperature.GetTemperatureFromSeasonAtTile(Find.TickManager.TicksAbs, of.At);
        request.Constants["kin"] = of.Kin switch { LetterKin.Partner => "partner", LetterKin.Family => "family", LetterKin.Friend => "friend", _ => "all" };
        Says("cold", warmth < 0f);
        Says("hot", warmth > 30f);
        Says("away", days >= 2);
        Says("long", days >= LongDays);
        Says("hasCompanion", of.Companion != null);
        Says("hasVehicle", of.Vehicle != null);
        Says("camp", of.Camp);
        Says("lent", of.Town != null);
        Says("hungry", of.Hungry);
        Says("hurt", of.Writer.health.hediffSet.PainTotal > 0.1f);
        Says("low", of.Writer.needs?.mood is { } mood && mood.CurLevel < of.Writer.mindState.mentalBreaker.BreakThresholdMinor);
        Says("answers", of.Answers);
        LetterMannerDef how = manner;
        OthersCode.Run(how, () => how.Tell(of.Writer, of.Reader, new LetterTold(Fact, (name, value) => request.Constants.TryAdd(name, value))));
        request.customizer = new JointLetters.Least(said, facts);
        return GrammarResolver.Resolve(root, request, "PhobosRadio letter").Trim();
    }

    // ---- Testing ----

    /// <summary>For testing: a letter home and one to the road in every manner, by a home's own people.</summary>
    internal static string Samples(Map home)
    {
        List<Pawn> people = home.mapPawns.FreeColonistsSpawned.ToList();
        if (people.Count == 0) return "Nobody at this home to write.";
        var text = new System.Text.StringBuilder();
        foreach (LetterMannerDef manner in DefDatabase<LetterMannerDef>.AllDefsListForReading)
        {
            Pawn writer = people.RandomElement();
            Pawn? reader = people.Where(pawn => pawn != writer).RandomElementWithFallback();
            foreach (bool lent in new[] { false, true })
                text.AppendLine("--- " + manner.defName + (lent ? ", lent to a town" : ", from the road")).AppendLine(Words("r_home", new LetterFacts(writer, Rand.Bool ? reader : null, home, home.Tile)
                    { Away = Rand.Range(1, 15) * GenDate.TicksPerDay, Companion = reader?.LabelShort, Vehicle = lent ? null : "truck", Town = lent ? "Saltmarsh" : null }, manner)).AppendLine();
            text.AppendLine("--- " + manner.defName + ", from home").AppendLine(Words("r_road", new LetterFacts(writer, reader, home, home.Tile) { Away = 5 * GenDate.TicksPerDay, Answers = Rand.Bool, Crew = "the crew" }, manner)).AppendLine();
        }
        return text.ToString();
    }

    /// <summary>For testing: somebody in each caravan writes home now. How many letters.</summary>
    internal static int WriteNow()
    {
        int count = 0;
        foreach (RoadNow road in LastHeard.Source.Look().ToList())
            if (LastHeard.WithKey(road.Key) is { } track && road.People.Where(RoadPost.Able).RandomElementWithFallback() is { } writer && Write(track, road, writer)) count++;
        return count;
    }
}
