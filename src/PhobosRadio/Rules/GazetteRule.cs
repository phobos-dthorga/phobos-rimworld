using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Phobos.Framework.Rules;

/// <summary>
/// The kinds of story a colony's paper prints (GZ1; docs/development/colony-gazette.md). <b>Their order is the tie order</b>: two stories of the same
/// measured size go in this order, earlier first (GZ3). Saved by number, so a kind is only ever added at the end.
/// </summary>
public enum GazetteKind
{
    Death,
    Birth,
    Arrival,
    Wedding,
    Departure,
    Raid,
    ThreatKilled,
    TownFallen,
    PeopleLost,
    TownHit,
    Nuclear,
    NewOwner,
    Robbed,
    PoorHarvest,
    GoodHarvest,
    Frost,
    Stormbound,
    PartyArrived,
    Trade,
    Deed,
    Sky,
    /// <summary>A World War's prelude, its start or its end (Radio 0.428.0; WW11): its stage is the story's key, its sides the subject and detail.</summary>
    War,
    /// <summary>A town's hall opened, grew, closed, or works short of its inputs (Radio 0.543.0; world industry IN46): its detail is the whole sentence, its figure how far away it is.</summary>
    HallOpened,
    HallGrew,
    HallClosed,
    HallShort,
    /// <summary>How many more halls' stories there were than an issue prints: its figure.</summary>
    HallsMore,
    /// <summary>Traders talk about what the colony buys for a great work of its own (Radio 0.567.0; the submarine yard's YD29): its detail is the whole
    /// sentence, its silver the worth of what was bought.</summary>
    WorkTalk,
    /// <summary>Another side held a boat of the colony's, or gave her back (Radio 0.589.0): its detail is the whole sentence.</summary>
    BoatHeld,
    /// <summary>A missile boat of the colony's called at another side's port, or was refused there (Radio 0.592.0): its detail is the whole sentence.</summary>
    PortCall,
    /// <summary>One of the colony's aircraft called Mayday and came down (Radio 0.594.0): its detail is the whole sentence.</summary>
    Mayday,
    /// <summary>Another side's yard took the colony's order for a boat, or handed one over (Radio 0.607.0): its detail is the whole sentence, its silver her price.</summary>
    BoatSold,
    /// <summary>A pit of the colony's burns (Radio 0.620.0; D'thorga Industry): its detail is the whole sentence.</summary>
    PitFire,
    /// <summary>Another side learnt that the colony used the bodies of the dead (Radio 0.628.0; HM483): its detail is the whole sentence.</summary>
    DeadUsed,
}

/// <summary>Where on the page a story is printed (GZ5).</summary>
public enum GazetteSection
{
    Colony,
    Region,
    Sky,
}

/// <summary>
/// One story, as it happened: its kind, the day of the game it happened on, who or where it is about (and a key the page can find it by), whether the
/// colony had heard of that place (AL5: a town never heard from is told as "a town" and its way), and its measured size: lives, then silver. <paramref name="Figure"/>
/// is the story's own number for the page (a share of a harvest, a count), never its rank. <b>Every story happened</b>: nothing here is made up.
/// </summary>
public sealed record GazetteStory(GazetteKind Kind, int Day, string Subject, string Key, bool Heard, int Lives, double Silver, double Figure, string Detail = "")
{
    public GazetteSection Section => GazetteRule.SectionOf(Kind);

    /// <summary>The story as one field of a saved line.</summary>
    public string ToField() => string.Join(";", ((int)Kind).ToString(CultureInfo.InvariantCulture), Day.ToString(CultureInfo.InvariantCulture), GazetteRule.Clean(Subject),
        GazetteRule.Clean(Key), Heard ? "1" : "0", Lives.ToString(CultureInfo.InvariantCulture), GazetteRule.N(Silver), GazetteRule.N(Figure), GazetteRule.Clean(Detail));

    public static GazetteStory? FromField(string? field)
    {
        if (string.IsNullOrEmpty(field)) return null;
        string[] p = field!.Split(';');
        if (p.Length < 8) return null;
        int kind = GazetteRule.I(p[0]);
        if (kind < 0 || kind >= GazetteRule.Kinds) return null;
        return new GazetteStory((GazetteKind)kind, GazetteRule.I(p[1]), p[2], p[3], p[4] == "1", GazetteRule.I(p[5]), GazetteRule.D(p[6]), GazetteRule.D(p[7]),
            p.Length > 8 ? p[8] : "");
    }
}

