using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What one named check says (LC33 in docs/development/launch-control.md).</summary>
public enum LampState
{
    /// <summary>The check is passed.</summary>
    Good,
    /// <summary>Held back for now, and expected to pass by itself.</summary>
    Waiting,
    /// <summary>The check is refused.</summary>
    Bad,
    /// <summary>Nothing works this check out yet, so it is never shown as passed.</summary>
    NotModelled,
}

/// <summary>Where one lamp stands in a row of them: how far in, and on which line.</summary>
public readonly record struct LampPlace(float X, int Line);

/// <summary>
/// The sums of a row of lamps (LC33, Framework 0.843.0): which one to speak of, how bad they are together, and how they fall on lines. The
/// order the caller gave is the order the checks are asked in, so the first bad one is the one that would refuse first. Game-free, with tests.
/// </summary>
public static class LampRule
{
    /// <summary>The first of <paramref name="states"/> that is <paramref name="wanted"/>, or -1.</summary>
    public static int First(IReadOnlyList<LampState> states, LampState wanted)
    {
        for (int i = 0; i < states.Count; i++)
            if (states[i] == wanted) return i;
        return -1;
    }

    /// <summary>The first bad one, or -1.</summary>
    public static int FirstBad(IReadOnlyList<LampState> states) => First(states, LampState.Bad);

    /// <summary>The one to put in words: the first bad one, else the first waiting, else the first nothing works out; -1 when all are good.</summary>
    public static int ToSay(IReadOnlyList<LampState> states)
    {
        int bad = FirstBad(states);
        if (bad >= 0) return bad;
        int waiting = First(states, LampState.Waiting);
        return waiting >= 0 ? waiting : First(states, LampState.NotModelled);
    }

    /// <summary>What they come to together: bad, then waiting, then not modelled, and good only when every one is. No checks at all is not modelled.</summary>
    public static LampState Worst(IReadOnlyList<LampState> states)
    {
        if (states.Count == 0) return LampState.NotModelled;
        int say = ToSay(states);
        return say < 0 ? LampState.Good : states[say];
    }

    /// <summary>
    /// Lays lamps <paramref name="widths"/> wide from the left, going on to a new line where one would run over <paramref name="room"/>, and
    /// then the words (<paramref name="words"/> wide, 0 for none): beside the last lamp where they fit whole, else on a line of their own.
    /// Fills <paramref name="places"/>; returns where the words go and how many lines there are.
    /// </summary>
    public static (LampPlace Words, int Lines) Lay(IReadOnlyList<float> widths, float room, float gap, float words, List<LampPlace> places)
    {
        places.Clear();
        float x = 0f;
        int line = 0;
        for (int i = 0; i < widths.Count; i++)
        {
            if (x > 0f && x + widths[i] > room)
            {
                x = 0f;
                line++;
            }
            places.Add(new LampPlace(x, line));
            x += widths[i] + gap;
        }
        if (words <= 0f) return (new LampPlace(x, line), widths.Count == 0 ? 0 : line + 1);
        if (x > 0f && x + words > room)
        {
            x = 0f;
            line++;
        }
        return (new LampPlace(x, line), line + 1);
    }
}
