using System;
using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Effects;

/// <summary>
/// How a salvo's flares and chaff look (Framework 0.479.0; ACM1 to ACM7 in docs/development/aircraft-countermeasures.md): the figures a caller
/// reads from its own rules Def and hands over with each salvo. Every figure is authored.
/// </summary>
public struct FlareLook
{
    /// <summary>How long a flare burns, seconds; it falls to the ground over <see cref="fallSeconds"/> (no longer than it burns).</summary>
    public float lifeSeconds;
    public float fallSeconds;
    /// <summary>How fast a flare is thrown out to the side, cells a second, and how quickly the air slows it (seconds to lose about two
    /// thirds).</summary>
    public float throwSpeed;
    public float dragSeconds;
    /// <summary>The share of the aircraft's own speed a flare keeps as it leaves.</summary>
    public float carryShare;
    /// <summary>The white-hot core's and the halo's size at first, cells across, and the share of it left as the flare burns out.</summary>
    public float coreSize;
    public float haloSize;
    public float leastSizeShare;
    public Color core;
    public Color halo;
    /// <summary>The smoke trail: its colour and size; a puff every two or three ticks while the flare is on screen, thinned by <see cref="smokeShare"/>.</summary>
    public Color smoke;
    public float smokeSize;
    public float smokeShare;
    /// <summary>The light thrown on the ground beneath each side's flares, cells; nought for none.</summary>
    public float lightRadius;
    public Color light;
    /// <summary>A chaff bundle: how long its cloud hangs, how long it takes to bloom, its full width in cells, its colour, and how far the wind
    /// carries it, cells a second.</summary>
    public float chaffSeconds;
    public float chaffBloomSeconds;
    public float chaffWidth;
    public Color chaff;
    public float chaffDrift;
    /// <summary>The pop each cartridge makes as it leaves, and how loud as a share of the sound's own; none when null.</summary>
    public SoundDef? pop;
    public float popVolume;
}

/// <summary>One salvo as it leaves an aircraft: where from, which way, how fast the aircraft goes, and its programme.</summary>
public struct FlareSalvo
{
    /// <summary>Where the dispensers are drawn, on the map.</summary>
    public Vector3 from;
    /// <summary>From the ground beneath to the drawn dispensers: how far a flare falls on the screen. Zero for an aircraft on the ground.</summary>
    public Vector3 drop;
    /// <summary>The aircraft's heading, degrees, and its speed over the ground, cells a second along that heading.</summary>
    public float heading;
    public float speed;
    /// <summary>The programme: how many cartridges, how many of them flares, and over how many seconds they leave.</summary>
    public int cartridges;
    public int flares;
    public float seconds;
}

/// <summary>
/// A chaff cloud now, as a radar over its map sees it (Framework 0.502.0; ACM6 in docs/development/aircraft-countermeasures.md): where it hangs
/// on the ground grid, how wide it has bloomed, in cells, and how dense it still is, from 0 to 1.
/// </summary>
public readonly record struct ChaffCloud(Vector3 At, float WidthCells, float Density);

/// <summary>
/// A map's burning flares and hanging chaff (Framework 0.479.0; ACM2 to ACM7): once out, they live here on their own, moved every tick by their
/// own place, so they keep falling when the aircraft flies on or leaves the view. Each side's flares light the ground beneath them through the
/// game's own light grid (one light a side, moved at most every <see cref="LightTicks"/> ticks, never under a roof).
/// <para>Cost: nothing while none are out, one look at two empty lists a tick. While a salvo burns (a few seconds), a short list moved each
/// tick; drawing only on the map being looked at, only what is on screen; smoke through the game's flecks; and the two lights moved now and
/// then, the costliest part (each move relights about a radius of seven cells). Nothing is saved: a load starts with none, and the lights,
/// which the game does not save either, go with them.</para>
/// </summary>
public sealed class MapComponent_PhobosFlares : MapComponent
{
    /// <summary>Ticks between moves of a side's light (the record's "at most every 15 ticks").</summary>
    public const int LightTicks = 15;
    /// <summary>The most flares and chaff bundles a map keeps at once; a salvo past it is drawn short (authored).</summary>
    public const int MostOut = 160;
    /// <summary>How many glints one chaff cloud is drawn with.</summary>
    const int ChaffGlints = 12;

    struct Pending
    {
        public int at;
        public Vector3 ground;
        public Vector3 drop;
        public Vector3 velocity;
        public bool flare;
        public int side;
        public FlareLook look;
    }

    struct Flare
    {
        public Vector3 ground;
        public Vector3 drop;
        public Vector3 velocity;
        public int born;
        public int side;
        public int nextSmoke;
        public float seed;
        public FlareLook look;
    }

