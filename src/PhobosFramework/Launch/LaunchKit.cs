using System;
using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>The kit's own flecks: the game's smoke and glow textures, timed for launches (Framework 0.634.0).</summary>
[DefOf]
public static class LaunchKitDefOf
{
    public static FleckDef PhobosLaunch_Puff = null!;
    public static FleckDef PhobosLaunch_Lit = null!;
    public static FleckDef PhobosLaunch_Cloud = null!;
    public static FleckDef PhobosLaunch_Gas = null!;
    public static FleckDef PhobosLaunch_Glow = null!;

    static LaunchKitDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(LaunchKitDefOf));
}

/// <summary>
/// One launch kit for every missile and rocket of ours (Framework 0.634.0; docs/development/launch-kit.md; the owner, 12 Dec 2026: "we should perhaps
/// unify the code-base here too just like the UI, vehicle and machines"). Anything may play a launch on a map with <see cref="Play"/>: a body rising
/// from a place with its flame and smoke, by a <see cref="PhobosLaunchLookDef"/>. What the launch does (a satellite destroyed, a payload in orbit) is
/// the caller's, decided before it plays, so a save made mid-launch loses only the picture.
/// </summary>
public static class LaunchKit
{
    /// <summary>The least ticks between two launches starting on one map, so a salvo ripples (LK8) [authored].</summary>
    public const int RippleTicks = 15;

    /// <summary>
    /// Plays a launch from <paramref name="origin"/> on <paramref name="map"/>: at once, or a ripple behind the map's last, and once
    /// <paramref name="ready"/> says so (a hatch open, LK7). <paramref name="body"/> is the rising thing's picture, pointing up the screen, on a
    /// transparent material so it can fade; none: only its flame and smoke are seen. <paramref name="done"/> runs as it ends.
    /// </summary>
    public static LaunchPlay Play(Map map, Vector3 origin, PhobosLaunchLookDef look, Material? body = null, Func<bool>? ready = null, Action? done = null)
    {
        var play = new LaunchPlay(map, origin, look, body, ready, done);
        MapComponent_PhobosLaunches.Of(map)?.Add(play);
        return play;
    }

    /// <summary>
    /// Plays a launch from a launcher building, with the kit's parts on it doing theirs (Framework 0.636.0, LK9): a cold look opens the launcher's
    /// hatch (<see cref="CompPhobosHatch"/>, LK7) and waits for it; a hot one sets off its backblast (<see cref="CompPhobosBackblast"/>, LK6) at once.
    /// A launcher with neither just plays. The one place both are decided, for the anti-satellite missile and the satellite kit's launcher alike.
    /// </summary>
    public static LaunchPlay PlayFrom(ThingWithComps launcher, PhobosLaunchLookDef look, Material? body = null, Action? done = null)
    {
        bool cold = look.start == LaunchStart.Cold;
        CompPhobosHatch? hatch = cold ? launcher.TryGetComp<CompPhobosHatch>() : null;
        hatch?.OpenForLaunch();
        LaunchPlay play = Play(launcher.Map, launcher.TrueCenter(), look, body, hatch != null ? () => hatch.IsOpen : null, done);
        if (!cold) launcher.TryGetComp<CompPhobosBackblast>()?.Blast();
        if (Seen.Wants("framework.launch-play", launcher, look.defName)) Seen.Note("framework.launch-play", launcher, launcher.LabelShort, look.defName);
        return play;
    }

    /// <summary>
    /// Plays a launch that follows a thing flying itself over a map (Framework 0.639.0, LK9; the owner's card of 13 Dec 2026: "A moving play"), such
    /// as a surface-to-air missile: it lights at <paramref name="launcher"/> as a hot launch does (and sets off its backblast), then carries the flame
    /// and lays the trail behind <paramref name="carrier"/> until its motor burns out or it stops flying. The thing keeps its own flight. A thing
    /// taken up again after a load passes how long it had <paramref name="flown"/>: it starts lit and part burnt, with no bursts and no blast.
    /// A moving play is never held back by the map's ripple, since the thing flies at once.
    /// </summary>
    public static LaunchPlay? Follow(Map map, IPhobosLaunchCarrier carrier, PhobosLaunchLookDef look, ThingWithComps? launcher = null, int flown = 0)
    {
        if (MapComponent_PhobosLaunches.Of(map) is not { } launches) return null;
        Vector3 origin = launcher?.TrueCenter() ?? carrier.FlightPos;
        origin.y = 0f;
        var play = new LaunchPlay(map, origin, look, null, null, null, carrier, flown);
        launches.Add(play);
        if (flown > 0 || launcher == null) return play;
        launcher.TryGetComp<CompPhobosBackblast>()?.Blast();
        if (Seen.Wants("framework.launch-follow", launcher, look.defName)) Seen.Note("framework.launch-follow", launcher, launcher.LabelShort, look.defName);
        return play;
    }

