namespace Phobos.Framework.Rules;

/// <summary>How many game hours have passed since a system last ran, capped. Game-free.</summary>
public static class ElapsedRule
{
    public const int TicksPerHour = 2500;

    /// <summary>Hours since <paramref name="lastTick"/>, 0 when time has not moved or went backwards, never above the cap.</summary>
    public static double Hours(int nowTick, int lastTick, double capHours)
    {
        if (lastTick < 0 || nowTick <= lastTick) return 0;
        double hours = (nowTick - lastTick) / (double)TicksPerHour;
        return hours > capHours ? capHours : hours;
    }
}
