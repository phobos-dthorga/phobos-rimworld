using System;
using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Effects;

/// <summary>
/// Which flecks come first when a pass reaches the emitter's cap (Framework 0.806.0, slice fx-s6 in docs/development/more-effects.md): a sign
/// that warns (an alarm, a trip, a leak, a fault), then a sign of work (a stack, chips, shimmer), then motion (dust, spray, wakes). Motion is
/// the default, so an emission that names no rank waits for the others. Lamps and glows are drawn apart from the cap.
/// </summary>
public enum FxRank
{
    Motion = 0,
    Work = 1,
    Warning = 2,
}

/// <summary>
/// One kind of puff a thing gives off (Framework 0.321.0; docs/development/vehicle-effects.md): the game's fleck, how many an hour, where on
/// the thing (cells ahead of its middle and to its right, along its heading), how it looks and how it moves. Looks only: never saved.
/// </summary>
public struct FxEmission
{
    public FleckDef def;
    public float perHour;
    public float scale;
    /// <summary>A tint over the fleck's own colour (alpha too); null keeps the game's.</summary>
    public Color? colour;
    public float forward;
    public float right;
    /// <summary>How far, in cells, each puff may land from its place.</summary>
    public float spread;
    /// <summary>How fast a thrown fleck leaves its place, cells a second.</summary>
    public float speed;
    /// <summary>The direction a thrown fleck leaves in, along the thing's heading (0 ahead, 180 behind); NaN any way.</summary>
    public float towards;
    /// <summary>Carried off by the map's wind (smoke and steam), rather than thrown along <see cref="towards"/>.</summary>
    public bool drift;
    /// <summary>Seconds a fleck stays whole before it fades (a rut lasts); NaN keeps the fleck's own.</summary>
    public float solidSeconds;
    /// <summary>A fleck laid along the heading, stretched to this many cells long and <see cref="width"/> wide (a rut); 0 keeps it round.</summary>
    public float length;
    public float width;
    /// <summary>Its place at the cap (Framework 0.806.0): warnings first, then work, then motion (the default).</summary>
    public FxRank rank;

    public static FxEmission Of(FleckDef def, float perHour, float scale) => new()
    {
        def = def, perHour = perHour, scale = scale, towards = float.NaN, solidSeconds = float.NaN,
    };
}

/// <summary>
/// A lamp held on a thing (Framework 0.810.0, slice fx-s1): its colour (alpha the brightness), its size in cells, its place along the thing's
/// heading, and its flash: lit for <see cref="litShare"/> of each <see cref="periodTicks"/>, until <see cref="steadyFrom"/> (a tick), then
/// steady. A period of 0 is steady from the start. Looks only: never saved.
/// </summary>
public struct FxLamp
{
    public Color colour;
    public float size;
    public float forward;
    public float right;
    public float periodTicks;
    public float litShare;
    public float phase;
    public int steadyFrom;

    public static FxLamp Steady(Color colour, float size) => new() { colour = colour, size = size, litShare = 1f, steadyFrom = int.MaxValue };

    public static FxLamp Flashing(Color colour, float size, float periodTicks, float litShare, int steadyFrom = int.MaxValue) =>
        new() { colour = colour, size = size, periodTicks = periodTicks, litShare = litShare, steadyFrom = steadyFrom };
}

/// <summary>A thing that works its own effects out each pass while it is on screen (a vehicle throwing up dust as it moves).</summary>
public interface IFxSource
{
    /// <summary>Make this pass's flecks (through <see cref="MapComponent_PhobosFx.Make"/>); <paramref name="ticks"/> since the last pass.</summary>
    void Emit(Map map, int ticks);
}

/// <summary>A source that also draws something each frame while it is on screen (Framework 0.326.0: lamps and burning flares, which must
/// stay put on a moving, turning thing, as a fleck left in place each pass would not). Drawing only: decide what to draw in
/// <see cref="IFxSource.Emit"/> and keep it, so a frame costs a few draw calls.</summary>
public interface IFxDrawn
{
    void Draw(Map map);
}

