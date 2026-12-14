using Phobos.Framework.MainMenu;
using Verse;

namespace Phobos.Framework.Setup;

/// <summary>The setup wizard's place in the main menu queue (Framework 0.692.0; its Def, PhobosMainMenu_SetupWizard, is first, at 100).</summary>
public sealed class SetupWizardMenuWindow : MainMenuWindowWorker
{
    public override Window? MakeIfDue() => SetupWizard.MakeIfDue();
}
