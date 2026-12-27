using System.Collections.Generic;
using UnityEngine;

namespace Phobos.Framework.Kit;

/// <summary>
/// Figures that move to where they are going instead of jumping there (Framework 0.910.0): a dial that sweeps up as its window opens, and swings
/// to a part's figures as the pointer comes to it. One per window or tab, held in a field, each figure by a name of the caller's own. It
/// goes by real time, so it moves while the game is paused, and settles in about a third of a second. Only what is drawn moves: the words
/// beside it say the true figure at once. Never saved. Promised from Framework 0.910.0.
/// </summary>
public sealed class KitEase
{
    /// <summary>How long it takes to cover two thirds of what is left, in seconds [A].</summary>
    const float Pace = 0.09f;
    /// <summary>Closer than this it is there.</summary>
    const float Near = 0.002f;
    /// <summary>The longest step one frame may take: a frame that took longer moves no further than this would.</summary>
    const float LongestFrame = 0.1f;

    readonly Dictionary<string, float> shown = new();
    int frame = -1;
    float step;

    /// <summary>Where the figure called <paramref name="name"/> is drawn now, on its way to <paramref name="target"/>. A new one starts from <paramref name="from"/>.</summary>
    public float To(string name, float target, float from = 0f)
    {
        if (float.IsNaN(target))
        {
            shown.Remove(name);
            return target;
        }
        if (!shown.TryGetValue(name, out float at)) at = from;
        if (Event.current.type != EventType.Repaint) return at;
        if (frame != Time.frameCount)
        {
            frame = Time.frameCount;
            step = 1f - Mathf.Exp(-Mathf.Min(Time.unscaledDeltaTime, LongestFrame) / Pace);
        }
        at += (target - at) * step;
        if (Mathf.Abs(target - at) < Near) at = target;
        shown[name] = at;
        return at;
    }

    /// <summary>Forgets every figure, so each starts again: for a tab that has gone to another thing.</summary>
    public void Clear() => shown.Clear();
}
