using System;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Launch;

/// <summary>
/// One launch being played on a map (Framework 0.634.0; docs/development/launch-kit.md, LK2, LK4 and LK5): the body rising from its launcher with its
/// flame, the smoke column laid behind it, and the bursts at its throw and ignition. Purely a picture: nothing of it is saved, and what the launch
/// does is the caller's, decided before it plays. Made by <see cref="LaunchKit.Play"/>.
/// <para>Smoke is the game's own flecks (our Defs, on the game's smoke and glow textures), which the game draws in batches; the body and flame are a
/// few meshes drawn each frame while the map is on screen. Puffs are laid only where the game would show flecks at all
/// (<see cref="GenView.ShouldSpawnMotesAt(Vector3, Map, bool)"/>), and under the map's budget (<see cref="LaunchRule"/>).</para>
/// <para>Where a puff is thrown is jittered a little by <see cref="Rand"/>: a picture only, which no outcome reads.</para>
/// <para>A moving play (Framework 0.639.0, LK9; <see cref="LaunchKit.Follow"/>) follows a thing that flies itself (<see cref="IPhobosLaunchCarrier"/>):
/// it lights at the launcher as a hot launch does, then draws the flame behind the thing along its heading and lays the trail along the way it flew,
/// until the motor burns out (<see cref="PhobosLaunchLookDef.playTicks"/>) or the thing stops flying. It is never held back by the map's ripple, since
/// the thing flies at once, and it has no body of its own to draw.</para>
/// </summary>
public sealed class LaunchPlay
{
    public readonly Map Map;
    public readonly Vector3 Origin;
    public readonly PhobosLaunchLookDef Look;
    readonly Material? body;
    readonly Func<bool>? ready;
    readonly Action? done;
    readonly IPhobosLaunchCarrier? carrier;
    /// <summary>For a moving play taken up again after a load: how long the thing had flown, so it starts lit and part burnt, with no bursts.</summary>
    readonly int flown;
    /// <summary>The tick it may start from (a ripple behind the last launch on the map, LK8), and the tick it did; -1 until then.</summary>
    internal int NotBefore;
    /// <summary>Whether whoever looks at another map hears it light (<see cref="LaunchHeard"/>; Framework 0.1071.0).</summary>
    internal bool HeardElsewhere;
    public int Started { get; private set; } = -1;
    /// <summary>The map's wind this tick, in cells a second downwind (Framework 0.642.0): every puff laid drifts with it. Set by the map's drawer.</summary>
    internal Vector3 Wind;
    /// <summary>Where the last puff of the column was laid, and where the nozzle was a tick ago; none until the column starts.</summary>
    Vector3 lastPuff, lastNozzle, lastHeading;
    int lastJetTick = -99999;
    bool trailStarted, lit, plateDropped;
    /// <summary>When its booster dropped (-1: not yet), where the body's centre was then, and how fast it climbed, cells a tick.</summary>
    int stagedTick = -1;
    Vector3 stagedAt;
    float stagedSpeed;
    int plateFrom = -1;
    Vector3 plateAt;
    /// <summary>Its light on the ground (Framework 0.655.0): the light grid's handle, the share lit now, and the tick it lit; none until a dark ignition.</summary>
    int lightHandle;
    float lightShare;
    int litTick = -1;
    /// <summary>How much bigger its puffs are in the air it was lit in (Framework 0.651.0; 1 with no propellant, or one that takes no water).</summary>
    float thick = 1f;
    /// <summary>How much longer its trail lasts in the cold, wet air it was lit in (Framework 0.657.0; 1 in warm or dry air).</summary>
    float persist = 1f;

    internal LaunchPlay(Map map, Vector3 origin, PhobosLaunchLookDef look, Material? body, Func<bool>? ready, Action? done,
        IPhobosLaunchCarrier? carrier = null, int flown = 0)
    {
        this.carrier = carrier;
        this.flown = flown;
        Map = map;
        Origin = origin;
        Look = look;
        this.body = body;
        this.ready = ready;
        this.done = done;
    }

    /// <summary>A cold launch; a moving play always lights as a hot one does (the thing flies from the moment it leaves).</summary>
    bool Cold => Look.start == LaunchStart.Cold && carrier == null;

    /// <summary>Whether it follows a thing flying itself, rather than climbing straight up from its launcher.</summary>
    public bool Moving => carrier != null;
    int Age => Started < 0 ? -1 : Find.TickManager.TicksGame - Started;
    int SinceIgnition => Age - (Cold ? Look.throwTicks : 0);