/// <summary>
/// One notice off a town's board, as an issue printed it (Radio 0.590.0; the board's RW29): its section and its town by their keys, the town's name as it was, the day it tells of (with
/// <paramref name="UpTo"/>, the earliest it can have been), and its words. The words are kept, so a page never changes once it is printed.
/// </summary>
public sealed record GazetteNotice(string Section, string Key, string Town, int Day, bool UpTo, string Words)
{
    public string ToField() => string.Join(";", GazetteRule.Clean(Section), GazetteRule.Clean(Key), GazetteRule.Clean(Town), Day.ToString(CultureInfo.InvariantCulture), UpTo ? "1" : "0",
        GazetteRule.Clean(Words));

    public static GazetteNotice? FromField(string? field) => field?.Split(';') is { Length: 6 } p && p[5].Length > 0 ? new GazetteNotice(p[0], p[1], p[2], GazetteRule.I(p[3]), p[4] == "1", p[5]) : null;
}

/// <summary>
/// One issue of the colony's paper (GZ1, GZ3, GZ6): its number, the days it covers (from, inclusive, to, exclusive), who wrote it and their skill, and its
/// stories in print order, the front page first. Saved as one readable line, as the almanac's years are.
/// </summary>
public sealed class GazetteIssue
{
    public int number, fromDay, toDay, skill;
    public string editor = "";
    public readonly List<GazetteStory> stories = new();
    /// <summary>What the colony asks for (GZ11): up to three goods by their key, the shortest first. Empty in an issue from before Radio 0.407.0.</summary>
    public readonly List<string> wanted = new();
    /// <summary>What the colony has plenty of, for sale (GZ11): up to three goods by their key.</summary>
    public readonly List<string> plenty = new();
    /// <summary>What the editor picked from the towns' notice boards (Radio 0.590.0), in print order. Empty in an older issue, and in one from a home no board reaches.</summary>
    public readonly List<GazetteNotice> board = new();

    /// <summary>The front-page story: the largest of the issue (GZ3), or none in a quiet week.</summary>
    public GazetteStory? Front => stories.Count > 0 ? stories[0] : null;

    public string ToLine()
    {
        var line = new StringBuilder();
        line.Append(number.ToString(CultureInfo.InvariantCulture)).Append('|').Append(fromDay.ToString(CultureInfo.InvariantCulture)).Append('|')
            .Append(toDay.ToString(CultureInfo.InvariantCulture)).Append('|').Append(skill.ToString(CultureInfo.InvariantCulture)).Append('|').Append(GazetteRule.Clean(editor))
            .Append('|').Append(string.Join("^", stories.Select(static s => s.ToField())))
            .Append('|').Append(string.Join(",", wanted.Select(GazetteRule.Clean))).Append('|').Append(string.Join(",", plenty.Select(GazetteRule.Clean)));
        if (board.Count > 0) line.Append('|').Append(string.Join("^", board.Select(static each => each.ToField())));
        return line.ToString();
    }

    public static GazetteIssue? Parse(string? line)
    {
        if (string.IsNullOrWhiteSpace(line)) return null;
        string[] f = line!.Split('|');
        if (f.Length < 6 || !int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)) return null;
        var issue = new GazetteIssue { number = number, fromDay = GazetteRule.I(f[1]), toDay = GazetteRule.I(f[2]), skill = GazetteRule.I(f[3]), editor = f[4] };
        foreach (string each in f[5].Split('^'))
            if (GazetteStory.FromField(each) is { } story) issue.stories.Add(story);
        // Radio 0.407.0 (GZ11): the needs and the goods for sale, two fields an older issue does not have.
        if (f.Length > 6) issue.wanted.AddRange(f[6].Split(',').Where(static s => s.Length > 0));
        if (f.Length > 7) issue.plenty.AddRange(f[7].Split(',').Where(static s => s.Length > 0));
        // Radio 0.590.0: the towns' notices, which an older issue does not have.
        if (f.Length > 8)
            foreach (string each in f[8].Split('^'))
                if (GazetteNotice.FromField(each) is { } notice) issue.board.Add(notice);
        return issue;
    }
}

