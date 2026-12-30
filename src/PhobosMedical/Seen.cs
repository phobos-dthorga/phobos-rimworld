using System.Collections.Generic;
using Phobos.Framework.Debug;
using Verse;

namespace Phobos.Medical;

/// <summary>
/// D'thorga Medical's "seen in play" notes for testing: a shell over D'thorga Framework's <see cref="SeenNotes"/>, which holds every rule a
/// note follows (Framework 0.475.0; docs/development/ui-kit-2026-12-06.md). Behind the Framework's setting, off by default; each key is
/// tied to test rows by config/test-evidence.json, and tests/test_test_evidence.py holds the two to each other.
/// </summary>
public static class Seen
{
    static readonly SeenNotes Notes = new("D'thorga Medical", MedicalMod.ModVersion);

    /// <summary>Whether notes are being taken: check it before building a note's key at the call.</summary>
    public static bool On => Notes.On;

    /// <summary>Whether this note would be written now: check it before building a note's text or figures at the call.</summary>
    public static bool Wants(string key, Thing? on = null, string? variant = null) => Notes.Wants(key, on, variant);

    /// <summary>Notes a feature seen working, with the thing it was seen on, which case and its figures.</summary>
    public static void Note(string key, Thing? on = null, string? what = null, string? variant = null,
        IReadOnlyList<KeyValuePair<string, double>>? values = null) => Notes.Note(key, on, what, variant, values);

    /// <summary>Whether this result would be written now: one that did not hold always is.</summary>
    public static bool WantsResult(string key, bool held, Thing? on = null, string? variant = null) => Notes.WantsResult(key, held, on, variant);

    /// <summary>Notes how something the code can check turned out; one that did not hold takes an accepted test row back.</summary>
    public static void Result(string key, bool held, Thing? on = null, string? what = null, string? variant = null,
        IReadOnlyList<KeyValuePair<string, double>>? values = null) => Notes.Result(key, held, on, what, variant, values);

    /// <summary>A finish action for every job of ours that goes to a patient: notes care that gave way to someone carrying them (Medical 0.18.0).</summary>
    public static void WhenFieldCareGaveWay(Verse.AI.JobDriver driver, System.Func<Pawn?> patient) =>
        driver.AddFinishAction(condition =>
        {
            if (condition != Verse.AI.JobCondition.Succeeded && patient() is { } lifted && Phobos.Framework.Health.FieldCare.BeingCarried(lifted))
            {
                Seen.Note("medical.field-care-gave-way", lifted, driver.job.def.label);
            }
        });
}
