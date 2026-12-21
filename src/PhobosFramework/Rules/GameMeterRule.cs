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
    /// this many while a tool listens and there are two maps or more, so timing every thing costs a recording that much less; the sum is scaled
    /// back up by the same figure (<see cref="Scaled"/>). An agent's choice, for the owner to revise (card <c>meter-thing-sample</c>): it was 4
    /// until Framework 0.848.1, when the owner's recording of 22 Dec 2026 showed the timing itself as 9.4% of ticking. Sixteen still times about
    /// 100 ticks in a minute's recording at the owner's usual pace, enough to tell two maps apart.
    /// </summary>
    public const int ThingSampleEvery = 16;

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
    public static int ThingScale(ThingTiming timing) => timing == ThingTiming.EachThing ? ThingSampleEvery : 1;

    /// <summary>Whether things' ticks are timed on this game tick (<see cref="ThingSampleEvery"/>).</summary>
    public static bool IsThingSampleTick(int tick) => tick % ThingSampleEvery == 0;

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
