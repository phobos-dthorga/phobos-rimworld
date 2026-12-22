namespace Phobos.Framework.Rules;

/// <summary>
/// The arithmetic behind the game's own figures for outside tools (Framework 0.380.0, <c>Debug/GameMeter</c>), game-free. Ticks are
/// counted as the game's tick count moves forward between two frames; a jump back (another save loaded) or a jump of more than
/// <see cref="MaxTicksPerFrame"/> (time advanced by a dev action, or a load) counts as none, so ticks per second stay the
/// simulation's own pace.
/// </summary>
public static class GameMeterRule
{
    /// <summary>
    /// The most ticks one frame can honestly simulate. RimWorld's fastest speed runs up to a few hundred ticks a frame on a small
    /// colony (agent's estimate); an in-game hour (2,500 ticks) in one frame is a jump, not play.
    /// </summary>
    public const int MaxTicksPerFrame = 2500;

    /// <summary>The ticks simulated between two readings of the game's tick count.</summary>
    public static int TicksAdvanced(int before, int now)
    {
        int step = now - before;
        return step > 0 && step <= MaxTicksPerFrame ? step : 0;
    }

    /// <summary>
    /// Each map's own time (Framework 0.725.0, M1 of docs/development/places-that-sleep.md): things' own ticks are timed on one game tick in
    /// this many while a tool listens and there are two maps, so timing every thing costs a recording that much less; the sum is scaled back up by
    /// the figure it was timed at. It was 4 until Framework 0.848.1, when the owner's recording of 22 Dec 2026 showed the timing itself as 9.4%
    /// of ticking, and 16 in that version alone. **The owner's choice** (card <c>meter-thing-sample</c>, 22 Dec 2026: "One tick in 8, but divide
    /// further as there are further maps open, up to a limit"), **then seven in place of eight** on the owner's second answer the same day: about
    /// 240 timed ticks in a minute's recording at the owner's usual pace. With more maps see <see cref="ThingSampleFor"/>.
    /// <para>Why seven and not eight: the game ticks rare things once in <see cref="RareTickTurns"/> ticks and long things once in
    /// <see cref="LongTickTurns"/>, each in its own fixed turn. A figure that shares a factor with those (any multiple of 2 or 5) lands on the same
    /// turns for ever, so half the rare things and most long ones would never be timed themselves. One that shares none reaches every turn.</para>
    /// </summary>
    public const int ThingSampleEvery = 7;

    /// <summary>The fewest ticks timed however many maps are open: one in this many (an agent's figure, for the owner to revise).</summary>
    public const int ThingSampleMost = 31;

    /// <summary>How many turns the game's rare and long tick lists have: a thing on one ticks once in that many ticks, in its own turn.</summary>
    public const int RareTickTurns = 250, LongTickTurns = 2000;

    /// <summary>One tick in this many, by maps open from two: each shares no factor with <see cref="RareTickTurns"/> or
    /// <see cref="LongTickTurns"/>, which the tests hold.</summary>
    static readonly int[] sampleByMaps = { ThingSampleEvery, 13, 19, ThingSampleMost };

    /// <summary>
    /// One tick in how many is timed thing by thing with this many maps open (Framework 0.848.3, the owner's card): one in 7 with two, 13 with
    /// three, 19 with four and 31 from five. More maps mean more things ticking, so this keeps a recording's own cost about level as maps are
    /// added. The steps and the limit are the agent's, for the owner to revise.
    /// </summary>
    public static int ThingSampleFor(int maps) => sampleByMaps[System.Math.Clamp(maps - 2, 0, sampleByMaps.Length - 1)];

    /// <summary>How things' ticks are timed (Framework 0.848.1): not at all, all at once through the game's tick lists, or thing by thing.</summary>
    public enum ThingTiming { None, Lists, EachThing }

    /// <summary>
    /// How things' ticks are timed while a tool listens (Framework 0.848.1). Timing thing by thing is only for sharing the time between maps, and
    /// costs a call before and after every thing's tick; with one map there is nothing to share, so the game's three tick lists are timed whole
    /// instead, six timestamps a tick, and every tick counts with no scaling.
    /// </summary>
    public static ThingTiming TimingOfThings(bool listening, int maps) =>
        !listening || maps <= 0 ? ThingTiming.None : maps == 1 ? ThingTiming.Lists : ThingTiming.EachThing;

    /// <summary>What a sum of things' time is multiplied by to stand for every tick: 1 for the lists, which time every tick.</summary>
    public static int ThingScale(ThingTiming timing) => ThingScale(timing, ThingSampleEvery);

    /// <summary>The same, for things timed on one tick in <paramref name="every"/> (<see cref="ThingSampleFor"/>).</summary>
    public static int ThingScale(ThingTiming timing, int every) => timing == ThingTiming.EachThing && every > 0 ? every : 1;

    /// <summary>Whether things' ticks are timed on this game tick (<see cref="ThingSampleEvery"/>).</summary>
    public static bool IsThingSampleTick(int tick) => IsThingSampleTick(tick, ThingSampleEvery);

    /// <summary>Whether things' ticks are timed on this game tick, at one tick in <paramref name="every"/>.</summary>
    public static bool IsThingSampleTick(int tick, int every) => every > 0 && tick % every == 0;

    /// <summary>A sum taken on one tick in <paramref name="every"/>, as the whole it stands for.</summary>
    public static double Scaled(double sampled, int every) => every > 0 ? sampled * every : 0.0;

    /// <summary>
    /// The tag that names a map in the meter's figures: its id, which stays the same for as long as the map exists, then its place's name when
    /// it has one, so two maps of the same name stay apart.
    /// </summary>
    public static string MapTag(int uniqueId, string? placeName) =>
        string.IsNullOrWhiteSpace(placeName) ? "map " + uniqueId : "map " + uniqueId + ": " + placeName!.Trim();

    /// <summary>
    /// What a map is, as the meter's <c>kind</c> tag says it (Framework 0.727.0), so a tool can name each map's cost by what it is: the words
    /// are the kit's to show (phobos-modkit's <c>games/rimworld/perf-maps.json</c>). A resting place is <see cref="KindResting"/> whatever else
    /// it is, since resting is what its figures then show; a pocket map is <see cref="KindPocket"/> before a home.
    /// </summary>
    public const string KindHome = "home", KindPocket = "pocket", KindResting = "resting", KindOther = "other";

    /// <summary>The <c>kind</c> tag of a map.</summary>
    public static string MapKind(bool resting, bool pocket, bool playerHome) =>
        resting ? KindResting : pocket ? KindPocket : playerHome ? KindHome : KindOther;

    /// <summary>
    /// A pocket map's place name for the meter (Framework 0.727.0): what it is, then what holds it ("cabin of Osprey"), since its world object
    /// has no name of its own. Null when it says nothing, so the place's own name is used.
    /// </summary>
    public static string? PocketPlace(string? what, string? holder)
    {
        bool hasWhat = !string.IsNullOrWhiteSpace(what), hasHolder = !string.IsNullOrWhiteSpace(holder);
        if (hasWhat && hasHolder) return what!.Trim() + " of " + holder!.Trim();
        if (hasWhat) return what!.Trim();
        return hasHolder ? holder!.Trim() : null;
    }

    /// <summary>Milliseconds from a stopwatch's ticks at its frequency.</summary>
    public static double Milliseconds(long stopwatchTicks, long frequency) =>
        frequency > 0 ? stopwatchTicks * 1000.0 / frequency : 0.0;
}
