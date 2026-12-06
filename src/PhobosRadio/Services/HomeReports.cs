using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What one of the colony's other homes has to say, and what it said last. Saved.</summary>
public sealed class HomeNews : IExposable
{
    public MapParent? home;
    /// <summary>What has happened there since its last report.</summary>
    public List<PhobosNews> news = new();
    /// <summary>When it last thought about writing, wrote, and wrote of something wrong; with a mark of what that was.</summary>
    public long askedAt, reportedAt, troubleAt;
    public string trouble = "";
    /// <summary>What it counted for its last report, and when.</summary>
    public Dictionary<ThingDef, int> counts = new();
    public long countedAt;

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving && home is { Destroyed: true }) home = null;
        Scribe_References.Look(ref home, "PhobosHome");
        Scribe_Collections.Look(ref news, "PhobosNews", LookMode.Deep);
        Scribe_Values.Look(ref askedAt, "PhobosAskedAt");
        Scribe_Values.Look(ref reportedAt, "PhobosReportedAt");
        Scribe_Values.Look(ref troubleAt, "PhobosTroubleAt");
        Scribe_Values.Look(ref trouble, "PhobosTroubleSaid", "");
        Scribe_Collections.Look(ref counts, "PhobosCounts", LookMode.Def, LookMode.Value);
        Scribe_Values.Look(ref countedAt, "PhobosCountedAt");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        news ??= new List<PhobosNews>();
        counts ??= new Dictionary<ThingDef, int>();
        news.RemoveAll(static each => each == null);
    }
}

/// <summary>
/// The colony's other homes report to one of them (Radio 0.189.0; docs/development/radio-mail.md, ML18 and ML19): their stores once a week, what runs low, and what has happened in
/// their fields and works, which any mod says through <see cref="PhobosReports"/>. One home is where the reports go: the one with most people, until the player chooses another. It
/// writes none, and with only one home there are none.
/// <para>A report goes as any mail between two homes does, so it needs a way between them; with none, nobody writes.</para>
/// <para>Cost: nothing with one home. With more, once a day for each that reports: its stores read, and the standing news asked for.</para>
/// </summary>
public static class HomeReports
{
    /// <summary>The most pieces of news one home keeps for its next report; the oldest go first [authored].</summary>
    const int MostNews = 20;
    const int MostLines = 12;
    /// <summary>The most things a report asks for by name, each with a button of its own.</summary>
    const int MostAsks = 4;
    const int UsualHour = 8;

    static List<HomeNews> homes = new();
    static MapParent? main;

    static long Now => Find.TickManager.TicksAbs;

    sealed class NewsCarrier : INewsCarrier
    {
        public bool Wants(WorldObject from) => Writes(from);
        public void Take(WorldObject from, PhobosNews news) => HomeReports.Take((MapParent)from, news);
    }

    public static readonly INewsCarrier Carrier = new NewsCarrier();