    struct Chaff
    {
        public Vector3 at;
        /// <summary>How far above its place on the ground it is drawn (Framework 0.502.0): the aircraft's drawn height when it was cut loose.</summary>
        public Vector3 drop;
        public Vector3 drift;
        public int born;
        public float seed;
        public FlareLook look;
    }

    readonly List<Pending> pending = new();
    readonly List<Flare> flares = new();
    readonly List<Chaff> chaff = new();
    readonly int[] lightHandle = { 0, 0 };
    readonly IntVec3[] lightCell = { IntVec3.Invalid, IntVec3.Invalid };

    public MapComponent_PhobosFlares(Map map) : base(map) { }

    /// <summary>
    /// Told of each flare that has reached the ground as it burns out (slice 12 of the 6 Dec 2026 round, ACM18): where a mod hangs fires on
    /// it (D'thorga Framework's vehicles, behind their setting). Null: nothing listens, and it costs nothing.
    /// </summary>
    public static System.Action<Map, IntVec3>? Landed;

    public static MapComponent_PhobosFlares? For(Map? map) => Persistence.RememberedPart.Of<MapComponent_PhobosFlares>(map);

    /// <summary>How many flares and chaff bundles are out or about to leave.</summary>
    public int Out => pending.Count + flares.Count + chaff.Count;

    /// <summary>
    /// Fires a salvo: its cartridges leave one by one over the programme, each from where the aircraft will be by then, flares thrown out to
    /// alternate sides and falling from the aircraft's drawn height, chaff blooming into a cloud behind.
    /// </summary>
    public void Launch(FlareSalvo salvo, FlareLook look)
    {
        int now = Find.TickManager.TicksGame;
        int cartridges = Math.Max(0, salvo.cartridges);
        int flareCount = Math.Min(cartridges, Math.Max(0, salvo.flares));
        Vector3 ahead = Quaternion.AngleAxis(salvo.heading, Vector3.up) * Vector3.forward;
        Vector3 carry = ahead * (salvo.speed * look.carryShare);
        Vector3 ground = new Vector3(salvo.from.x, 0f, salvo.from.z) - new Vector3(salvo.drop.x, 0f, salvo.drop.z);
        // Flares and chaff are spread through the programme, a chaff bundle after every few flares, as a dispenser's sequence runs.
        int every = flareCount == 0 ? 1 : Math.Max(1, cartridges / Math.Max(1, cartridges - flareCount));
        int flaresLeft = flareCount, chaffLeft = cartridges - flareCount;
        for (int i = 0; i < cartridges && Out < MostOut; i++)
        {
            bool isChaff = chaffLeft > 0 && (flaresLeft == 0 || (i + 1) % every == 0);
            if (isChaff) chaffLeft--;
            else flaresLeft--;
            int after = FlareRule.ReleaseTick(i, cartridges, salvo.seconds, GenTicks.TicksPerRealSecond);
            float seconds = after / (float)GenTicks.TicksPerRealSecond;
            int side = i % 2 == 0 ? 1 : -1;
            float angle = salvo.heading + side * Rand.Range(100f, 150f);
            Vector3 thrown = Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward * (look.throwSpeed * Rand.Range(0.8f, 1.2f));
            pending.Add(new Pending
            {
                at = now + after,
                ground = ground + ahead * (salvo.speed * seconds),
                drop = salvo.drop,
                velocity = carry + (isChaff ? thrown * 0.3f : thrown),
                flare = !isChaff,
                side = side > 0 ? 0 : 1,
                look = look,
            });
        }
    }

