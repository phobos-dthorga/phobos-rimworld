using Phobos.Framework.MainMenu;
using Verse;

namespace Phobos.Framework.News;

/// <summary>The news's place in the main menu queue (Framework 0.692.0; its Def, PhobosMainMenu_News, at 200, after the setup wizard).</summary>
public sealed class NewsMenuWindow : MainMenuWindowWorker
{
    public override Window? MakeIfDue() => ModNews.MakeWaiting();
}
