using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// The box over a picture that is slow to come (the owner's idea, 5 Dec 2026, for the mail's map; in the kit since Framework 0.844.0, LC39 in
/// docs/development/launch-control.md): how much is done, and that pausing the game helps, while it is not paused. On trial until launch control
/// uses it (docs/modding/stability.md).
/// </summary>
public static class KitSlowBox
{
    static readonly Color Ground = new(0.05f, 0.06f, 0.08f, 0.92f);

    /// <summary>Draws it in the middle of a picture. With no words of your own it says that a map is being painted.</summary>
    /// <param name="inside">The picture.</param>
    /// <param name="done">How much is done, from 0 to 1.</param>
    /// <param name="words">What is being done and how far it is, in words, where it is not a map.</param>
    public static void Draw(Rect inside, float done, string? words = null)
    {
        string first = words ?? "PhobosKit_MapPainting".Translate(done.ToStringPercent("0").Named("SHARE")).Resolve();
        bool runs = Current.ProgramState == ProgramState.Playing && !Find.TickManager.Paused;
        string second = runs ? "PhobosKit_MapPaintingPause".Translate().Resolve() : "";
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Color.white))
        {
            float wide = Mathf.Min(inside.width - 20f, Mathf.Max(Text.CalcSize(first).x, Text.CalcSize(second).x) + 40f), high = second.Length > 0 ? 62f : 38f;
            var box = new Rect(inside.center.x - wide / 2f, inside.center.y - high / 2f, wide, high);
            Widgets.DrawBoxSolid(box, Ground);
            GUI.color = KitColours.Caution;
            Widgets.DrawBox(box);
            GUI.color = Color.white;
            Widgets.Label(new Rect(box.x, box.y + 4f, box.width, 26f), first);
            if (second.Length > 0) Widgets.Label(new Rect(box.x, box.y + 27f, box.width, 26f), second);
            KitRows.ThinBar(new Rect(box.x + 1f, box.yMax - 4f, box.width - 2f, 3f), done, KitColours.Caution);
        }
    }
}
