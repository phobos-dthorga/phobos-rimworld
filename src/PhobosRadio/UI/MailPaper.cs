using Phobos.Framework.Interface;
using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A letter as it lies on the desk (Radio 0.184.0; docs/development/radio-mail.md, "How it looks"): typed on the stock its sender's people write on, with their stamp in their
/// colour, and a postmark for where it was written and where it came to. Stamp, postmarks and ink are drawn here, in code; how each lies, and how well it was inked, comes from
/// the message's own number, so a letter looks the same whenever it is opened.
/// <para>Cost: five small pictures made once a session. A letter on screen is some eighty labels, most of them the postmarks' single letters.</para>
/// </summary>
public static class MailPaper
{
    const float StampWide = 62f, StampHigh = 76f, MarkSize = 88f, Pad = 18f;
    /// <summary>The longest name round a postmark, in letters: more would meet itself.</summary>
    const int MarkLetters = 17;

    static readonly Color Cream = new(0.95f, 0.93f, 0.87f);

    static readonly Color Wax = new(0.55f, 0.07f, 0.08f);
    const float SealSize = 66f;

    static Texture2D? ring, waves, perforated, disc, wax, waxRim;

    /// <summary>The words of the letter last drawn, as written and as they go on paper: worked out once a letter, not each frame.</summary>
    static string? wordsAsWritten;
    static string wordsOnPaper = "";

