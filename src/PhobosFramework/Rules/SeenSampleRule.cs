using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// Which "seen in play" notes need only a sample (Framework 0.863.0; docs/development/companion-speed.md, SP19; the owner's card sp-seen-log).
/// A note is written once a session for each thing, so in a colony of hundreds of machines a few keys wrote three in four of a million notes.
/// For a key named here a session notes the first <see cref="PerSession"/> things of each case and no more: every session still writes, so the
/// days, the saves, the versions and several things are all there, and only the true number of things is lost.
/// <b>Never name a key whose test rows expect figures, or that an order rule reads</b>: the note left out could be the fault, or the one whose
/// absence looks like a fault. tests/test_test_evidence.py refuses it. Game-free.
/// </summary>
public static class SeenSampleRule
{
    /// <summary>Things noted a session for each case of a sampled key: an authored value, as many as a row needs to count as seen often.</summary>
    public const int PerSession = 10;

    /// <summary>The sampled keys: the three that were most of the owner's notes on 23 Dec 2026.</summary>
    static readonly HashSet<string> Keys = new(StringComparer.Ordinal)
    {
        "framework.standby.idle",
        "framework.standby.woke",
        "radio.machine-noise",
    };

    /// <summary>Whether a session needs only a sample of this key's notes.</summary>
    public static bool Sampled(string key) => Keys.Contains(key);

    /// <summary>Whether a session has noted enough things of one case of a sampled key.</summary>
    public static bool Enough(int noted) => noted >= PerSession;
}
