using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>How the player set a staged build's work: the owner's card yd-build-scale of 17 Dec 2026, "with a setting" (half, normal, double).</summary>
public enum BuildPace
{
    Half,
    Normal,
    Double,
}

/// <summary>
/// A build in stages on a map (YD3, YD7 and YD10 of docs/development/strategic-submarine-yard.md; Framework 0.778.0), game-free. A frame holds its
/// stages as the world map's SiteBuild does: each stage's goods are brought, then its work is done by everyone at it, and a finished stage is never
/// lost. A hit takes work back off the stage under way, and only that one. The work under way is kept as a share of the stage (0 to 1), so a changed
/// pace setting moves only the work still to do. Every figure is authored [A]; nothing here is measured.
/// </summary>
public static class StagedBuildRule
{
    /// <summary>The game's frame work a builder of construction speed 1 does in a tick (its JobDriver_ConstructFinishFrame multiplies by 1.7).</summary>
    public const float WorkPerTickAtSpeedOne = 1.7f;

    /// <summary>The game's ticks in a day.</summary>
    public const int TicksPerDay = 60000;

    /// <summary>
    /// The share of a day a colonist spends at the work [A]: the rest goes on sleep, meals, recreation and walking. A person-day is a day of one
    /// colonist's life, not of their working hours, so that "ten people take about two quadrums" (the owner's card yd-build-scale) reads as days
    /// on the calendar.
    /// </summary>
    public const float WorkingShareOfDay = 0.5f;

    /// <summary>The game's frame work in one person-day: 1.7 a tick at speed 1, for half of a 60,000-tick day, so 51,000.</summary>
    public const float WorkPerPersonDay = WorkPerTickAtSpeedOne * TicksPerDay * WorkingShareOfDay;

    /// <summary>The setting's figure: half the work, the work as authored, or double.</summary>
    public static float Scale(BuildPace pace) => pace switch
    {
        BuildPace.Half => 0.5f,
        BuildPace.Double => 2f,
        _ => 1f,
    };

    /// <summary>A stage's work in the game's frame work: its person-days by the pace's scale. Never below one, so a stage always takes a tick.</summary>
    public static float StageWork(float personDays, float scale) => Math.Max(1f, personDays * Math.Max(0f, scale) * WorkPerPersonDay);

    /// <summary>The share of a stage done after <paramref name="work"/> more of its <paramref name="stageWork"/>, never past whole.</summary>
    public static float Advance(float share, float work, float stageWork) =>
        stageWork <= 0f ? 1f : Math.Min(1f, Math.Max(0f, share) + Math.Max(0f, work) / stageWork);

    /// <summary>Whether a stage at this share is finished.</summary>
    public static bool Finished(float share) => share >= 1f;

    /// <summary>
    /// What is still to be brought for a stage: each good's count less what has been brought, those with nothing left out. The stage's work starts
    /// only once this is empty.
    /// </summary>
    public static List<(string what, int count)> Missing(IReadOnlyList<(string what, int count)> cost, IReadOnlyDictionary<string, int> brought)
    {
        var missing = new List<(string, int)>();
        foreach ((string what, int count) in cost)
        {
            int have = brought.TryGetValue(what, out int n) ? n : 0;
            if (count - have > 0) missing.Add((what, count - have));
        }
        return missing;
    }

    /// <summary>
    /// A hit of <paramref name="damage"/> on a stage of <paramref name="stageHitPoints"/> at <paramref name="share"/> done (YD10): its work comes off
    /// in proportion, and never below the stage's start, so finished stages are never touched and a stage not begun takes nothing.
    /// </summary>
    public static float Hit(float share, float damage, int stageHitPoints)
    {
        if (damage <= 0f) return share;
        if (stageHitPoints <= 0) return 0f;
        return Math.Max(0f, share - damage / stageHitPoints);
    }

    /// <summary>
    /// The frame's hit points: every finished stage's whole, and the stage under way by its share done, never below one, so the frame stands while
    /// anything is built. <paramref name="finishedHitPoints"/> is the finished stages' sum.
    /// </summary>
    public static int HitPoints(int finishedHitPoints, int stageHitPoints, float share) =>
        Math.Max(1, finishedHitPoints + (int)Math.Floor(Math.Max(0, stageHitPoints) * Math.Min(1f, Math.Max(0f, share))));

    /// <summary>
    /// What taking the frame down gives back of one good (the agent's lean on card yd-frame-down): all of what was brought for the stage under way and
    /// not yet built in, and the game's own deconstruction share of what the finished stages used.
    /// </summary>
    public static int GivenBack(int broughtUnused, int usedInFinished, float deconstructShare) =>
        Math.Max(0, broughtUnused) + (int)Math.Floor(Math.Max(0, usedInFinished) * Math.Min(1f, Math.Max(0f, deconstructShare)));
}