    public static void Clear()
    {
        homes = new List<HomeNews>();
        main = null;
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref homes, "PhobosRadioHomeNews", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.Saving && main is { Destroyed: true }) main = null;
        Scribe_References.Look(ref main, "PhobosRadioHomeReportsTo");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        homes ??= new List<HomeNews>();
        homes.RemoveAll(static each => each?.home == null);
    }

    // ---- Where reports go ----

    // Radio 0.249.0: a home in orbit too (docs/development/radio-from-orbit.md, OH2).
    static bool Stands(MapParent? home) => home != null && SatelliteMail.OwnHome(home);

    /// <summary>The home the others report to; null with none.</summary>
    public static MapParent? Main
    {
        get
        {
            if (Stands(main)) return main;
            Map? best = null;
            foreach (Map map in Find.Maps)
                if (Stands(map.Parent) && (best == null || map.mapPawns.FreeColonistsCount > best.mapPawns.FreeColonistsCount)) best = map;
            return main = best?.Parent;
        }
    }

    /// <summary>The homes that could be it, by name.</summary>
    public static List<MapParent> Candidates => Find.Maps.Select(static map => map.Parent).Where(Stands).OrderBy(static home => home.Label).ToList();

    public static void SetMain(MapParent home)
    {
        if (main == home || !Stands(home)) return;
        main = home;
        homes.RemoveAll(each => each.home == home);
        Messages.Message("PhobosRadioAway_MainSet".Translate(home.LabelCap.Named("HOME")), MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.reports-to")) Seen.Note("radio.reports-to", null, home.LabelCap);
    }

    /// <summary>Whether a place of the colony's is a home that writes reports: standing, and not the one they go to.</summary>
    static bool Writes(WorldObject from) => from is MapParent home && Main != null && home != main && Stands(home) && PhobosMail.SenderOf(PhobosMail.KeyOf(home)) is not { blocked: true };

    static HomeNews Of(MapParent home)
    {
        foreach (HomeNews each in homes)
            if (each.home == home) return each;
        var made = new HomeNews { home = home };
        homes.Add(made);
        return made;
    }

    static void Take(MapParent home, PhobosNews news)
    {
        HomeNews at = Of(home);
        foreach (PhobosNews known in at.news)
        {
            if (known.key != news.key) continue;
            known.count++;
            known.words = news.words;
            known.trouble |= news.trouble;
            return;
        }
        at.news.Add(news);
        if (at.news.Count > MostNews) at.news.RemoveAt(0);
    }

    // ---- Writing ----

    /// <summary>The first of the hours the player has chosen for the mail: when reports are written, by the clock of whoever writes.</summary>
    public static int Hour => MailPlaces.Hours.Count > 0 ? MailPlaces.Hours[0] : UsualHour;

    static int? DaysSince(long at) => at <= 0 ? null : MailReportRule.DaysBetween(at, Now, GenDate.TicksPerDay);

    internal static void Hourly()
    {
        homes.RemoveAll(static each => each.home is not { Destroyed: false });
        if (Main is not { } to) return;
        foreach (Map map in Find.Maps)
        {
            if (map.Parent is not { } home || !Writes(home)) continue;
            HomeNews of = Of(home);
            if (MailPlaces.LocalHour(home, Now / GenDate.TicksPerHour) < Hour || DaysSince(of.askedAt) is 0) continue;
            Ask(of, map, to, now: false);
        }
    }

    /// <summary>Whether a report is due, and it is written if so. Not asked while nobody is there to write it, or nothing would take it.</summary>
    static bool Ask(HomeNews of, Map home, MapParent to, bool now)
    {
        if (!SatelliteMail.HasStation(home) || !SatelliteMail.HasStation(to.Map) || SatelliteMail.ReportWaits(home)) return false;
        Pawn? writer = home.mapPawns.FreeColonistsSpawned.Where(RoadPost.Able).OrderByDescending(static pawn => pawn.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0).FirstOrDefault();
        if (writer == null || SatelliteMail.Estimate(RoadDefOf.PhobosRadio_OwnPost, home, to, OwnPost.ReportKilobytes, 0f) == null) return false;
        string key = PhobosMail.KeyOf(home.Parent);
        MailSender sender = PhobosMail.KnowOurs(key, home.Parent.LabelCap, MailOften.Weekly);
        of.askedAt = Now;
        if (OwnPost.Unwanted(sender)) return false;
        Stores stores = Count(of, home);
        List<PhobosNews> told = of.news.Concat(PhobosReports.Standing(home)).OrderByDescending(static each => each.trouble).ToList();
        string trouble = string.Join(";", told.Where(static each => each.trouble).Select(static each => each.key).Concat(stores.Low.Select(static low => low.Thing.defName)).Concat(stores.Hungry ? new[] { "food" } : Array.Empty<string>()).OrderBy(static mark => mark));
        if (!now && !MailReportRule.Due(sender.Often, DaysSince(of.reportedAt), DaysSince(of.troubleAt), trouble.Length > 0, trouble != of.trouble)) return false;
        (of.reportedAt, of.trouble) = (Now, trouble);
        if (trouble.Length > 0) of.troubleAt = Now;
        Remember(of, home);
        of.news.Clear();
        Write(home, to, writer, sender, stores, told, trouble.Length > 0);
        return true;
    }

    static void Write(Map home, MapParent to, Pawn writer, MailSender sender, Stores stores, List<PhobosNews> told, bool trouble)
    {
        NamedArgument name = home.Parent.LabelCap.Named("HOME");
        var lines = new List<string>
        {
            (stores.Hungry ? "PhobosRadioAway_StoresHungry" : "PhobosRadioAway_StoresFood").Translate(stores.People.Named("PEOPLE"), stores.FoodDays.ToString("0.#").Named("DAYS")).Resolve(),
        };
        if (stores.Have.Count > 0) lines.Add("PhobosRadioAway_StoresHave".Translate(stores.Have.Select(static each => each.Thing.label + " " + each.Count).ToCommaList().Named("LIST")).Resolve());
        foreach (StoresLow low in stores.Low)
            lines.Add((low.Going > 0 ? "PhobosRadioAway_StoresLowGoing" : "PhobosRadioAway_StoresLow")
                .Translate(low.Thing.label.CapitalizeFirst().Named("THING"), low.Have.Named("COUNT"), low.Going.ToString("0.#").Named("ADAY"), low.Ask.Named("ASK")).Resolve());
        if (told.Count > 0) lines.Add("");
        lines.AddRange(told.Take(MostLines).Select(static each => each.Line));
        if (told.Count > MostLines) lines.Add("PhobosRadioAway_AndMore".Translate((told.Count - MostLines).Named("COUNT")).Resolve());
        string subject = (trouble ? "PhobosRadioAway_HomeTrouble" : "PhobosRadioAway_HomeSubject").Translate(name).Resolve();
        PhobosMessage message = OwnPost.From(new PhobosMessage(RoadDefOf.PhobosRadio_HomeReport, trouble ? MailGrade.Priority : MailGrade.Routine, subject, string.Join("\n", lines))
        {
            signed = writer.LabelShort, kilobytes = OwnPost.ReportKilobytes, place = home.Parent, data = string.Join(";", stores.Low.Take(MostAsks).Select(static low => low.Thing.defName + ":" + low.Ask)),
        }, sender.key, sender.name);
        SatelliteMail.SendReport(message, home, to);
        string how = trouble ? "trouble" : "ordinary";
        if (Seen.Wants("radio.home-report", writer, how)) Seen.Note("radio.home-report", writer, subject + ": " + string.Join(" / ", lines), how, new[] { new KeyValuePair<string, double>("news", told.Count) });
    }

    // ---- Stores (ML18) ----

    readonly record struct StoresLow(ThingDef Thing, int Have, double Going, int Ask);

    sealed class Stores
    {
        public int People;
        public double FoodDays;
        public bool Hungry;
        public readonly List<(ThingDef Thing, int Count)> Have = new();
        public readonly List<StoresLow> Low = new();
    }

    /// <summary>How many of a thing a home has in its stores.</summary>
    public static int InStore(Map home, ThingDef thing) => thing.CountAsResource ? home.resourceCounter.GetCount(thing) : home.listerThings.ThingsOfDef(thing).Where(static each => each.IsInAnyStorage()).Sum(static each => each.stackCount);

    static Stores Count(HomeNews of, Map home)
    {
        var stores = new Stores { People = home.mapPawns.FreeColonistsCount };
        stores.FoodDays = Math.Min(999, StoresRule.DaysOfFood(home.resourceCounter.TotalHumanEdibleNutrition, stores.People));
        stores.Hungry = stores.FoodDays < RadioRulesDef.Current.storesFoodDays;
        double days = of.countedAt > 0 ? (Now - of.countedAt) / (double)GenDate.TicksPerDay : 0;
        foreach (StoresWatched watched in RadioRulesDef.Current.storesWatched)
        {
            if (watched.thing is not { } thing) continue;
            int have = InStore(home, thing), floor = watched.Floor(stores.People);
            double going = StoresRule.GoingADay(have, of.counts.TryGetValue(thing, out int before) ? before : null, days);
            // Of what it never had and is not asked to keep, there is nothing to say.
            if (have > 0) stores.Have.Add((thing, have));
            if (StoresRule.Low(have, floor, going) && StoresRule.Ask(have, floor, going) is > 0 and var ask) stores.Low.Add(new StoresLow(thing, have, going, ask));
        }
        return stores;
    }

    static void Remember(HomeNews of, Map home)
    {
        of.countedAt = Now;
        of.counts.Clear();
        foreach (StoresWatched watched in RadioRulesDef.Current.storesWatched)
            if (watched.thing is { } thing) of.counts[thing] = InStore(home, thing);
    }

    /// <summary>What a report asks for: each thing and how many, as it was written.</summary>
    public static IEnumerable<(ThingDef Thing, int Count)> Asked(PhobosMessage message)
    {
        foreach (string each in message.data.Split(';'))
            if (each.Split(':') is [{ } name, { } many] && DefDatabase<ThingDef>.GetNamedSilentFail(name) is { } thing && int.TryParse(many, out int count)) yield return (thing, count);
    }

    /// <summary>
    /// Opens the game's own caravan window at a home with so many of a thing already chosen, its way begun towards whoever asked. The player adds whoever goes, and may change anything.
    /// </summary>
    public static void Load(Map from, MapParent to, ThingDef thing, int count)
    {
        var dialog = new Dialog_FormCaravan(from);
        Find.WindowStack.Add(dialog);
        int left = count;
        foreach (TransferableOneWay row in dialog.transferables.Where(row => row.ThingDef == thing).OrderByDescending(static row => row.MaxCount))
        {
            int take = Math.Min(left, row.MaxCount);
            if (take <= 0) break;
            row.AdjustTo(take);
            left -= take;
        }
        int packed = count - left;
        if (Find.WorldRoutePlanner.Active) Find.WorldRoutePlanner.TryAddWaypoint(to.Tile);
        Messages.Message((packed < count ? "PhobosRadioAway_LoadedSome" : "PhobosRadioAway_Loaded").Translate(packed.Named("COUNT"), thing.label.Named("THING"), to.LabelCap.Named("HOME")),
            packed == 0 ? MessageTypeDefOf.RejectInput : MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("radio.stores-sent")) Seen.Note("radio.stores-sent", null, thing.defName + " to " + to.LabelCap, null, new[] { new KeyValuePair<string, double>("packed", packed), new KeyValuePair<string, double>("asked", count) });
    }

    // ---- Testing ----

    /// <summary>For testing: every other home writes its report now, whether or not one is due. How many did.</summary>
    internal static int ReportNow()
    {
        if (Main is not { } to) return 0;
        int count = 0;
        foreach (Map map in Find.Maps.ToList())
            if (map.Parent is { } home && Writes(home) && Ask(Of(home), map, to, now: true)) count++;
        return count;
    }
}
