namespace Phobos.Framework.Rules;

/// <summary>The figures of a flare-up, from <c>PhobosGasRulesDef</c>. Temperatures are degrees Celsius, shares 0 to 1.</summary>
public readonly record struct FlareUpFigures(
    float From, float HotFrom, float FreshBelow, float ChanceAtLeast, float ChanceAtMost,
    float RadiusAtLeast, float RadiusAtMost, int CellsForMost, int DamageAtLeast, int DamageAtMost);

/// <summary>
/// When opening the door on a starved fire makes it flare up, and how badly (Framework 0.405.0; docs/development/fire-smoke-and-bad-air.md).
/// A real backdraught needs a closed place, hot gas that has not burned for want of air, and fresh air let in. There is no oxygen model: the
/// room's carbon monoxide stands for the used-up air and the unburned gas, its temperature for the heat. Every figure is authored. Game-free.
/// </summary>
public static class FlareUpRule
{
    /// <summary>Past this much vacuum there is no air on the far side to feed it.</summary>
    const float TooThin = 0.5f;

    /// <summary>Whether a room is ready to flare up: short enough of air, and still hot. A share of 0 to start from means never.</summary>
    public static bool Ready(float spent, float temperature, in FlareUpFigures figures) =>
        figures.From > 0f && spent >= figures.From && temperature >= figures.HotFrom;

    /// <summary>Whether the far side of the door has air to feed it: not another starved room, and not space.</summary>
    public static bool Feeds(float spentBeyond, float vacuumBeyond, in FlareUpFigures figures) =>
        spentBeyond < figures.FreshBelow && vacuumBeyond < TooThin;

    /// <summary>The chance that opening the door makes it burst.</summary>
    public static float Chance(float spent, in FlareUpFigures figures) =>
        Between(figures.ChanceAtLeast, figures.ChanceAtMost, Severity(spent, figures));

    /// <summary>How far the flame reaches from the doorway, in cells: a bigger room holds more to burn.</summary>
    public static float Radius(int cells, in FlareUpFigures figures) =>
        Between(figures.RadiusAtLeast, figures.RadiusAtMost, figures.CellsForMost <= 0 ? 1f : (float)cells / figures.CellsForMost);

    /// <summary>The flame damage to each thing it reaches.</summary>
    public static int Damage(float spent, in FlareUpFigures figures) =>
        (int)System.Math.Round(Between(figures.DamageAtLeast, figures.DamageAtMost, Severity(spent, figures)));

    /// <summary>How bad it is: 0 at the share it starts from, 1 in a room with no air left.</summary>
    static float Severity(float spent, in FlareUpFigures figures)
    {
        if (spent <= figures.From) return 0f;
        return spent >= 1f ? 1f : (spent - figures.From) / (1f - figures.From);
    }

    static float Between(float least, float most, float share) => least + (most - least) * (share <= 0f ? 0f : share >= 1f ? 1f : share);
}
