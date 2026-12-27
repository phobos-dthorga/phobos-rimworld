using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// A stage for a thing's own picture (Framework 0.910.0): a dark panel ruled like a drawing board, bracketed at its corners, with the picture
/// lit from behind, large enough to be worth looking at. The same board, without a picture, is a screen's own band behind its figures.
/// Presentation only. Promised from Framework 0.910.0.
/// </summary>
[StaticConstructorOnStartup]
public static class KitStage
{
    /// <summary>How far apart the board's fine lines are.</summary>
    const int GridStep = 12;
    /// <summary>How many fine lines to a strong one.</summary>
    const int GridStrong = 4;
    const float BracketLength = 14f, BracketWidth = 2f;

    static readonly Color Fill = new(0.075f, 0.095f, 0.115f);
    static readonly Color Rule = new(0.45f, 0.72f, 0.95f, 0.11f);
    static readonly Color Glow = new(0.45f, 0.72f, 0.95f, 0.20f);
    static readonly Texture2D Grid = MakeGrid();

    /// <summary>The board alone, filling <paramref name="rect"/>. <paramref name="bracket"/> is its corners' colour; the planned blue for none.</summary>
    public static void Board(Rect rect, Color? bracket = null)
    {
        Widgets.DrawBoxSolid(rect, Fill);
        if (Event.current.type != EventType.Repaint) return;
        const float whole = GridStep * GridStrong;
        GUI.color = Rule;
        // From the top left, so the first strong line stands on the edge at every size.
        GUI.DrawTextureWithTexCoords(rect, Grid, new Rect(0f, -rect.height / whole, rect.width / whole, rect.height / whole));
        GUI.color = Color.white;
        Brackets(rect, bracket ?? KitColours.Planned);
    }

    /// <summary>
    /// The board with <paramref name="picture"/> standing on it, as large as fits, lit from behind. A picture that is missing shows the kit's own
    /// (<see cref="KitIcons.Missing"/>). <paramref name="foot"/> keeps room under it for the caller's own words.
    /// </summary>
    public static void Picture(Rect rect, Texture? picture, Color? tint = null, Color? bracket = null, float foot = 0f)
    {
        Board(rect, bracket);
        if (Event.current.type != EventType.Repaint) return;
        Rect inside = rect.ContractedBy(8f);
        inside.height -= foot;
        // The light behind it is wider than it is tall, and never leaves the board.
        float light = Mathf.Min(rect.width, rect.height);
        GUI.color = Glow;
        GUI.DrawTexture(new Rect(rect.center.x - light / 2f, rect.center.y - light / 2f, light, light), KitGlobe.SoftDot);
        GUI.color = tint ?? Color.white;
        GUI.DrawTexture(inside, picture != null ? picture : KitIcons.Missing, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
    }

    /// <summary>The corners' brackets alone, round anything.</summary>
    public static void Brackets(Rect rect, Color colour)
    {
        float along = Mathf.Min(BracketLength, Mathf.Min(rect.width, rect.height) / 3f);
        for (int corner = 0; corner < 4; corner++)
        {
            bool right = corner % 2 == 1, foot = corner >= 2;
            Widgets.DrawBoxSolid(new Rect(right ? rect.xMax - along : rect.x, foot ? rect.yMax - BracketWidth : rect.y, along, BracketWidth), colour);
            Widgets.DrawBoxSolid(new Rect(right ? rect.xMax - BracketWidth : rect.x, foot ? rect.yMax - along : rect.y, BracketWidth, along), colour);
        }
    }

    static Texture2D MakeGrid()
    {
        const int size = GridStep * GridStrong;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: false) { name = "PhobosKit_Board", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        var pixels = new Color[size * size];
        for (int row = 0; row < size; row++)
        {
            // A texture's rows run up; count from its top.
            int y = size - 1 - row;
            for (int x = 0; x < size; x++)
            {
                float alpha = x == 0 || y == 0 ? 1f : x % GridStep == 0 || y % GridStep == 0 ? 0.4f : 0f;
                pixels[row * size + x] = new Color(1f, 1f, 1f, alpha);
            }
        }
        texture.SetPixels(pixels);
        texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return texture;
    }
}
