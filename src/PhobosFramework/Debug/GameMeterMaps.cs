using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Threading;
using HarmonyLib;
using Phobos.Framework.Insides;
using Phobos.Framework.Patching;
using Phobos.Framework.Places;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>
/// Each map's own time, for tools outside the game (Framework 0.725.0; M1 of docs/development/places-that-sleep.md, and the second half of the
/// owner's card <c>cb0-next</c>, "the meter after"). Every recording until now held two maps or more and could not say what the second one cost.
/// One counter, <c>rimworld.map.ms</c>, gives milliseconds spent on each map, tagged <c>map</c> (<see cref="GameMeterRule.MapTag"/>) and
/// <c>work</c>:
///
/// <list type="bullet">
/// <item><c>things</c>: its things' own ticks. With two maps or more, <c>Thing.DoTick</c> on things of that map (held contents included once),
/// timed on one game tick in <see cref="GameMeterRule.ThingSampleFor"/> (7 with two maps, fewer ticks with more) and scaled up to stand for every tick. With one map (Framework
/// 0.848.1), the game's three tick lists timed whole (<c>TickList.Tick</c>) on every tick, since there is nothing to share out
/// (<see cref="GameMeterRule.TimingOfThings"/>);</item>
/// <item><c>pre-tick</c> and <c>post-tick</c>: <c>Map.MapPreTick</c> and <c>Map.MapPostTick</c>, the second holding every mod's map
/// components;</item>
/// <item><c>update</c>: <c>Map.MapUpdate</c>, once a frame, the drawing of the map in view included.</item>
/// </list>
///
/// A tool shows a counter per second, so each figure reads as milliseconds of that work a second.
///
/// <para>From Framework 0.727.0 each figure also says what the map is, tagged <c>kind</c> (<see cref="GameMeterRule.MapKind"/>: home, pocket,
/// resting or other), so phobos-modkit's report can name each map's cost by what it is; a map whose kind changes (a place going to rest)
/// starts a fresh series, with sums of its own. A pocket map is named by what it is and what holds it ("cabin of Osprey",
/// <see cref="GameMeterRule.PocketPlace"/>), since its world object has no name: a part that makes pocket maps says what holds one through
/// <see cref="AddHolder"/>.</para>
///
/// <para>Cost: <b>nothing while no tool listens</b>. The patches go in only while a tool reads the counter (looked at every 60 frames, with
/// <see cref="SwitchedPatch"/>), and come out when it stops: the four methods are left exactly as the game wrote them otherwise. While a
/// tool listens with two maps or more, every thing's tick pays a prefix and a postfix, and two timestamps on a timed tick; that cost falls
/// inside the recording, and is the same for every map, so it does not change which map costs more. With one map nothing is put on things'
/// ticks at all: the lists cost six timestamps a tick. In the owner's recording of 22 Dec 2026 (one map, one tick in four timed) the two calls on
/// every thing showed as 9.4% of ticking, which is why the single map is timed by its lists and the sample was one tick in 16 in Framework
/// 0.848.1, then the owner's one in 7, thinning with more maps, from 0.848.3 (docs/development/performance-savings.md). Nothing is saved.</para>
/// </summary>
public static class GameMeterMaps
{
    public const string CounterName = "rimworld.map.ms";

    /// <summary>One map's sums, in stopwatch ticks. Written on the main thread only; read by the runtime's own thread.</summary>
    sealed class Slot
    {
        public Map map = null!;
        public string tag = "";
        public string kind = "";
        public long things, pre, post, update;
    }

    static readonly Harmony harmony = new(FrameworkMod.PackageId + ".GameMeterMaps");
    static readonly SwitchedPatch thingTicks = new(harmony, () => AccessTools.Method("Verse.Thing:DoTick"),
        prefix: AccessTools.Method(typeof(GameMeterMaps), nameof(ThingStart)), postfix: AccessTools.Method(typeof(GameMeterMaps), nameof(ThingEnd)));
    /// <summary>The game's three tick lists, timed whole while there is one map (Framework 0.848.1): things' ticks at six timestamps a tick.</summary>
    static readonly SwitchedPatch listTicks = new(harmony, () => AccessTools.Method("Verse.TickList:Tick"),
        prefix: AccessTools.Method(typeof(GameMeterMaps), nameof(Start)), postfix: AccessTools.Method(typeof(GameMeterMaps), nameof(ListEnd)));
    static readonly SwitchedPatch preTicks = new(harmony, () => AccessTools.Method("Verse.Map:MapPreTick"),
        prefix: AccessTools.Method(typeof(GameMeterMaps), nameof(PreStart)), postfix: AccessTools.Method(typeof(GameMeterMaps), nameof(PreEnd)));
    static readonly SwitchedPatch postTicks = new(harmony, () => AccessTools.Method("Verse.Map:MapPostTick"),
        prefix: AccessTools.Method(typeof(GameMeterMaps), nameof(Start)), postfix: AccessTools.Method(typeof(GameMeterMaps), nameof(PostEnd)));
    static readonly SwitchedPatch updates = new(harmony, () => AccessTools.Method("Verse.Map:MapUpdate"),
        prefix: AccessTools.Method(typeof(GameMeterMaps), nameof(Start)), postfix: AccessTools.Method(typeof(GameMeterMaps), nameof(UpdateEnd)));

