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

    public static IffVerdict Judge(bool enemy, IffLook look) =>
        Identifies(enemy, look) ? IffVerdict.Identified : LooksHostile(enemy, look) ? IffVerdict.UnknownThreat : IffVerdict.UnknownHarmless;

    /// <summary>Whether the site fires: at an enemy it can name, or at anything it cannot name that looks hostile.</summary>
    public static bool Fires(bool enemy, IffLook look) => Judge(enemy, look) switch
    {
        IffVerdict.Identified => enemy,
        IffVerdict.UnknownThreat => true,
        _ => false,
    };
}