    /// <summary>Whether it has finished, and may be forgotten.</summary>
    public bool Over => Started >= 0 && (Age >= Look.playTicks || carrier is { InFlight: false });

    /// <summary>How high its body stands now, in cells above the launcher.</summary>
    public float Height => LaunchRule.Height(Math.Max(0, Age), Look.accel, Cold ? Look.throwTicks : 0, Look.throwSpeed);

    /// <summary>Where its body's centre is now: the thing it follows, or its launcher and the height it has climbed.</summary>
    Vector3 Body => carrier != null ? Flat(carrier.FlightPos) : Origin + new Vector3(0f, 0f, Height);

    /// <summary>Which way its body points: the thing's heading, or straight up the screen.</summary>
    Vector3 Heading => carrier?.FlightHeading ?? Vector3.forward;

    /// <summary>Where its nozzle is now, behind its body's centre.</summary>
    Vector3 Nozzle => Body - Heading * NozzleBelow;

    /// <summary>Whether its booster has dropped (Framework 0.647.0): the look stages, and the booster has burnt out.</summary>
    bool Staged => stagedTick >= 0;

    /// <summary>The nozzle's place below the body's centre: at the joint once staged.</summary>
    float NozzleBelow => Staged ? Look.stageNozzleBelow : Look.nozzleBelow;

    static Vector3 Flat(Vector3 at) => new(at.x, 0f, at.z);

    /// <summary>How long the longest of its puffs may live at this setting, which the map's budget counts each of them as living.</summary>
    internal int LongestLifeTicks(LaunchSmoke level) => (int)(Math.Max(Look.puffLifeTicks, Look.groundCloudLifeTicks) * LaunchRule.LifeFactor(level) * persist);

    /// <summary>A tick of it: starts it once it may, then lays its smoke and bursts. Returns how many puffs it laid, for the map's budget.</summary>
    internal int Tick(int alive, LaunchSmoke level)
    {
        int now = Find.TickManager.TicksGame;
        if (Started < 0)
        {
            if (now < NotBefore || ready != null && !ready()) return 0;
            if (flown > 0)
            {
                // Taken up again after a load: already lit, part burnt, and its bursts long gone.
                Started = now - flown;
                lit = true;
                return 0;
            }
            Started = now;
            return Begin(alive, level);
        }
        int laid = 0;
        if (Cold && !lit && Age >= Look.throwTicks - 4 && !plateDropped && !Look.plateTexPath.NullOrEmpty())
        {
            plateDropped = true;
            plateFrom = now;
            plateAt = Origin + new Vector3(0f, 0f, Height);
        }
        if (Cold && !lit && Age >= Look.throwTicks) laid += Ignite(alive, level);
        if (lit) laid += Stage(alive, level) + Column(alive, level) + SideJets(alive, level);
        if (litTick >= 0) Light(Over ? 0f : LaunchRule.LightShare(now - litTick, Look.groundLightTicks));
        if (Over) done?.Invoke();
        return laid;
    }

    int Begin(int alive, LaunchSmoke level)
    {
        IntVec3 cell = Origin.ToIntVec3();
        if (!Cold) return Ignite(alive, level);
        // Thrown out by gas: a column of it up from the mouth, a ring of it along the ground.
        if (Look.throwShake > 0f && Map == Find.CurrentMap) Find.CameraDriver.shaker.DoShake(Look.throwShake);
        Look.throwSound?.PlayOneShot(new TargetInfo(cell, Map));
        int count = LaunchRule.BurstCount(Look.gasPuffs, alive, level);
        int laid = 0;
        for (int i = 0; i < count; i++)
        {
            bool ring = i % 2 == 0;
            float angle = ring ? i * 360f / count : Rand.Range(-25f, 25f);
            float speed = ring ? Look.groundCloudSpeed * 1.4f : Look.throwSpeed * Rand.Range(0.6f, 1.1f);
            laid += Throw(LaunchKitDefOf.PhobosLaunch_Gas, Origin, Look.puffSize * Rand.Range(1.1f, 1.8f), angle, speed, Look.gasColour,
                Look.puffLifeTicks * 0.6f * LaunchRule.LifeFactor(level));
        }
        return laid;
    }

