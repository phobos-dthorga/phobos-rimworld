using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>How a slot stands. Promised from Framework 0.910.0.</summary>
public enum KitSlotState
{
    /// <summary>Nothing in it: a dashed outline.</summary>
    Free,
    /// <summary>Something is on its way into it: the planned colour, its picture faint.</summary>
    Ordered,
    /// <summary>Filled and whole.</summary>
    Filled,
    /// <summary>Filled, and wanting attention.</summary>
    Worn,
    /// <summary>Filled with something that no longer works.</summary>
    Failed,
    /// <summary>What is in it is on its way out: its picture faint.</summary>
    Leaving,
}

/// <summary>What the player did with a slot this frame. Promised from Framework 0.910.0.</summary>
public enum KitSlotAct
{
    None,
    /// <summary>Pressed the slot's button.</summary>
    Button,
    /// <summary>Clicked the slot itself.</summary>
    Slot,
}

/// <summary>One slot: what is in it (or what a free one is called), and how it stands. Promised from Framework 0.910.0.</summary>
public readonly record struct KitSlot(string Name, KitSlotState State)
{
    /// <summary>What it gives, in a few words, under its name.</summary>
    public string? Gives { get; init; }
    /// <summary>How it stands, in a few words, at its foot: a colour alone never says it.</summary>
    public string? Words { get; init; }
    /// <summary>How much of its life is left, 0 to 1, as a bar over the words; null for none.</summary>
    public float? Life { get; init; }
    /// <summary>Its picture; a free slot's shows as a faint outline of what goes there.</summary>
    public Texture? Picture { get; init; }
    public Color? Tint { get; init; }
    /// <summary>Its button, or null for none.</summary>
    public string? Button { get; init; }
    /// <summary>More, for the tooltip, which always starts with the whole of its name.</summary>
    public string? Tip { get; init; }
}

/// <summary>
/// Slots that take things: a part's picture in a well, its name, what it gives, how much of its life is left, and a button with room of its
/// own (Framework 0.910.0; first for a machine's parts). Each state differs in its outline and its words, not in its colour alone.
/// Presentation only: the caller acts on what comes back. Promised from Framework 0.910.0.
/// </summary>
[StaticConstructorOnStartup]
public static class KitSlots
{
    public const float Height = 78f;
    const float Inset = 6f, WellSize = 58f, ButtonWidth = 66f, ButtonHeight = 22f, BarHeight = 4f, TinyLine = 18f;
    const int Dash = 8, DashInk = 5;

    static readonly Color Fill = new(1f, 1f, 1f, 0.045f);
    static readonly Color FreeFill = new(0f, 0f, 0f, 0.16f);
    static readonly Color Well = new(0f, 0f, 0f, 0.32f);
    static readonly Color Outline = new(1f, 1f, 1f, 0.13f);
    static readonly Color FreeOutline = new(1f, 1f, 1f, 0.24f);
    static readonly Texture2D across = MakeDash(Dash, 1), down = MakeDash(1, Dash);

    /// <summary>A state's colour.</summary>
    public static Color ColourOf(KitSlotState state) => state switch
    {
        KitSlotState.Ordered => KitColours.Planned,
        KitSlotState.Filled => KitColours.Good,
        KitSlotState.Worn or KitSlotState.Leaving => KitColours.Caution,
        KitSlotState.Failed => KitColours.Bad,
        _ => KitColours.Dim,
    };