/// <summary>
/// A town's running sums as the paper last read them, for what changed since (GZ1, the owner's card of 12 Dec 2026: events as they happen, and the
/// harvest and frost by difference). Growth in the temperatures the tile really had, growth on its ordinary curve, and growth frost killed.
/// </summary>
public readonly record struct GazetteTotals(double RealGrowth, double OrdinaryGrowth, double FrostLost);

/// <summary>
/// The colony paper's arithmetic, game-free (GZ1, GZ3, GZ13; docs/development/colony-gazette.md). <b>No dice</b> [O, the shared rule "honest data, not
/// dice"]: the stories are what happened, the front page is the largest by a measured size, and the editor's skill decides how many fit.
/// </summary>
public static class GazetteRule
{
    /// <summary>An issue every 5 days [O, card 3 of 11 Dec 2026].</summary>
    public const int IssueDays = 5;
    /// <summary>A copy is old once this many newer issues are out (GZ13): ten days.</summary>
    public const int OldAfter = 2;
    /// <summary>The newest issues a news rack holds (GZ14, the owner's card of 12 Dec 2026: "2x1, newest 5").</summary>
    public const int RackIssues = 5;
    /// <summary>The stories an issue holds at least, and at most [A]: a novice writes three, a master thirteen.</summary>
    public const int StoriesLeast = 3, StoriesMost = 13;
    /// <summary>A harvest this far from its ordinary over the period is news [A; as the economy's cause threshold, <see cref="EconomyFigures.causeHarvest"/>].</summary>
    public const double HarvestNews = 0.15;
    /// <summary>The carbons a typewriter makes legible at one typing, beside the top copy [gen: about four to six; the lower figure, A].</summary>
    public const int CarbonsLegible = 4;
    /// <summary>The most days an issue reaches back, when the editor is late: three issues' worth [A]. Older facts are let go, so the saved list stays short.</summary>
    public const int MostDaysBack = 3 * IssueDays;
    /// <summary>
    /// How much a reader enjoys a copy [A] (GZ7, GZ13): a fresh issue fully; one they have read, or an old one, a little ("news is news once").
    /// </summary>
    public const float JoyFresh = 1f, JoyReadOrOld = 0.25f;

    /// <summary>The joy factor of a copy for a reader: <see cref="JoyFresh"/>, or <see cref="JoyReadOrOld"/> once read or old.</summary>
    public static float Joy(bool readIt, bool old) => readIt || old ? JoyReadOrOld : JoyFresh;

    /// <summary>Whether a front-page story of this kind makes the colonist it names proud (GZ8): a deed, a threat killed or a wedding, never a loss.</summary>
    public static bool Proud(GazetteKind kind) => kind is GazetteKind.Deed or GazetteKind.ThreatKilled or GazetteKind.Wedding;

    internal static readonly int Kinds = Enum.GetValues(typeof(GazetteKind)).Length;

    public static GazetteSection SectionOf(GazetteKind kind) => kind switch
    {
        GazetteKind.Death or GazetteKind.Birth or GazetteKind.Arrival or GazetteKind.Wedding or GazetteKind.Departure or GazetteKind.Raid
            or GazetteKind.ThreatKilled or GazetteKind.Trade or GazetteKind.Deed or GazetteKind.BoatHeld or GazetteKind.PortCall
            or GazetteKind.Mayday or GazetteKind.BoatSold or GazetteKind.PitFire or GazetteKind.DeadUsed => GazetteSection.Colony,
        GazetteKind.Sky => GazetteSection.Sky,
        _ => GazetteSection.Region,
    };

    /// <summary>How many stories an editor of this skill (0 to 20) fits into an issue (GZ2): skill, never a roll, decides it.</summary>
    public static int StoriesFit(int skill) => Math.Clamp(StoriesLeast + Math.Max(0, skill) / 2, StoriesLeast, StoriesMost);

    /// <summary>The copies one typing makes (GZ18): the top copy, and a carbon for each sheet of carbon paper up to <see cref="CarbonsLegible"/>.</summary>
    public static int Copies(int carbonSheets) => 1 + Math.Clamp(carbonSheets, 0, CarbonsLegible);