    /// <summary>What holds a pocket map, from each part that makes them (a machine for a walk-in, a vehicle for a cabin); asked only when a
    /// map gets a slot, never on a tick.</summary>
    static readonly List<Func<Map, Thing?>> holders = new() { static map => WalkIns.InsideOf(map)?.parent };

    /// <summary>A part that makes pocket maps says what holds one (Framework 0.727.0), so the meter can name it.</summary>
    public static void AddHolder(Func<Map, Thing?> holderOf) => holders.Add(holderOf);

    static ObservableCounter<double>? counter;
    /// <summary>The slots the runtime's thread reads: replaced whole, never changed in place.</summary>
    static volatile Slot[] slots = System.Array.Empty<Slot>();
    /// <summary>Whether this game tick times things' ticks; set at each tick's first map pre-tick.</summary>
    static bool timingThings;
    /// <summary>The thing whose tick is being timed now, so a held thing's tick inside it is not counted twice.</summary>
    static Thing? timing;
    static int lastTimedTick = -1;
    /// <summary>One tick in this many is timed thing by thing: set at each look from how many maps there are.</summary>
    static int sampleEvery = GameMeterRule.ThingSampleEvery;

    /// <summary>Adds the counter to the meter, once, as the meter opens.</summary>
    internal static void AddTo(Meter meter) =>
        counter = meter.CreateObservableCounter(CounterName, Read, "ms", "Milliseconds of each map's own work: its things, its two map ticks, its frame update");

    /// <summary>Every 60 frames: the patches in while a tool listens, out when none does; the slots kept to the maps there are.</summary>
    internal static void Look()
    {
        bool listening = counter is { Enabled: true };
        int mapCount = listening ? Find.Maps.Count : 0;
        GameMeterRule.ThingTiming things = GameMeterRule.TimingOfThings(listening, mapCount);
        sampleEvery = GameMeterRule.ThingSampleFor(mapCount);
        thingTicks.Set(things == GameMeterRule.ThingTiming.EachThing);
        listTicks.Set(things == GameMeterRule.ThingTiming.Lists);
        preTicks.Set(listening);
        postTicks.Set(listening);
        updates.Set(listening);
        if (!listening)
        {
            if (slots.Length > 0) slots = System.Array.Empty<Slot>();
            return;
        }
        List<Map> maps = Find.Maps;
        Slot[] now = slots;
        bool same = now.Length == maps.Count;
        for (int i = 0; same && i < maps.Count; i++) same = now[i].map == maps[i] && now[i].kind == KindOf(maps[i]);
        if (same) return;
        var fresh = new Slot[maps.Count];
        for (int i = 0; i < maps.Count; i++)
        {
            Map map = maps[i];
            string kind = KindOf(map);
            Slot? kept = null;
            foreach (Slot slot in now) if (slot.map == map && slot.kind == kind) kept = slot;
            fresh[i] = kept ?? new Slot { map = map, kind = kind, tag = GameMeterRule.MapTag(map.uniqueID, PlaceOf(map)) };
        }
        slots = fresh;
    }

    static string KindOf(Map map) => GameMeterRule.MapKind(PlaceRest.IsResting(map), map.IsPocketMap, map.IsPlayerHome);

    /// <summary>The place a map's tag names: a pocket map by what it is and what holds it, any other by its place's name.</summary>
    static string? PlaceOf(Map map)
    {
        if (!map.IsPocketMap) return map.Parent?.LabelCap;
        Thing? holder = null;
        foreach (Func<Map, Thing?> holderOf in holders)
        {
            holder = holderOf(map);
            if (holder != null) break;
        }
        return GameMeterRule.PocketPlace(map.generatorDef?.label, holder?.LabelShort) ?? map.Parent?.LabelCap;
    }

