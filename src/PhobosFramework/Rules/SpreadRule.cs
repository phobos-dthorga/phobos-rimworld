using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// Where three labels sharing a line go, one at its left, one in its middle and one at its right, so they never run into each other
/// (Framework 0.689.1; the owner's screenshot of 15 Dec 2026, a side view's place names written over one another). Game-free: widths in,
/// places out. The three stay on one line when they fit side by side with <see cref="Gap"/> between them, the middle one as near the
/// centre as the ends allow. When they do not, the ends keep the first line and the middle goes to a second line under them, centred. An
/// end still too wide for the first line shares it with the other: each keeps what it needs up to half, and the shorter one gives the
/// longer what it leaves. A label given less room than it needs is cut, and its full text is for the caller to show as a tooltip.
/// </summary>
public static class SpreadRule
{
    /// <summary>The space kept between two labels on one line, in pixels (authored: about two characters of the tiny font).</summary>
    public const float Gap = 12f;

    /// <summary>One label's place: from <see cref="X"/>, <see cref="Width"/> wide, on line <see cref="Line"/> (0 the first);
    /// <see cref="Cut"/> when it has less room than it needs.</summary>
    public readonly record struct Place(float X, float Width, int Line, bool Cut);

    /// <summary>The three places, and how many lines they take (1 or 2).</summary>
    public readonly record struct Layout(Place Left, Place Middle, Place Right, int Lines);

    /// <summary>Sets out labels <paramref name="left"/>, <paramref name="middle"/> and <paramref name="right"/> pixels wide (0 for one
    /// with nothing to say) across a line <paramref name="width"/> wide.</summary>
    public static Layout For(float width, float left, float middle, float right)
    {
        width = Math.Max(0f, width);
        left = Math.Max(0f, left);
        middle = Math.Max(0f, middle);
        right = Math.Max(0f, right);
        int gaps = (left > 0 ? 1 : 0) + (right > 0 ? 1 : 0);
        if (middle <= 0 || left + middle + right + gaps * Gap <= width)
        {
            (Place l, Place r) = Ends(width, left, right);
            if (middle <= 0) return new Layout(l, new Place(width / 2f, 0f, 0, false), r, 1);
            // As near the centre as the two ends leave room for.
            float lowest = left > 0 ? left + Gap : 0f;
            float highest = width - middle - (right > 0 ? right + Gap : 0f);
            float x = Math.Min(Math.Max((width - middle) / 2f, lowest), highest);
            return new Layout(l, new Place(x, middle, 0, false), r, 1);
        }
        (Place a, Place b) = Ends(width, left, right);
        float wide = Math.Min(middle, width);
        return new Layout(a, new Place((width - wide) / 2f, wide, 1, middle > width), b, 2);
    }

    /// <summary>The two ends on the first line: each as wide as it needs where both fit, otherwise the room shared out.</summary>
    static (Place Left, Place Right) Ends(float width, float left, float right)
    {
        float room = left > 0 && right > 0 ? Math.Max(0f, width - Gap) : width;
        float l = left, r = right;
        if (l + r > room)
        {
            float half = room / 2f;
            if (l <= half) r = room - l;
            else if (r <= half) l = room - r;
            else l = r = half;
        }
        return (new Place(0f, l, 0, l < left), new Place(width - r, r, 0, r < right));
    }
}
