using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Guide;

/// <summary>The guide's key (Framework 0.718.0; docs/development/in-game-guide.md, IG6).</summary>
[DefOf]
public static class GuideDefOf
{
    public static KeyBindingDef PhobosGuide_Open = null!;
    public static MainButtonDef PhobosGuide_Button = null!;

    static GuideDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GuideDefOf));
}

/// <summary>
/// Listens for the guide's key while a game is running, and opens the page of what is selected (Framework 0.718.0). Once for the
/// player, it says that the guide is there (0.870.0, IG20). Saves nothing: the game makes it afresh for every colony, old saves included.
/// </summary>
public sealed class GameComponent_PhobosGuide : GameComponent
{
    public GameComponent_PhobosGuide(Game game)
    {
    }

    /// <summary>Whether the one message still waits to be said: read as a colony starts or loads, and never again once said.</summary>
    bool toSay;

    public override void FinalizeInit()
    {
        toSay = ModGuide.SayOnceWaiting;
        GuideLessons.ColonyReady();
        (GuideDefOf.PhobosGuide_Button.Worker as MainButtonWorker_PhobosGuide)?.RefreshWords();
    }

    public override void GameComponentUpdate() => GuideLessons.Update();

    public override void GameComponentOnGUI()
    {
        // Said once the colony is on the screen and nothing holds the game paused over it, such as the opening letter, so it is not missed.
        if (toSay && Event.current.type == EventType.Repaint && Find.CurrentMap != null && !Find.WindowStack.WindowsForcePause)
        {
            toSay = false;
            ModGuide.SayOnce();
        }
        if (Event.current.type != EventType.KeyDown || !GuideDefOf.PhobosGuide_Open.KeyDownEvent) return;
        Event.current.Use();
        ModGuide.OpenForSelection();
    }
}
