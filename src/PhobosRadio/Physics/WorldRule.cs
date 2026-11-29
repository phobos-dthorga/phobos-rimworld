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
