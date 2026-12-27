using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What the game side read of a boat on trials at one look, for <see cref="SeaTrialRule"/> to decide on.</summary>
/// <param name="Rung">The rung of her depth ladder she lies at, 0 at the surface; -1 while she moves between two.</param>
/// <param name="PlantRuns">Whether any plant aboard gives power now.</param>
/// <param name="AirServes">Whether her air plant serves everyone aboard.</param>
/// <param name="WeightAndLevel">Whether her weight, trim and list let her dive.</param>
/// <param name="PowerCovers">Whether her plant makes what her machines draw.</param>
/// <param name="CoolingHolds">Whether her cooling carries her plant's heat away.</param>
public readonly record struct TrialLook(int Rung, bool PlantRuns, bool AirServes, bool WeightAndLevel, bool PowerCovers, bool CoolingHolds);

/// <summary>
/// A new boat's sea trials (YD9 of docs/development/strategic-submarine-yard.md; the owner's card yd-trials, "Trials before she counts as
/// commissioned"), game-free: each rung of her depth ladder reached once, a day in all spent sealed below the surface with her plant running and her
/// air good, and her five budgets all holding at once while she is sealed so. Until then she is fitting out. The hours are authored [A].
/// </summary>
public static class SeaTrialRule
{
    /// <summary>The hours sealed, plant and air plant running, that trials ask for in all [A: the owner's list says a day].</summary>
    public const float SealedHours = 24f;

    /// <summary>Whether these hours count toward her day sealed: below the surface, her plant running, her air plant serving everyone.</summary>
    public static bool Seals(in TrialLook look) => look.Rung > 0 && look.PlantRuns && look.AirServes;

    /// <summary>Whether all five budgets (weight, level, power, cooling and air) hold at once while she is sealed.</summary>
    public static bool BudgetsHold(in TrialLook look) => Seals(look) && look.WeightAndLevel && look.PowerCovers && look.CoolingHolds;

    /// <summary>Her hours sealed after this look: the time since the last one is added when it counts, never past what is asked.</summary>
    public static float HoursAfter(float had, float elapsed, in TrialLook look, float asked = SealedHours) =>
        Seals(look) ? Math.Min(asked, Math.Max(0f, had) + Math.Max(0f, elapsed)) : had;

    /// <summary>The rungs below the surface not reached yet, shallowest first. A boat with no ladder has one: being under.</summary>
    public static List<int> RungsLeft(int rungCount, IEnumerable<int> reached)
    {
        var done = new HashSet<int>(reached);
        return Enumerable.Range(1, Math.Max(0, rungCount - 1)).Where(rung => !done.Contains(rung)).ToList();
    }

    /// <summary>Whether her trials are done.</summary>
    public static bool Done(int rungCount, IEnumerable<int> reached, float sealedHours, bool budgetsHeld, float asked = SealedHours) =>
        budgetsHeld && sealedHours >= asked && RungsLeft(rungCount, reached).Count == 0;
}
