using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Guide;

/// <summary>The guide's key (Framework 0.718.0; docs/development/in-game-guide.md, IG6).</summary>
[DefOf]
public static class GuideDefOf
{
    public static KeyBindingDef PhobosGuide_Open = null!;

    static GuideDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GuideDefOf));
}

/// <summary>
/// Listens for the guide's key while a game is running, and opens the page of what is selected (Framework 0.718.0). Holds nothing and saves
/// nothing: the game makes it afresh for every colony, old saves included.
/// </summary>
public sealed class GameComponent_PhobosGuide : GameComponent
{
    public GameComponent_PhobosGuide(Game game)
    {
    }

    public override void GameComponentOnGUI()
    {
        if (Event.current.type != EventType.KeyDown || !GuideDefOf.PhobosGuide_Open.KeyDownEvent) return;
        Event.current.Use();
        ModGuide.OpenForSelection();
    }
}
