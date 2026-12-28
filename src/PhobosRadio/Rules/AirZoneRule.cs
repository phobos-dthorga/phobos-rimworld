using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What a colony's air defence zone made of a flight as it came in (AZ3 and AZ5).</summary>
public enum ZoneEntry
{
    /// <summary>It called the station on guard, and somebody (or a subpersona) on radio watch took the call.</summary>
    Called = 0,
    /// <summary>It called, and nobody was on radio watch to take it.</summary>
    Unheard = 1,
    /// <summary>It crossed without a word: an enemy's, or a faction defying the zone.</summary>
    Silent = 2,
    /// <summary>The colony knew whose it was without a call: its transponder answers everyone, or the radar named it.</summary>
    Named = 3,
}

/// <summary>A faction that could defy a zone: its load number and its goodwill with the colony.</summary>
public readonly record struct ZoneCandidate(int Id, int Goodwill);

/// <summary>
/// A colony's air defence zone (Framework 0.696.0; docs/development/air-zones-and-identification.md, AZ1 to AZ9; the owner's cards of 15 Dec 2026). Game-free.
/// Where it reaches, what a flight crossing it did, and whether the colony's batteries fire, by RD35's own rule turned round (<see cref="IffRule"/>):
/// the same facts the colony's flights are judged on at an enemy's site. Nothing here is a roll of the dice.
/// </summary>
public static class AirZoneRule
{
    /// <summary>How far the zone reaches past a home or a client town, in world tiles (authored, the owner's "territory plus a band").</summary>
    public const double BandTiles = 4.0;

    /// <summary>A flight whose way passes this near a home is coming at it (authored).</summary>
    public const double CloseTiles = 2.0;

    /// <summary>What each quadrum's crossings cost with a faction that is neither ally nor client, in goodwill (authored).</summary>
    public const int ResentGoodwill = 2;

    /// <summary>What a missile fired at a flight that was no enemy's costs with its faction, in goodwill (authored; a shot that misses is still a shot).</summary>
    public const int ShotAtGoodwill = 15;

    /// <summary>Whether a place is inside the zone: on land the colony or a client state holds, or within the band of a home or a client town. Radar sight is the caller's.</summary>
    public static bool Inside(bool heldByUs, double nearestHomeTiles) => heldByUs || nearestHomeTiles <= BandTiles;

    /// <summary>
    /// What a flight's entry was. An enemy's flight never calls, nor does one of the faction defying the zone this quadrum; any other calls, and is heard when
    /// somebody keeps radio watch. A transponder that answers everyone, or a radar that named it, names it whatever it said.
    /// </summary>
    public static ZoneEntry Entry(bool enemy, bool defiant, bool answersEveryone, bool radarNamed, bool watchKept) =>
        answersEveryone || radarNamed ? ZoneEntry.Named
        : enemy || defiant ? ZoneEntry.Silent
        : watchKept ? ZoneEntry.Called : ZoneEntry.Unheard;

    /// <summary>The look an enemy's site would have of it, from the zone's side: a call heard is an answer on guard, a call nobody heard is no answer.</summary>
    public static IffLook Look(ZoneEntry entry, bool armed, bool closing) => new(
        AnswersEveryone: entry == ZoneEntry.Named,
        RadarHeard: false,
        Reply: entry switch { ZoneEntry.Called => GuardReply.Answered, ZoneEntry.Unheard => GuardReply.Unanswered, _ => GuardReply.NoCall },
        Jamming: false,
        Armed: armed,
        Closing: closing);

    /// <summary>The verdict, as <see cref="IffRule.Judge"/> gives it.</summary>
    public static IffVerdict Judge(bool enemy, ZoneEntry entry, bool armed, bool closing) => IffRule.Judge(enemy, Look(entry, armed, closing));

    /// <summary>Whether the colony's batteries fire: at an enemy's flight it can name, or at one it cannot name that looks hostile (armed and an enemy's, or coming at a home).</summary>
    public static bool Fires(bool enemy, ZoneEntry entry, bool armed, bool closing) => IffRule.Fires(enemy, Look(entry, armed, closing));

    /// <summary>Whether a faction resents the zone this quadrum: its flights crossed it, and it is neither the colony's ally nor its client state.</summary>
    public static bool Resents(int crossings, bool ally, bool client) => crossings > 0 && !ally && !client;

    /// <summary>The faction that defies the zone: the one that likes the colony least, the lowest load number on a tie; null with none.</summary>
    public static int? Defiant(IEnumerable<ZoneCandidate> candidates)
    {
        ZoneCandidate? pick = null;
        foreach (ZoneCandidate each in candidates)
            if (pick is not { } best || each.Goodwill < best.Goodwill || each.Goodwill == best.Goodwill && each.Id < best.Id) pick = each;
        return pick?.Id;
    }
}
