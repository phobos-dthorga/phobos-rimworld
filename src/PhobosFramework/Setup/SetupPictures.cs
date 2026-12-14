using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Setup;

/// <summary>
/// The setup wizard's picture run (Framework 0.579.0; the wizard record's "pictures of each step", for the owner to look at without
/// playing): started with <c>-dthorga-setup-pictures=FOLDER</c>, the game waits at the main menu, opens the whole wizard as the settings
/// window's button does, saves each step as FOLDER/NN-KEY.png, writes FOLDER/pictures.json, and quits. It closes the wizard without
/// Finish or Skip and puts back every setting the play style moved, so the owner's settings and what the wizard counts as seen are left
/// as they were. A step taller than the window shows its top part only. Started without the argument, it does nothing.
/// </summary>
[StaticConstructorOnStartup]
public static class SetupPictures
{
    /// <summary>The command-line argument that starts the run: its value is the folder the pictures go to.</summary>
    public const string Argument = "dthorga-setup-pictures";

    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Setup");

    static SetupPictures()
    {
        if (!GenCommandLine.TryGetCommandLineArg(Argument, out string folder) || folder.NullOrEmpty()) return;
        Find.Root.StartCoroutine(Run(folder));
    }

    static IEnumerator Run(string folder)
    {
        yield return KitPictures.SettleAtMainMenu();
        // The wizard may have opened by itself at start-up: close it the same quiet way, so only ours is on screen.
        foreach (Window open in Find.WindowStack.Windows.ToArray())
        {
            if (open is not Dialog_PhobosSetup shown) continue;
            shown.Session.Discard();
            shown.Close(doCloseSound: false);
        }
        yield return null;

        Directory.CreateDirectory(folder);
        var wizard = new Dialog_PhobosSetup(new SetupSession(everything: true));
        Find.WindowStack.Add(wizard);
        var taken = new List<string>();
        try
        {
            List<string> keys = wizard.StepKeys();
            for (int i = 0; i < keys.Count; i++)
            {
                wizard.ShowStep(i);
                yield return null;
                yield return null;
                yield return new WaitForEndOfFrame();
                yield return new WaitForEndOfFrame(); // two: see KitPictures.Save
                string name = (i + 1).ToString("00") + "-" + Safe(keys[i]);
                try
                {
                    KitPictures.Save(wizard.windowRect, Path.Combine(folder, name + ".png"));
                    taken.Add(name);
                }
                catch (Exception e)
                {
                    Logger.Error("The setup wizard's picture of step \"" + keys[i] + "\" could not be saved.", e);
                }
            }
        }
        finally
        {
            wizard.Session.Discard();
            wizard.Close(doCloseSound: false);
        }
        File.WriteAllText(Path.Combine(folder, "pictures.json"),
            "{\n  \"taken\": " + GameRunRule.Quote(DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")) + ",\n  \"framework\": " +
            GameRunRule.Quote(BuiltVersionRule.Of(typeof(SetupPictures).Assembly)) + ",\n  \"pieces\": " + GameRunRule.List(taken) + "\n}\n");
        Logger.Info("The setup wizard's pictures are saved in " + folder + ".");
        Root.Shutdown();
    }

    /// <summary>A step's key as a file name: a topic's key carries its defName after a prefix.</summary>
    static string Safe(string key)
    {
        char[] chars = key.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
            if (!char.IsLetterOrDigit(chars[i]) && chars[i] != '-' && chars[i] != '_') chars[i] = '_';
        return new string(chars);
    }
}
