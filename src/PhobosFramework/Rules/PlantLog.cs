using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;

namespace Phobos.Framework.Rules;

/// <summary>
/// What has happened to a plant (Framework 0.427.0; docs/development/building-systems.md, BS8): which reading came into which stage and which part was mended, with
/// when. Kept by name, not in words, so it reads in the player's language whatever it was written in, and a line for a thing the plant no longer has is passed over.
/// The newest first. Since Framework 0.625.0 its lines are kept by the one machine log (<see cref="MachineLog{TLine}"/>, MS10), and saved as before. Game-free.
/// </summary>
public sealed class PlantLog
{
    /// <summary>As many as are kept.</summary>
    public const int Most = 40;

    public readonly struct Line : IMachineLogLine<Line>
    {
        public int Tick { get; }
        /// <summary>A reading and its stage's number, or a part with a stage of -1: it was mended.</summary>
        public readonly string Key;
        public readonly int Stage;

        public Line(int tick, string key, int stage) => (Tick, Key, Stage) = (tick, key, stage);

        public bool Same(Line other) => Key == other.Key && Stage == other.Stage;
    }

    readonly MachineLog<Line> log = new(Most);
    readonly NewestFirst newest;

    public PlantLog() => newest = new NewestFirst(log);

    /// <summary>The lines, the newest first.</summary>
    public IReadOnlyList<Line> Lines => newest;

    public void Add(int tick, string key, int stage) => log.Record(new Line(tick, key, stage), tick);

    public List<string> Write()
    {
        var written = new List<string>(log.Count);
        foreach (Line line in newest) written.Add(FormattableString.Invariant($"{line.Tick} {line.Key} {line.Stage}"));
        return written;
    }

    public void Read(IReadOnlyList<string> written)
    {
        var read = new List<Line>();
        foreach (string line in written)
        {
            string[] words = (line ?? "").Split(' ');
            if (read.Count < Most && words.Length == 3 && int.TryParse(words[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int tick)
                && int.TryParse(words[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int stage)) read.Add(new Line(tick, words[1], stage));
        }
        // Saved newest first; the machine log keeps the oldest first.
        read.Reverse();
        log.Load(read);
    }

    /// <summary>The machine log's lines read the other way round, without copying them.</summary>
    sealed class NewestFirst : IReadOnlyList<Line>
    {
        readonly MachineLog<Line> log;

        public NewestFirst(MachineLog<Line> log) => this.log = log;

        public int Count => log.Count;

        public Line this[int index] => log.Lines[log.Count - 1 - index];

        public IEnumerator<Line> GetEnumerator()
        {
            for (int i = log.Count - 1; i >= 0; i--) yield return log.Lines[i];
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