    /// <summary>Copies printed from one bundle of newsprint (GZ19, GZ20): a copy is a fifth of a bundle (the copy's mass, 0.08 kg, against the bundle's 0.4).</summary>
    public const int CopiesPerNewsprint = 5;
    /// <summary>Copies one tin of ink prints [gen: about 2 g of ink a copy of four broadsheet pages; a tin is 0.05 kg].</summary>
    public const int CopiesPerInk = 25;
    /// <summary>The most a batch prints at the stencil duplicator (GZ19) and at the rotary press (GZ20) [A; the owner's card of 12 Dec 2026, "the bill sets it,
    /// capped"]. A stencil prints one batch.</summary>
    public const int DuplicatorBatch = 25, PressBatch = 200;

    /// <summary>The copies a batch prints for a bill (GZ19, GZ20): what the bill still wants (its count, or <paramref name="forever"/>), up to the machine's
    /// <paramref name="most"/>, and never fewer than one.</summary>
    public static int Batch(int wanted, bool forever, int most) => Math.Max(1, forever ? most : Math.Min(Math.Max(1, wanted), most));

    /// <summary>The bundles of newsprint a batch of <paramref name="copies"/> takes, rounded up.</summary>
    public static int NewsprintFor(int copies) => (Math.Max(1, copies) + CopiesPerNewsprint - 1) / CopiesPerNewsprint;

    /// <summary>The tins of ink a batch of <paramref name="copies"/> takes, rounded up.</summary>
    public static int InkFor(int copies) => (Math.Max(1, copies) + CopiesPerInk - 1) / CopiesPerInk;

    /// <summary>The copies a batch really prints from what was brought (GZ19: "a batch gives what the paper and ink allow"): never more than the paper and ink
    /// can make, nor than the machine's <paramref name="most"/>, nor than the bill asked.</summary>
    public static int Printed(int newsprint, int inkTins, int asked, int most) =>
        Math.Max(0, Math.Min(Math.Min(newsprint * CopiesPerNewsprint, inkTins * CopiesPerInk), Math.Min(Math.Max(1, asked), most)));

    // ---- Towns that read the paper (GZ9 to GZ11, Radio 0.407.0) ----

    /// <summary>How many goods an issue asks for, and how many it offers for sale.</summary>
    public const int NeedsMost = 3, PlentyMost = 3;
    /// <summary>A copy of an old issue sells for this share of its price [O, card of 12 Dec 2026: "older issues for a tenth"].</summary>
    public const float OldCopyPrice = 0.1f;
    /// <summary>What a town that read the issue pays for the goods it printed for sale [O: "a tenth more"].</summary>
    public const float PlentyFactor = 1.1f;
    /// <summary>The share of its town's shop a caravan brings of each good the colony asked for [O: "a quarter of its shop"].</summary>
    public const double NeedShare = 0.25;
    /// <summary>A subscribed town gains a point of goodwill once this many issues are paid for [O: "+1 every 6 issues"].</summary>
    public const int GoodwillEvery = 6;
    /// <summary>A town told "not now" asks again this many issues later [A].</summary>
    public const int AskAgainAfter = 10;
    /// <summary>A caravan acts on its town's knowledge while the issue it knows is no more than this many issues old [A].</summary>
    public const int NeedsFreshFor = 3;
    /// <summary>A stock is offered for sale only when worth at least this much silver [A]: a few logs are not plenty.</summary>
    public const double PlentyLeastWorth = 100;

    /// <summary>The copies of one issue a town buys, by its size from smallest (0, a village) to largest (3, a city) [O: "by size, 2 to 6"].</summary>
    public static int TownCopies(int size) => size switch { <= 0 => 2, 1 => 3, 2 => 4, _ => 6 };

    /// <summary>What a subscribed town pays an issue, in silver, by its size [O: "by size, 5 to 15"].</summary>
    public static int Subscription(int size) => size switch { <= 0 => 5, 1 => 8, 2 => 11, _ => 15 };

    /// <summary>How many of a good a caravan brings from its town's shop holding <paramref name="inShop"/>: a quarter, rounded down.</summary>
    public static int Brings(int inShop) => Math.Max(0, (int)Math.Floor(inShop * NeedShare));

