using System;
using System.Collections.Generic;
using Phobos.Framework.Kit;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>The trading hall's own look (the owner's pick of 1 Jan 2027, "Trading Hall"): dark wood, brass, cream paper tape and a black split-flap board. Drawn from boxes and
/// letters; no pictures.</summary>
static class MarketHall
{
    public static readonly Color Brass = new(0.80f, 0.64f, 0.33f), BrassDim = new(0.80f, 0.64f, 0.33f, 0.45f), Ivory = new(0.96f, 0.91f, 0.78f);
    static readonly Color Wood = new(0.155f, 0.095f, 0.062f), WoodLight = new(0.215f, 0.135f, 0.085f), Grain = new(0.05f, 0.025f, 0.015f, 0.35f);
    static readonly Color Paper = new(0.93f, 0.88f, 0.74f), PaperShade = new(0.35f, 0.26f, 0.14f, 0.22f), Ink = new(0.16f, 0.12f, 0.09f), InkUp = new(0.10f, 0.38f, 0.14f), InkDown = new(0.62f, 0.13f, 0.09f);

    /// <summary>The time the moving parts run by: the player's own clock, since a market is read while the game is paused. A scene sets it, so a picture is always the same.</summary>
    public static float? StillAt { get; set; }

    public static float Clock => StillAt ?? Time.realtimeSinceStartup;

    /// <summary>A panel of boards with a brass line round it.</summary>
    public static void Panel(Rect rect)
    {
        const float Board = 58f;
        Widgets.DrawBoxSolid(rect, Wood);
        for (float y = rect.y; y < rect.yMax; y += Board)
        {
            float high = Mathf.Min(Board, rect.yMax - y);
            Widgets.DrawBoxSolid(new Rect(rect.x, y, rect.width, high * 0.32f), new Color(WoodLight.r, WoodLight.g, WoodLight.b, 0.42f));
            Widgets.DrawBoxSolid(new Rect(rect.x, y, rect.width, 1f), Grain);
            Widgets.DrawBoxSolid(new Rect(rect.x, y + high * 0.58f, rect.width, 1f), new Color(Grain.r, Grain.g, Grain.b, 0.16f));
        }
        Frame(rect);
    }

    public static void Frame(Rect rect)
    {
        GUI.color = BrassDim;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;
    }

    /// <summary>A brass word in small capitals, for a column or a part of the window.</summary>
    public static void Caption(Rect rect, string text, TextAnchor anchor = TextAnchor.MiddleLeft)
    {
        using (new TextBlock(GameFont.Tiny, anchor, Brass)) Widgets.Label(rect, text.ToUpperInvariant());
    }