    /// <summary>A new game, or a load: the old maps' sums go with them.</summary>
    internal static void NewGame()
    {
        slots = System.Array.Empty<Slot>();
        timing = null;
        lastTimedTick = -1;
    }

    static Slot? SlotOf(Map? map)
    {
        if (map == null) return null;
        Slot[] now = slots;
        for (int i = 0; i < now.Length; i++) if (now[i].map == map) return now[i];
        return null;
    }

    static IEnumerable<Measurement<double>> Read()
    {
        Slot[] now = slots;
        long frequency = Stopwatch.Frequency;
        foreach (Slot slot in now)
        {
            var map = new KeyValuePair<string, object?>("map", slot.tag);
            var kind = new KeyValuePair<string, object?>("kind", slot.kind);
            // Scaled as it was added (Framework 0.848.1): a sum may hold ticks timed by the lists and ticks timed thing by thing.
            yield return Measure(GameMeterRule.Milliseconds(Interlocked.Read(ref slot.things), frequency), map, kind, "things");
            yield return Measure(GameMeterRule.Milliseconds(Interlocked.Read(ref slot.pre), frequency), map, kind, "pre-tick");
            yield return Measure(GameMeterRule.Milliseconds(Interlocked.Read(ref slot.post), frequency), map, kind, "post-tick");
            yield return Measure(GameMeterRule.Milliseconds(Interlocked.Read(ref slot.update), frequency), map, kind, "update");
        }
    }

    static Measurement<double> Measure(double ms, KeyValuePair<string, object?> map, KeyValuePair<string, object?> kind, string work) =>
        new(ms, map, new KeyValuePair<string, object?>("work", work), kind);

    // ---- The patches: timing only, never changing what the game does ----

    [HarmonyPriority(Priority.First)]
    static void Start(out long __state) => __state = Stopwatch.GetTimestamp();

    /// <summary>A map's pre-tick: also decides, once a game tick, whether things' ticks are timed on it.</summary>
    [HarmonyPriority(Priority.First)]
    static void PreStart(out long __state)
    {
        int tick = Find.TickManager.TicksGame;
        if (tick != lastTimedTick)
        {
            lastTimedTick = tick;
            timingThings = GameMeterRule.IsThingSampleTick(tick, sampleEvery);
            timing = null;   // a tick that threw last time leaves nothing half-timed
        }
        __state = Stopwatch.GetTimestamp();
    }

    [HarmonyPriority(Priority.Last)]
    static void PreEnd(Map __instance, long __state) => Add(ref SlotOrNone(__instance).pre, __state);
    [HarmonyPriority(Priority.Last)]
    static void PostEnd(Map __instance, long __state) => Add(ref SlotOrNone(__instance).post, __state);
    [HarmonyPriority(Priority.Last)]
    static void UpdateEnd(Map __instance, long __state) => Add(ref SlotOrNone(__instance).update, __state);

    [HarmonyPriority(Priority.First)]
    static void ThingStart(Thing __instance, out long __state)
    {
        if (!timingThings || timing != null)
        {
            __state = 0;
            return;
        }
        timing = __instance;
        __state = Stopwatch.GetTimestamp();
    }

    [HarmonyPriority(Priority.Last)]
    static void ThingEnd(Thing __instance, long __state)
    {
        if (__state == 0 || timing != __instance) return;
        timing = null;
        Slot? slot = SlotOf(__instance.Map);
        if (slot != null) Add(ref slot.things, __state, GameMeterRule.ThingScale(GameMeterRule.ThingTiming.EachThing, sampleEvery));
    }

    /// <summary>One of the game's tick lists, with one map: all its things' ticks, given to that map. A second map made since the last look
    /// has its things counted here until the next look puts the other patch in, 60 frames at most.</summary>
    [HarmonyPriority(Priority.Last)]
    static void ListEnd(long __state)
    {
        Slot[] now = slots;
        if (now.Length == 1) Add(ref now[0].things, __state);
    }

    /// <summary>A map no slot has yet (made since the last look) is timed into a slot nobody reads.</summary>
    static readonly Slot nowhere = new();

    static Slot SlotOrNone(Map map) => SlotOf(map) ?? nowhere;

    static void Add(ref long sum, long started, int scale = 1) => Volatile.Write(ref sum, sum + (Stopwatch.GetTimestamp() - started) * scale);
}