    /// <summary>Whether a town's newest known issue is fresh enough for its caravans to act on.</summary>
    public static bool Fresh(int known, int newest) => known > 0 && newest - known < NeedsFreshFor;

    /// <summary>
    /// The goods an issue asks for (GZ11): those set to "always" first, in their order, then those the colony is short of (<c>Have &lt; Want</c>), the
    /// shortest share first, leaving out those set to "never"; at most <see cref="NeedsMost"/>.
    /// </summary>
    public static List<string> Needs(IEnumerable<(string Key, double Have, double Want)> stock, ICollection<string> always, ICollection<string> never)
    {
        var picked = always.Where(k => !never.Contains(k)).Take(NeedsMost).ToList();
        foreach (var (key, _, _) in stock.Where(s => s.Want > 0 && s.Have < s.Want && !never.Contains(s.Key) && !picked.Contains(s.Key))
                     .OrderBy(static s => s.Have / s.Want).ThenBy(static s => s.Key, StringComparer.Ordinal))
        {
            if (picked.Count >= NeedsMost) break;
            picked.Add(key);
        }
        return picked;
    }

    /// <summary>What an issue offers for sale (GZ11): the goods whose stock is worth the most, leaving out those named in <paramref name="leaveOut"/>.</summary>
    public static List<string> Plenty(IEnumerable<(string Key, double Worth)> stock, ICollection<string> leaveOut) =>
        stock.Where(s => s.Worth > 0 && !leaveOut.Contains(s.Key)).OrderByDescending(static s => s.Worth).ThenBy(static s => s.Key, StringComparer.Ordinal)
            .Take(PlentyMost).Select(static s => s.Key).ToList();

    /// <summary>
    /// The rule table's tier of a kind (GZ3) [A]: a raid, a threat killed, a town fallen, struck or taken is news before any sum of silver, as a paper
    /// would print it; everything else is weighed by its silver.
    /// </summary>
    public static int Tier(GazetteKind kind) => kind is GazetteKind.Raid or GazetteKind.ThreatKilled or GazetteKind.TownFallen or GazetteKind.Nuclear
        or GazetteKind.NewOwner or GazetteKind.War or GazetteKind.BoatHeld or GazetteKind.Mayday or GazetteKind.PitFire or GazetteKind.DeadUsed ? 0 : 1;

    /// <summary>
    /// The order stories are printed in (GZ3): lives first, then the kind's tier (<see cref="Tier"/>), then silver either way, then the kind's fixed
    /// order, then the earlier day, then the subject's name. The same facts always give the same page.
    /// </summary>
    public static int Compare(GazetteStory a, GazetteStory b)
    {
        int c = Math.Abs(b.Lives).CompareTo(Math.Abs(a.Lives));
        if (c != 0) return c;
        c = Tier(a.Kind).CompareTo(Tier(b.Kind));
        if (c != 0) return c;
        c = Math.Abs(b.Silver).CompareTo(Math.Abs(a.Silver));
        if (c != 0) return c;
        c = ((int)a.Kind).CompareTo((int)b.Kind);
        if (c != 0) return c;
        c = a.Day.CompareTo(b.Day);
        return c != 0 ? c : string.CompareOrdinal(a.Subject, b.Subject);
    }

    /// <summary>
    /// An issue written: the period's facts ranked (<see cref="Compare"/>), as many as the editor's skill fits (<see cref="StoriesFit"/>), the largest on
    /// the front page. Facts outside the period are left out. A week with no news is an issue with no stories: a quiet week, as it was.
    /// </summary>
    public static GazetteIssue Write(int number, int fromDay, int toDay, IEnumerable<GazetteStory> facts, int skill, string editor)
    {
        var issue = new GazetteIssue { number = number, fromDay = fromDay, toDay = toDay, skill = skill, editor = editor };
        var ranked = facts.Where(f => f.Day >= fromDay && f.Day < toDay).ToList();
        ranked.Sort(Compare);
        issue.stories.AddRange(ranked.Take(StoriesFit(skill)));
        return issue;
    }

    /// <summary>Whether a copy of issue <paramref name="copy"/> is old, with <paramref name="newest"/> out (GZ13).</summary>
    public static bool IsOld(int copy, int newest) => newest - copy >= OldAfter;

