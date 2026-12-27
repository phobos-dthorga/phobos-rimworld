using System.Collections.Generic;
using Phobos.Framework.Debug;
using Verse;

namespace Phobos.VehiclePatches;

/// <summary>
/// D'thorga Patches' Harrier part's "seen in play" notes for testing: a shell over D'thorga Framework's <see cref="SeenNotes"/>, which holds
/// every rule a note follows. Behind the Framework's setting, off by default; each key is tied to test rows by config/test-evidence.json,
/// and tests/test_test_evidence.py holds the two to each other.
/// </summary>
public static class Seen
{
    static readonly SeenNotes Notes = new("D'thorga Patches", PatchesPart.ModVersion);

    /// <summary>Whether this result would be written now: check it before building its text or figures at the call.</summary>
    public static bool WantsResult(string key, bool held, Thing? on = null, string? variant = null) => Notes.WantsResult(key, held, on, variant);

    /// <summary>Notes how something the code can check turned out; one that did not hold is written even after a good one.</summary>
    public static void Result(string key, bool held, Thing? on = null, string? what = null, string? variant = null,
        IReadOnlyList<KeyValuePair<string, double>>? values = null) => Notes.Result(key, held, on, what, variant, values);
}
