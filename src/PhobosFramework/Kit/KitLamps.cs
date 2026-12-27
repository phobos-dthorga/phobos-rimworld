using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>What a lamp says. Promised from Framework 0.847.0.</summary>
public enum KitLampState
{
    /// <summary>The check is passed: a filled disc, green.</summary>
    Good = LampState.Good,
    /// <summary>Held back for now, and expected to pass by itself: a ring, amber.</summary>
    Waiting = LampState.Waiting,
    /// <summary>Refused: a cross, red.</summary>
    Bad = LampState.Bad,
    /// <summary>Nothing works this check out yet: a dash, dim grey. Never shown as passed.</summary>
    NotModelled = LampState.NotModelled,
}

/// <summary>One named check: a short label, what it says, and why in words (for any state but good).</summary>
public readonly record struct KitLamp(string Label, KitLampState State, string? Reason = null);

/// <summary>
/// A row of go or no-go lamps (LC33, Framework 0.843.0): each check a small mark and its label, and the first bad one's reason in words beside
/// them, or the first waiting one's when none is bad. Give them in the order the checks are asked in. Each state has a shape as well as a
/// colour, so it reads without telling the colours apart. The sums are <see cref="LampRule"/>'s. Presentation only. Promised from Framework 0.847.0.
/// </summary>
[StaticConstructorOnStartup]
public static class KitLamps
{
    /// <summary>How tall one line of lamps is.</summary>
    public const float LineHeight = 18f;
    /// <summary>How large a lamp's mark is.</summary>
    public const float MarkSize = 10f;

    const float LabelGap = 4f, LampGap = 10f;
    /// <summary>The marks are made this many pixels across and drawn smaller, so their edges are smooth.</summary>
    const int MarkPixels = 32;

    static readonly Texture2D[] Marks = { Make(Disc), Make(Ring), Make(Cross), Make(Dash) };

    // Used again for every row drawn: the game draws its interface on one thread, one row at a time.
    static readonly List<LampState> states = new();
    static readonly List<float> widths = new();
    static readonly List<LampPlace> places = new();

    /// <summary>The colour a state is drawn in.</summary>
    public static Color ColourOf(KitLampState state) => state switch
    {
        KitLampState.Good => KitColours.Good,
        KitLampState.Waiting => KitColours.Caution,
        KitLampState.Bad => KitColours.Bad,
        _ => KitColours.Dim,
    };

    /// <summary>A state in a word or two.</summary>
    public static string WordOf(KitLampState state) => state switch
    {
        KitLampState.Good => "PhobosKit_LampGood".Translate(),
        KitLampState.Waiting => "PhobosKit_LampWaiting".Translate(),
        KitLampState.Bad => "PhobosKit_LampBad".Translate(),
        _ => "PhobosKit_LampNotModelled".Translate(),
    };

    /// <summary>What the lamps come to together: the worst of them, and good only when every one is.</summary>
    public static KitLampState Worst(IReadOnlyList<KitLamp> lamps)
    {
        Read(lamps);
        return (KitLampState)LampRule.Worst(states);
    }

    /// <summary>The lamps as one line of words: the first bad one's label and reason, else the first waiting one's; "all ready" when all are good; empty with none.</summary>
    public static string Words(IReadOnlyList<KitLamp> lamps)
    {
        if (lamps.Count == 0) return "";
        Read(lamps);
        int say = LampRule.ToSay(states);
        return say < 0 ? "PhobosKit_LampsAllGood".Translate() : Say(lamps[say]);
    }

    /// <summary>How tall <see cref="Row"/> is across <paramref name="width"/>: one line, or more where the lamps or their words do not fit on it.</summary>
    public static float HeightOf(IReadOnlyList<KitLamp> lamps, float width)
    {
        using (new TextBlock(GameFont.Tiny)) return Lay(lamps, width, out _, out _) * LineHeight;
    }

    /// <summary>Draws the lamps from the left of <paramref name="rect"/>, each with its reason as a tooltip, and the reason to read beside or under them. Returns the height used.</summary>
    public static float Row(Rect rect, IReadOnlyList<KitLamp> lamps) => Row(rect, lamps, say: true);

    /// <summary>The lamps and their names alone, for a screen that says the reason itself (a <see cref="KitBanner"/> over them): each one's reason is still its
    /// tooltip. Returns the height used. Promised from Framework 0.910.0.</summary>
    public static float Names(Rect rect, IReadOnlyList<KitLamp> lamps) => Row(rect, lamps, say: false);