    /// <summary>Whether a copy of issue <paramref name="copy"/> is among the newest <see cref="RackIssues"/>, with <paramref name="newest"/> out (GZ14).</summary>
    public static bool InRack(int copy, int newest) => newest - copy < RackIssues;

    /// <summary>
    /// An issue added to the kept ones, newest last; any that ended more than <paramref name="years"/> years before it are let go (GZ6, the almanac's own
    /// setting [O, GZ-d corrected]).
    /// </summary>
    public static void Keep(List<GazetteIssue> kept, GazetteIssue issue, int years, int daysAYear)
    {
        kept.Add(issue);
        int oldest = issue.toDay - Math.Max(1, years) * Math.Max(1, daysAYear);
        kept.RemoveAll(each => each.toDay <= oldest);
    }

    /// <summary>
    /// What a town's sums gained since the paper last read them. A sum smaller than before was started again at a quadrum's turn, so all of it is new: the
    /// part before the turn is lost to the issue, a simplification (it was told in the quadrum's own news).
    /// </summary>
    public static GazetteTotals Since(GazetteTotals was, GazetteTotals now) => new(
        Gained(was.RealGrowth, now.RealGrowth), Gained(was.OrdinaryGrowth, now.OrdinaryGrowth), Gained(was.FrostLost, now.FrostLost));

    /// <summary>The most stories of towns' halls an issue prints (the owner, card wi3-gazette, 18 Dec 2026: "at most three hall stories an issue").</summary>
    public const int HallStories = 3;

    /// <summary>
    /// The period's facts with its hall stories held to <see cref="HallStories"/>: the nearest first (by their figure, the way from home), then the later,
    /// and the rest told as one count.
    /// </summary>
    public static List<GazetteStory> FewHalls(IReadOnlyList<GazetteStory> facts, int fromDay, int toDay)
    {
        static bool Hall(GazetteStory f) => f.Kind is GazetteKind.HallOpened or GazetteKind.HallGrew or GazetteKind.HallClosed or GazetteKind.HallShort;
        List<GazetteStory> halls = facts.Where(f => Hall(f) && f.Day >= fromDay && f.Day < toDay).OrderBy(static f => f.Figure).ThenByDescending(static f => f.Day)
            .ThenBy(static f => f.Subject, StringComparer.Ordinal).ThenBy(static f => f.Detail, StringComparer.Ordinal).ToList();
        List<GazetteStory> kept = facts.Where(static f => !Hall(f)).Concat(halls.Take(HallStories)).ToList();
        if (halls.Count > HallStories) kept.Add(new GazetteStory(GazetteKind.HallsMore, halls.Max(static f => f.Day), "", "", true, 0, 0, halls.Count - HallStories));
        return kept;
    }

    static double Gained(double was, double now) => now >= was ? now - was : now;

    /// <summary>
    /// A town's harvest and frost over the period, as stories (GZ1): a harvest <see cref="HarvestNews"/> or more from its ordinary, and any frost that
    /// killed a crop. Their figure is the share above or below, and the share frost killed.
    /// </summary>
    public static IEnumerable<GazetteStory> Harvest(GazetteTotals period, int day, string subject, string key, bool heard)
    {
        if (period.FrostLost > 0 && period.RealGrowth + period.FrostLost > 0)
            yield return new GazetteStory(GazetteKind.Frost, day, subject, key, heard, 0, 0, period.FrostLost / (period.RealGrowth + period.FrostLost));
        if (period.OrdinaryGrowth <= 0) yield break;
        double share = period.RealGrowth / period.OrdinaryGrowth - 1.0;
        if (share <= -HarvestNews) yield return new GazetteStory(GazetteKind.PoorHarvest, day, subject, key, heard, 0, 0, share);
        else if (share >= HarvestNews) yield return new GazetteStory(GazetteKind.GoodHarvest, day, subject, key, heard, 0, 0, share);
    }

    // ---- Saved lines ----

    /// <summary>A name kept in a line: the line's own marks taken out.</summary>
    public static string Clean(string? text) => (text ?? "").Replace('|', '/').Replace(';', ',').Replace('^', ' ');

    public static string N(double value) => Math.Round(value, 3).ToString("0.###", CultureInfo.InvariantCulture);
    public static int I(string text) => int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value) ? value : 0;
    public static double D(string text) => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : 0;
}
