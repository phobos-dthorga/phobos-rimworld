using System;
using System.Collections.Generic;
using System.Globalization;

namespace Phobos.Framework.Rules;

/// <summary>
/// What has happened to a plant (Framework 0.427.0; docs/development/building-systems.md, BS8): which reading came into which stage and which part was mended, with
/// when. Kept by name, not in words, so it reads in the player's language whatever it was written in, and a line for a thing the plant no longer has is passed over.
/// The newest first. Game-free.
/// </summary>
public sealed class PlantLog
{
    /// <summary>As many as are kept.</summary>
    public const int Most = 40;

    public readonly struct Line
    {
        public readonly int Tick;
        /// <summary>A reading and its stage's number, or a part with a stage of -1: it was mended.</summary>
        public readonly string Key;
        public readonly int Stage;

        public Line(int tick, string key, int stage) => (Tick, Key, Stage) = (tick, key, stage);
    }

    readonly List<Line> lines = new();

    public IReadOnlyList<Line> Lines => lines;

    public void Add(int tick, string key, int stage)
    {
        lines.Insert(0, new Line(tick, key, stage));
        if (lines.Count > Most) lines.RemoveAt(Most);
    }

    public List<string> Write()
    {
        var written = new List<string>(lines.Count);
        foreach (Line line in lines) written.Add(FormattableString.Invariant($"{line.Tick} {line.Key} {line.Stage}"));
        return written;
    }

    public void Read(IReadOnlyList<string> written)
    {
        lines.Clear();
        foreach (string line in written)
        {
            string[] words = (line ?? "").Split(' ');
            if (lines.Count < Most && words.Length == 3 && int.TryParse(words[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int tick)
                && int.TryParse(words[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int stage)) lines.Add(new Line(tick, words[1], stage));
        }
    }
}
