using System.Collections.Generic;
using System.Reflection;
using Verse;

namespace Phobos.Framework.Debug;

/// <summary>
/// One mod's "seen in play" notes (Framework 0.475.0; docs/development/ui-kit-2026-12-06.md): every rule a note follows, in one place, for
/// <see cref="SeenInPlay"/>. Each mod or part keeps a small static class named <c>Seen</c> that forwards to one of these, so its call sites
/// (and other assemblies naming <c>Phobos.Medical.Seen</c>) stay as they were. Before this, sixteen copies each wrote the rule, and nine
/// never passed the thing, the case or the figures on. Reads one boolean when the setting is off, before building anything.
/// Other mods may use it the same way: <c>static readonly SeenNotes Notes = new("My Mod", "1.0.0");</c>.
/// </summary>
public sealed class SeenNotes
{
    readonly string mod;
    readonly string version;

    /// <summary>Notes under a mod's name as the test list shows it, and its version.</summary>
    public SeenNotes(string mod, string version)
    {
        this.mod = mod;
        this.version = version;
    }

    /// <summary>Notes for a mod whose version is the one its assembly was built as (major.minor.patch, from its informational version:
    /// the assembly version holds only the first number), for a mod with no version constant.</summary>
    public static SeenNotes ForAssembly(string mod, Assembly assembly) => new(mod, Rules.BuiltVersionRule.Of(assembly));

    /// <summary>Whether notes are being taken: check it before building a note's key at the call.</summary>
    public bool On => SeenInPlay.On;

    /// <summary>Whether this note would be written now (on, and not yet seen this session for this key, case and thing): check it before
    /// building a note's text or figures at the call (tests/test_seen_note_cost.py).</summary>
    public bool Wants(string key, Thing? on = null, string? variant = null) => SeenInPlay.Wants(key, variant, on);

    /// <summary>Notes a feature seen working, with the thing it was seen on, which case and its figures. Returns before building anything
    /// when the note would not be written.</summary>
    public void Note(string key, Thing? on = null, string? what = null, string? variant = null,
        IReadOnlyList<KeyValuePair<string, double>>? values = null)
    {
        if (!SeenInPlay.Wants(key, variant, on)) return;
        SeenInPlay.Note(mod, version, key, Detail(on, what), on, variant, values);
    }

    /// <summary>Whether this result would be written now: one that did not hold is, even after a good one (Framework 0.877.0).</summary>
    public bool WantsResult(string key, bool held, Thing? on = null, string? variant = null) => SeenInPlay.WantsResult(key, held, variant, on);

    /// <summary>Notes how something the code can check turned out: seen working when it <paramref name="held"/>, and otherwise that it went wrong,
    /// which takes an accepted test row back (Framework 0.877.0; docs/development/accepting-tests.md, TA5). Read what it judges back from the
    /// game, never from what was just set. It is worked out at every event, so it suits what happens now and then.</summary>
    public void Result(string key, bool held, Thing? on = null, string? what = null, string? variant = null,
        IReadOnlyList<KeyValuePair<string, double>>? values = null)
    {
        if (!SeenInPlay.WantsResult(key, held, variant, on)) return;
        SeenInPlay.Note(mod, version, key, Detail(on, what), on, variant, values, !held);
    }

    /// <summary>A note's few words: the thing's short label, then what was seen, either alone when the other is missing.</summary>
    public static string? Detail(Thing? on, string? what) =>
        on == null ? what : what == null ? on.LabelShort : on.LabelShort + ": " + what;
}