    /// <summary>A large button in the hall's own look: brass edge, lit while chosen, faint with its reason as a tip where it can't be pressed. True when pressed.</summary>
    public static bool Button(Rect rect, string label, bool lit = false, string? refused = null, string? tip = null, bool strong = false)
    {
        bool able = refused == null, over = Mouse.IsOver(rect);
        Widgets.DrawBoxSolid(rect, lit ? new Color(0.42f, 0.31f, 0.12f) : strong && able ? new Color(0.17f, 0.30f, 0.15f) : new Color(0.10f, 0.065f, 0.045f));
        if (over && able) Widgets.DrawBoxSolid(rect, new Color(1f, 0.9f, 0.6f, 0.10f));
        GUI.color = !able ? new Color(1f, 1f, 1f, 0.12f) : lit || over ? Brass : BrassDim;
        Widgets.DrawBox(rect, lit ? 2 : 1);
        GUI.color = Color.white;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, able ? lit || strong ? Color.white : Ivory : new Color(0.7f, 0.68f, 0.62f, 0.5f)))
        {
            string shown = label.Truncate(rect.width - 8f);
            Widgets.Label(rect, shown);
            if (tip == null && refused == null && shown != label) tip = label;
        }
        if ((refused ?? tip) is { } words) TooltipHandler.TipRegion(rect, words);
        return able && Widgets.ButtonInvisible(rect);
    }

    /// <summary>Words that wrap, and how high they came out.</summary>
    public static float Words(string text, float x, float y, float wide, Color colour)
    {
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, colour))
        {
            float high = Text.CalcHeight(text, wide);
            Widgets.Label(new Rect(x, y, wide, high), text);
            return high;
        }
    }

    /// <summary>A paper betting slip under a brass pin, stamped once it is settled: 1 won, 0 lost, 2 given back.</summary>
    public static void Slip(Rect rect, string question, string stake, string stamp, int result)
    {
        Widgets.DrawBoxSolid(new Rect(rect.x + 3f, rect.y + 4f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.35f));
        Widgets.DrawBoxSolid(rect, result == 0 ? new Color(0.76f, 0.72f, 0.62f) : Paper);
        // The torn edge.
        for (float y = rect.y + 3f; y < rect.yMax - 3f; y += 8f) Widgets.DrawBoxSolid(new Rect(rect.x, y, 3f, 4f), PaperShade);
        GUI.color = Brass;
        GUI.DrawTexture(new Rect(rect.center.x - 7f, rect.y - 6f, 14f, 14f), KitGlobe.SoftDot);
        GUI.color = Color.white;
        float room = rect.width - 24f - (stamp.Length > 0 ? 130f : 0f);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Ink)) Widgets.Label(new Rect(rect.x + 14f, rect.y + 7f, rect.width - 24f, 24f), question.Truncate(rect.width - 24f));
        using (new TextBlock(GameFont.Small, TextAnchor.LowerLeft, Ink)) Widgets.Label(new Rect(rect.x + 14f, rect.yMax - 29f, room, 24f), stake.Truncate(room));
        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, question);
        if (stamp.Length == 0) return;
        var box = new Rect(rect.xMax - 134f, rect.yMax - 32f, 126f, 26f);
        Color ink = result == 1 ? InkUp : result == 0 ? InkDown : Ink;
        GUI.color = ink;
        Widgets.DrawBox(box, 2);
        GUI.color = Color.white;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, ink)) Widgets.Label(box, stamp.Truncate(box.width - 6f));
    }

    // ---- The ticker tape ----

    const float TapeSpeed = 46f, TapeGap = 44f;
    static float tapeAt, tapeSeen;

    /// <summary>The paper tape, running to the left and standing still under the mouse. The key of the item clicked, or null.</summary>
    public static string? Tape(Rect rect, IReadOnlyList<MarketTapeItem> items)
    {
        Widgets.DrawBoxSolid(rect, Paper);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, 3f), PaperShade);
        Widgets.DrawBoxSolid(new Rect(rect.x, rect.yMax - 3f, rect.width, 3f), PaperShade);
        if (items.Count == 0) return null;
        bool over = Mouse.IsOver(rect);
        string? clicked = null;
        if (Event.current.type == EventType.Repaint)
        {
            float now = Clock;
            if (!over) tapeAt += Mathf.Clamp(now - tapeSeen, 0f, 0.1f) * TapeSpeed;
            tapeSeen = now;
        }
        Widgets.BeginGroup(rect);
        try
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            {
                float all = 0f;
                foreach (MarketTapeItem item in items) all += Text.CalcSize(item.Text).x + TapeGap;
                if (tapeAt >= all) tapeAt %= all;
                for (float x = -tapeAt; x < rect.width; x += all)
                {
                    float at = x;
                    foreach (MarketTapeItem item in items)
                    {
                        float wide = Text.CalcSize(item.Text).x;
                        if (at + wide > 0f && at < rect.width)
                        {
                            var place = new Rect(at, 0f, wide + 4f, rect.height);
                            bool on = Mouse.IsOver(place);
                            if (on) Widgets.DrawBoxSolid(place.ExpandedBy(6f, 0f), new Color(0.55f, 0.40f, 0.15f, 0.22f));
                            GUI.color = item.Way > 0 ? InkUp : item.Way < 0 ? InkDown : Ink;
                            Widgets.Label(place, item.Text);
                            GUI.color = Color.white;
                            if (Widgets.ButtonInvisible(place)) clicked = item.Key;
                        }
                        // The holes punched between two items.
                        Widgets.DrawBoxSolid(new Rect(at + wide + TapeGap / 2f - 2f, rect.height / 2f - 2f, 4f, 4f), PaperShade);
                        at += wide + TapeGap;
                    }
                    if (all <= 1f) break;
                }
            }
        }
        finally
        {
            Widgets.EndGroup();
        }
        return clicked;
    }
}

/// <summary>
/// A split-flap board, as an old station or exchange had: every letter on a flap of its own, turning over to its new one. A letter turns through at most <see cref="MostTurns"/>
/// others, one after another along the row, so a page fills like a wave.
/// <para>Cost: only while drawn. A field's empty flaps are one small picture repeated, so what is left is a label for each letter that shows, about two hundred at the window's full size.</para>
/// </summary>
public sealed class MarketFlaps
{
    const string Letters = " ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.%=-'\u25B2\u25BC";
    const int MostTurns = 7;
    const float TurnTime = 0.042f, ColumnDelay = 0.011f, RowDelay = 0.022f;
    public const float CellWide = 15f, CellHigh = 26f;