/// <summary>
/// A source that shows itself over more ground than its own cell (Framework 0.1051.0: a dry dock's basin, 49 cells from its gate): it is worked and drawn while
/// any of that ground is on screen. A source without this is, while its own cell is.
/// </summary>
public interface IFxCovers
{
    CellRect Covers { get; }
}

/// <summary>
/// A soft glow drawn straight to the screen for one frame (Framework 0.326.0, slice 3: lamps, beacons, flares): the game's own fire glow
/// picture, tinted, through its additive glow shader, on the layer above the night's darkness, so a lamp shines at night as a lamp does.
/// No picture of ours.
/// </summary>
public static class PhobosGlow
{
    static Material? material;
    static readonly MaterialPropertyBlock block = new();
    static readonly int ColourId = Shader.PropertyToID("_Color");

    /// <summary>The height glows are drawn at: above the darkness of night and over aircraft in the air, under the fog of war.</summary>
    public static readonly float Altitude = AltitudeLayer.VisEffects.AltitudeFor();

    static Material Material => material ??= MaterialPool.MatFrom("Things/Mote/FireGlow", ShaderDatabase.MoteGlow, Color.white);

    /// <summary>Draws one glow of <paramref name="size"/> cells across at this place on the map, in this colour (its alpha the brightness).</summary>
    public static void Draw(Vector3 at, float size, Color colour) => Draw(at, size, colour, Material);

    static void Draw(Vector3 at, float size, Color colour, Material with)
    {
        if (size <= 0f || colour.a <= 0f) return;
        block.SetColor(ColourId, colour);
        Matrix4x4 matrix = Matrix4x4.TRS(new Vector3(at.x, Altitude, at.z), Quaternion.identity, new Vector3(size, 1f, size));
        Graphics.DrawMesh(MeshPool.plane10, matrix, with, 0, null, 0, block);
    }

    static Material? core, halo;

    /// <summary>
    /// A small, hard, white-hot centre (Framework 0.479.0, ACM1 in docs/development/aircraft-countermeasures.md): a radial gradient of our own,
    /// drawn once in code, flat at its middle and falling away sharply at its edge, through the same additive glow shader.
    /// </summary>
    public static void DrawCore(Vector3 at, float size, Color colour) => Draw(at, size, colour, core ??= Radial("PhobosGlowCore", 0.35f, 3f));

    /// <summary>A wide, soft halo (Framework 0.479.0, ACM1): a radial gradient of our own that fades gently from the middle to its edge.</summary>
    public static void DrawHalo(Vector3 at, float size, Color colour) => Draw(at, size, colour, halo ??= Radial("PhobosGlowHalo", 0f, 1.6f));

    /// <summary>A white radial gradient: full out to <paramref name="flat"/> of the radius, then falling with the given power to nothing at the edge.</summary>
    static Material Radial(string name, float flat, float power)
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, name = name, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        float centre = (size - 1) / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float r = Mathf.Sqrt((x - centre) * (x - centre) + (y - centre) * (y - centre)) / centre;
                float fall = r <= flat ? 1f : Mathf.Clamp01(1f - (r - flat) / (1f - flat));
                // Premultiplied: an additive shader may read the colour alone, so the colour fades with the alpha.
                float v = Mathf.Pow(fall, power);
                pixels[y * size + x] = new Color(v, v, v, v);
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return MaterialPool.MatFrom(texture, ShaderDatabase.MoteGlow, Color.white);
    }
}

