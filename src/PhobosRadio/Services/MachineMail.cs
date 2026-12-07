using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Machines that write (Radio 0.314.0; docs/development/radio-mail-answers.md, MA52): the colony's own kit reports in figures, on paper, in a quiet folder of its own so it never
/// crowds the inbox. Two machines so far:
/// <list type="bullet">
/// <item><b>A radar's day</b>, once a game day, from each home with a working radar: how many contacts were seen, how many of them unknown, and a bar for each hour of how many
/// were on the screen at its look. A contact is counted once a session, by the picture's own key; across a load it may be counted again [a simplification].</item>
/// <item><b>A jammer's week</b>, every seven days, from each home with a jammer that sent: its hours on, a bar a day, which factions it drowned, and how many of them wrote.</item>
/// </list>
/// A satellite's health and a far outpost's power are not built: neither keeps figures over time yet.
/// <para>Cost: once an in-game hour, for each home, the radar's picture (worked out at most once a look interval, as for its console; with nobody watching, this is the one look
/// that hour) and a count of the home's jammers; a few numbers kept. Once a game day, a letter for each home with something to say.</para>
/// </summary>
public static class MachineMail
{
    public const int Hours = 24, WeekDays = 7;

    /// <summary>The paper's facts: the bars, those of them marked (unknown contacts), and whether a bar is an hour or a day.</summary>
    public const string FactBars = "bars", FactMarked = "barsMarked", FactBarsOf = "barsOf", BarsHours = "hours", BarsDays = "days";

    /// <summary>The keys of the contacts already counted today, for each home, kept only for the session.</summary>
    static readonly Dictionary<int, HashSet<object>> seenKeys = new();
    static Game? seenGame;

    static readonly List<CompJammer> jammers = new();

    internal static void Hourly()
    {
        if (GameComponent_PhobosMachineLog.Current is not { } logs) return;
        if (seenGame != Current.Game)
        {
            seenGame = Current.Game;
            seenKeys.Clear();
        }
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || map.Parent is not { } home) continue;
            MapComponent_PhobosRadar radar = MapComponent_PhobosRadar.For(map);
            bool radarWorks = radar.WorkingRadarCount > 0;
            Jammers.On(map, jammers);
            bool jamming = jammers.Any(static jammer => jammer.Live && jammer.parent.Faction == Faction.OfPlayer);
            if (!radarWorks && !jamming && logs.Find(home) == null) continue;
            MachineLog log = logs.Of(home);
            if (radarWorks)
            {
                List<RadarContact> contacts = radar.Contacts();
                int hour = GenLocalDate.HourOfDay(map);
                log.radarHours[hour] = contacts.Count;
                log.radarUnknown[hour] = contacts.Count(static contact => contact.Identity == RadarIdentity.Unknown);
                if (!seenKeys.TryGetValue(home.ID, out HashSet<object>? keys)) seenKeys[home.ID] = keys = new HashSet<object>();
                foreach (RadarContact contact in contacts)
                {
                    if (!keys.Add(contact.Key)) continue;
                    log.radarSeen++;
                    if (contact.Identity == RadarIdentity.Unknown) log.radarUnknownSeen++;
                }
                log.radarLooked = true;
            }
            if (jamming)
            {
                log.jamHours[log.jamDay % WeekDays]++;
                if (GameComponent_PhobosJammedAllies.Current is { } allies)
                    foreach (Faction faction in allies.DrownedLast)
                        if (!log.drowned.Contains(faction.Name)) log.drowned.Add(faction.Name);
            }
        }
    }



    /// <summary>A town wrote to say our jamming drowned it (MA28): counted in the week of the home it wrote to.</summary>
    internal static void Wrote(MapParent home)
    {
        if (GameComponent_PhobosMachineLog.Current is { } logs) logs.Of(home).wrote++;
    }

    /// <summary>Once a game day: each radar's day is written, and each jammer's week when seven days have passed.</summary>
    internal static void Daily()
    {
        if (GameComponent_PhobosMachineLog.Current is not { } logs) return;
        foreach (MachineLog log in logs.All.ToList())
        {
            if (log.home is not { HasMap: true } home || !home.Map.IsPlayerHome)
            {
                logs.Forget(log);
                continue;
            }
            if (log.radarLooked) RadarDay(log, home);
            log.jamDay++;
            if (log.jamDay % WeekDays == 0)
            {
                if (log.jamHours.Sum() > 0) JammerWeek(log, home);
                log.jamHours = Enumerable.Repeat(0, WeekDays).ToList();
                log.drowned.Clear();
                log.wrote = 0;
            }
            else log.jamHours[log.jamDay % WeekDays] = 0;
        }
    }

    static void RadarDay(MachineLog log, MapParent home)
    {
        int busiest = 0;
        for (int hour = 1; hour < Hours; hour++)
            if (log.radarHours[hour] > log.radarHours[busiest]) busiest = hour;
        string words = "PhobosRadioMachine_RadarWords".Translate(log.radarSeen.Named("SEEN"), log.radarUnknownSeen.Named("UNKNOWN"), busiest.Named("HOUR"),
            log.radarHours[busiest].Named("MOST")).Resolve();
        Write(home, "PhobosRadioMachine_RadarSubject".Translate(log.radarSeen.Named("SEEN"), log.radarUnknownSeen.Named("UNKNOWN")).Resolve(), words, log.radarHours, log.radarUnknown, BarsHours,
            "PhobosRadioMachine_RadarSigned".Translate().Resolve());
        if (Seen.Wants("radio.machine-mail", null, "radar"))
            Seen.Note("radio.machine-mail", null, home.LabelCap + ": " + log.radarSeen + " contacts, " + log.radarUnknownSeen + " unknown", "radar");
        log.radarHours = Enumerable.Repeat(0, Hours).ToList();
        log.radarUnknown = Enumerable.Repeat(0, Hours).ToList();
        log.radarSeen = log.radarUnknownSeen = 0;
        log.radarLooked = false;
        if (seenKeys.TryGetValue(home.ID, out HashSet<object>? keys)) keys.Clear();
    }

    static void JammerWeek(MachineLog log, MapParent home)
    {
        // The bars from the oldest day to today, as the week was kept round its ring.
        var days = new List<int>();
        for (int i = 0; i < WeekDays; i++) days.Add(log.jamHours[(log.jamDay + i) % WeekDays]);
        string drowned = log.drowned.Count > 0 ? log.drowned.ToCommaList(useAnd: true) : "PhobosRadioMachine_JamNobody".Translate().Resolve();
        int hours = days.Sum();
        string words = "PhobosRadioMachine_JamWords".Translate(hours.Named("HOURS"), drowned.Named("DROWNED"), log.wrote.Named("WROTE")).Resolve();
        Write(home, "PhobosRadioMachine_JamSubject".Translate(hours.Named("HOURS")).Resolve(), words, days, null, BarsDays, "PhobosRadioMachine_JamSigned".Translate().Resolve());
        if (Seen.Wants("radio.machine-mail", null, "jammer"))
            Seen.Note("radio.machine-mail", null, home.LabelCap + ": " + hours + " h, " + log.drowned.Count + " drowned, " + log.wrote + " wrote", "jammer");
    }

    static void Write(MapParent home, string subject, string words, IReadOnlyList<int> bars, IReadOnlyList<int>? marked, string of, string signed)
    {
        string data = MailFactsRule.Set("", FactBars, bars.Select(static bar => bar.ToString(CultureInfo.InvariantCulture)));
        if (marked != null) data = MailFactsRule.Set(data, FactMarked, marked.Select(static bar => bar.ToString(CultureInfo.InvariantCulture)));
        data = MailFactsRule.Set(data, FactBarsOf, new[] { of });
        var letter = new PhobosMessage(MachineMailDefOf.PhobosRadio_MachineReport, MailGrade.Routine, subject, words) { signed = signed, data = data }.From(home).To(home);
        OwnPost.From(letter, PhobosMail.KeyOf(home), home.LabelCap);
        PhobosMail.Deliver(letter);
    }
}

