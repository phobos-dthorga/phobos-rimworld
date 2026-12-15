namespace Phobos.Framework.Rules;

/// <summary>What came of an air defence's call on a guard frequency to something it sees flying (RD35).</summary>
public enum GuardReply
{
    /// <summary>No call was made: the site keeps no radio on a guard band, or the radio is not installed.</summary>
    NoCall = 0,
    /// <summary>The call did not reach the aircraft, or its answer did not reach back: too far, behind high ground, or no set aboard that works a guard band.</summary>
    OutOfReach = 1,
    /// <summary>The call would have reached, but jamming drowned it at one end or the other.</summary>
    Drowned = 2,
    /// <summary>It reached, and nobody answered: nobody aboard able to talk, and nobody at home (or no subpersona) to answer for a crewless one.</summary>
    Unanswered = 3,
    /// <summary>It reached, and the crew kept radio silence: what a crew does when an enemy calls.</summary>
    KeptSilent = 4,
    /// <summary>It reached, and somebody answered, aboard or from home through the aircraft's radio.</summary>
    Answered = 5,
}

/// <summary>What an air defence makes of an aircraft once it has asked (RD35).</summary>
public enum IffVerdict
{
    /// <summary>It knows whose the aircraft is: by the transponder, by the answer on guard, or by the radar it heard. It fires only if that side is its enemy.</summary>
    Identified = 0,
    /// <summary>It cannot tell, and what the aircraft does looks hostile: it fires.</summary>
    UnknownThreat = 1,
    /// <summary>It cannot tell, and nothing the aircraft does looks hostile: it holds its fire and keeps watching.</summary>
    UnknownHarmless = 2,
}

/// <summary>What an air defence sees of an aircraft it cannot yet name, all from the game's own state (RD35: honest data, not dice).</summary>
/// <param name="AnswersEveryone">Its transponder answers every radar that asks.</param>
/// <param name="RadarHeard">The site's side heard the aircraft's own radar lately, and knows it by it.</param>
/// <param name="Reply">What came of the call on guard.</param>
/// <param name="Jamming">It is jamming: a radar-deceiving pod, or a radio jammer sending.</param>
/// <param name="Armed">It carries guns or missiles.</param>
/// <param name="Closing">It comes in close, as if to land or strike: within the share of the site's reach it fires at once inside.</param>
public readonly record struct IffLook(bool AnswersEveryone, bool RadarHeard, GuardReply Reply, bool Jamming, bool Armed, bool Closing);

/// <summary>An enemy's air defence, how far on it is: what a bluff on guard must get past (RD36).</summary>
public enum BluffAgainst
{
    /// <summary>Radio and radar, and people at them who check what they hear by ear.</summary>
    Industrial = 0,
    /// <summary>Codes and flight lists to check an answer against.</summary>
    Spacer = 1,
    /// <summary>Machines that know every aircraft's voice; past the best liar's reach once anything else gives it away.</summary>
    Ultra = 2,
}

/// <summary>What a bluff on guard is weighed on, all from the game's own state (RD36: honest data, not dice).</summary>
/// <param name="Social">The Social level of whoever answers, or below 0 when they cannot talk their way through anything (disabled, or a subpersona).</param>
/// <param name="Against">How far on the enemy's air defence is.</param>
/// <param name="Armed">It carries guns or missiles: hard to pass off as somebody else's peaceful flight.</param>
/// <param name="Closing">It comes in close, which nobody's flight on its own business does.</param>
/// <param name="GivenAway">The enemy knows it already, whatever is said: it heard the aircraft's radar, its transponder answers everyone, or it is jamming.</param>
public readonly record struct BluffLook(int Social, BluffAgainst Against, bool Armed, bool Closing, bool GivenAway);

/// <summary>
/// Identification before an air defence fires (Framework 0.691.0; docs/development/radar-and-air-defence.md, RD35; the owner, 15 Dec 2026: "contact over agreed, open
/// frequencies, is made in an attempt and if that fails, only then are combat maneuvers attempted"). Game-free. In the order real air defence works: the transponder,
/// then a call on guard, then what the aircraft is doing. Nothing here is a roll of the dice.
/// </summary>
public static class IffRule
{
    /// <summary>
    /// Whether the site knows whose the aircraft is. A friend learns it from a transponder answering everyone or an answer on guard; an enemy, whom a crew never answers,
    /// from a transponder answering everyone or the aircraft's own radar, which it heard and knows (agent's default).
    /// </summary>
    public static bool Identifies(bool enemy, IffLook look) =>
        look.AnswersEveryone || (enemy ? look.RadarHeard : look.Reply == GuardReply.Answered);