/// <summary>
/// The visual effects emitter (Framework 0.321.0; docs/development/vehicle-effects.md; the owner's cards of 26 Nov 2026). Every
/// <see cref="PassTicks"/> ticks, on the map being looked at only, it makes the flecks of every thing on screen: the steady puffs asked for
/// with <see cref="Hold"/> (a stage's smoke, spread evenly rather than in a clump at each systems update) and whatever each registered
/// <see cref="IFxSource"/> makes. Nothing is saved and nothing runs on a map nobody is looking at, so a convoy elsewhere costs nothing.
/// </summary>
public sealed class MapComponent_PhobosFx : MapComponent
{
    /// <summary>Ticks between passes: four a second at normal speed.</summary>
    public const int PassTicks = 15;
    /// <summary>The most flecks one pass makes, whatever is asked (a guard, not a figure to tune).</summary>
    const int MostPerPass = 120;

    /// <summary>The heading of a thing, degrees clockwise from north; a mod whose things turn freely sets its own (vehicles).</summary>
    public static Func<Thing, float> HeadingOf = thing => thing.Rotation.AsAngle;

    sealed class Held
    {
        public object key = null!;
        public FxEmission emission;
        public int until;
    }

    readonly Dictionary<Thing, List<Held>> holds = new();
    readonly Dictionary<Thing, IFxSource> sources = new();
    readonly List<Thing> scratch = new();
    int madeThisPass;
    Vector3 downwind;

    /// <summary>A fleck asked for during a pass, made at its end in rank order (Framework 0.806.0).</summary>
    readonly struct Pending
    {
        public readonly Vector3 centre;
        public readonly float heading;
        public readonly FxEmission emission;

        public Pending(Vector3 centre, float heading, FxEmission emission)
        {
            this.centre = centre;
            this.heading = heading;
            this.emission = emission;
        }
    }

    /// <summary>What this pass asked for, one list a rank, each kept to the cap: more of one rank than the cap could never be made.</summary>
    readonly List<Pending>[] pending = { new(), new(), new() };
    bool inPass;

    public MapComponent_PhobosFx(Map map) : base(map) { }

    public static MapComponent_PhobosFx? For(Map? map) => Persistence.RememberedPart.Of<MapComponent_PhobosFx>(map);

    /// <summary>Keeps a thing giving off this emission for <paramref name="ticks"/> more ticks, one per <paramref name="key"/>; asked again
    /// before it runs out, it simply carries on.</summary>
    public void Hold(Thing thing, object key, FxEmission emission, int ticks)
    {
        if (emission.def == null || emission.perHour <= 0f) return;
        if (!holds.TryGetValue(thing, out List<Held>? list)) holds[thing] = list = new List<Held>();
        int until = Find.TickManager.TicksGame + ticks;
        foreach (Held held in list)
        {
            if (held.key != key) continue;
            held.emission = emission;
            held.until = until;
            return;
        }
        list.Add(new Held { key = key, emission = emission, until = until });
    }

    /// <summary>Makes <paramref name="count"/> flecks at once (a burst: a tyre blowing, a cough at the key), if the thing is on screen.</summary>
    public void Burst(Thing thing, FxEmission emission, int count)
    {
        if (count <= 0 || emission.def == null || !Visible(thing)) return;
        downwind = PhobosWind.Downwind(map);
        for (int i = 0; i < count; i++) Make(thing, emission);
    }

    /// <summary>Registers a thing that works its own effects out each pass; one per thing. One that also draws each frame
    /// (<see cref="IFxDrawn"/>) is drawn while it is on screen.</summary>
    public void AddSource(Thing thing, IFxSource source)
    {
        sources[thing] = source;
        if (source is IFxDrawn drawnSource) drawn[thing] = drawnSource;
        else drawn.Remove(thing);
    }

    public void RemoveSource(Thing thing)
    {
        sources.Remove(thing);
        drawn.Remove(thing);
        holds.Remove(thing);
        lamps.Remove(thing);
    }

    /// <summary>Takes a thing's source away and leaves the lamps and puffs held on it (Framework 0.1051.0: a dock whose water is still, its beacons its own).</summary>
    public void DropSource(Thing thing)
    {
        sources.Remove(thing);
        drawn.Remove(thing);
    }