    static readonly Color Flap = new(0.105f, 0.105f, 0.115f), FlapLow = new(0.078f, 0.078f, 0.087f), Seam = new(0f, 0f, 0f, 0.85f), Turning = new(0f, 0f, 0f, 0.45f);

    struct Cell
    {
        public char Now, Next;
        public float Begins;
    }

    readonly Dictionary<int, Cell> cells = new();
    static readonly Dictionary<char, string> Drawn = new();

    /// <summary>Forgets every letter, so the next page fills from blank.</summary>
    public void Clear() => cells.Clear();

    static Texture2D? flap, seam;

    /// <summary>One empty flap and the gap beside it, and the seam across it that lies over the letter: each drawn once, then repeated along a field.</summary>
    static Texture2D Tile(bool seamOnly)
    {
        const int Wide = (int)CellWide, High = (int)CellHigh;
        var texture = new Texture2D(Wide, High, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, name = seamOnly ? "PhobosMarketSeam" : "PhobosMarketFlap" };
        var pixels = new Color32[Wide * High];
        for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++)
            {
                bool middle = y == High / 2 - 1;
                pixels[y * Wide + x] = x == Wide - 1 ? new Color(0f, 0f, 0f, 0f) : seamOnly ? middle ? Seam : new Color(0f, 0f, 0f, 0f) : y >= High / 2 ? Flap : FlapLow;
            }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    /// <summary>One field of a row: <paramref name="text"/> in <paramref name="count"/> flaps, cut or filled with blanks. <paramref name="slot"/> is the row's place on the board and
    /// <paramref name="first"/> the field's first column, which together say whose letters these are.</summary>
    public void Field(float x, float y, int slot, int first, int count, string text, Color colour, bool right = false, float scale = 1f)
    {
        if (Event.current.type != EventType.Repaint) return;
        float now = MarketHall.Clock, high = CellHigh * scale, cellWide = CellWide * scale;
        text = text.ToUpperInvariant();
        int shift = right ? Math.Max(0, count - text.Length) : 0;
        GUI.color = Color.white;
        var field = new Rect(x, y, count * cellWide, high);
        GUI.DrawTextureWithTexCoords(field, flap ??= Tile(false), new Rect(0f, 0f, count, 1f));
        for (int i = 0; i < count; i++)
        {
            int from = i - shift;
            char wanted = from >= 0 && from < text.Length ? text[from] : ' ';
            int id = slot * 100 + first + i;
            cells.TryGetValue(id, out Cell cell);
            if (cell.Now == default(char)) cell.Now = cell.Next = ' ';
            if (wanted != cell.Next) cell = new Cell { Now = cell.Next, Next = wanted, Begins = now + slot * RowDelay + (first + i) * ColumnDelay };
            char shown = cell.Next;
            float turned = 1f;
            if (cell.Now != cell.Next && MarketHall.StillAt == null)
            {
                int to = Math.Max(0, Letters.IndexOf(cell.Next)), start = Math.Max(0, Letters.IndexOf(cell.Now));
                int turns = Math.Min(MostTurns, Math.Max(1, (to - start + Letters.Length) % Letters.Length));
                float passed = (now - cell.Begins) / TurnTime;
                if (passed < 0f) shown = cell.Now;
                else if (passed < turns)
                {
                    shown = Letters[(to - (turns - 1 - (int)passed) + Letters.Length * 2) % Letters.Length];
                    turned = passed - (int)passed;
                }
                else cell.Now = cell.Next;
            }
            else cell.Now = cell.Next;
            cells[id] = cell;
            var box = new Rect(x + i * cellWide, y, cellWide - scale, high);
            if (shown != ' ')
            {
                if (!Drawn.TryGetValue(shown, out string? letter)) Drawn[shown] = letter = shown.ToString();
                using (new TextBlock(scale > 1.3f ? GameFont.Medium : GameFont.Small, TextAnchor.MiddleCenter, colour)) Widgets.Label(new Rect(box.x - 3f, box.y, box.width + 6f, high), letter);
            }
            if (turned < 1f) Widgets.DrawBoxSolid(new Rect(box.x, box.y, box.width, high / 2f * (1f - turned)), Turning);
        }
        GUI.DrawTextureWithTexCoords(field, seam ??= Tile(true), new Rect(0f, 0f, count, 1f));
        GUI.color = Color.white;
    }
}

