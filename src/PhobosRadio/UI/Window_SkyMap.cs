using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Radio.UI;

/// <summary>
/// The colony's map of the sky in hydrogen (Radio 0.185.0; docs/development/radio-hydrogen-line.md, HL17): the map as strength or as speed, the galaxy from above once its turning is
/// known, the line at whatever place the mouse is over, the telescopes, and everything found. Presentation only: <see cref="SkySurvey"/> holds and decides.
/// <para>Cost: nothing while shut. Open, the pictures (<see cref="SkyMapPicture"/>), a few hundred small boxes a frame, and one line of the sky when the mouse moves to another place.</para>
/// </summary>
public class Window_SkyMap : Window
{
    const string Key = "The sky map window";
    const float MapHigh = 264f, LineHigh = 168f, Gap = 8f, RowHigh = 24f;
    /// <summary>What a line is drawn over again at, for the faint things beside the bright.</summary>
    const float Closer = 25f;

    enum View { Strength, Speed, Above }

    static readonly Color Soft = new(0.74f, 0.77f, 0.79f), Ink = new(1f, 0.85f, 0.5f), Panel = new(0.05f, 0.055f, 0.075f), Grid = new(1f, 1f, 1f, 0.09f);
    static readonly Color LineFill = new(0.93f, 0.70f, 0.29f, 0.35f), LineEdge = new(1f, 0.84f, 0.45f), CloseInk = new(0.45f, 0.85f, 0.85f, 0.8f), Mark = new(0.55f, 0.95f, 0.95f);

    static View view;
    readonly double[] line = new double[Galaxy.Channels];
    int column = -1, row = -1;
    /// <summary>How well the strip was known when the line was last worked out.</summary>
    float lineWeight = -1f;
    bool known;
    Vector2 scroll;

    public Window_SkyMap()
    {
        doCloseX = true;
        doCloseButton = true;
        draggable = true;
        closeOnClickedOutside = true;
        absorbInputAroundWindow = false;
        forcePause = false;
    }

    public override Vector2 InitialSize => new(860f, 780f);

    /// <summary>The button that opens it: on a telescope in orbit and on a radio station.</summary>
    public static Command_Action Button() => new()
    {
        defaultLabel = "PhobosRadioSky_Button".Translate(),
        defaultDesc = "PhobosRadioSky_ButtonDesc".Translate(),
        icon = SkyMapTextures.Map,
        action = Open,
    };

    public static void Open()
    {
        Find.WindowStack.TryRemove(typeof(Window_SkyMap), doCloseSound: false);
        Find.WindowStack.Add(new Window_SkyMap());
        if (Seen.Wants("radio.sky-map")) Seen.Note("radio.sky-map", null, SkySurvey.Weights.Count(weight => weight > 0f) + " strips");
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (UiGuard.Resting(Key)) { UiGuard.Fallback(inRect); return; }
        try { Draw(inRect); } catch (Exception e) { UiGuard.Report(Key, e); }
    }

    void Draw(Rect inRect)
    {
        bool turning = SkySurvey.Found(SkyFindingKind.Curve);
        if (view == View.Above && !turning) view = View.Strength;
        SkyMapPicture.Update(view == View.Above);
        SkyFinding? whole = SkySurvey.Findings.FirstOrDefault(finding => finding.kind == SkyFindingKind.Whole);
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(inRect.x, inRect.y, 420f, 34f), whole?.RenamableLabel.CapitalizeFirst() ?? "PhobosRadioSky_Title".Translate().Resolve());
        Views(new Rect(inRect.xMax - 390f, inRect.y + 6f, 350f, 22f), turning);