    readonly HeldWelds welds = new();

    /// <summary>The loops kept going at works on this map (<see cref="WorkSounds"/>).</summary>
    internal readonly KeptLoops Loops = new();

    /// <summary>Keeps a weld burning where a worker is at a building (<see cref="WeldLook"/>); true when it was not burning already.</summary>
    public bool HoldWeld(Thing welder, Vector3 at, int ticks) => welds.Hold(welder, at, ticks);

    /// <summary>A weld that burns by itself for a while, as along a seam.</summary>
    public void FlashWeld(Vector3 at, float seed, int after, int ticks) => welds.Flash(at, seed, after, ticks);

    /// <summary>Whether a source is on screen: any of the ground it covers, or its thing's own cell.</summary>
    static bool OnScreen(CellRect view, Thing thing, object source) =>
        source is IFxCovers wide ? view.Overlaps(wide.Covers) : view.Contains(thing.Position);

    /// <summary>Whether a point of this map is on screen now.</summary>
    public bool Visible(Vector3 at) => map == Find.CurrentMap && Find.CameraDriver.CurrentViewRect.ExpandedBy(4).Contains(at.ToIntVec3());

    sealed class HeldLamp
    {
        public object key = null!;
        public FxLamp lamp;
        public int until;
    }

    readonly Dictionary<Thing, List<HeldLamp>> lamps = new();
    readonly List<Thing> lampScratch = new();

    /// <summary>
    /// Keeps a lamp lit on a thing for <paramref name="ticks"/> more ticks, one per <paramref name="key"/> (Framework 0.810.0, slice fx-s1: a gas
    /// alarm's strobe, a tripped works' lamp); asked again before it runs out, it carries on. Drawn each frame while on screen, apart from the
    /// fleck cap: a lamp is a sign. A source that already draws itself (<see cref="IFxDrawn"/>) needs none of this.
    /// </summary>
    public void HoldLamp(Thing thing, object key, FxLamp lamp, int ticks)
    {
        if (!lamps.TryGetValue(thing, out List<HeldLamp>? list)) lamps[thing] = list = new List<HeldLamp>();
        int until = Find.TickManager.TicksGame + ticks;
        foreach (HeldLamp held in list)
        {
            if (held.key != key) continue;
            held.lamp = lamp;
            held.until = until;
            return;
        }
        list.Add(new HeldLamp { key = key, lamp = lamp, until = until });
    }

    /// <summary>Puts a held lamp out at once (the alarm falls quiet).</summary>
    public void DropLamp(Thing thing, object key)
    {
        if (lamps.TryGetValue(thing, out List<HeldLamp>? list)) list.RemoveAll(h => h.key == key);
    }

    void DrawLamps()
    {
        CellRect view = Find.CameraDriver.CurrentViewRect.ExpandedBy(4);
        int now = Find.TickManager.TicksGame;
        lampScratch.Clear();
        lampScratch.AddRange(lamps.Keys);
        foreach (Thing thing in lampScratch)
        {
            List<HeldLamp> list = lamps[thing];
            list.RemoveAll(h => h.until < now);
            if (list.Count == 0 || !thing.Spawned || thing.Map != map)
            {
                lamps.Remove(thing);
                continue;
            }
            if (!view.Contains(thing.Position)) continue;
            float heading = HeadingOf(thing);
            Vector3 centre = thing.DrawPos;
            foreach (HeldLamp held in list)
            {
                FxLamp l = held.lamp;
                bool flashing = l.periodTicks > 0f && now < l.steadyFrom;
                if (!FxRule.LampLit(flashing, now, l.periodTicks, l.phase, l.litShare)) continue;
                (double ox, double oz) = FxRule.Offset(heading, l.forward, l.right);
                var at = new Vector3(centre.x + (float)ox, centre.y, centre.z + (float)oz);
                PhobosGlow.DrawHalo(at, l.size * 3f, new Color(l.colour.r, l.colour.g, l.colour.b, l.colour.a * 0.45f));
                PhobosGlow.DrawCore(at, l.size, l.colour);
            }
        }
    }