    /// <summary>The body material for a picture: transparent, so the body can fade as it leaves.</summary>
    public static Material BodyMaterial(string texPath) => MaterialPool.MatFrom(texPath, ShaderDatabase.Transparent);

    static readonly Dictionary<string, Material> plates = new();

    /// <summary>The falling plate's picture for a look, or null for one with none.</summary>
    internal static Material? Plate(PhobosLaunchLookDef look)
    {
        if (look.plateTexPath.NullOrEmpty()) return null;
        if (!plates.TryGetValue(look.plateTexPath, out Material? material)) plates[look.plateTexPath] = material = BodyMaterial(look.plateTexPath);
        return material;
    }

    /// <summary>How much launch smoke the player chose.</summary>
    public static LaunchSmoke Smoke => FrameworkMod.Settings.launchSmoke;
}

/// <summary>
/// The launches being played on one map (Framework 0.634.0, LK2, LK3 and LK8): each ticked, its puffs counted against the map's budget, and drawn
/// each frame while the map is on screen. Nothing saved.
/// <para>Cost: nothing while no launch plays (one count of an empty list a tick). While one plays, its puffs a tick (at most 6 at the default, on
/// screen only) and a few meshes a frame; the map's puffs alive are counted by when they end, a short list.</para>
/// </summary>
public class MapComponent_PhobosLaunches : MapComponent
{
    readonly List<LaunchPlay> plays = new();
    /// <summary>How many of the puffs laid end at each tick, soonest first: their sum is the map's puffs alive. Each play's puffs are counted by
    /// its own look's longest life (Framework 0.639.0), so a short-lived missile trail is not counted as a rocket's.</summary>
    readonly SortedList<int, int> ending = new();
    int alive, lastStart = -99999;

    public MapComponent_PhobosLaunches(Map map) : base(map) { }

    public static MapComponent_PhobosLaunches? Of(Map? map) => Persistence.RememberedPart.Of<MapComponent_PhobosLaunches>(map);

    /// <summary>The launch puffs alive on the map now, for the budget.</summary>
    public int Alive => alive;

    public bool Playing => plays.Count > 0;

    internal void Add(LaunchPlay play)
    {
        int now = Find.TickManager.TicksGame;
        // A moving play follows a thing already flying: it starts at once, and holds no later launch back.
        if (play.Moving) play.NotBefore = now;
        else
        {
            play.NotBefore = Math.Max(now, lastStart + LaunchKit.RippleTicks);
            lastStart = play.NotBefore;
        }
        plays.Add(play);
    }

    public override void MapComponentTick()
    {
        if (plays.Count == 0 && alive == 0) return;
        int now = Find.TickManager.TicksGame;
        while (ending.Count > 0 && ending.Keys[0] <= now)
        {
            alive -= ending.Values[0];
            ending.RemoveAt(0);
        }
        if (plays.Count == 0) return;
        LaunchSmoke level = LaunchKit.Smoke;
        // The map's real wind, read once a tick while launches play (Framework 0.642.0): every puff laid this tick drifts with it.
        float knots = PhobosWind.Knots(map);
        Vector3 wind = PhobosWind.Downwind(map) * (float)WindRule.SmokeDrift(knots);
        int laid = 0;
        for (int i = plays.Count - 1; i >= 0; i--)
        {
            LaunchPlay play = plays[i];
            bool waiting = play.Started < 0;
            play.Wind = wind;
            int these = play.Tick(alive + laid, level);
            if (these > 0)
            {
                laid += these;
                int ends = now + play.LongestLifeTicks(level);
                ending[ends] = ending.TryGetValue(ends, out int already) ? already + these : these;
            }
            if (waiting && play.Started >= 0 && !play.Moving) lastStart = Math.Max(lastStart, play.Started);
            if (play.Over) plays.RemoveAt(i);
        }
        alive += laid;
        if (laid > 0 && wind.sqrMagnitude > 0f && Seen.Wants("framework.launch-wind"))
            Seen.Note("framework.launch-wind", null, knots.ToString("0") + " kt, towards " + PhobosWind.DownwindBearing(map).ToString("0") + " degrees", null,
                new[] { new KeyValuePair<string, double>("knots", knots) });
    }

    public override void MapComponentUpdate()
    {
        if (plays.Count == 0 || map != Find.CurrentMap || WorldRendererUtility.WorldRendered) return;
        foreach (LaunchPlay play in plays) play.Draw();
    }
}
