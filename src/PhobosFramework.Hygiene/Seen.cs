using Phobos.Framework.Debug;
using Verse;

namespace Phobos.Framework.Hygiene;

/// <summary>
/// The Dubs Bad Hygiene tie-in's "seen in play" notes for testing (<see cref="SeenInPlay"/>, behind its setting, off by default). Each key is
/// tied to test rows by config/test-evidence.json in the repository; tests/test_test_evidence.py holds the two to each other.
/// </summary>
static class Seen
{
    /// <summary>Whether this note would be written now: check it before building a note's text.</summary>
    public static bool Wants(string key, Thing? on = null, string? variant = null) => SeenInPlay.Wants(key, variant, on);

    /// <summary>Notes a feature seen working, with what it was seen on, what was seen, and which case of the feature it was.</summary>
    public static void Note(string key, Thing? on = null, string? what = null, string? variant = null)
    {
        if (!SeenInPlay.Wants(key, variant, on)) return;
        string? detail = on == null ? what : what == null ? on.LabelShort : on.LabelShort + ": " + what;
        SeenInPlay.Note("D'thorga Framework", FrameworkMod.ModVersion, key, detail, on, variant);
    }
}