    /// <summary>Draws the slot in <paramref name="rect"/>. Returns what the player did with it.</summary>
    public static KitSlotAct Draw(Rect rect, KitSlot slot)
    {
        bool free = slot.State == KitSlotState.Free;
        Color colour = ColourOf(slot.State);
        Widgets.DrawBoxSolid(rect, free ? FreeFill : slot.State == KitSlotState.Ordered ? new Color(colour.r, colour.g, colour.b, 0.09f) : Fill);
        if (free || slot.State == KitSlotState.Ordered) Dashed(rect, free ? FreeOutline : colour);
        else
        {
            GUI.color = Outline;
            Widgets.DrawBox(rect);
            GUI.color = Color.white;
            KitRows.Edge(rect, colour);
        }
        Widgets.DrawHighlightIfMouseover(rect);

        var well = new Rect(rect.x + Inset + KitRows.EdgeWidth, rect.y + (rect.height - WellSize) / 2f, WellSize, WellSize);
        if (!free) Widgets.DrawBoxSolid(well, Well);
        if (slot.Picture != null)
        {
            Color tint = slot.Tint ?? Color.white;
            // A free slot's picture is a ghost of what goes there, never mistaken for one that is in it.
            GUI.color = free ? new Color(1f, 1f, 1f, 0.15f) : slot.State is KitSlotState.Ordered or KitSlotState.Leaving ? new Color(tint.r, tint.g, tint.b, tint.a * 0.5f) : tint;
            GUI.DrawTexture(well.ContractedBy(3f), slot.Picture, ScaleMode.ScaleToFit);
            GUI.color = Color.white;
        }

        float x = well.xMax + 8f, wide = rect.xMax - x - Inset;
        KitText.Cut(new Rect(x, rect.y + 5f, wide, 22f), slot.Name, GameFont.Small, free ? KitColours.Dim : Color.white, tip: false);
        if (slot.Gives != null) KitText.Cut(new Rect(x, rect.y + 26f, wide, TinyLine), slot.Gives, GameFont.Tiny, free ? KitColours.Dim : KitColours.Quiet, tip: false);

        float left = slot.Button == null ? wide : wide - ButtonWidth - 6f;
        if (slot.Life is { } life) KitRows.ThinBar(new Rect(x, rect.yMax - Inset - BarHeight, left, BarHeight), life, colour);
        if (slot.Words != null)
        {
            float y = rect.yMax - Inset - TinyLine - (slot.Life.HasValue ? BarHeight + 1f : 0f);
            KitText.Cut(new Rect(x, y, left, TinyLine), slot.Words, GameFont.Tiny, slot.State == KitSlotState.Filled ? KitColours.Quiet : colour, tip: false);
        }

        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, slot.Tip == null ? slot.Name : "<b>" + slot.Name + "</b>\n" + slot.Tip);
        if (slot.Button != null)
        {
            Rect button = ButtonOf(rect);
            if (Widgets.ButtonText(button, slot.Button)) return KitSlotAct.Button;
            // A click on the button is never one on the slot as well.
            if (Mouse.IsOver(button)) return KitSlotAct.None;
        }
        return Widgets.ButtonInvisible(rect, doMouseoverSound: false) ? KitSlotAct.Slot : KitSlotAct.None;
    }

    /// <summary>Where the slot's button stands, for a caller that shows what pressing it would do while the pointer is on it.</summary>
    public static Rect ButtonOf(Rect rect) => new(rect.xMax - Inset - ButtonWidth, rect.yMax - Inset - ButtonHeight, ButtonWidth, ButtonHeight);

    /// <summary>A dashed outline round anything: a place for something that is not there.</summary>
    public static void Dashed(Rect rect, Color colour)
    {
        if (Event.current.type != EventType.Repaint) return;
        GUI.color = colour;
        var wide = new Rect(0f, 0f, rect.width / Dash, 1f);
        var tall = new Rect(0f, 0f, 1f, rect.height / Dash);
        GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y, rect.width, 1f), across, wide);
        GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), across, wide);
        GUI.DrawTextureWithTexCoords(new Rect(rect.x, rect.y, 1f, rect.height), down, tall);
        GUI.DrawTextureWithTexCoords(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), down, tall);
        GUI.color = Color.white;
    }

    static Texture2D MakeDash(int width, int height)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, mipChain: false) { name = "PhobosKit_Dash", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
        var pixels = new Color[Dash];
        for (int i = 0; i < Dash; i++) pixels[i] = new Color(1f, 1f, 1f, i < DashInk ? 1f : 0f);
        texture.SetPixels(pixels);
        texture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
        return texture;
    }
}
