using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// The figures and small rules of life on the air's slice 4, the world answers (Radio 0.80.0; docs/development/radio-life-on-the-air.md):
/// the gossip hour, broadcast evenings, friends with lives, silent keys and word of mouth. Every figure is the agent's, authored [A], for
/// the owner to revise. They are named here rather than in the rules Def while that file holds another session's unfinished lines, as
/// slice 2's were; they move into it when it is next free. Game-free, for its tests.
/// </summary>
public static class WorldRule
{
    /// <summary>The map's hour the gossip hour opens (RN11), and the memorial net is held (RN14).</summary>
    public const int GossipHour = 18;
    /// <summary>How long the gossip hour stays open, in ticks: a game hour.</summary>
    public const int GossipTicks = 2500;
    /// <summary>At most this many news items at a gossip hour.</summary>
    public const int GossipItems = 3;
    /// <summary>At most this many items a visiting group tells by word of mouth (RN44).</summary>
    public const int WordOfMouthItems = 2;
    /// <summary>A news item is not told again within this many ticks: two days.</summary>
    public const int NewsRepeatTicks = 120000;
    /// <summary>A change in the world stays news for this many ticks: three days.</summary>
    public const int NewsKeepTicks = 180000;
    /// <summary>Another faction's caravan within this many tiles is news; a hostile settlement within it is a friend's trouble.</summary>
    public const int NearTiles = 10;
    /// <summary>Travellers warn of a hostile settlement within this many tiles of the colony (RN45).</summary>
    public const int WarnTiles = 8;

    /// <summary>Broadcasts are made from this hour (RN12)...</summary>
    public const int BroadcastFromHour = 17;
    /// <summary>...until this one.</summary>
    public const int BroadcastToHour = 22;
    /// <summary>The Artistic or Social skill a colonist needs to go on the air for the colony.</summary>
    public const int BroadcastSkill = 6;
    /// <summary>A broadcast shorter than this, in ticks, reaches nobody away: half an hour.</summary>
    public const int BroadcastHeardTicks = 1250;

    /// <summary>A defeated faction's friend flees to the colony this share of the time (RN24).</summary>
    public const float FleeChance = 0.5f;
    /// <summary>A friend calls with news this share of the weeks.</summary>
    public const float FriendCallChance = 0.5f;
    /// <summary>A dead friend is "not heard from" this many ticks before word of the death: two days.</summary>
    public const int NotHeardTicks = 120000;
    /// <summary>A week of hours: each friendship is looked at once in this many hourly looks.</summary>
    public const int HoursPerWeek = 168;

    /// <summary>The lonely call is answered this share of the time (RN13)...</summary>
    public const float LonelyAnswerChance = 0.25f;
    /// <summary>...and a stranger comes to join this share of the time.</summary>
    public const float LonelyJoinChance = 1f / 30f;

    // ---- Word of mouth, the rest of group G (Radio 0.81.0; the owner's direction of 29 Nov 2026) ----

    /// <summary>A raid is warned of by word of mouth this share of the time, when someone could have seen it (RN45).</summary>
    public const float WordOfMouthWarnChance = 1f / 3f;
    /// <summary>A raid warned of by word of mouth is held this share of the radio's warning: word on foot comes later.</summary>
    public const float WordOfMouthWarnShare = 0.5f;
    /// <summary>A runner comes from a settlement within this many tiles of the colony (RN46).</summary>
    public const int RunnerTiles = 12;
    /// <summary>A runner's request may be answered within this many ticks: ten days.</summary>
    public const int RunnerTicks = 600000;
    /// <summary>What the runner's town gives for a colonist who came: more than the radio's hour earns, as a journey of days costs more.</summary>
    public const int RunnerGoodwill = 12;
    /// <summary>What the colonist who went learns of the skill, in experience.</summary>
    public const float RunnerSkillXp = 2000f;
    /// <summary>A colonist and a visitor become pen friends when each thinks this well of the other or better (RN47).</summary>
    public const int PenFriendOpinion = 20;
    /// <summary>A visitor with Medicine at this level or more may be asked to advise the colony's doctors (RN49).</summary>
    public const int HealerSkill = 6;

    /// <summary>How long a raid warned of by word of mouth is held, in ticks: a share of the radio's warning, at least an hour.</summary>
    public static int WordOfMouthHoldTicks(float radioWarningHours, int ticksPerHour) =>
        Math.Max(ticksPerHour, (int)Math.Round(radioWarningHours * WordOfMouthWarnShare * ticksPerHour));

    /// <summary>Whether word of mouth stands in for the radio with a faction: when it keeps no radio, or none of the colony's stations reaches it.</summary>
    public static bool ByWordOfMouth(bool keepsRadio, bool inRadioReach) => !keepsRadio || !inRadioReach;

    /// <summary>Whether a colonist and a visitor become pen friends: each thinks well enough of the other.</summary>
    public static bool PenFriends(int colonistOpinion, int visitorOpinion) => colonistOpinion >= PenFriendOpinion && visitorOpinion >= PenFriendOpinion;

    /// <summary>Whether a runner's request accepted at <paramref name="acceptedTick"/> still stands at <paramref name="now"/>.</summary>
    public static bool RunnerStands(int acceptedTick, int now) => now - acceptedTick < RunnerTicks;

    /// <summary>Whether this hour of the map's day is one for broadcasting.</summary>
    public static bool BroadcastHours(int hour) => hour >= BroadcastFromHour && hour < BroadcastToHour;

    /// <summary>How much a broadcast lifts its listeners, by the broadcaster's better skill of Artistic and Social: from 0.6 at no skill
    /// to 1.8 at the top (20), the game's own recreation at 1.0 near skill 7.</summary>
    public static float ListenFactor(int skill) => 0.6f + 0.06f * Math.Max(0, Math.Min(20, skill));

    /// <summary>Whether this hourly look is a friendship's weekly turn: spread over the week by the colonist's number.</summary>
    public static bool WeeklyTurn(long hourIndex, int id) => ((hourIndex + id) % HoursPerWeek + HoursPerWeek) % HoursPerWeek == 0;

    /// <summary>Whether a news item last told at <paramref name="toldTick"/> (or never, -1) may be told again at <paramref name="now"/>.</summary>
    public static bool MayTell(int toldTick, int now) => toldTick < 0 || now - toldTick >= NewsRepeatTicks;
}
