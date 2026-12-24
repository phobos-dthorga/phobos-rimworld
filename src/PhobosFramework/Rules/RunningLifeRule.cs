namespace Phobos.Framework.Rules;

/// <summary>
/// How long a machine runs before it fails, worked out and never rolled (docs/development/machine-systems.md, MS17 to MS20; slice ms-s10). Game-free: a
/// game brings what counts as running, what counts as hard use, and its repair.
/// </summary>
public static class RunningLifeRule
{
    /// <summary>The game's own average between failures, in ticks of running: 228 days.</summary>
    public const double AverageTicks = 13_680_000;
    /// <summary>The shortest and longest life, as shares of the average (the owner's card ms-breakdown-spread, 23 Dec 2026: "A wide spread").</summary>
    public const double Shortest = 0.25, Longest = 1.75;
    /// <summary>A room hotter than this, in degrees C, ages a machine <see cref="HardUse"/> times as fast (MS18) [A].</summary>
    public const double HotAbove = 40, HardUse = 1.5;
    /// <summary>The last share of a life in which it says so and a builder may service it (MS20) [A].</summary>
    public const double NearEnd = 0.1;

    /// <summary>The length of one of a building's lives, in ticks of running: fixed by its number and how often it has been put right, so a save loaded again gives the same.</summary>
    public static double Life(int building, int lives, double average = AverageTicks) => average * (Shortest + (Longest - Shortest) * Share(building, lives, 0x51));

    /// <summary>Where a building that was running before anything counted starts its life: anywhere in it, evenly.</summary>
    public static double StartsAt(int building, double life) => life * Share(building, 0, 0xA7);

    /// <summary>What a span of running adds, in ticks.</summary>
    public static double Aged(int ticks, double degrees) => ticks * (degrees > HotAbove ? HardUse : 1.0);

    public static bool Fails(double run, double life) => run >= life;

    public static bool WantsService(double run, double life) => run >= life * (1.0 - NearEnd) && run < life;

    /// <summary>A share from 0 up to 1, spread evenly over any run of buildings and lives (the splitmix64 mixing steps).</summary>
    static double Share(int building, int lives, uint salt)
    {
        unchecked
        {
            ulong z = ((ulong)(uint)building << 32 | (uint)lives) + 0x9E3779B97F4A7C15UL * salt;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            z ^= z >> 31;
            return (z >> 11) * (1.0 / (1UL << 53));
        }
    }
}