    /// <summary>
    /// The smoke's colour now: the propellant's ignition colour fading into its smoke's (Framework 0.651.0), and denser by half its thickening in humid
    /// air.
    /// </summary>
    Color PuffColour()
    {
        Color colour = Look.puffColour;
        if (Look.propellant is { } fuel && fuel.ignitionColour.a > 0f)
            colour = Color.Lerp(colour, fuel.ignitionColour, LaunchRule.IgnitionShare(SinceIgnition, fuel.ignitionTicks));
        if (thick > 1f) colour.a = Math.Min(1f, colour.a * (1f + 0.5f * (thick - 1f)));
        return colour;
    }

    /// <summary>
    /// How humid the air is where it lights, read once (Framework 0.651.0; <see cref="LaunchRule.Humidity"/>): the tile's yearly rainfall, the rain now,
    /// and the open ground's wetness.
    /// </summary>
    float Humidity() => LaunchRule.Humidity(Map.TileInfo?.rainfall ?? 0f, Map.weatherManager.RainRate,
        global::Phobos.Framework.Environment.MapComponent_PhobosGroundWetness.OpenOn(Map));

    /// <summary>
    /// Its flame's light on the ground round the launcher, at this share of the look's (Framework 0.655.0; the owner's card of 13 Dec 2026: "Night
    /// glow lights ground"): relit only when the share changes, at most three times a launch, and put out at 0.
    /// </summary>
    void Light(float share)
    {
        if (share == lightShare) return;
        if (lightShare > 0f) Map.glowGrid.DeregisterCustomGlower(lightHandle);
        lightShare = share;
        if (share <= 0f)
        {
            litTick = -1;
            return;
        }
        Color flame = Look.flameColour;
        float bright = 255f * Mathf.Clamp01(flame.a);
        lightHandle = Map.glowGrid.RegisterCustomGlower(Origin.ToIntVec3(), Look.groundLight * share,
            new ColorInt((int)(flame.r * bright), (int)(flame.g * bright), (int)(flame.b * bright), 0));
    }

    int Ignite(int alive, LaunchSmoke level)
    {
        lit = true;
        // Framework 0.655.0: at night, the flame lights the ground round the launcher, under an open sky.
        IntVec3 pad = Origin.ToIntVec3();
        if (Look.groundLight > 0f && LaunchRule.DarkEnough(Map.skyManager.CurSkyGlow) && pad.InBounds(Map) && !pad.Roofed(Map))
        {
            litTick = Find.TickManager.TicksGame;
            Light(1f);
            if (Seen.Wants("framework.launch-light", null, Look.defName))
                Seen.Note("framework.launch-light", null, Look.defName + " lit " + Look.groundLight.ToString("0") + " cells", Look.defName,
                    new[] { new System.Collections.Generic.KeyValuePair<string, double>("radius", Look.groundLight) });
        }
        if (Look.propellant is { humidThickens: > 0f } fuel)
        {
            float humidity = Humidity(), celsius = Map.mapTemperature.OutdoorTemp;
            thick = LaunchRule.Thickening(humidity, fuel.humidThickens);
            persist = LaunchRule.TrailPersistence(celsius, humidity, fuel.humidThickens);
            if (persist > 1f && Seen.Wants("framework.launch-trail-cold", null, fuel.defName))
                Seen.Note("framework.launch-trail-cold", null, fuel.defName + " at " + celsius.ToString("0") + " °C", fuel.defName,
                    new[] { new System.Collections.Generic.KeyValuePair<string, double>("persistence", persist) });
            if (Seen.Wants("framework.launch-propellant", null, fuel.defName))
                Seen.Note("framework.launch-propellant", null, fuel.defName + " in " + humidity.ToString("0.00") + " humidity", fuel.defName,
                    new[] { new System.Collections.Generic.KeyValuePair<string, double>("humidity", humidity),
                        new System.Collections.Generic.KeyValuePair<string, double>("thickening", thick) });
        }
        IntVec3 cell = Origin.ToIntVec3();
        Vector3 at = Body;
        if (Look.ignitionShake > 0f && Map == Find.CurrentMap) Find.CameraDriver.shaker.DoShake(Look.ignitionShake);
        Look.ignitionSound?.PlayOneShot(new TargetInfo(cell, Map));
        Look.climbSound?.PlayOneShot(new TargetInfo(cell, Map));
        if (HeardElsewhere) LaunchHeard.From(Map);
        if (!GenView.ShouldSpawnMotesAt(Origin, Map)) return 0;
        if (Look.flashSize > 0f) FleckMaker.Static(at, Map, FleckDefOf.ExplosionFlash, Look.flashSize);
        if (Look.glowSize > 0f) Map.flecks.CreateFleck(FleckMaker.GetDataStatic(Origin, Map, LaunchKitDefOf.PhobosLaunch_Glow, Look.glowSize));
        // An igniter's flash of its own colour (Framework 0.651.0): a kerosene engine's pyrophoric igniter burns green.
        if (Look.propellant is { } flashing && flashing.ignitionFlashColour.a > 0f && Look.flashSize > 0f)
        {
            FleckCreationData flash = FleckMaker.GetDataStatic(at - Heading * Look.nozzleBelow, Map, LaunchKitDefOf.PhobosLaunch_Lit, Look.flashSize * 0.5f);
            flash.instanceColor = flashing.ignitionFlashColour;
            Map.flecks.CreateFleck(flash);
        }
        int laid = 0;
        // The cloud along the ground: all of it at a hot launch, the low flame's downwash at a cold one, and the cold one's thin ring.
        int cloud = LaunchRule.BurstCount((int)Math.Round(Look.groundCloud * (Cold ? Look.downwash : 1f)), alive, level);
        Color cloudColour = PuffColour();
        for (int i = 0; i < cloud; i++)
            laid += Throw(LaunchKitDefOf.PhobosLaunch_Cloud, Origin, Look.groundCloudSize.RandomInRange * thick, i * 360f / cloud + Rand.Range(-10f, 10f),
                Look.groundCloudSpeed * Rand.Range(0.7f, 1.3f), cloudColour, Look.groundCloudLifeTicks * LaunchRule.LifeFactor(level) * persist);
        if (Cold)
        {
            int ring = LaunchRule.BurstCount(Look.shockRing, alive, level);
            for (int i = 0; i < ring; i++)
                laid += Throw(LaunchKitDefOf.PhobosLaunch_Puff, at, Look.puffSize * 0.6f, i * 360f / ring, Look.groundCloudSpeed * 3f, Look.gasColour, 50f);
        }
        return laid;
    }

