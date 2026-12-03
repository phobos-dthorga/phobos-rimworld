using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// What a link's speed does to the pictures the radio already carries (Radio 0.173.0; docs/development/radio-data-links.md, DL44 to DL46): how long a
/// swap takes, how often another colony's radar picture comes whole, and how well a gun is aimed through a machine's camera. Game-free. It is asked
/// only while the player has speeds follow the signal (<see cref="DataSpeedChoice.Shannon"/>); the other two choices keep the fixed times.
/// </summary>
public static class PictureRule
{
    /// <summary>How long a swap sent as data takes, in ticks: the talk round it, our picture out and theirs back. Null where one way carries nothing.</summary>
    public static int? SwapTicks(int talkTicks, double pictureBits, double sendBps, double hearBps) =>
        sendBps > 0 && hearBps > 0 ? talkTicks + (int)Math.Ceiling((pictureBits / sendBps + pictureBits / hearBps) / SkyFigures.SecondsPerTick) : null;

    /// <summary>
    /// How often a whole radar picture comes, in ticks: as long as one takes to cross. Never slower than <paramref name="slowestTicks"/>: over a line too
    /// slow for the picture, the far crew sends only its plots, that often [authored].
    /// </summary>
    public static int RefreshTicks(double pictureBits, double bps, int slowestTicks) =>
        bps <= 0 ? slowestTicks : (int)Math.Min(slowestTicks, Math.Ceiling(pictureBits / bps / SkyFigures.SecondsPerTick));

    /// <summary>
    /// How much of a camera's full picture a signal carries, 0 to 1: its speed over the speed at the signal the full picture needs, both Shannon's limit
    /// for the picture's width less its shortfall. Whole at that signal and above it.
    /// </summary>
    public static double Share(double snrDb, double widthHz, double fullSnrDb, double shortfallDb)
    {
        if (double.IsNaN(snrDb)) return 0;
        double full = DataSpeed.LimitBps(widthHz, fullSnrDb - shortfallDb);
        return full <= 0 ? 0 : Math.Min(1.0, DataSpeed.LimitBps(widthHz, snrDb - shortfallDb) / full);
    }

    /// <summary>What a gun's accuracy is multiplied by when it is aimed through this share of the picture: 1 with all of it, down to <paramref name="worst"/> at
    /// the least share a picture is served at.</summary>
    public static double Aim(double share, double leastShare, double worst) =>
        leastShare >= 1 ? 1 : worst + (1 - worst) * Math.Clamp((share - leastShare) / (1 - leastShare), 0, 1);
}