    /// <summary>Makes <paramref name="count"/> flecks at once at a point on the map (a chipper's chute, a vent), if it is on screen.</summary>
    public void BurstAt(Vector3 at, FxEmission emission, int count)
    {
        if (count <= 0 || emission.def == null || !Visible(at)) return;
        downwind = PhobosWind.Downwind(map);
        for (int i = 0; i < count; i++) MakeAt(at, 0f, emission);
    }

    /// <summary>The source registered for a thing, or null (Framework 0.326.0: a salvo's flares are handed to the aircraft's own).</summary>
    public IFxSource? SourceOf(Thing thing) => sources.TryGetValue(thing, out IFxSource? source) ? source : null;

    readonly Dictionary<Thing, IFxDrawn> drawn = new();
    readonly List<Thing> drawScratch = new();

    /// <summary>Each frame, on the map being looked at: draws every drawing source on screen (Framework 0.326.0). Nothing when none is.</summary>
    public override void MapComponentUpdate()
    {
        if (map != Find.CurrentMap) return;
        if (lamps.Count > 0) DrawLamps();
        if (welds.Any) welds.Draw(Find.CameraDriver.CurrentViewRect.ExpandedBy(4));
        if (drawn.Count == 0) return;
        CellRect view = Find.CameraDriver.CurrentViewRect.ExpandedBy(4);
        drawScratch.Clear();
        drawScratch.AddRange(drawn.Keys);
        foreach (Thing thing in drawScratch)
        {
            if (!thing.Spawned || thing.Map != map)
            {
                drawn.Remove(thing);
                continue;
            }
            if (!OnScreen(view, thing, drawn[thing])) continue;
            try
            {
                drawn[thing].Draw(map);
            }
            catch (Exception error)
            {
                // Looks only: a drawing that fails is dropped, never allowed to throw each frame.
                drawn.Remove(thing);
                FrameworkMod.Logger.WarnOnce("a light on " + thing.LabelShort + " failed and is switched off for it: " + error.Message);
            }
        }
    }

    /// <summary>Whether a thing is on this map, the one being looked at, and on screen (with a margin, so smoke drifting in is seen).</summary>
    public bool Visible(Thing thing) =>
        map == Find.CurrentMap && thing.Spawned && thing.Map == map && Find.CameraDriver.CurrentViewRect.ExpandedBy(4).Contains(thing.Position);

    public override void MapComponentTick()
    {
        if (Find.TickManager.TicksGame % PassTicks != 0 || map != Find.CurrentMap || (holds.Count == 0 && sources.Count == 0 && !welds.Any)) return;
        madeThisPass = 0;
        inPass = true;
        try
        {
            Pass();
        }
        finally
        {
            inPass = false;
            MakePending();
        }
    }

    /// <summary>Makes what the pass asked for, warnings first, then work, then motion, up to the cap (slice fx-s6).</summary>
    void MakePending()
    {
        for (int rank = pending.Length - 1; rank >= 0; rank--)
        {
            List<Pending> list = pending[rank];
            foreach (Pending p in list) Create(p.centre, p.heading, p.emission);
            list.Clear();
        }
    }

