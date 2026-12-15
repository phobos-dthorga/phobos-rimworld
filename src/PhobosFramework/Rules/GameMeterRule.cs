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
    /// this many while a tool listens, so timing every thing costs a recording a quarter as much; the sum is scaled back up by the same figure
    /// (<see cref="Scaled"/>). An agent's choice, for the owner to revise: four still times about 60 ticks a second at the owner's usual pace,
    /// enough to tell two maps apart in a minute's recording.
    /// </summary>
    public const int ThingSampleEvery = 4;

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

    /// <summary>Milliseconds from a stopwatch's ticks at its frequency.</summary>
    public static double Milliseconds(long stopwatchTicks, long frequency) =>
        frequency > 0 ? stopwatchTicks * 1000.0 / frequency : 0.0;
}