    public override void MapComponentTick()
    {
        if (pending.Count == 0 && flares.Count == 0 && chaff.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        const float step = 1f / GenTicks.TicksPerRealSecond;
        bool looking = map == Find.CurrentMap;
        CellRect view = looking ? Find.CameraDriver.CurrentViewRect.ExpandedBy(4) : CellRect.Empty;
        for (int i = pending.Count - 1; i >= 0; i--)
        {
            Pending p = pending[i];
            if (now < p.at) continue;
            pending.RemoveAt(i);
            Leave(p, now);
        }
        for (int i = flares.Count - 1; i >= 0; i--)
        {
            Flare f = flares[i];
            float age = (now - f.born) * step;
            if (age >= f.look.lifeSeconds)
            {
                flares.RemoveAt(i);
                // A flare falls for no longer than it burns, so by now it lies on the ground.
                if (Landed != null && f.look.fallSeconds <= f.look.lifeSeconds && f.ground.ToIntVec3() is { } landed && landed.InBounds(map)) Landed(map, landed);
                continue;
            }
            f.ground += f.velocity * step;
            f.velocity *= (float)FxRule.Drag(step, f.look.dragSeconds);
            if (looking && now >= f.nextSmoke)
            {
                f.nextSmoke = now + Rand.RangeInclusive(2, 3);
                Vector3 drawn = Drawn(f, age);
                if (view.Contains(drawn.ToIntVec3()) && Rand.Value < f.look.smokeShare) Smoke(drawn, f.look);
            }
            flares[i] = f;
        }
        for (int i = chaff.Count - 1; i >= 0; i--)
        {
            Chaff c = chaff[i];
            if ((now - c.born) * step >= c.look.chaffSeconds)
            {
                chaff.RemoveAt(i);
                continue;
            }
            c.at += c.drift * step;
            chaff[i] = c;
        }
        if (now % LightTicks == 0 || flares.Count == 0) MoveLights();
    }

    void Leave(Pending p, int now)
    {
        if (p.look.pop != null)
        {
            IntVec3 cell = (p.ground + p.drop).ToIntVec3();
            if (cell.InBounds(map))
            {
                SoundInfo info = SoundInfo.InMap(new TargetInfo(cell, map));
                info.volumeFactor = p.look.popVolume;
                p.look.pop.PlayOneShot(info);
            }
        }
        if (p.flare)
        {
            flares.Add(new Flare
            {
                ground = p.ground, drop = p.drop, velocity = p.velocity, born = now, side = p.side, nextSmoke = now + 1, seed = Rand.Value * 100f,
                look = p.look,
            });
            return;
        }
        Vector3 downwind = PhobosWind.Downwind(map);
        chaff.Add(new Chaff
        {
            // Chaff hangs where it was cut loose, at the aircraft's drawn height, and the wind carries it.
            at = p.ground + p.drop,
            drop = p.drop,
            drift = downwind * p.look.chaffDrift + p.velocity * 0.15f,
            born = now,
            seed = Rand.Value * 100f,
            look = p.look,
        });
    }

    /// <summary>
    /// Where a shot lured to a salvo goes (Framework 0.502.0; ACM11 in docs/development/aircraft-countermeasures.md, a lured missile chasing its
    /// flare): the flare (<paramref name="flare"/>) or chaff bundle nearest <paramref name="near"/> within <paramref name="radius"/> cells, out or
    /// about to leave, as it will be on the ground grid <paramref name="ticksAhead"/> ticks from now. Its drift is followed in a straight line
    /// with no drag, near enough for a flight of a second or two [A]. False with none.
    /// <para>Cost: a pass over the few flares and bundles out, only when a shot is lured.</para>
    /// </summary>
    public bool TryLurePoint(Vector3 near, bool flare, float radius, int ticksAhead, out Vector3 point)
    {
        Vector3 chosen = default;
        int now = Find.TickManager.TicksGame;
        const float step = 1f / GenTicks.TicksPerRealSecond;
        float best = radius * radius;
        bool found = false;
        void Consider(Vector3 ground)
        {
            float apart = (ground - near).MagnitudeHorizontalSquared();
            if (apart > best || !ground.ToIntVec3().InBounds(map)) return;
            (best, chosen, found) = (apart, ground, true);
        }
        float ahead = Math.Max(0, ticksAhead) * step;
        if (flare)
            foreach (Flare f in flares) Consider(f.ground + f.velocity * ahead);
        else
            foreach (Chaff c in chaff) Consider(c.at - c.drop + c.drift * ahead);
        foreach (Pending p in pending)
            if (p.flare == flare) Consider(p.ground + p.velocity * Math.Max(0f, ahead - (p.at - now) * step));
        point = chosen;
        return found;
    }

    /// <summary>
    /// The chaff clouds hanging now (Framework 0.502.0; ACM6), for a radar's scope: each where it is, how wide and how dense, as the clouds
    /// are drawn. Nothing while none hangs.
    /// </summary>
    public void ChaffClouds(List<ChaffCloud> into)
    {
        if (chaff.Count == 0) return;
        int now = Find.TickManager.TicksGame;
        const float step = 1f / GenTicks.TicksPerRealSecond;
        foreach (Chaff c in chaff)
        {
            float age = (now - c.born) * step;
            into.Add(new ChaffCloud(c.at - c.drop, c.look.chaffWidth * (float)FlareRule.ChaffWidthShare(age, c.look.chaffBloomSeconds, c.look.chaffSeconds),
                (float)FlareRule.ChaffAlphaShare(age, c.look.chaffBloomSeconds, c.look.chaffSeconds)));
        }
    }

    /// <summary>Where a flare is drawn: above its ground point by the share of the drop it has still to fall.</summary>
    static Vector3 Drawn(Flare f, float age) => f.ground + f.drop * (float)FlareRule.HeightShare(age, Math.Min(f.look.fallSeconds, f.look.lifeSeconds));

    void Smoke(Vector3 at, FlareLook look)
    {
        if (!at.ToIntVec3().InBounds(map)) return;
        FleckCreationData data = FleckMaker.GetDataStatic(at, map, FleckDefOf.Smoke, look.smokeSize * Rand.Range(0.8f, 1.2f));
        data.instanceColor = look.smoke;
        data.rotationRate = Rand.Range(-30f, 30f);
        Vector3 downwind = PhobosWind.Downwind(map);
        data.velocityAngle = downwind.sqrMagnitude < 0.01f ? Rand.Range(0f, 360f) : downwind.AngleFlat() + Rand.Range(-15f, 15f);
        data.velocitySpeed = Rand.Range(0.2f, 0.6f);
        map.flecks.CreateFleck(data);
    }

    /// <summary>Each side's light, moved to the middle of that side's burning flares on the ground, or put out when none burns there.</summary>
    void MoveLights()
    {
        for (int side = 0; side < 2; side++)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            FlareLook look = default;
            foreach (Flare f in flares)
            {
                if (f.side != side || f.look.lightRadius <= 0f) continue;
                sum += f.ground;
                count++;
                look = f.look;
            }
            IntVec3 cell = count == 0 ? IntVec3.Invalid : (sum / count).ToIntVec3();
            if (cell.IsValid && (!cell.InBounds(map) || cell.Roofed(map))) cell = IntVec3.Invalid;
            if (cell == lightCell[side]) continue;
            PutOut(side);
            if (!cell.IsValid) continue;
            lightHandle[side] = map.glowGrid.RegisterCustomGlower(cell, look.lightRadius, new ColorInt(look.light));
            lightCell[side] = cell;
        }
    }