        var map = new Rect(inRect.x, inRect.y + 40f, inRect.width, MapHigh);
        Widgets.DrawBoxSolid(map, Panel);
        if (view == View.Above) FromAbove(map);
        else Map(map);
        var lower = new Rect(inRect.x, map.yMax + Gap, inRect.width, LineHigh);
        Line(lower);
        float top = lower.yMax + Gap, high = inRect.yMax - CloseButSize.y - 8f - top, half = (inRect.width - Gap) / 2f;
        InGroup(new Rect(inRect.x, top, half, high), Telescopes);
        InGroup(new Rect(inRect.x + half + Gap, top, half, high), Findings);
    }

    /// <summary>A panel drawn from its own corner, as the section bar begins at the left edge of whatever it is drawn in.</summary>
    static void InGroup(Rect rect, Action<Rect> draw)
    {
        Widgets.BeginGroup(rect);
        try { draw(new Rect(0f, 0f, rect.width, rect.height)); }
        finally { Widgets.EndGroup(); }
    }

    static void Views(Rect rect, bool turning)
    {
        float wide = (rect.width - 8f) / 3f;
        if (PhobosRows.Toggle(new Rect(rect.x, rect.y, wide, rect.height), "PhobosRadioSky_ViewStrength".Translate(), view == View.Strength, "PhobosRadioSky_ViewStrengthTip".Translate())) view = View.Strength;
        if (PhobosRows.Toggle(new Rect(rect.x + wide + 4f, rect.y, wide, rect.height), "PhobosRadioSky_ViewSpeed".Translate(), view == View.Speed, "PhobosRadioSky_ViewSpeedTip".Translate())) view = View.Speed;
        var last = new Rect(rect.x + 2f * (wide + 4f), rect.y, wide, rect.height);
        if (PhobosRows.Toggle(last, "PhobosRadioSky_ViewAbove".Translate(), view == View.Above, (turning ? "PhobosRadioSky_ViewAboveTip" : "PhobosRadioSky_ViewAboveNot").Translate()) && turning) view = View.Above;
        if (!turning) Widgets.DrawBoxSolid(last, new Color(0f, 0f, 0f, 0.45f));
    }

    // ---- The map ----

    void Map(Rect rect)
    {
        GUI.DrawTexture(rect, view == View.Speed ? SkyMapPicture.Speed : SkyMapPicture.Strength, ScaleMode.StretchToFill);
        float wide = rect.width / SkySurveyRule.Columns, high = rect.height / SkySurveyRule.Rows;
        for (int i = 1; i < 6; i++) Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + rect.height * i / 6f, rect.width, 1f), Grid);
        for (int i = 1; i < 12; i++) Widgets.DrawBoxSolid(new Rect(rect.x + rect.width * i / 12f, rect.y, 1f, rect.height), Grid);
        // The strips telescopes are on now, as far as they have come; and the one asked for.
        foreach (WorldObject_PhobosSatellite satellite in SkySurvey.Telescopes())
            if (!satellite.Silent && satellite.Listening.row is >= 0 and var on)
            {
                float done = Mathf.Clamp01(satellite.Listening.hours / satellite.Payload.telescope!.hoursPerStrip);
                Widgets.DrawBoxSolid(new Rect(rect.x, rect.y + on * high, rect.width * done, high), new Color(Mark.r, Mark.g, Mark.b, 0.28f));
                Widgets.DrawBoxSolid(new Rect(rect.x + rect.width * done - 1f, rect.y + on * high - 2f, 2f, high + 4f), Mark);
            }
        if (SkySurvey.Wanted >= 0) Outline(new Rect(rect.x, rect.y + SkySurvey.Wanted * high, rect.width, high), PhobosWidgets.Caution);
        foreach (SkyFinding finding in SkySurvey.Findings)
        {
            if (finding.kind != SkyFindingKind.Cloud || finding.cloud >= SkySurvey.Galaxy.Clouds.Count) continue;
            (double c, double r) = SkySurveyRule.Spot(SkySurvey.Galaxy.Clouds[finding.cloud].Direction);
            var at = new Vector2(rect.x + (float)(c + 0.5) * wide, rect.y + (float)(r + 0.5) * high);
            Ring(at, 9f, Mark);
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Mark))
            {
                float length = Text.CalcSize(finding.RenamableLabel).x + 4f;
                Widgets.Label(new Rect(at.x + 12f + length > rect.xMax ? at.x - 12f - length : at.x + 12f, at.y - 9f, length, 18f), finding.RenamableLabel);
            }
        }
        if (!Mouse.IsOver(rect)) return;
        Vector2 mouse = Event.current.mousePosition;
        Look(Mathf.Clamp((int)((mouse.x - rect.x) / wide), 0, SkySurveyRule.Columns - 1), Mathf.Clamp((int)((mouse.y - rect.y) / high), 0, SkySurveyRule.Rows - 1));
        Outline(new Rect(rect.x, rect.y + row * high, rect.width, high), new Color(1f, 1f, 1f, 0.5f));
        Widgets.DrawBoxSolid(new Rect(rect.x + (column + 0.5f) * wide, rect.y, 1f, rect.height), new Color(1f, 1f, 1f, 0.35f));
        TooltipHandler.TipRegion(rect, () => StripTip(row), 90210185);
        if (!Widgets.ButtonInvisible(rect)) return;
        if (SkySurvey.Want(row)) SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
        else Messages.Message((SkySurvey.Telescopes().Any(satellite => !satellite.Dead) ? "PhobosRadioSky_WantNotKnown" : "PhobosRadioSky_WantNoTelescope").Translate(), MessageTypeDefOf.RejectInput, historical: false);
    }

    static string StripTip(int row)
    {
        float weight = SkySurvey.Weights[row];
        string text = "PhobosRadioSky_StripTip".Translate(SkySurvey.HeightText(row).Named("STRIP")).Resolve() + "\n";
        text += weight <= 0f ? "PhobosRadioSky_StripUnknown".Translate().Resolve() : "PhobosRadioSky_StripKnown".Translate(SkySurveyRule.NoiseOf(weight).ToString("0.000").Named("KELVIN")).Resolve();
        return text + "\n\n" + (SkySurvey.Wanted == row ? "PhobosRadioSky_StripWanted" : "PhobosRadioSky_StripWant").Translate().Resolve();
    }

    static void Outline(Rect rect, Color colour)
    {
        GUI.color = colour;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;
    }

    static void Ring(Vector2 middle, float radius, Color colour)
    {
        Vector2 last = middle + new Vector2(radius, 0f);
        for (int i = 1; i <= 16; i++)
        {
            float angle = Mathf.PI * 2f * i / 16f;
            Vector2 next = middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            Widgets.DrawLine(last, next, colour, 1f);
            last = next;
        }
    }

    // ---- The galaxy from above ----

    static void FromAbove(Rect rect)
    {
        Galaxy galaxy = SkySurvey.Galaxy;
        var picture = new Rect(rect.x, rect.y, rect.height, rect.height);
        GUI.DrawTexture(picture, SkyMapPicture.Above, ScaleMode.StretchToFill);
        (double across, double up) = SkyMapArt.Us(galaxy);
        var us = new Vector2(picture.center.x + (float)across * picture.width / 2f, picture.center.y - (float)up * picture.height / 2f);
        Ring(us, 5f, Mark);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Mark)) Widgets.Label(new Rect(us.x + 9f, us.y - 9f, 120f, 18f), "PhobosRadioSky_Us".Translate());
        var side = new Rect(picture.xMax + 16f, rect.y + 10f, rect.xMax - picture.xMax - 28f, rect.height - 20f);
        const float High = 42f;
        float wide = (side.width - 8f) / 2f;
        void Tile(int at, string label, string value, string tip) => PhobosRows.Tile(new Rect(side.x + at % 2 * (wide + 8f), side.y + at / 2 * (High + 8f), wide, High), label, value, Color.white, tip);
        Tile(0, "PhobosRadioSky_TileArms".Translate(), galaxy.Arms.ToString(), "PhobosRadioSky_TileArmsTip".Translate(galaxy.PitchDegrees.ToString("0").Named("DEGREES")));
        Tile(1, "PhobosRadioSky_TileFar".Translate(), "PhobosRadioSky_LightYears".Translate(SkySurvey.LightYears(galaxy.OurKpc).Named("FAR")).Resolve(), "PhobosRadioSky_TileFarTip".Translate());
        Tile(2, "PhobosRadioSky_TileSpeed".Translate(), "PhobosRadioSky_Kms".Translate(galaxy.OurSpeedKms.ToString("0").Named("SPEED")).Resolve(), "PhobosRadioSky_TileSpeedTip".Translate());
        Tile(3, "PhobosRadioSky_TileYear".Translate(), "PhobosRadioSky_MillionYears".Translate(SkySurvey.YearText().Named("YEAR")).Resolve(), "PhobosRadioSky_TileYearTip".Translate());
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(side.x, side.y + 2f * (High + 8f) + 6f, side.width, side.height - 2f * (High + 8f) - 6f), "PhobosRadioSky_AboveText".Translate());
    }

    // ---- The line ----

    /// <summary>Works out the line at a place, when it is another one or its strip is better known than it was.</summary>
    void Look(int atColumn, int atRow)
    {
        if (column == atColumn && row == atRow && lineWeight == SkySurvey.Weights[atRow]) return;
        (column, row, lineWeight) = (atColumn, atRow, SkySurvey.Weights[atRow]);
        known = SkyMapPicture.Line(column, row, line);
    }

    /// <summary>Before the mouse has been anywhere: the galaxy's middle, or the first strip there is.</summary>
    void LookSomewhere()
    {
        if (row >= 0 && lineWeight == SkySurvey.Weights[row] && (known || lineWeight > 0f)) return;
        if (row >= 0 && SkySurvey.Weights[row] > 0f)
        {
            Look(column, row);
            return;
        }
        if (row >= 0) return;
        Galaxy galaxy = SkySurvey.Galaxy;
        for (int step = 0; step < 36; step++)
        {
            (double c, double r) = SkySurveyRule.Spot(galaxy.OnPlane(Mathf.PI * 2f * step / 36f + 0.6f));
            int atRow = Mathf.Clamp(Mathf.RoundToInt((float)r), 0, SkySurveyRule.Rows - 1);
            if (SkySurvey.Weights[atRow] <= 0f) continue;
            Look(Mathf.Clamp(Mathf.RoundToInt((float)c), 0, SkySurveyRule.Columns - 1), atRow);
            return;
        }
        for (int atRow = 0; atRow < SkySurveyRule.Rows; atRow++)
            if (SkySurvey.Weights[atRow] > 0f)
            {
                Look(0, atRow);
                return;
            }
    }

    void Line(Rect rect)
    {
        LookSomewhere();
        Widgets.DrawBoxSolid(rect, Panel);
        string title = row < 0 || !known ? "PhobosRadioSky_LineNone".Translate().Resolve()
            : "PhobosRadioSky_LineAt".Translate(SkySurvey.HeightText(row).Named("STRIP"), (360f * (column + 0.5f) / SkySurveyRule.Columns).ToString("0").Named("ROUND")).Resolve();
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Ink)) Widgets.Label(new Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, 22f), title);
        var plot = new Rect(rect.x + 44f, rect.y + 30f, rect.width - 56f, rect.height - 54f);
        float At(double speedKms) => plot.x + (float)((speedKms + Galaxy.MostKms) / (2 * Galaxy.MostKms)) * plot.width;
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperCenter, Soft))
            for (int speed = -300; speed <= 300; speed += 100)
            {
                Widgets.DrawBoxSolid(new Rect(At(speed), plot.y, 1f, plot.height), speed == 0 ? new Color(1f, 1f, 1f, 0.25f) : Grid);
                // By speed for most, by the frequency it is heard on for an engineer.
                Widgets.Label(new Rect(At(speed) - 45f, plot.yMax + 2f, 90f, 18f), RadioMod.Settings.displayMode == DisplayMode.Engineer ? SkySurveyRule.HeardMHz(speed).ToString("0.000") : speed.ToString());
            }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, new Color(0.45f, 0.65f, 1f))) Widgets.Label(new Rect(plot.x + 4f, plot.y, 220f, 18f), "PhobosRadioSky_AxisComing".Translate());
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, new Color(1f, 0.5f, 0.42f))) Widgets.Label(new Rect(plot.xMax - 224f, plot.y, 220f, 18f), "PhobosRadioSky_AxisGoing".Translate());
        if (row < 0 || !known) return;
        double most = 1;
        foreach (double kelvin in line) most = Math.Max(most, kelvin);
        float foot = plot.yMax, tall = plot.height - 18f, wide = plot.width / Galaxy.Channels;
        var last = Vector2.zero;
        var lastClose = Vector2.zero;
        for (int i = 0; i < Galaxy.Channels; i++)
        {
            float x = plot.x + i * wide, high = (float)(Math.Max(0, line[i]) / most) * tall, close = Mathf.Clamp((float)(line[i] * Closer / most), -0.1f, 1f) * tall;
            Widgets.DrawBoxSolid(new Rect(x, foot - high, wide + 0.5f, high), LineFill);
            var next = new Vector2(x + wide / 2f, foot - high);
            var nextClose = new Vector2(x + wide / 2f, Mathf.Min(foot, foot - close));
            if (i > 0)
            {
                // The same line drawn large, for what is faint beside it; left out where it runs off the top.
                if (close < tall || lastClose.y > foot - tall) Widgets.DrawLine(lastClose, nextClose, CloseInk, 1f);
                Widgets.DrawLine(last, next, LineEdge, 1f);
            }
            (last, lastClose) = (next, nextClose);
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, Soft))
        {
            Widgets.Label(new Rect(rect.x, foot - tall - 8f, 40f, 18f), most.ToString(most < 10 ? "0.0" : "0") + " K");
            Widgets.Label(new Rect(rect.x, foot - 14f, 40f, 18f), "0");
        }
        TooltipHandler.TipRegion(rect, () => "PhobosRadioSky_LineTip".Translate(Closer.ToString("0").Named("TIMES")), 90210186);
    }

    // ---- The telescopes and what is found ----

    static void Telescopes(Rect rect)
    {
        float y = PhobosRows.SectionBar(0f, rect.width, null, "PhobosRadioSky_Telescopes".Translate());
        int heard = 0;
        foreach (float weight in SkySurvey.Weights)
            if (weight > 0f) heard++;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, Color.white))
            Widgets.Label(new Rect(rect.x + 6f, y, rect.width - 12f, 22f), "PhobosRadioSky_Progress".Translate(heard.Named("DONE"), SkySurveyRule.Rows.Named("ALL")).Resolve());
        y += 22f;
        PhobosRows.ThinBar(new Rect(rect.x + 6f, y, rect.width - 12f, 5f), heard / (float)SkySurveyRule.Rows, Ink);
        y += 12f;
        using var block = new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft);
        void Say(string text)
        {
            float high = Text.CalcHeight(text, rect.width - 12f);
            if (y + high <= rect.yMax) Widgets.Label(new Rect(rect.x + 6f, y, rect.width - 12f, high), text);
            y += high + 3f;
        }
        if (SkySurvey.Waiting.Count > 0) Say("PhobosRadioSky_WaitingText".Translate(SkySurvey.Waiting.Count.Named("COUNT")).Resolve());
        bool any = false;
        foreach (WorldObject_PhobosSatellite satellite in SkySurvey.Telescopes())
        {
            any = true;
            Say("<b>" + satellite.Label + "</b>: " + SkySurvey.InspectText(satellite).Replace("\n", " "));
        }
        if (!any) Say("PhobosRadioSky_NoTelescope".Translate().Resolve());
    }

    void Findings(Rect rect)
    {
        IReadOnlyList<SkyFinding> findings = SkySurvey.Findings;
        float top = PhobosRows.SectionBar(0f, rect.width, null, "PhobosRadioSky_Findings".Translate(), findings.Count == 0 ? null : findings.Count.ToString());
        var body = new Rect(0f, top, rect.width, rect.height - top);
        if (findings.Count == 0)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(body.ContractedBy(6f, 0f), "PhobosRadioSky_NoFindings".Translate());
            return;
        }
        var inner = new Rect(0f, 0f, body.width - 16f, findings.Count * RowHigh);
        Widgets.BeginScrollView(body, ref scroll, inner);
        for (int i = 0; i < findings.Count; i++)
        {
            // The newest first.
            SkyFinding finding = findings[findings.Count - 1 - i];
            var at = new Rect(0f, i * RowHigh, inner.width, RowHigh);
            if (at.yMax < scroll.y || at.y > scroll.y + body.height) continue;
            Widgets.DrawHighlightIfMouseover(at);
            float right = at.xMax - 4f;
            if (finding.Named)
            {
                var button = new Rect(right - 64f, at.y + 2f, 64f, RowHigh - 4f);
                if (Widgets.ButtonText(button, "PhobosRadioSky_Rename".Translate())) Find.WindowStack.Add(new Dialog_RenameSkyFinding(finding));
                right = button.x - 6f;
            }
            string who = "PhobosRadioSky_FoundBy".Translate(finding.finder.Named("PAWN")).Resolve();
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleRight, Soft))
            {
                float wide = Text.CalcSize(who).x + 4f;
                Widgets.Label(new Rect(right - wide, at.y, wide, RowHigh), who);
                right -= wide + 6f;
            }
            var label = new Rect(at.x + 6f, at.y, right - at.x - 6f, RowHigh);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, finding.kind == SkyFindingKind.Cloud ? Mark : Ink)) Widgets.Label(label, finding.Label.Truncate(label.width));
            string date = GenDate.DateFullStringAt(GenDate.TickGameToAbs(finding.tick), Find.AnyPlayerHomeMap is { } home ? Find.WorldGrid.LongLatOf(home.Tile) : Vector2.zero);
            TooltipHandler.TipRegion(label, finding.Label + "\n" + date);
            if (finding.kind != SkyFindingKind.Cloud || finding.cloud >= SkySurvey.Galaxy.Clouds.Count || !Widgets.ButtonInvisible(label)) continue;
            // A cloud's own place, and its line.
            (double c, double r) = SkySurveyRule.Spot(SkySurvey.Galaxy.Clouds[finding.cloud].Direction);
            if (view == View.Above) view = View.Strength;
            Look(Mathf.Clamp(Mathf.RoundToInt((float)c), 0, SkySurveyRule.Columns - 1), Mathf.Clamp(Mathf.RoundToInt((float)r), 0, SkySurveyRule.Rows - 1));
        }
        Widgets.EndScrollView();
    }
}

/// <summary>Another name for a cloud, or for the whole galaxy.</summary>
public class Dialog_RenameSkyFinding : Dialog_Rename<SkyFinding>
{
    public Dialog_RenameSkyFinding(SkyFinding finding) : base(finding) { }

    protected override int MaxNameLength => 40;
    /// <summary>An empty name gives it back the one its finder chose.</summary>
    protected override AcceptanceReport NameIsValid(string name) => true;
}

/// <summary>The map's button.</summary>
[StaticConstructorOnStartup]
public static class SkyMapTextures
{
    public static readonly Texture2D Map = ContentFinder<Texture2D>.Get("Phobos/Radio/Satellites/SkyMap", reportFailure: false) ?? SatelliteTextures.Passes;
}