/// <summary>One home's figures, kept between days and saved with the game.</summary>
public sealed class MachineLog : IExposable
{
    public MapParent? home;
    public List<int> radarHours = Enumerable.Repeat(0, MachineMail.Hours).ToList();
    public List<int> radarUnknown = Enumerable.Repeat(0, MachineMail.Hours).ToList();
    public int radarSeen, radarUnknownSeen;
    public bool radarLooked;
    public List<int> jamHours = Enumerable.Repeat(0, MachineMail.WeekDays).ToList();
    public int jamDay;
    public List<string> drowned = new();
    public int wrote;

    public void ExposeData()
    {
        Scribe_References.Look(ref home, "PhobosHome");
        Scribe_Collections.Look(ref radarHours, "PhobosRadarHours", LookMode.Value);
        Scribe_Collections.Look(ref radarUnknown, "PhobosRadarUnknown", LookMode.Value);
        Scribe_Values.Look(ref radarSeen, "PhobosRadarSeen");
        Scribe_Values.Look(ref radarUnknownSeen, "PhobosRadarUnknownSeen");
        Scribe_Values.Look(ref radarLooked, "PhobosRadarLooked");
        Scribe_Collections.Look(ref jamHours, "PhobosJamHours", LookMode.Value);
        Scribe_Values.Look(ref jamDay, "PhobosJamDay");
        Scribe_Collections.Look(ref drowned, "PhobosJamDrowned", LookMode.Value);
        Scribe_Values.Look(ref wrote, "PhobosJamWrote");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        radarHours = Fit(radarHours, MachineMail.Hours);
        radarUnknown = Fit(radarUnknown, MachineMail.Hours);
        jamHours = Fit(jamHours, MachineMail.WeekDays);
        drowned ??= new List<string>();
    }

    static List<int> Fit(List<int>? list, int count) => list is { } kept && kept.Count == count ? kept : Enumerable.Repeat(0, count).ToList();
}

/// <summary>The machines' figures for every home (Radio 0.314.0, MA52), saved.</summary>
public sealed class GameComponent_PhobosMachineLog : GameComponent
{
    List<MachineLog> logs = new();

    public GameComponent_PhobosMachineLog(Game game) { }

    public static GameComponent_PhobosMachineLog? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosMachineLog>();

    public IReadOnlyList<MachineLog> All => logs;

    public MachineLog? Find(MapParent home) => logs.Find(log => log.home == home);

    public MachineLog Of(MapParent home)
    {
        if (Find(home) is { } log) return log;
        logs.Add(log = new MachineLog { home = home });
        return log;
    }

    public void Forget(MachineLog log) => logs.Remove(log);

    public override void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) logs.RemoveAll(static log => log.home is not { Destroyed: false });
        Scribe_Collections.Look(ref logs, "PhobosMachineLogs", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) logs = logs?.Where(static log => log?.home != null).ToList() ?? new List<MachineLog>();
    }
}

[DefOf]
public static class MachineMailDefOf
{
    public static PhobosMailKindDef PhobosRadio_MachineReport = null!;

    static MachineMailDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(MachineMailDefOf));
}
