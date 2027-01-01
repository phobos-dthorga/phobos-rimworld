using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A stacker over a stockyard, game-free (HM254 and HM255 of docs/development/machines-and-chemistry/heavy-lifts.md): what stands beside the yard, how much it takes at a time, and
/// where its bridge goes. Places are in cells from the yard's middle, as it lies facing north: along its length, and across it. Every figure is authored.
/// </summary>
public static class StackerRule
{
    /// <summary>How fast it turns warm coal: twice a builder's pace.</summary>
    public const double TurnsTonnesAnHour = 20;
    /// <summary>How near the yard's ends its bridge comes, and how far from the middle its belt gives to a machine.</summary>
    public const double AlongMost = 6.75, AcrossMost = 4.8;

    /// <summary>Whether two footprints stand side by side and touch along an edge; corners alone do not count. Each is its lowest and highest cell.</summary>
    public static bool Beside((int minX, int minZ, int maxX, int maxZ) a, (int minX, int minZ, int maxX, int maxZ) b)
    {
        int gapX = Math.Max(a.minX, b.minX) - Math.Min(a.maxX, b.maxX), gapZ = Math.Max(a.minZ, b.minZ) - Math.Min(a.maxZ, b.maxZ);
        return (gapX == 1 && gapZ <= 0) || (gapZ == 1 && gapX <= 0);
    }

    /// <summary>How many it takes at a time: what is wanted and there, up to its load, and always one, however heavy one is.</summary>
    public static int Load(int wanted, int there, double eachKg, double mostKg) =>
        Math.Min(Math.Min(wanted, there), eachKg <= 0 ? 0 : Math.Max(1, (int)Math.Floor(mostKg / eachKg + 1e-6)));

    /// <summary>Where the bridge stands to give to something, and which end of its belt does: 1 or -1.</summary>
    public static (double along, int side) GivesFrom(double along, double across) => (Math.Clamp(along, -AlongMost, AlongMost), across < 0 ? -1 : 1);

    /// <summary>Where a piece on the belt is after a share of its way: from the wheel, by the crusher if there is one, to the end that gives.</summary>
    /// <returns>Its place across the yard, and whether it has been through the crusher.</returns>
    public static (double across, bool crushed) OnBelt(double wheel, double? crusher, double end, double share)
    {
        double first = crusher is { } by ? Math.Abs(by - wheel) : 0, all = first + Math.Abs(end - (crusher ?? wheel)), gone = Math.Clamp(share, 0, 1) * all;
        if (crusher is not { } at || gone >= first) return (Toward(crusher ?? wheel, end, gone - first), crusher != null);
        return (Toward(wheel, at, gone), false);
    }

    static double Toward(double from, double to, double by) => from + Math.Sign(to - from) * Math.Min(Math.Abs(to - from), Math.Max(0, by));
}