    /// <summary>
    /// The column: puffs laid along the way the nozzle went since the last one, a share of their size apart, each pushed back from the nozzle. Straight
    /// up the screen for a climb, or along a moving play's flight.
    /// </summary>
    int Column(int alive, LaunchSmoke level)
    {
        float thrust = LaunchRule.Thrust(SinceIgnition, Look.rampTicks, Look.boosterTicks, Look.sustain);
        if (thrust <= 0.01f) return 0;
        Vector3 nozzle = Nozzle;
        if (!trailStarted)
        {
            lastPuff = lastNozzle = nozzle;
            trailStarted = true;
        }
        float speed = (nozzle - lastNozzle).magnitude;
        lastNozzle = nozzle;
        // Off screen: no column, and the next one starts where the nozzle is then, not with a burst to catch up.
        if (!GenView.ShouldSpawnMotesAt(carrier == null ? Origin : nozzle, Map))
        {
            lastPuff = nozzle;
            return 0;
        }
        int pressure = LaunchRule.Pressure(alive, level);
        float size = Look.puffSize * (0.6f + 0.4f * thrust) * thick;
        Color colour = PuffColour();
        float step = LaunchRule.Spacing(size, Look.spacing, pressure);
        Vector3 way = nozzle - lastPuff;
        float gone = way.magnitude;
        if (gone < step) return 0;
        Vector3 along = way / gone;
        // Each puff is pushed back by the flame, and carries a tenth of the nozzle's own speed forward (Framework 0.639.0), so a fast trail stretches.
        Vector3 push = along * (CarriedShare * speed - Look.exhaustSpeed * thrust);
        float back = push.AngleFlat(), pushSpeed = push.magnitude;
        int most = LaunchRule.PuffsNow(alive, level), laid = 0;
        float life = Look.puffLifeTicks * LaunchRule.LifeFactor(level) * persist * (pressure >= 1 ? 0.5f : 1f), walked = 0f;
        while (walked + step <= gone && laid < most)
        {
            walked += step;
            Vector3 at = lastPuff + along * walked + new Vector3(Rand.Range(-0.08f, 0.08f), 0f, Rand.Range(-0.08f, 0.08f));
            laid += Throw(LaunchKitDefOf.PhobosLaunch_Puff, at, size, back + Rand.Range(-12f, 12f), pushSpeed, colour, life);
            if (laid % 2 == 1) Throw(LaunchKitDefOf.PhobosLaunch_Lit, at, size * 0.8f, back, pushSpeed, Look.litColour, 20f, counts: false);
        }
        lastPuff += along * walked;
        // Too far behind to catch up this tick: skip ahead, so the column never trails a tick's worth behind the nozzle.
        if (gone - walked >= step) lastPuff = nozzle - along * step;
        return laid;
    }