    static float Row(Rect rect, IReadOnlyList<KitLamp> lamps, bool say)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
        {
            int lines = Lay(lamps, rect.width, out string? words, out LampPlace wordsAt, say);
            for (int i = 0; i < lamps.Count; i++)
            {
                KitLamp lamp = lamps[i];
                var at = new Rect(rect.x + places[i].X, rect.y + places[i].Line * LineHeight, Mathf.Min(widths[i], rect.width), LineHeight);
                Mark(new Rect(at.x, at.y + (LineHeight - MarkSize) / 2f, MarkSize, MarkSize), lamp.State);
                Widgets.Label(new Rect(at.x + MarkSize + LabelGap, at.y, at.width - MarkSize - LabelGap, LineHeight), lamp.Label);
                if (Mouse.IsOver(at)) TooltipHandler.TipRegion(at, Say(lamp));
            }
            if (words != null)
            {
                var at = new Rect(rect.x + wordsAt.X, rect.y + wordsAt.Line * LineHeight, rect.width - wordsAt.X, LineHeight);
                GUI.color = ColourOf((KitLampState)LampRule.Worst(states));
                Widgets.Label(at, words.Truncate(at.width));
                TooltipHandler.TipRegion(at, words);
            }
            return lines * LineHeight;
        }
    }

    /// <summary>The lamps in one line of any width: the worst state's mark, and <see cref="Words"/>.</summary>
    public static void Summary(Rect rect, IReadOnlyList<KitLamp> lamps)
    {
        if (lamps.Count == 0) return;
        KitLampState worst = Worst(lamps);
        string words = Words(lamps);
        Mark(new Rect(rect.x, rect.y + (rect.height - MarkSize) / 2f, MarkSize, MarkSize), worst);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, ColourOf(worst)))
        {
            var at = new Rect(rect.x + MarkSize + LabelGap, rect.y, rect.width - MarkSize - LabelGap, rect.height);
            Widgets.Label(at, words.Truncate(at.width));
        }
        TooltipHandler.TipRegion(rect, words);
    }

    /// <summary>One state's mark alone, in its shape and colour.</summary>
    public static void Mark(Rect rect, KitLampState state)
    {
        Color before = GUI.color;
        GUI.color = ColourOf(state);
        GUI.DrawTexture(rect, Marks[(int)state]);
        GUI.color = before;
    }

    static string Say(KitLamp lamp) => "PhobosKit_LampSays".Translate(lamp.Label.Named("LABEL"), (lamp.Reason ?? WordOf(lamp.State)).Named("REASON"));

    static void Read(IReadOnlyList<KitLamp> lamps)
    {
        states.Clear();
        for (int i = 0; i < lamps.Count; i++) states.Add((LampState)lamps[i].State);
    }

    /// <summary>Lays the lamps out in the font set now; a row all good has no words beside it.</summary>
    static int Lay(IReadOnlyList<KitLamp> lamps, float width, out string? words, out LampPlace wordsAt, bool withWords = true)
    {
        Read(lamps);
        widths.Clear();
        // A pixel more than the text measures, as the game's labels wrap a word that fills its rect exactly.
        for (int i = 0; i < lamps.Count; i++) widths.Add(MarkSize + LabelGap + Text.CalcSize(lamps[i].Label).x + 1f);
        int say = LampRule.ToSay(states);
        words = say < 0 || !withWords ? null : Say(lamps[say]);
        (wordsAt, int lines) = LampRule.Lay(widths, width, LampGap, words == null ? 0f : Text.CalcSize(words).x + 1f, places);
        return lines;
    }

    // ---- The marks: how far a point (from -1 to 1 each way) is inside the shape, in the same units; below 0 is outside. ----

    static float Disc(float x, float y) => 0.9f - Mathf.Sqrt(x * x + y * y);
    static float Ring(float x, float y) => 0.16f - Mathf.Abs(0.72f - Mathf.Sqrt(x * x + y * y));
    static float Cross(float x, float y) =>
        Mathf.Min(0.18f - Mathf.Min(Mathf.Abs(x - y), Mathf.Abs(x + y)) * 0.7071f, 0.85f - Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)));
    static float Dash(float x, float y) => Mathf.Min(0.17f - Mathf.Abs(y), 0.8f - Mathf.Abs(x));

    static Texture2D Make(Func<float, float, float> inside)
    {
        var texture = new Texture2D(MarkPixels, MarkPixels, TextureFormat.RGBA32, mipChain: true) { name = "PhobosKit_Lamp", filterMode = FilterMode.Trilinear };
        var pixels = new Color[MarkPixels * MarkPixels];
        for (int y = 0; y < MarkPixels; y++)
            for (int x = 0; x < MarkPixels; x++)
            {
                float edge = inside((x + 0.5f) / MarkPixels * 2f - 1f, (y + 0.5f) / MarkPixels * 2f - 1f);
                pixels[y * MarkPixels + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(edge * MarkPixels / 2f + 0.5f));
            }
        texture.SetPixels(pixels);
        texture.Apply(updateMipmaps: true, makeNoLongerReadable: true);
        return texture;
    }
}