    /// <summary>
    /// Whether an aircraft nobody could name looks hostile (agent's default, for the owner to revise): jamming and coming in close look hostile to anybody; guns and
    /// missiles only to an enemy, since a friend's sky is full of armed aircraft that are no danger to it.
    /// </summary>
    public static bool LooksHostile(bool enemy, IffLook look) => look.Jamming || look.Closing || enemy && look.Armed;

    /// <summary>
    /// Whether a site that is no enemy knows the aircraft before it calls (Framework 0.704.0): its transponder answers everyone, or the site's side has it
    /// on its own flight lists, since it took off from one of that side's towns, or the side is the aircraft's ally or client state. Such a site never
    /// calls it, and never takes it for hostile. An enemy is never spared by this.
    /// </summary>
    public static bool KnownFriend(bool enemy, bool answersEveryone, bool listed) => !enemy && (answersEveryone || listed);

    /// <summary>
    /// Whether the aircraft is coming in close (Framework 0.704.0): inside the share of the site's reach where it fires at once, <b>and getting nearer</b>.
    /// An aircraft climbing away from a town it just left, or one holding where it is, is not coming in, however close it still is.
    /// </summary>
    public static bool ComesClose(double tilesBefore, double tilesNow, double closeTiles) => tilesNow <= closeTiles && tilesNow < tilesBefore - CloserBy;

    /// <summary>How much nearer, in tiles, an aircraft must have come since the last look to count as coming in, so a hold in one place does not (authored).</summary>
    public const double CloserBy = 0.01;

    public static IffVerdict Judge(bool enemy, IffLook look) =>
        Identifies(enemy, look) ? IffVerdict.Identified : LooksHostile(enemy, look) ? IffVerdict.UnknownThreat : IffVerdict.UnknownHarmless;

    // ---- A bluff on guard (RD36, Framework 0.694.0; the owner's cards of 15 Dec 2026: a Social level against a bar a player can read) ----

    /// <summary>The Social level an answer must have against each kind of air defence (authored, for the owner to revise; 20 is the most a colonist has).</summary>
    public const int BarIndustrial = 6, BarSpacer = 10, BarUltra = 14;

    /// <summary>What guns, and coming in close, add to the bar (authored).</summary>
    public const int BarArmed = 3, BarClosing = 4;

    /// <summary>The Social level a bluff needs here: past 20, nobody's.</summary>
    public static int BluffBar(BluffAgainst against, bool armed, bool closing) =>
        (against switch { BluffAgainst.Spacer => BarSpacer, BluffAgainst.Ultra => BarUltra, _ => BarIndustrial })
        + (armed ? BarArmed : 0) + (closing ? BarClosing : 0);

    /// <summary>Whether the enemy believes the answer: nothing gave the aircraft away, and the one who answered is at or above the bar. The same facts give the same answer.</summary>
    public static bool Believes(BluffLook look) =>
        !look.GivenAway && look.Social >= 0 && look.Social >= BluffBar(look.Against, look.Armed, look.Closing);

    // ---- An enemy's bluff at the colony (EB2 and EB3, Framework 0.697.0; the owner's cards of 15 Dec 2026: "Your listener vs a bar", and the radar's own aids) ----

    /// <summary>What a faction's flight plan standing with the colony adds to the bar (authored): an expected flight is easy cover.</summary>
    public const int BarPlanDue = 4;

    /// <summary>What each of the colony's radar aids takes off the bar (authored): the moving-target filter, the plot extractor, the optical tracker.</summary>
    public const int BarPerAid = 2;

    /// <summary>The Social level the colony's listener needs to see through an enemy's claim: the same bars as a bluff at an enemy's site, by how far on the liar is.</summary>
    public static int SeeThroughBar(BluffAgainst liar, bool planDue, int aids) =>
        (liar switch { BluffAgainst.Spacer => BarSpacer, BluffAgainst.Ultra => BarUltra, _ => BarIndustrial }) + (planDue ? BarPlanDue : 0) - BarPerAid * System.Math.Max(0, aids);

    /// <summary>
    /// Whether the colony's listener sees through an enemy's claim: always once the radar has named it hostile; otherwise a listener who can talk at all, at or above the bar.
    /// A subpersona is never asked (it never names a liar): its caller gives -1.
    /// </summary>
    public static bool SeesThrough(int social, BluffAgainst liar, bool planDue, int aids, bool named) =>
        named || social >= 0 && social >= SeeThroughBar(liar, planDue, aids);

    /// <summary>Whether the site fires: at an enemy it can name, or at anything it cannot name that looks hostile.</summary>
    public static bool Fires(bool enemy, IffLook look) => Judge(enemy, look) switch
    {
        IffVerdict.Identified => enemy,
        IffVerdict.UnknownThreat => true,
        _ => false,
    };
}
