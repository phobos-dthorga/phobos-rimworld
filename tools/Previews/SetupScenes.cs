using System.Collections.Generic;
using System.IO;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Setup;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using Verse;

namespace Phobos.Previews;

/// <summary>
/// The setup wizard, with every mod's cards and questions as they ship. The settings are stand-ins made from the answers themselves, each
/// at its question's recommended value, so a name shown under "Show each setting" is its ID and not its words.
/// </summary>
public sealed class SetupScenes : IScenes
{
    public void Add(SceneList scenes)
    {
        DefFiles.Read(Directory.GetFiles(Path.Combine(scenes.Root, "mods"), "Setup*.xml", SearchOption.AllDirectories)
            .Where(f => !f.Contains("SetupTieIns") && f.Contains("Defs")).OrderBy(f => f.Contains("SetupTopics") ? 0 : 1).ToArray());
        DefFiles.Read(Path.Combine(scenes.Root, "mods/PhobosFramework/Common/Defs/Phobos/Framework/Guide.xml"));  // The last step names the guide's key.
        scenes.Window("setup-style", "The setup wizard: how you like to play, and how much to choose", () => At("style"));
        scenes.Window("setup-short", "The same, the short way: raids and war", () => At("topic:PhobosSetupTopic_Raids"));
        scenes.Window("setup-full", "The same, every question: raids and war", () => At("topic:PhobosSetupTopic_Raids", full: true));
        scenes.Window("setup-fire", "The same, every question: fire, gas and radiation", () => At("topic:PhobosSetupTopic_Fire", full: true));
        scenes.Window("setup-review", "The same, the last step on the short way", () => At("review"));
    }

    static Dialog_PhobosSetup At(string step, bool full = false)
    {
        foreach (PhobosSetupQuestionDef question in DefDatabase<PhobosSetupQuestionDef>.AllDefsListForReading) Register(question);
        var session = new SetupSession(everything: true);
        session.SetFull(full);
        var wizard = new Dialog_PhobosSetup(session);
        Inside.Call(wizard, "ShowStep", ((List<string>)Inside.Call(wizard, "StepKeys")).IndexOf(step));
        return wizard;
    }

    static void Register(PhobosSetupQuestionDef question)
    {
        if (question.setting is { } one)
        {
            if (SetupSettings.Get(one) == null) Tick(one, question.gentle != "true" && question.harsh != "true");
            return;
        }
        SetupAnswer start = question.answers.FirstOrDefault(a => a.recommended) ?? question.answers[0];
        foreach (string id in question.answers.SelectMany(a => a.sets).Select(s => s.setting).Distinct())
        {
            if (SetupSettings.Get(id) != null) continue;
            string value = start.sets.First(s => s.setting == id).value;
            string[] options = question.answers.SelectMany(a => a.sets).Where(s => s.setting == id).Select(s => s.value).Distinct().ToArray();
            SetupSettings.Choice(id, null!, () => id, null, () => value, v => value = v, value, options, v => v);
        }
    }

    static void Tick(string id, bool on)
    {
        bool value = on;
        SetupSettings.Tick(id, null!, () => id, null, () => value, v => value = v, on);
    }
}
