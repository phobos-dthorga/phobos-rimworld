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
    /// <paramref name="ready"/> holds it back for a launcher with no hatch part of its own (a boat's tube, Framework 0.1071.0). Whoever looks at another map hears
    /// it there as it lights (<see cref="LaunchHeard"/>).
    /// </summary>
    public static LaunchPlay PlayFrom(ThingWithComps launcher, PhobosLaunchLookDef look, Material? body = null, Action? done = null, Func<bool>? ready = null)
    {
        bool cold = look.start == LaunchStart.Cold;
        CompPhobosHatch? hatch = cold ? launcher.TryGetComp<CompPhobosHatch>() : null;
        hatch?.OpenForLaunch();
        LaunchPlay play = Play(launcher.Map, launcher.TrueCenter(), look, body, hatch != null ? () => hatch.IsOpen : ready, done);
        play.HeardElsewhere = true;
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

    /// <summary>
    /// The burst where a missile ends (Framework 0.644.0; docs/development/launch-kit.md, the owner's card of 13 Dec 2026: "A bigger burst at a
    /// hit"), by its look's "at its end" figures: a flash, a glow, fireballs carried on by half the missile's motion, smoke balls drifting with the
    /// wind, and sparks. <paramref name="scale"/> shrinks it (a miss, 0.5); <paramref name="carry"/> is the missile's motion, in cells a tick. On
    /// screen only, and under the map's smoke budget. What the hit does is the caller's.
    /// </summary>
    public static void Burst(Map map, Vector3 at, PhobosLaunchLookDef look, float scale = 1f, Vector3 carry = default) =>
        MapComponent_PhobosLaunches.Of(map)?.Burst(at, look, scale, carry);

    /// <summary>
    /// Throws one of the kit's flecks: its own push (<paramref name="speed"/> cells a tick along <paramref name="angle"/>) and a
    /// <paramref name="drift"/> (cells a second: the wind, and anything it carries) as one motion, living <paramref name="lifeTicks"/>. On screen
    /// only. Returns 1 when it <paramref name="counts"/> against the map's budget and was laid. The one way every launch fleck is thrown.
    /// </summary>
    internal static int Throw(Map map, Vector3 drift, FleckDef def, Vector3 at, float size, float angle, float speed, Color colour, float lifeTicks,
        bool counts = true)
    {
        if (!GenView.ShouldSpawnMotesAt(at, map)) return 0;
        FleckCreationData data = FleckMaker.GetDataStatic(at, map, def, size);
        Vector3 motion = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward * (speed * 60f) + drift;
        data.velocityAngle = motion.sqrMagnitude > 1e-6f ? motion.AngleFlat() : angle;
        data.velocitySpeed = motion.magnitude;
        data.rotationRate = Rand.Range(-30f, 30f);
        data.instanceColor = colour;
        data.solidTimeOverride = Math.Max(0.1f, lifeTicks / 60f - def.fadeInTime - def.fadeOutTime);
        map.flecks.CreateFleck(data);
        return counts ? 1 : 0;
    }

    /// <summary>The map's wind as smoke drifts in it, in cells a second downwind (Framework 0.642.0).</summary>
    internal static Vector3 SmokeWind(Map map) => PhobosWind.Downwind(map) * (float)WindRule.SmokeDrift(PhobosWind.Knots(map));

    /// <summary>The body material for a picture: transparent, so the body can fade as it leaves.</summary>
    public static Material BodyMaterial(string texPath) => MaterialPool.MatFrom(texPath, ShaderDatabase.Transparent);

    static readonly Dictionary<string, Material> pictures = new();

    /// <summary>A look's own picture (its falling plate, its upper stage, its booster), made once; null for none.</summary>
    internal static Material? Picture(string texPath)
    {
        if (texPath.NullOrEmpty()) return null;
        if (!pictures.TryGetValue(texPath, out Material? material)) pictures[texPath] = material = BodyMaterial(texPath);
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
        Vector3 wind = LaunchKit.SmokeWind(map);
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
            Seen.Note("framework.launch-wind", null, PhobosWind.Knots(map).ToString("0") + " kt, towards " + PhobosWind.DownwindBearing(map).ToString("0")
                + " degrees", null, new[] { new KeyValuePair<string, double>("knots", PhobosWind.Knots(map)) });
    }

    /// <summary>A missile's burst (see <see cref="LaunchKit.Burst"/>): its smoke balls counted against the map's budget.</summary>
    internal void Burst(Vector3 at, PhobosLaunchLookDef look, float scale, Vector3 carry)
    {
        at.y = 0f;
        if (look.burstSize <= 0f || scale <= 0f || !GenView.ShouldSpawnMotesAt(at, map)) return;
        LaunchSmoke level = LaunchKit.Smoke;
        Vector3 wind = LaunchKit.SmokeWind(map);
        float size = look.burstSize * scale;
        FleckMaker.Static(at, map, FleckDefOf.ExplosionFlash, size * 2f);
        map.flecks.CreateFleck(FleckMaker.GetDataStatic(at, map, LaunchKitDefOf.PhobosLaunch_Glow, size * 1.5f));
        // Fireballs go on with half the missile's motion, smoke balls with a quarter; both drift with the wind.
        Vector3 onward = carry * 60f;
        int fire = LaunchRule.BurstCount(look.burstFireballs, alive, level);
        for (int i = 0; i < fire; i++)
            LaunchKit.Throw(map, wind + onward * 0.5f, LaunchKitDefOf.PhobosLaunch_Lit, at, size * Rand.Range(0.5f, 0.8f), Rand.Range(0f, 360f),
                Rand.Range(0.01f, 0.03f) * size, look.burstFireColour, 40f, counts: false);
        int laid = 0, smoke = LaunchRule.BurstCount(look.burstSmoke, alive, level);
        float life = look.burstLifeTicks * LaunchRule.LifeFactor(level);
        for (int i = 0; i < smoke; i++)
            laid += LaunchKit.Throw(map, wind + onward * 0.25f, LaunchKitDefOf.PhobosLaunch_Puff, at, size * Rand.Range(0.6f, 1f), Rand.Range(0f, 360f),
                Rand.Range(0.005f, 0.02f) * size, look.burstSmokeColour, life);
        for (int i = 0; i < look.burstSparks; i++) FleckMaker.ThrowMicroSparks(at, map);
        if (laid > 0)
        {
            alive += laid;
            int ends = Find.TickManager.TicksGame + (int)life;
            ending[ends] = ending.TryGetValue(ends, out int already) ? already + laid : laid;
        }
        if (Seen.Wants("framework.launch-burst", null, look.defName))
            Seen.Note("framework.launch-burst", null, look.defName + " at " + scale.ToString("0.0"), look.defName,
                new[] { new KeyValuePair<string, double>("size", size) });
    }

    public override void MapComponentUpdate()
    {
        if (plays.Count == 0 || map != Find.CurrentMap || WorldRendererUtility.WorldRendered) return;
        foreach (LaunchPlay play in plays) play.Draw();
    }
}