    void PutOut(int side)
    {
        if (lightCell[side].IsValid) map.glowGrid.DeregisterCustomGlower(lightHandle[side]);
        lightCell[side] = IntVec3.Invalid;
        lightHandle[side] = 0;
    }

    public override void MapRemoved()
    {
        pending.Clear();
        flares.Clear();
        chaff.Clear();
        lightCell[0] = lightCell[1] = IntVec3.Invalid;
    }

    /// <summary>Each frame, on the map being looked at: the flares (a halo under a white-hot core, flickering, shrinking as they burn) and the
    /// chaff clouds' glints. Nothing when none is out.</summary>
    public override void MapComponentUpdate()
    {
        if ((flares.Count == 0 && chaff.Count == 0) || map != Find.CurrentMap) return;
        CellRect view = Find.CameraDriver.CurrentViewRect.ExpandedBy(4);
        int now = Find.TickManager.TicksGame;
        float step = 1f / GenTicks.TicksPerRealSecond;
        float time = Time.realtimeSinceStartup;
        foreach (Flare f in flares)
        {
            float age = (now - f.born) * step;
            Vector3 at = Drawn(f, age);
            if (!view.Contains(at.ToIntVec3())) continue;
            FlareLook look = f.look;
            float size = (float)FlareRule.SizeShare(age, look.lifeSeconds, look.leastSizeShare);
            // A flicker from noise, never the game's random numbers, which drawing must not move.
            float flicker = 0.85f + 0.3f * Mathf.PerlinNoise(time * 12f, f.seed);
            Color halo = look.halo, core = look.core;
            float fade = Mathf.Clamp01((look.lifeSeconds - age) / 0.4f);
            halo.a *= fade;
            core.a *= fade;
            PhobosGlow.DrawHalo(at, look.haloSize * size * flicker, halo);
            PhobosGlow.DrawCore(at, look.coreSize * size * (0.9f + 0.2f * flicker), core);
        }
        foreach (Chaff c in chaff)
        {
            if (!view.Contains(c.at.ToIntVec3())) continue;
            FlareLook look = c.look;
            float age = (now - c.born) * step;
            float width = look.chaffWidth * (float)FlareRule.ChaffWidthShare(age, look.chaffBloomSeconds, look.chaffSeconds);
            float alpha = (float)FlareRule.ChaffAlphaShare(age, look.chaffBloomSeconds, look.chaffSeconds);
            if (width <= 0f || alpha <= 0f) continue;
            for (int g = 0; g < ChaffGlints; g++)
            {
                // Each glint's place in the cloud is fixed by the bundle's seed; it twinkles as the foil turns.
                float a = Mathf.PerlinNoise(c.seed, g * 1.7f) * 360f * Mathf.Deg2Rad * 2f;
                float r = Mathf.Sqrt(Mathf.PerlinNoise(g * 2.3f, c.seed)) * width * 0.5f;
                var at = new Vector3(c.at.x + Mathf.Cos(a) * r, 0f, c.at.z + Mathf.Sin(a) * r);
                float twinkle = Mathf.PerlinNoise(time * 6f + g, c.seed);
                Color colour = look.chaff;
                colour.a *= alpha * twinkle * twinkle;
                PhobosGlow.DrawCore(at, 0.25f + 0.2f * twinkle, colour);
            }
        }
    }
}