/// <summary>A price's past as a lit line on a dark board, with a mark for each cause that moved it, what the colony paid, and the stretch its shares have been frozen.</summary>
static class MarketGraph
{
    static readonly Color Ground = new(0.035f, 0.045f, 0.055f), Rule = new(1f, 1f, 1f, 0.07f), Frost = new(0.45f, 0.72f, 0.95f, 0.10f), Paid = new(0.45f, 0.72f, 0.95f, 0.9f);
    const float Left = 46f, Right = 14f, Top = 14f, Foot = 24f, MarkSize = 17f;
    /// <summary>A move smaller than this part has no mark of its own.</summary>
    const double Marked = 0.03;

    public static void Draw(Rect rect, MarketSheet sheet, float grown)
    {
        Widgets.DrawBoxSolid(rect, Ground);
        MarketHall.Frame(rect);
        var points = new List<double>(sheet.Prices);
        if (sheet.Now is { } now) points.Add(now);
        if (points.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, KitColours.Quiet)) Widgets.Label(rect, "PhobosMarket_GraphNone".Translate(sheet.Line.Name.Named("NAME")));
            return;
        }
        if (Event.current.type != EventType.Repaint) return;
        double low = double.MaxValue, high = double.MinValue;
        foreach (double each in points) (low, high) = (Math.Min(low, each), Math.Max(high, each));
        if (sheet.PaidEach > 0) (low, high) = (Math.Min(low, sheet.PaidEach), Math.Max(high, sheet.PaidEach));
        double room = Math.Max(1.0, (high - low) * 0.18);
        (low, high) = (Math.Max(0, low - room), high + room);
        var inner = new Rect(rect.x + Left, rect.y + Top, rect.width - Left - Right, rect.height - Top - Foot);
        float X(int i) => inner.x + (points.Count == 1 ? inner.width : inner.width * i / (points.Count - 1));
        float Y(double price) => inner.yMax - (float)((price - low) / (high - low)) * inner.height;
        double step = Step(high - low);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, KitColours.Quiet))
            for (double at = Math.Ceiling(low / step) * step; at <= high; at += step)
            {
                Widgets.DrawBoxSolid(new Rect(inner.x, Y(at), inner.width, 1f), Rule);
                Widgets.Label(new Rect(rect.x, Y(at) - 9f, Left - 6f, 18f), at.ToString(step < 1 ? "0.0" : "0"));
            }
        if (sheet.FrozenFor > 0)
        {
            float from = X(Math.Max(0, points.Count - 1 - sheet.FrozenFor));
            Widgets.DrawBoxSolid(new Rect(from, inner.y, inner.xMax - from, inner.height), Frost);
        }
        // The line, drawn on from the left as the sheet opens: a wide faint glow, then the line itself.
        Color colour = MarketWords.ColourOf(points.Count > 1 ? points[points.Count - 1] / Math.Max(1e-6, points[0]) - 1 : 0);
        float end = grown * (points.Count - 1);
        for (int pass = 0; pass < 3; pass++)
        {
            float wide = pass == 0 ? 9f : pass == 1 ? 5f : 2f, alpha = pass == 0 ? 0.10f : pass == 1 ? 0.20f : 1f;
            for (int i = 0; i < points.Count - 1 && i < end; i++)
            {
                Vector2 a = new(X(i), Y(points[i])), b = new(X(i + 1), Y(points[i + 1]));
                if (end < i + 1) b = Vector2.Lerp(a, b, end - i);
                Widgets.DrawLine(a, b, new Color(colour.r, colour.g, colour.b, alpha), wide);
            }
        }
        if (sheet.PaidEach > 0)
        {
            float y = Y(sheet.PaidEach);
            for (float x = inner.x; x < inner.xMax; x += 12f) Widgets.DrawBoxSolid(new Rect(x, y, 7f, 1.5f), Paid);
            using (new TextBlock(GameFont.Tiny, TextAnchor.LowerLeft, Paid)) 
            {
                string text = "PhobosMarket_GraphPaid".Translate(sheet.PaidEach.ToString("0.0").Named("PRICE")).Resolve();
                float wide = Text.CalcSize(text).x;
                // Beside the end of the line that is further from it, so the words lie over nothing.
                bool left = Math.Abs(points[0] - sheet.PaidEach) >= Math.Abs(points[points.Count - 1] - sheet.PaidEach);
                var place = new Rect(left ? inner.x + 4f : inner.xMax - wide - 8f, y - 19f, wide + 4f, 18f);
                Widgets.DrawBoxSolid(place, new Color(Ground.r, Ground.g, Ground.b, 0.8f));
                Widgets.Label(place, text);
            }
        }
        for (int i = 1; i < sheet.Prices.Count && i <= end; i++)
        {
            double was = sheet.Prices[i - 1], move = was > 0 ? sheet.Prices[i] / was - 1 : 0;
            string mark = i < sheet.Causes.Count ? MarketWords.Mark(sheet.Causes[i]) : "";
            if (mark.Length == 0 || Math.Abs(move) < Marked) continue;
            Mark(new Vector2(X(i), Y(sheet.Prices[i])), mark, move, inner);
        }
        // The last point breathes, so the eye finds today.
        if (grown >= 1f)
        {
            float size = 13f + 3f * Mathf.Sin(MarketHall.Clock * 2.6f);
            GUI.color = colour;
            GUI.DrawTexture(new Rect(X(points.Count - 1) - size / 2f, Y(points[points.Count - 1]) - size / 2f, size, size), KitGlobe.SoftDot);
            GUI.color = Color.white;
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, KitColours.Quiet)) Widgets.Label(new Rect(inner.x, inner.yMax + 4f, 200f, 18f), sheet.When(0));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, KitColours.Quiet))
            Widgets.Label(new Rect(inner.xMax - 260f, inner.yMax + 4f, 260f, 18f), sheet.Now != null ? "PhobosMarket_GraphNow".Translate().Resolve() : sheet.When(Math.Max(0, sheet.Prices.Count - 1)));
        Hover(rect, inner, sheet, points, X, Y);
    }

    static void Mark(Vector2 at, string mark, double move, Rect inner)
    {
        float y = move > 0 ? Mathf.Max(inner.y + MarkSize / 2f, at.y - 18f) : Mathf.Min(inner.yMax - MarkSize / 2f, at.y + 18f);
        var box = new Rect(at.x - MarkSize / 2f, y - MarkSize / 2f, MarkSize, MarkSize);
        Color colour = MarketWords.ColourOf(move);
        Widgets.DrawBoxSolid(box, new Color(0.03f, 0.035f, 0.04f, 0.95f));
        GUI.color = colour;
        Widgets.DrawBox(box);
        GUI.color = Color.white;
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, colour)) Widgets.Label(box.ExpandedBy(4f), mark);
    }

    static void Hover(Rect rect, Rect inner, MarketSheet sheet, List<double> points, Func<int, float> x, Func<double, float> y)
    {
        if (!Mouse.IsOver(rect) || points.Count < 2) return;
        int near = Mathf.Clamp(Mathf.RoundToInt((Event.current.mousePosition.x - inner.x) / inner.width * (points.Count - 1)), 0, points.Count - 1);
        Widgets.DrawBoxSolid(new Rect(x(near), inner.y, 1f, inner.height), MarketHall.BrassDim);
        bool now = near >= sheet.Prices.Count;
        string text = "PhobosMarket_GraphHover".Translate((now ? "PhobosMarket_GraphNow".Translate().Resolve() : sheet.When(near)).Named("DATE"), points[near].ToString("0.0").Named("PRICE")).Resolve();
        if (near > 0 && points[near - 1] > 0) text += "  " + MarketWords.Move(points[near] / points[near - 1] - 1);
        if (now ? sheet.Line.Why.Length > 0 && sheet.Line.Cause != Phobos.Framework.Rules.EconomyCause.None : near < sheet.Causes.Count && sheet.Causes[near] != Phobos.Framework.Rules.EconomyCause.None && !sheet.Line.Papers)
            text += "\n" + (now ? sheet.Line.Why : Services.LivingEconomy.CauseText(sheet.Causes[near])).CapitalizeFirst();
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
        {
            Vector2 size = Text.CalcSize(text);
            var box = new Rect(Mathf.Clamp(x(near) + 10f, inner.x, inner.xMax - size.x - 14f), Mathf.Clamp(y(points[near]) - size.y - 22f, inner.y, inner.yMax - size.y - 10f), size.x + 14f, size.y + 8f);
            Widgets.DrawBoxSolid(box, new Color(0.05f, 0.04f, 0.03f, 0.96f));
            MarketHall.Frame(box);
            Widgets.Label(new Rect(box.x + 7f, box.y + 4f, size.x + 4f, size.y + 2f), text);
        }
    }

    /// <summary>A round step that puts three to six lines on the board.</summary>
    static double Step(double span)
    {
        double ten = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(0.1, span))));
        foreach (double each in new[] { 0.2, 0.5, 1.0, 2.0, 5.0 })
            if (span / (ten * each) <= 6) return ten * each;
        return ten * 10;
    }
}