    /// <summary>
    /// The whole letter. Its heading stays where it is, and what is below it scrolls when it is long (Radio 0.265.1, MA3: the heading was in the scroll view, which was 48 px
    /// taller than what it held, so even a short letter scrolled its heading away).
    /// </summary>
    public static void Draw(Rect rect, PhobosMessage message, ref Vector2 scroll)
    {
        // Radio 0.316.0 (Framework 0.530.0): one of the paper standards, each held to the contrast rule, with its own pen and postmark inks; another home of the
        // colony's, and anybody whose people have no stock of their own, types on typing paper.
        PaperStandard standard = Standard(message);
        if (Seen.Wants("radio.mail-paper-standard", null, standard.Name)) Seen.Note("radio.mail-paper-standard", null, message.from + ": " + message.subject, standard.Name);
        (Color paper, Color ink, Color edge, int edgeWidth) = (PaperStock.ToColour(standard.Paper), PaperStock.ToColour(standard.Ink), PaperStock.ToColour(standard.Edge), standard.EdgeWidth);
        Widgets.DrawBoxSolid(new Rect(rect.x + 3f, rect.y + 4f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.35f));
        Widgets.DrawBoxSolid(rect, paper);
        GUI.color = edge;
        Widgets.DrawBox(rect, edgeWidth);
        GUI.color = Color.white;

        // MA2: the game colours time spans, sums and counts for its dark windows; on paper they are ink like the rest.
        if (!ReferenceEquals(wordsAsWritten, message.words))
        {
            (wordsAsWritten, wordsOnPaper) = (message.words, MailTextRule.OnPaper(message.words));
            if (!ReferenceEquals(wordsOnPaper, message.words) && Seen.Wants("radio.mail-paper-ink", null, message.kind?.defName))
                Seen.Note("radio.mail-paper-ink", null, message.from + ": " + message.subject, message.kind?.defName);
        }
        string words = wordsOnPaper;

        Texture? picture = message.kind is { } kind ? OthersCode.Ask(kind, () => kind.Worker.Picture(message), null) : null;
        float wide = rect.width - Pad * 2f - 16f, pictureHigh = picture == null ? 0f : Mathf.Min(wide, 360f) * picture.height / picture.width;
        float headHigh = MarkSize + 16f, wordsHigh, signHigh = message.isSealed ? SealSize + 8f : message.signed.Length > 0 ? 52f : 0f;
        using (new TextBlock(GameFont.Small)) wordsHigh = words.Length > 0 ? Text.CalcHeight(words, wide) : 0f;
        // Radio 0.191.0: what its kind draws under the words, such as a list of prices.
        var drawing = message.kind?.Worker as IMailDrawing;
        float drawnHigh = drawing?.High(message, wide) ?? 0f;

        var head = new Rect(rect.x, rect.y, rect.width - 16f, headHigh);
        Widgets.BeginGroup(head);
        try
        {
            Heading(head.width, message, ink, paper, standard);
        }
        finally
        {
            Widgets.EndGroup();
        }
        Widgets.DrawBoxSolid(new Rect(rect.x + Pad, rect.y + headHigh - 4f, head.width - Pad * 2f, 1f), Faded(ink, PaperRule.RuleShare));

        var below = new Rect(rect.x, rect.y + headHigh + 4f, rect.width, Mathf.Max(0f, rect.height - headHigh - 6f));
        float high = 4f + (picture == null ? 0f : pictureHigh + 14f) + (words.Length > 0 ? wordsHigh + 8f : 0f) + (drawnHigh > 0f ? drawnHigh + 10f : 0f) + signHigh;
        var view = new Rect(0f, 0f, rect.width - 16f, Mathf.Max(below.height, high));
        Widgets.BeginScrollView(below, ref scroll, view);
        try
        {
            float y = 4f;
            if (picture != null)
            {
                var box = new Rect(Pad, y, Mathf.Min(wide, 360f), pictureHigh);
                Widgets.DrawBoxSolid(box.ExpandedBy(4f), Cream);
                GUI.DrawTexture(box, picture);
                y = box.yMax + 14f;
            }
            if (words.Length > 0)
            {
                using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, ink)) Widgets.Label(new Rect(Pad, y, wide, wordsHigh + 4f), words);
                y += wordsHigh + 8f;
            }
            if (drawnHigh > 0f)
            {
                drawing!.Draw(new Rect(Pad, y + 4f, wide, drawnHigh), message, ink, paper);
                y += drawnHigh + 10f;
            }
            if (message.signed.Length > 0)
            {
                PenSignature.Draw(new Rect(Pad + 4f, y, 150f, 26f), message.signed, PaperStock.ToColour(standard.Pen, PaperRule.PenShare));
                using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Faded(ink, PaperRule.QuietShare))) Widgets.Label(new Rect(Pad, y + 28f, 260f, 20f), message.signed);
            }
            // Radio 0.197.0 (ML28): nobody on its way could read it.
            if (message.isSealed)
            {
                Seal(new Rect(view.width - Pad - SealSize - 12f, y, SealSize, SealSize), message);
                // Test row 1508: a letter that came sealed, by its kind, and the pair it went between.
                string sealedKind = message.kind?.defName ?? "";
                if (Seen.Wants("radio.mail-sealed", null, sealedKind)) Seen.Note("radio.mail-sealed", null, message.from + " to " + message.homeName, sealedKind);
            }
        }
        finally
        {
            Widgets.EndScrollView();
        }
    }

    static Color Faded(Color colour, float share) => new(colour.r, colour.g, colour.b, share);

    /// <summary>The paper standard a letter is written on.</summary>
    static PaperStandard Standard(PhobosMessage message) =>
        message.stamp is { isPlayer: false } people ? PaperStock.Standard(people.techLevel, message.stampColour, gilt: false) : PaperRule.Typing;

    static void Heading(float wide, PhobosMessage message, Color ink, Color paper, PaperStandard standard)
    {
        var stamp = new Rect(wide - Pad - StampWide, 12f, StampWide, StampHigh);
        // How many of its places there is room for: where it was written is stamped on the stamp itself, where it came to beside it.
        float left = Mathf.Max(200f, stamp.x - MarkSize * 1.5f - 4f) - Pad;
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperLeft, ink)) Widgets.Label(new Rect(Pad, 10f, left, 32f), message.from.Truncate(left));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Faded(ink, PaperRule.QuietShare)))
        {
            Widgets.Label(new Rect(Pad, 40f, left, 20f), message.fromWhere.Truncate(left));
            Widgets.Label(new Rect(Pad, 57f, left, 20f), "PhobosRadioPost_To".Translate(message.homeName.Named("HOME"), DateAt(message.arrivedAt, message.home?.Tile ?? PlanetTile.Invalid).Named("DATE")).Resolve().Truncate(left));
        }
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, ink)) Widgets.Label(new Rect(Pad, 75f, left, 26f), ("<b>" + message.subject + "</b>").Truncate(left));
        if (Event.current.type != EventType.Repaint) return;
        Stamp(stamp, message, paper);
        if (message.marks.Count == 0) return;
        int seed = Gen.HashCombineInt(message.id, 40503);
        Mark(new Vector2(stamp.x + 3f, stamp.center.y + 9f), message.marks[0], seed, withWaves: true, standard);
        if (message.marks.Count > 1) Mark(new Vector2(stamp.x - MarkSize * 0.94f, stamp.center.y - 1f), message.marks[^1], seed + 7, withWaves: false, standard);
    }

    // ---- The stamp ----

    static void Stamp(Rect rect, PhobosMessage message, Color paper)
    {
        float tilt = (Gen.HashCombineInt(message.id, 911) & 7) - 3.5f;
        Turned(rect.center, tilt * 0.6f, () =>
        {
            GUI.color = new Color(0f, 0f, 0f, 0.25f);
            GUI.DrawTexture(new Rect(rect.x + 1f, rect.y + 2f, rect.width, rect.height), perforated ??= Perforated());
            GUI.color = Cream;
            GUI.DrawTexture(rect, perforated);
            GUI.color = Color.white;
            Rect face = rect.ContractedBy(6f);
            Color own = message.stampColour;
            Color.RGBToHSV(own, out float hue, out float strong, out float bright);
            // Radio 0.316.0: the face is its people's colour, from any mod; darkened or lightened only as far as the cream value on it needs to be read.
            Rgb shade = PaperStock.ToRgb(Color.HSVToRGB(hue, strong * 0.85f, Mathf.Clamp(bright, 0.25f, 0.58f)));
            Widgets.DrawBoxSolid(face, PaperStock.ToColour(ContrastRule.GroundFor(PaperStock.ToRgb(Cream), shade, ContrastRule.Words)));
            GUI.color = Faded(Cream, 0.7f);
            Widgets.DrawBox(face.ContractedBy(2f));
            if ((message.stamp?.FactionIcon ?? message.kind?.Icon) is { } sign)
            {
                GUI.color = Cream;
                GUI.DrawTexture(new Rect(face.center.x - 17f, face.y + 6f, 34f, 34f), sign, ScaleMode.ScaleToFit);
            }
            GUI.color = Color.white;
            // Its value is what it cost to carry: how big it was.
            string worth = message.kilobytes > 0f ? RadioData.Size(message.kilobytes * 8000.0) : message.kind?.label ?? "";
            using (new TextBlock(GameFont.Tiny, TextAnchor.LowerCenter, Cream)) Widgets.Label(new Rect(face.x, face.yMax - 20f, face.width, 20f), worth);
        });
    }

    // ---- The seal ----

    /// <summary>Red wax, pressed with the sign of whoever wrote it, a little askew.</summary>
    static void Seal(Rect rect, PhobosMessage message)
    {
        TooltipHandler.TipRegion(rect, "PhobosRadioSeal_PaperTip".Translate());
        if (Event.current.type != EventType.Repaint) return;
        Turned(rect.center, Gen.HashCombineInt(message.id, 271) % 31, () =>
        {
            wax ??= WaxBlob();
            void Layer(Texture2D picture, Vector2 off, Color colour, float smaller = 0f)
            {
                GUI.color = colour;
                GUI.DrawTexture(new Rect(rect.x + off.x + smaller, rect.y + off.y + smaller, rect.width - smaller * 2f, rect.height - smaller * 2f), picture);
            }
            Layer(wax, new Vector2(2f, 3f), new Color(0f, 0f, 0f, 0.35f));
            Layer(wax, Vector2.zero, Wax * 0.72f + new Color(0f, 0f, 0f, 0.28f));
            Layer(wax, new Vector2(-1f, -1.5f), Wax, 2f);
            // The edge the stamp left: its far side in light, its near side in shade.
            waxRim ??= WaxRim();
            Layer(waxRim, new Vector2(1f, 1f), new Color(1f, 0.62f, 0.56f, 0.45f));
            Layer(waxRim, Vector2.zero, new Color(0.25f, 0.02f, 0.03f, 0.8f));
            if ((message.stamp?.FactionIcon ?? message.kind?.Icon) is { } sign)
            {
                Rect face = rect.ContractedBy(rect.width * 0.31f);
                GUI.color = new Color(1f, 0.62f, 0.56f, 0.4f);
                GUI.DrawTexture(new Rect(face.x + 1f, face.y + 1f, face.width, face.height), sign, ScaleMode.ScaleToFit);
                GUI.color = new Color(0.25f, 0.02f, 0.03f, 0.85f);
                GUI.DrawTexture(face, sign, ScaleMode.ScaleToFit);
            }
            GUI.color = Color.white;
        });
    }

    // ---- Postmarks ----

    static void Mark(Vector2 centre, MailPostmark mark, int seed, bool withWaves, PaperStandard standard)
    {
        int roll = Gen.HashCombineInt(seed, 7907) & 0xffff;
        float tilt = roll % 41 - 20f;
        // Radio 0.316.0: in the paper's own postmark inks, never fainter than PaperRule.FaintestMarkShare (they were dark on every paper, and lost on a dark one).
        Color ink = PaperStock.ToColour(standard.Marks[(seed & 0xff) % standard.Marks.Count], PaperRule.FaintestMarkShare + roll % 23 / 100f);
        var box = new Rect(centre.x - MarkSize / 2f, centre.y - MarkSize / 2f, MarkSize, MarkSize);
        Turned(centre, tilt, () =>
        {
            GUI.color = ink;
            if (withWaves) GUI.DrawTexture(new Rect(box.xMax - 5f, centre.y - 17f, 64f, 34f), waves ??= Waves());
            GUI.DrawTexture(box, ring ??= Ring());
            GUI.color = Color.white;
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, ink))
            {
                Widgets.Label(new Rect(box.x, centre.y - 17f, box.width, 18f), DayAt(mark.at, mark.tile));
                Widgets.Label(new Rect(box.x, centre.y - 4f, box.width, 18f), HourAt(mark.at, mark.tile));
            }
        });
        Round(centre, MarkSize / 2f - 10f, tilt, Short(mark.place), ink, below: false);
        if (mark.WayLabel.Length > 0) Round(centre, MarkSize / 2f - 10f, tilt, Short(mark.WayLabel), ink, below: true);
    }

    static string Short(string name) => (name.Length > MarkLetters ? name.Substring(0, MarkLetters - 1).TrimEnd() + "." : name).ToUpperInvariant();

    static readonly Dictionary<char, float> widths = new();

    static float WidthOf(char letter)
    {
        if (!widths.TryGetValue(letter, out float wide)) widths[letter] = wide = Mathf.Max(3f, Text.CalcSize(letter.ToString()).x);
        return wide;
    }

    /// <summary>Words round a circle, letter by letter: over its top, or under its foot and still read from left to right.</summary>
    static void Round(Vector2 centre, float radius, float tilt, string words, Color ink, bool below)
    {
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, ink))
        {
            float whole = words.Sum(WidthOf), along = -whole / 2f;
            // A name too long for its half of the ring is set closer.
            float closer = Mathf.Min(1f, radius * 2.5f / Mathf.Max(1f, whole));
            foreach (char letter in words)
            {
                float wide = WidthOf(letter), angle = (along + wide / 2f) * closer / radius * Mathf.Rad2Deg;
                along += wide;
                float turn = tilt + (below ? -angle : angle), up = below ? radius : -radius;
                string one = letter.ToString();
                Turned(centre, turn, () => Widgets.Label(new Rect(centre.x - 10f, centre.y + up - 10f, 20f, 20f), one));
            }
        }
    }

    /// <summary>
    /// Draws something turned about a point. The game's own turning (UI.RotateAroundPivot) takes the point for one on the bare screen, and misses it inside a window or a
    /// scrolled view as soon as the player's UI scale is not 1; this turns first and scales after, so it is right at every scale.
    /// </summary>
    static void Turned(Vector2 about, float degrees, Action draw)
    {
        Matrix4x4 was = GUI.matrix;
        GUI.matrix = Matrix4x4.identity;
        GUIUtility.RotateAroundPivot(degrees, about);
        GUI.matrix = was * GUI.matrix;
        try
        {
            draw();
        }
        finally
        {
            GUI.matrix = was;
        }
    }

    // ---- Dates ----

    internal static float LongitudeOf(PlanetTile tile) => tile.Valid ? Find.WorldGrid.LongLatOf(tile).x : Find.AnyPlayerHomeMap is { } home ? Find.WorldGrid.LongLatOf(home.Tile).x : 0f;

    /// <summary>A day as its place's own clock had it: "5 Apr".</summary>
    internal static string DayAt(long at, PlanetTile tile)
    {
        float longitude = LongitudeOf(tile);
        return "PhobosRadioPost_MarkDay".Translate((GenDate.DayOfQuadrum(at, longitude) + 1).Named("DAY"), GenDate.Quadrum(at, longitude).LabelShort().Named("QUADRUM")).Resolve();
    }

    static string HourAt(long at, PlanetTile tile) => "PhobosRadioPost_MarkHour".Translate(GenDate.HourOfDay(at, LongitudeOf(tile)).Named("HOUR")).Resolve();

    /// <summary>A day and hour in one line, as a place's own clock had it.</summary>
    public static string DateAt(long at, PlanetTile tile) => DayAt(at, tile) + " " + GenDate.Year(at, LongitudeOf(tile)) + ", " + HourAt(at, tile);

    // ---- Pictures made once ----

    static Texture2D Make(int wide, int high, Func<int, int, float> alpha)
    {
        var made = new Texture2D(wide, high, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "PhobosMailPaper" };
        var pixels = new Color32[wide * high];
        for (int y = 0; y < high; y++)
            for (int x = 0; x < wide; x++) pixels[y * wide + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x, y)) * 255f));
        made.SetPixels32(pixels);
        made.Apply();
        return made;
    }

    /// <summary>Ink that did not take everywhere: a share of each small patch is thin.</summary>
    static float Worn(int x, int y) => 0.72f + 0.28f * Mathf.PerlinNoise(x * 0.11f, y * 0.11f) - ((Gen.HashCombineInt(x, y) & 15) == 0 ? 0.3f : 0f);

    static Texture2D Ring()
    {
        const int Size = 192;
        return Make(Size, Size, (x, y) =>
        {
            float off = Mathf.Sqrt((x - Size / 2f + 0.5f) * (x - Size / 2f + 0.5f) + (y - Size / 2f + 0.5f) * (y - Size / 2f + 0.5f));
            float outer = 1.6f - Mathf.Abs(off - Size * 0.485f), inner = 1.2f - Mathf.Abs(off - Size * 0.30f);
            return Mathf.Max(outer, inner) * Worn(x, y);
        });
    }

    const int WaxSize = 128;

    static float WaxOff(int x, int y) => Mathf.Sqrt((x - WaxSize / 2f + 0.5f) * (x - WaxSize / 2f + 0.5f) + (y - WaxSize / 2f + 0.5f) * (y - WaxSize / 2f + 0.5f));

    /// <summary>A drop of wax as it ran: round, with a few bulges.</summary>
    static Texture2D WaxBlob() => Make(WaxSize, WaxSize, (x, y) =>
    {
        float turn = Mathf.Atan2(y - WaxSize / 2f, x - WaxSize / 2f);
        return WaxSize * 0.43f * (1f + 0.06f * Mathf.Sin(3f * turn + 1f) + 0.04f * Mathf.Sin(5f * turn + 2f) + 0.025f * Mathf.Sin(8f * turn)) - WaxOff(x, y);
    });

    static Texture2D WaxRim() => Make(WaxSize, WaxSize, (x, y) => 1.8f - Mathf.Abs(WaxOff(x, y) - WaxSize * 0.31f));

    static Texture2D Waves() => Make(128, 68, (x, y) =>
    {
        float line = 0f;
        for (int i = 0; i < 4; i++) line = Mathf.Max(line, 1.7f - Mathf.Abs(y - (10f + i * 16f + 3.6f * Mathf.Sin(x * 0.17f))));
        return line * Worn(x + 40, y) * Mathf.Clamp01((128 - x) / 24f + 0.25f);
    });

    /// <summary>A stamp's sheet, with half a hole bitten out of it every few pixels all round.</summary>
    static Texture2D Perforated()
    {
        const int Wide = 124, High = 152;
        const float Every = 12.4f, Bite = 4.2f;
        return Make(Wide, High, (x, y) =>
        {
            float nearX = Mathf.Abs(Mathf.Repeat(x + 0.5f, Every) - Every / 2f), nearY = Mathf.Abs(Mathf.Repeat(y + 0.5f, High / 12f) - High / 24f);
            float edgeX = Mathf.Min(x + 0.5f, Wide - x - 0.5f), edgeY = Mathf.Min(y + 0.5f, High - y - 0.5f);
            return Mathf.Min(Mathf.Sqrt(nearX * nearX + edgeY * edgeY), Mathf.Sqrt(nearY * nearY + edgeX * edgeX)) - Bite;
        });
    }

    /// <summary>A square stood on its corner.</summary>
    public static void Diamond(Vector2 centre, float size, Color colour) =>
        Turned(centre, 45f, () => Widgets.DrawBoxSolid(new Rect(centre.x - size / 2f, centre.y - size / 2f, size, size), colour));

    /// <summary>A soft round dot, for the map's places and lights.</summary>
    public static Texture2D Disc => disc ??= Make(64, 64, (x, y) => (31f - Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f))) / 2f);
}
