using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>The figures of a treaty that limits launchers (Framework 0.981.0; WM15 to WM19 in docs/development/strategic-submarine-world.md). Every one authored [A].</summary>
public sealed class LauncherLimitFigures
{
    /// <summary>The days a side has, from the signing, to seal or take down what it holds over the number.</summary>
    public float comeDownDays = 15f;
    /// <summary>The trust a proposal needs more for each launcher the number leaves room to add.</summary>
    public float trustPerLauncherMore = 2f;
    /// <summary>The most room to add that is worth asking for.</summary>
    public int mostMore = 8;
    /// <summary>A builder's work on one bay, sealing it or opening it again, and the Construction skill it takes.</summary>
    public float bayWork = 8000f;
    public int baySkill = 6;

    public string? Error() => comeDownDays < 0f || trustPerLauncherMore < 0f || mostMore < 0 ? "comeDownDays, trustPerLauncherMore and mostMore cannot be below 0"
        : bayWork <= 0f || baySkill is < 0 or > 20 ? "bayWork must be above 0, and baySkill 0 to 20" : null;
}

/// <summary>What a partner makes of the launchers it knows of.</summary>
public enum LimitVerdict
{
    /// <summary>Nothing is wrong, or it is not yet due.</summary>
    Holds,
    /// <summary>It counts too many from what it saw at different times, and the true count is within the number: shown that, it is satisfied.</summary>
    Miscounted,
    /// <summary>More than the number, and truly so.</summary>
    Broken,
}

/// <summary>
/// A treaty that limits launchers, game-free (Framework 0.981.0; WM15 to WM19). What counts is every bay that can take a strike missile, loaded or not, unless it is sealed. No
/// dice: a breach is a count, a bay opened in silence, a roof or a blinded camera, each of them something the other side saw.
/// </summary>
public static class LauncherLimitRule
{
    /// <summary>
    /// The numbers worth proposing, the least first: from none to a little more than is held now. A side that holds many is offered steps, never the number it holds left
    /// out.
    /// </summary>
    public static List<int> Offers(int held, LauncherLimitFigures f)
    {
        held = Math.Max(0, held);
        int step = Math.Max(1, (held + 15) / 16);
        var offers = new List<int>();
        for (int limit = held % step; limit <= held + f.mostMore; limit += step) offers.Add(limit);
        if (offers.Count == 0 || offers[0] != 0) offers.Insert(0, 0);
        return offers;
    }

    /// <summary>The trust a number needs over the treaty's own line: nothing for the number held or fewer, and so much for each more.</summary>
    public static float TrustExtra(int limit, int held, LauncherLimitFigures f) => Math.Max(0, limit - Math.Max(0, held)) * f.trustPerLauncherMore;

    /// <summary>From when more than the number is a breach: at once where no more are held, else once the days to come down have run.</summary>
    public static int DueFrom(int now, int limit, int held, int comeDownTicks) => held <= limit ? now : now + Math.Max(0, comeDownTicks);

    /// <summary>What a partner makes of the <paramref name="known"/> launchers it counts, where <paramref name="held"/> truly stand.</summary>
    public static LimitVerdict Judge(int known, int held, int limit, int now, int dueFrom) =>
        now < dueFrom || known <= limit ? LimitVerdict.Holds : held <= limit ? LimitVerdict.Miscounted : LimitVerdict.Broken;

    /// <summary>
    /// Whether a roof built since the signing hides a thing from above: too little of it lies open now, and enough would without the new roof.
    /// <paramref name="openShare"/> is the share that must lie open for a camera to make it out.
    /// </summary>
    public static bool HiddenByNewRoof(int cells, int openNow, int underNewRoof, float openShare) =>
        cells > 0 && underNewRoof > 0 && openNow <= cells * openShare && openNow + underNewRoof > cells * openShare;

    // ---- The roofs that stood at the signing, a bit a cell ----

    public static byte[] NewMarks(int cells) => new byte[(Math.Max(0, cells) + 7) / 8];

    public static void Mark(byte[] marks, int cell) => marks[cell >> 3] |= (byte)(1 << (cell & 7));

    /// <summary>Whether a cell is marked; one outside the marks is not.</summary>
    public static bool Marked(byte[] marks, int cell) => cell >= 0 && cell >> 3 < marks.Length && (marks[cell >> 3] & 1 << (cell & 7)) != 0;
}
