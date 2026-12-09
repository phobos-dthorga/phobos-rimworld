using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// Asking for a restart after choices that take effect only when the game next starts (Framework, round two of the setup wizard, 10 Dec
/// 2026; the settings window and the wizard each had a copy). At the main menu it offers to restart now; in a game it only says so, as the
/// player may want to save first.
/// </summary>
public static class KitRestart
{
    /// <summary>Asks, naming each setting by the label given. Nothing happens for an empty list.</summary>
    public static void Ask(IEnumerable<string> labels)
    {
        List<string> names = labels.Distinct().ToList();
        if (names.Count == 0 || Find.WindowStack == null) return;
        NamedArgument settings = string.Join("\n", names.Select(label => "  - " + label)).Named("SETTINGS");
        if (Current.ProgramState == ProgramState.Entry)
            Find.WindowStack.Add(new Dialog_MessageBox("PhobosKit_RestartAtMenu".Translate(settings), "PhobosKit_RestartNow".Translate(), GenCommandLine.Restart,
                "PhobosKit_RestartLater".Translate()));
        else Find.WindowStack.Add(new Dialog_MessageBox("PhobosKit_RestartInGame".Translate(settings)));
    }
}