    void Pass()
    {
        downwind = PhobosWind.Downwind(map);
        CellRect view = Find.CameraDriver.CurrentViewRect.ExpandedBy(4);
        int now = Find.TickManager.TicksGame;
        if (welds.Any) welds.Throw(this, view);
        if (holds.Count > 0)
        {
            scratch.Clear();
            scratch.AddRange(holds.Keys);
            foreach (Thing thing in scratch)
            {
                List<Held> list = holds[thing];
                list.RemoveAll(h => h.until < now);
                if (list.Count == 0 || !thing.Spawned || thing.Map != map)
                {
                    if (list.Count == 0 || !thing.Spawned) holds.Remove(thing);
                    continue;
                }
                if (!view.Contains(thing.Position)) continue;
                foreach (Held held in list)
                {
                    int count = FxRule.Count(held.emission.perHour, PassTicks, Rand.Value);
                    for (int i = 0; i < count; i++) Make(thing, held.emission);
                }
            }
        }
        if (sources.Count > 0)
        {
            scratch.Clear();
            scratch.AddRange(sources.Keys);
            foreach (Thing thing in scratch)
            {
                if (!thing.Spawned || thing.Map != map)
                {
                    sources.Remove(thing);
                    continue;
                }
                if (!OnScreen(view, thing, sources[thing])) continue;
                try
                {
                    sources[thing].Emit(map, PassTicks);
                }
                catch (Exception error)
                {
                    // Looks only: a source that fails is dropped, never allowed to throw each pass.
                    sources.Remove(thing);
                    FrameworkMod.Logger.WarnOnce("a visual effect on " + thing.LabelShort + " failed and is switched off for it: " + error.Message);
                }
            }
        }
    }

    /// <summary>Makes one fleck of the emission at its place on the thing.</summary>
    public void Make(Thing thing, FxEmission e) => MakeAt(thing.DrawPos, HeadingOf(thing), e);

    /// <summary>Makes one fleck of the emission at a place given along a heading from a point (a rotor's ring around its middle).</summary>
    public void MakeAt(Vector3 centre, float heading, FxEmission e)
    {
        if (e.def == null) return;
        if (inPass)
        {
            // Within a pass every fleck waits for the pass's end, so the cap is spent by rank, not by who asked first.
            List<Pending> list = pending[Mathf.Clamp((int)e.rank, 0, pending.Length - 1)];
            if (list.Count < MostPerPass) list.Add(new Pending(centre, heading, e));
            return;
        }
        Create(centre, heading, e);
    }

    void Create(Vector3 centre, float heading, FxEmission e)
    {
        if (madeThisPass >= MostPerPass) return;
        (double ox, double oz) = FxRule.Offset(heading, e.forward, e.right);
        var at = new Vector3(centre.x + (float)ox, centre.y, centre.z + (float)oz);
        if (e.spread > 0f) at += new Vector3(Rand.Range(-e.spread, e.spread), 0f, Rand.Range(-e.spread, e.spread));
        if (!at.ToIntVec3().InBounds(map)) return;
        FleckCreationData data = FleckMaker.GetDataStatic(at, map, e.def, e.scale * Rand.Range(0.85f, 1.15f));
        if (e.colour.HasValue) data.instanceColor = e.colour.Value;
        if (!float.IsNaN(e.solidSeconds)) data.solidTimeOverride = e.solidSeconds;
        if (e.length > 0f)
        {
            data.exactScale = new Vector3(Math.Max(0.05f, e.width), 1f, e.length);
            data.rotation = heading;
        }
        else data.rotationRate = Rand.Range(-30f, 30f);
        if (e.drift)
        {
            bool calm = downwind.sqrMagnitude < 0.01f;
            data.velocityAngle = calm ? Rand.Range(-25f, 25f) : downwind.AngleFlat() + Rand.Range(-15f, 15f);
            data.velocitySpeed = e.speed + (calm ? 0.2f : 0.5f);
        }
        else if (e.speed > 0f)
        {
            data.velocityAngle = float.IsNaN(e.towards) ? Rand.Range(0f, 360f) : heading + e.towards + Rand.Range(-25f, 25f);
            data.velocitySpeed = e.speed * Rand.Range(0.7f, 1.3f);
        }
        map.flecks.CreateFleck(data);
        madeThisPass++;
    }
}
