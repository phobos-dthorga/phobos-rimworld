using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Phobos.Framework.Rules;

/// <summary>
/// A plant's state as lines of text for a save (Framework 0.423.0): what each vessel holds and how hot it is, each part's health, each control's option,
/// which fires burn, how far a batch has come and how fouled it is. Everything is named, never numbered, so a plant whose blueprint has changed since keeps all it still knows: a vessel, part or
/// substance that is gone is passed over, and a new one stays as it was made. Game-free.
/// </summary>
public static class PlantRecord
{
    const string VesselLine = "vessel", PartLine = "part", ControlLine = "control", FireLine = "fire", BatchLine = "batch", MadeLine = "made", FoulingLine = "fouling",
        Kelvin = "kelvin", Activity = "activity";

    public static List<string> Write(PlantRun run)
    {
        var lines = new List<string>();
        foreach (ProcessVessel vessel in run.Plant.Vessels)
        {
            var line = new StringBuilder(VesselLine).Append(' ').Append(vessel.Key);
            Add(line, Kelvin, vessel.Kelvin);
            if (vessel.Catalyst != null || vessel.CatalystActivity < 1) Add(line, Activity, vessel.CatalystActivity);
            for (int i = 0; i < vessel.Moles.Length; i++)
            {
                if (vessel.Moles[i] > 0) Add(line, vessel.Substances[i].Key, vessel.Moles[i]);
            }
            lines.Add(line.ToString());
        }
        for (int p = 0; p < run.Health.Length; p++)
        {
            if (run.Health[p] < 1) lines.Add(PartLine + " " + run.Spec.parts[p].key + " " + Text(run.Health[p]));
        }
        for (int c = 0; c < run.Chosen.Length; c++) lines.Add(ControlLine + " " + run.Spec.controls[c].key + " " + run.Spec.controls[c].options[run.Chosen[c]].key);
        foreach (ProcessDevice device in run.Plant.Devices)
        {
            if (device.Lit) lines.Add(FireLine + " " + device.Key);
        }
        if (run.Batch is { Now: { } step } batch) lines.Add(BatchLine + " " + step.key + " " + Text(StepRule.Share(batch.At)));
        // What is still in the works from the kind it made last, so a works washed before the save is not washed again after it (Framework 0.1072.0).
        if (run.Batch?.MadeLast is var made and not ("" or null)) lines.Add(MadeLine + " " + made);
        if (run.Runs > 0 || run.Failures > 0) lines.Add(FoulingLine + " " + Text(run.Runs) + " " + run.Failures.ToString(CultureInfo.InvariantCulture) + " " + Text(run.RunsPerDay));
        return lines;
    }

    /// <summary>Puts a saved state into a plant just made. A line it cannot read changes nothing.</summary>
    public static void Read(PlantRun run, IReadOnlyList<string> lines)
    {
        foreach (string line in lines)
        {
            string[] words = (line ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length < 2) continue;
            switch (words[0])
            {
                case VesselLine:
                    if (run.Spec.Vessel(words[1]) is var v and >= 0) Vessel(run.Plant.Vessels[v], words);
                    break;
                case PartLine:
                    if (run.Spec.Part(words[1]) is var p and >= 0 && words.Length > 2 && Number(words[2], out double health)) run.Health[p] = Math.Clamp(health, 0, 1);
                    break;
                case ControlLine:
                    if (run.Spec.Control(words[1]) is not (var c and >= 0) || words.Length < 3) break;
                    int option = run.Spec.controls[c].options.FindIndex(one => one.key == words[2]);
                    if (option >= 0) run.Chosen[c] = option;
                    break;
                case FireLine:
                    if (run.Spec.Device(words[1]) is var d and >= 0) run.Plant.Devices[d].Lit = true;
                    break;
                case FoulingLine:
                    if (words.Length > 3 && Number(words[1], out double runs) && Number(words[2], out double failures) && Number(words[3], out double pace)) run.RestoreFouling(runs, (int)failures, pace);
                    break;
                case BatchLine:
                    if (words.Length > 2 && Number(words[2], out double share)) run.Batch?.Restore(words[1], share);
                    break;
                case MadeLine:
                    run.Batch?.RestoreMadeLast(words[1]);
                    break;
            }
        }
        // A vessel found hot was started before the save, and its lining has paid for that already.
        run.NoteStarts();
        run.Tune();
    }

    static void Vessel(ProcessVessel vessel, string[] words)
    {
        Array.Clear(vessel.Moles, 0, vessel.Moles.Length);
        for (int w = 2; w + 1 < words.Length; w += 2)
        {
            if (!Number(words[w + 1], out double value)) continue;
            if (words[w] == Kelvin)
            {
                if (value > 0) vessel.Kelvin = value;
            }
            else if (words[w] == Activity) vessel.CatalystActivity = Math.Clamp(value, 0, 1);
            else
            {
                for (int i = 0; i < vessel.Moles.Length; i++)
                {
                    if (vessel.Substances[i].Key == words[w]) vessel.Moles[i] = Math.Max(0, value);
                }
            }
        }
    }

    static void Add(StringBuilder line, string name, double value) => line.Append(' ').Append(name).Append(' ').Append(Text(value));

    /// <summary>Nine figures: closer than the sums themselves are, and short in a save.</summary>
    static string Text(double value) => value.ToString("G9", CultureInfo.InvariantCulture);

    static bool Number(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && double.IsFinite(value);
}
