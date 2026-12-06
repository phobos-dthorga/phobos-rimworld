using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>Where one band runs: its top at the left column, its top at the right, and how thick it is.</summary>
public readonly record struct BandPlace(double LeftY, double RightY, double Thick);

/// <summary>Where everything in a banded picture stands: each column's boxes (top and height), and each band.</summary>
public sealed record BandLayout(double[] LeftTop, double[] LeftHigh, double[] RightTop, double[] RightHigh, BandPlace[] Bands);

/// <summary>
/// A picture of two columns joined by bands (Framework 0.513.0; docs/development/radio-mail-answers.md, MA65 and MA66): each band as thick as its size, each box as tall as the
/// bands that leave or reach it, the boxes of a column stacked with a gap between, and a column's bands stacked in its boxes in the order of the other column. Game-free, with
/// tests; the kit's bands picture draws by it.
/// </summary>
public static class BandLayoutRule
{
    /// <summary>
    /// Lays out <paramref name="left"/> and <paramref name="right"/> boxes joined by <paramref name="bands"/> (left box, right box, size) in <paramref name="height"/>, a
    /// <paramref name="gap"/> between boxes. A band of no size, or naming a box that is not there, has no thickness.
    /// </summary>
    public static BandLayout Lay(int left, int right, IReadOnlyList<(int Left, int Right, double Size)> bands, double height, double gap)
    {
        var leftSum = new double[left];
        var rightSum = new double[right];
        double total = 0;
        foreach ((int l, int r, double size) in bands)
        {
            if (!Valid(l, r, left, right) || size <= 0) continue;
            leftSum[l] += size;
            rightSum[r] += size;
            total += size;
        }
        int most = Math.Max(left, right);
        double scale = total <= 0 ? 0 : Math.Max(0, height - gap * Math.Max(0, most - 1)) / total;
        double[] leftTop = Stack(leftSum, scale, gap), rightTop = Stack(rightSum, scale, gap);
        var leftHigh = Array.ConvertAll(leftSum, sum => sum * scale);
        var rightHigh = Array.ConvertAll(rightSum, sum => sum * scale);

        var places = new BandPlace[bands.Count];
        var order = new List<int>(bands.Count);
        for (int i = 0; i < bands.Count; i++) order.Add(i);
        // At the left, a box's bands in the order of the right boxes they reach; at the right, in the order of the left boxes they leave.
        var leftAt = (double[])leftTop.Clone();
        order.Sort((a, b) => bands[a].Left != bands[b].Left ? bands[a].Left.CompareTo(bands[b].Left) : bands[a].Right.CompareTo(bands[b].Right));
        var leftY = new double[bands.Count];
        foreach (int i in order)
        {
            if (!Valid(bands[i].Left, bands[i].Right, left, right) || bands[i].Size <= 0) continue;
            leftY[i] = leftAt[bands[i].Left];
            leftAt[bands[i].Left] += bands[i].Size * scale;
        }
        var rightAt = (double[])rightTop.Clone();
        order.Sort((a, b) => bands[a].Right != bands[b].Right ? bands[a].Right.CompareTo(bands[b].Right) : bands[a].Left.CompareTo(bands[b].Left));
        foreach (int i in order)
        {
            if (!Valid(bands[i].Left, bands[i].Right, left, right) || bands[i].Size <= 0) continue;
            places[i] = new BandPlace(leftY[i], rightAt[bands[i].Right], bands[i].Size * scale);
            rightAt[bands[i].Right] += bands[i].Size * scale;
        }
        return new BandLayout(leftTop, leftHigh, rightTop, rightHigh, places);
    }

    static bool Valid(int l, int r, int left, int right) => l >= 0 && l < left && r >= 0 && r < right;

    static double[] Stack(double[] sums, double scale, double gap)
    {
        var tops = new double[sums.Length];
        double y = 0;
        for (int i = 0; i < sums.Length; i++)
        {
            tops[i] = y;
            y += sums[i] * scale + gap;
        }
        return tops;
    }
}