    /// <summary>
    /// Side jets while a moving play's thing turns (Framework 0.645.0; the owner's card of 13 Dec 2026: "Side jets while turning"): while its heading
    /// swings by more than the look's <see cref="PhobosLaunchLookDef.sideJetTurnDegrees"/> a tick, a small white puff pulses at its nose and one at
    /// its tail, on opposite sides, as attitude jets push a nose round (turning right, the nose jet fires to the left and the tail's to the right).
    /// None under the budget's heaviest pressure. Returns the puffs laid.
    /// </summary>
    int SideJets(int alive, LaunchSmoke level)
    {
        if (carrier == null || Look.sideJetSize <= 0f) return 0;
        Vector3 heading = carrier.FlightHeading, before = lastHeading;
        lastHeading = heading;
        if (before.sqrMagnitude < 0.5f) return 0;
        float turn = Vector3.SignedAngle(before, heading, Vector3.up);
        int now = Find.TickManager.TicksGame;
        if (Math.Abs(turn) < Look.sideJetTurnDegrees || now - lastJetTick < Look.sideJetEveryTicks || LaunchRule.Pressure(alive, level) >= 2) return 0;
        lastJetTick = now;
        // Cross(up, heading) is the thing's right-hand side; a positive turn is to the right.
        Vector3 right = Vector3.Cross(Vector3.up, heading), noseOut = -right * Math.Sign(turn), tailOut = -noseOut;
        Vector3 nose = Body + heading * Look.nozzleBelow, tail = Nozzle;
        int laid = Throw(LaunchKitDefOf.PhobosLaunch_Gas, nose + noseOut * 0.15f, Look.sideJetSize, noseOut.AngleFlat(), 0.04f, Look.sideJetColour, 30f);
        laid += Throw(LaunchKitDefOf.PhobosLaunch_Gas, tail + tailOut * 0.15f, Look.sideJetSize, tailOut.AngleFlat(), 0.04f, Look.sideJetColour, 30f);
        if (laid > 0 && Seen.Wants("framework.launch-side-jets", null, Look.defName))
            Seen.Note("framework.launch-side-jets", null, Look.defName + ", " + turn.ToString("0.0") + " degrees a tick", Look.defName,
                new[] { new System.Collections.Generic.KeyValuePair<string, double>("turnDegrees", Math.Abs(turn)) });
        return laid;
    }

    /// <summary>
    /// Drops the booster when it burns out (Framework 0.647.0; the owner's card of 13 Dec 2026: "Booster falls away"): the body becomes its upper
    /// stage, the nozzle moves up to the joint, and a small ring of gas marks the parting. Once, for a look with a stage picture.
    /// </summary>
    int Stage(int alive, LaunchSmoke level)
    {
        if (Staged || Look.stageTexPath.NullOrEmpty() || !LaunchRule.BoosterGone(SinceIgnition, Look.boosterTicks)) return 0;
        stagedTick = Find.TickManager.TicksGame;
        stagedAt = Body;
        stagedSpeed = Height - LaunchRule.Height(Math.Max(0, Age - 1), Look.accel, Cold ? Look.throwTicks : 0, Look.throwSpeed);
        Vector3 joint = Body - Heading * Look.stageNozzleBelow;
        int laid = 0, puffs = LaunchRule.BurstCount(6, alive, level);
        for (int i = 0; i < puffs; i++)
            laid += Throw(LaunchKitDefOf.PhobosLaunch_Gas, joint, Look.puffSize * 0.7f, i * 360f / puffs, 0.03f, Look.gasColour, 60f);
        if (Seen.Wants("framework.launch-staged", null, Look.defName))
            Seen.Note("framework.launch-staged", null, Look.defName + " at " + Height.ToString("0") + " cells", Look.defName,
                new[] { new System.Collections.Generic.KeyValuePair<string, double>("heightCells", Height) });
        return laid;
    }

    /// <summary>The share of the nozzle's own speed a puff carries as it leaves [authored].</summary>
    const float CarriedShare = 0.1f;

