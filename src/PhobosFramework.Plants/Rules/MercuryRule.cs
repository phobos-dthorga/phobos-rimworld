using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a hall of mercury cells loses, and what its air does to whoever works by it (Framework 0.1056.0; docs/development/machines-and-chemistry/cell-hall.md, HM170 and HM171). Game-free.
/// The loss is the Royal Society of Chemistry's figure for older cells, 100 to 200 g for each tonne of chlorine; how upkeep moves it, and every rate of the illness, is authored.
/// </summary>
public static class MercuryRule
{
    /// <summary>Grams lost for each tonne of chlorine: in a hall kept perfectly, and in one nobody cares for. At two thirds kept it is 150, the middle of the source's range.</summary>
    public const double KeptGrams = 75, NeglectedGrams = 300;
    /// <summary>How much of the vapour is left in the air once the cells stand.</summary>
    public const double IdleShare = 0.25;

    /// <summary>The condition's stages, as the Def writes them: hands that tremble, shaking and a short temper, and badly poisoned.</summary>
    public const float Tremor = 0.2f, Shakes = 0.45f, Severe = 0.7f;

    /// <summary>Grams for each tonne of chlorine, by how well the parts that keep the mercury in are kept: 1 new, 0 gone.</summary>
    public static double GramsPerTonne(double kept) => NeglectedGrams + (KeptGrams - NeglectedGrams) * Math.Min(1, Math.Max(0, kept));

    /// <summary>Grams lost while so many kilograms of chlorine were made.</summary>
    public static double GramsLost(double chlorineKilograms, double kept) => Math.Max(0, chlorineKilograms) / 1000 * GramsPerTonne(kept);

    /// <summary>
    /// What an hour or less by the cells adds to the condition's severity: by the time, whether the cells work, what a mask lets through (1 with none, 0 sealed) and how well the
    /// body clears poisons (0 as usual, 1 not touched by any).
    /// </summary>
    public static double Adds(double perHour, double hours, bool working, double letThrough, double resistance) =>
        perHour * Math.Max(0, hours) * (working ? 1 : IdleShare) * Math.Min(1, Math.Max(0, letThrough)) * Math.Min(1, Math.Max(0, 1 - resistance));

    /// <summary>Whole days away from the cells until the condition is gone, with nobody treating it.</summary>
    public static int DaysToClear(double severity, double clearsPerDay) => clearsPerDay <= 0 ? 0 : (int)Math.Ceiling(Math.Max(0, severity) / clearsPerDay);
}

/// <summary>
/// When a prisoner kept at a machine goes to it, stays and is brought back, and when they run (Framework 0.1056.0; HM172). Game-free; every figure is authored. No dice: they run when
/// nobody of the colony has been near them for an hour, and never while somebody is.
/// </summary>
public static class KeptAtWorkRule
{
    /// <summary>The hours of the day they are kept at it between.</summary>
    public const int FromHour = 6, ToHour = 22;
    /// <summary>They are taken back once hungrier or more tired than this.</summary>
    public const float LeastFood = 0.25f, LeastRest = 0.28f;
    /// <summary>How near somebody of the colony must be, in cells, and the ticks without anybody until a warning and until they run.</summary>
    public const float WatchCells = 30f;
    public const int WarnTicks = 1250, RunTicks = 2500;

    public static bool MayWork(int hour, float food, float rest) => hour >= FromHour && hour < ToHour && food > LeastFood && rest > LeastRest;

    /// <summary>The ticks they have been out of sight, after a look.</summary>
    public static int Unwatched(int before, bool watched, int ticks) => watched ? 0 : before + ticks;

    public static bool Warns(int before, int now) => before < WarnTicks && now >= WarnTicks;
    public static bool Runs(int unwatched) => unwatched >= RunTicks;
}
