using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.Setup;
using RimWorld;
using Verse;

namespace Phobos.Triage;

/// <summary>
/// A setup question's answers as presets at the top of a settings page (Medical 0.62.0, slice wz-s4; the owner's card of 31 Dec 2026,
/// "Four presets"): the wizard and the settings window offer the same answers, written once, in the question's Def. Each setting an answer
/// sets keeps its own row below. Medical's own until a second mod wants it; then it goes to the Framework's Setup folder as it is.
/// </summary>
public static class SetupPresets
{
    /// <summary>Draws the question as a choice, with what the answer held now means under it. Nothing is drawn for a question that is not there
    /// or has fewer than two answers whose settings are.</summary>
    public static void Draw(SettingsList list, string questionName)
    {
        if (DefDatabase<PhobosSetupQuestionDef>.GetNamedSilentFail(questionName) is not { } question) return;
        List<SetupChoice> offered = SetupWizard.ChoicesOf(question);
        if (offered.Count < 2) return;
        int at = SetupRule.MatchingPreset(offered.Select(Values).ToList(), id => SetupSettings.Get(id)?.Current);
        string held = at >= 0 ? offered[at].Key : "";
        string chosen = held;
        // The answer a reset of the page comes to: the one every setting's default makes.
        int usual = SetupRule.MatchingPreset(offered.Select(Values).ToList(), id => SetupSettings.Get(id)?.Default);
        if (list.Radio(question.LabelCap, ref chosen, usual >= 0 ? offered[usual].Key : held, offered.Select(c => c.Key), key => Of(offered, key)?.Label ?? key,
                key => Of(offered, key)?.Description, question.description) && Of(offered, chosen) is { } choice)
            Choose(question, choice, ask: held == "" && !list.Resetting);
        list.Note(at >= 0 ? offered[at].Description ?? "" : "PhobosTriage_PresetOwnMix".Translate().ToString());
    }

    /// <summary>Sets what the answer sets. A mix of the player's own is only given up once they have said so, with how many settings change.</summary>
    static void Choose(PhobosSetupQuestionDef question, SetupChoice choice, bool ask)
    {
        void Set()
        {
            foreach ((SetupSetting setting, string value) in choice.Sets) setting.Set(value);
            Medical.Seen.Note("medical.doctor-presets", null, choice.Key);
        }

        int changes = choice.Sets.Count(s => !string.Equals(s.Setting.Current, s.Value, StringComparison.OrdinalIgnoreCase));
        if (!ask || changes == 0) Set();
        else Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosTriage_PresetReplacesMix".Translate(choice.Label.Named("PRESET"), changes.Named("COUNT")), Set));
    }

    static IReadOnlyList<(string, string)> Values(SetupChoice choice) => choice.Sets.Select(s => (s.Setting.Id, s.Value)).ToList();

    static SetupChoice? Of(List<SetupChoice> offered, string key) => offered.FirstOrDefault(c => c.Key == key);
}