    /// <summary>How much the flame's length wavers, by two waves on the game's ticks: about a tenth either way [authored]. A picture only.</summary>
    float Flicker => 1f + 0.06f * Mathf.Sin(Find.TickManager.TicksGame * 0.9f + Origin.x) + 0.04f * Mathf.Sin(Find.TickManager.TicksGame * 2.3f + Origin.z);

    int Throw(FleckDef def, Vector3 at, float size, float angle, float speed, Color colour, float lifeTicks, bool counts = true) =>
        LaunchKit.Throw(Map, Wind, def, at, size, angle, speed, colour, lifeTicks, counts);

    static readonly MaterialPropertyBlock block = new();
    static Material? flame;
    static Material Flame => flame ??= MaterialPool.MatFrom("Things/Mote/FireGlow", ShaderDatabase.MoteGlow, Color.white);

    /// <summary>Draws the body, its flame and a falling plate, while the map is the one on screen. A few meshes.</summary>
    internal void Draw()
    {
        if (Started < 0) return;
        int age = Age;
        float fade = Mathf.Clamp01((Look.playTicks - age) / 20f);
        float altitude = AltitudeLayer.Skyfaller.AltitudeFor();
        Vector3 centre = Body, heading = Heading;
        centre.y = altitude;
        Quaternion turn = Quaternion.AngleAxis(heading.AngleFlat(), Vector3.up);
        if (lit)
        {
            float thrust = LaunchRule.Thrust(SinceIgnition, Look.rampTicks, Look.boosterTicks, Look.sustain);
            float flicker = Flicker;
            float outer = Look.coreLength * Look.outerFactor * thrust * flicker, core = Look.coreLength * thrust * flicker;
            if (outer > 0.05f)
            {
                float below = NozzleBelow;
                Mesh(centre - heading * (below + outer / 2f) + new Vector3(0f, -0.01f, 0f), new Vector2(Look.flameWidth, outer), Flame,
                    Look.flameColour, fade, turn);
                Mesh(centre - heading * (below + core / 2f) + new Vector3(0f, -0.005f, 0f), new Vector2(Look.flameWidth / 3f, core), Flame,
                    Look.coreColour, fade, turn);
            }
        }
        Material? drawn = Staged && LaunchKit.Picture(Look.stageTexPath) is { } stage ? stage : body;
        if (drawn != null) Mesh(centre, Look.bodySize, drawn, Color.white, fade, turn);
        // The booster, once dropped: it coasts on with the speed it had, slows and falls back, tumbling, and fades.
        int sinceStaged = Find.TickManager.TicksGame - stagedTick;
        if (Staged && sinceStaged < Look.boosterFallTicks && LaunchKit.Picture(Look.boosterTexPath) is { } booster)
        {
            float rise = stagedSpeed * sinceStaged - 0.5f * BoosterFall * sinceStaged * sinceStaged;
            Vector3 at = stagedAt - heading * Look.boosterBelow + heading * rise + new Vector3(0.012f * sinceStaged, 0f, 0f);
            at.y = altitude - 0.02f;
            Quaternion tumble = turn * Quaternion.AngleAxis(sinceStaged * BoosterTumbleDegrees, Vector3.up);
            Mesh(at, Look.boosterSize, booster, Color.white, 1f - (float)sinceStaged / Look.boosterFallTicks, tumble);
        }
        if (plateFrom >= 0 && Find.TickManager.TicksGame - plateFrom < 60 && LaunchKit.Picture(Look.plateTexPath) is { } plate)
        {
            float t = (Find.TickManager.TicksGame - plateFrom) / 60f;
            Vector3 at = plateAt + new Vector3(t * 1.2f, 0f, -t * 1.6f);
            at.y = altitude - 0.01f;
            Mesh(at, new Vector2(Look.plateSize, Look.plateSize), plate, Color.white, 1f - t, Quaternion.identity);
        }
    }

    /// <summary>How fast a dropped booster loses speed, cells a tick a tick, and how fast it tumbles, degrees a tick [authored]. A picture only.</summary>
    const float BoosterFall = 0.012f, BoosterTumbleDegrees = 1.6f;

    static void Mesh(Vector3 at, Vector2 size, Material material, Color colour, float alpha, Quaternion turn)
    {
        colour.a *= alpha;
        block.SetColor(ShaderPropertyIDs.Color, colour);
        Graphics.DrawMesh(MeshPool.plane10, Matrix4x4.TRS(at, turn, new Vector3(size.x, 1f, size.y)), material, 0, null, 0, block);
    }
}
