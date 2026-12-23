using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// Draws the mark of a kind (Framework 0.873.0; LC76 in docs/development/launch-control.md): a shape in the kind's colour with a capital letter inside, so
/// that three things tell it and any one of them may fail a player. The same mark stands at the head of a lane (<see cref="KitLane.Face"/>), on a
/// map (<see cref="KitGlobeMark.Face"/>) and in a key (<see cref="KitKeyEntry.Face"/>). Which kind has which is <see cref="KindMarkRule.Settle"/>'s.
/// <para>Cost: one small picture and one letter each time; the ten pictures are made once, as each is first drawn.</para>
/// </summary>
public static class KitFaces
{
    /// <summary>The side of a mark, in pixels, where there is room to choose [authored]: it fits a lane of <see cref="KitTimeLanes.LaneHeight"/>.</summary>
    public const float Size = 18f;
    /// <summary>Under this side the letter could not be read, so the shape is drawn alone; say the kind in its tip.</summary>
    public const float LeastForLetter = 14f;

    const int Pixels = 64;
    /// <summary>How thick the dark rim is, as a share of the side: one pixel at <see cref="Size"/>.</summary>
    const double Rim = 1.0 / Size;

    static readonly Color Ink = new(0.05f, 0.055f, 0.065f);
    static readonly Texture2D?[] pictures = new Texture2D?[10];

    /// <summary>Draws <paramref name="face"/> filling <paramref name="rect"/>, a square, in <paramref name="colour"/>; faint where the colour is.</summary>
    public static void Draw(Rect rect, KindMarkFace face, Color colour)
    {
        if (Event.current.type != EventType.Repaint) return;
        Color before = GUI.color;
        GUI.color = colour;
        GUI.DrawTexture(rect, Picture(face.Shape, face.Bar));
        GUI.color = before;
        if (rect.width < LeastForLetter || face.Letter.Length == 0) return;
        // The letter's room is wider and taller than the mark, so the game's label never wraps or cuts it.
        float middle = rect.y + rect.height * (float)KindMarkRule.LetterMiddle(face.Shape, face.Bar);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, new Color(Ink.r, Ink.g, Ink.b, colour.a)))
            Widgets.Label(new Rect(rect.center.x - 15f, middle - 12f, 30f, 24f), "<b>" + face.Letter + "</b>");
    }

    static Texture2D Picture(KindShape shape, bool bar)
    {
        int at = (int)shape + (bar ? 5 : 0);
        return pictures[at] ??= Make(shape, bar);
    }

    /// <summary>White inside and dark at the rim, so any colour drawn over it keeps a dark edge on light ground and dark alike.</summary>
    static Texture2D Make(KindShape shape, bool bar)
    {
        var texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, mipChain: true) { filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, name = "PhobosKitFace_" + shape + (bar ? "Bar" : "") };
        var pixels = new Color[Pixels * Pixels];
        for (int y = 0; y < Pixels; y++)
            for (int x = 0; x < Pixels; x++)
            {
                // A picture's rows run up from its foot, the rule's down from its top.
                double outside = KindMarkRule.Outside(shape, bar, (x + 0.5) / Pixels, 1.0 - (y + 0.5) / Pixels) * Pixels;
                float alpha = Mathf.Clamp01((float)(0.5 - outside)), white = Mathf.Clamp01((float)(0.5 - outside - Rim * Pixels));
                pixels[y * Pixels + x] = new Color(Mathf.Lerp(0.07f, 1f, white), Mathf.Lerp(0.07f, 1f, white), Mathf.Lerp(0.07f, 1f, white), alpha);
            }
        texture.SetPixels(pixels);
        texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
        return texture;
    }
}
