using System.Linq;
using System.Text;
using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A station's own tab (Radio 0.143.0): as tall as it asks to be, but never taller than the room above the inspect pane, so its top and its
/// close button stay on the screen with a large interface scale or a tall pane.
/// </summary>
public abstract class StationTab : ITab
{
    /// <summary>The row of tab buttons between a tab and the pane (the game's own figure, InspectTabBase.TabRect).</summary>
    private const float TabButtonsHeight = 30f;
    private const float Width = 500f;
    /// <summary>However little room there is, a tab is at least this tall, so a little of its list always shows.</summary>
    private const float Least = 300f;

    private readonly float tall;

    protected StationTab(float tall, string labelKey)
    {
        this.tall = tall;
        size = new Vector2(Width, tall);
        this.labelKey = labelKey;
    }

    public override bool IsVisible => SelThing?.TryGetComp<CompRadio>()?.Props.isStation == true;

    protected override void UpdateSize()
    {
        base.UpdateSize();
        size.y = Mathf.Clamp(PaneTopY - TabButtonsHeight - 2f, Least, tall);
    }
}

/// <summary>
/// The station's front panel, as the Log tab (Radio 0.93.0) and the Net tab (Radio 0.143.0) both draw it: a rig's dark faceplate, an amber
/// display with the power the station sends, counters, and the S-meter with its reading. Presentation only.
/// </summary>
public static class StationPanel
{
    public const float LcdHeight = 76f;
    public const float CounterHeight = 34f;
    public const float MeterWidth = 62f;
    public const float Margin = 10f;

    // A rig's dark faceplate and an amber display (agent's choice, from the Log tab's mock-up the owner approved).
    private static readonly Color Faceplate = new(0.13f, 0.15f, 0.17f);
    private static readonly Color FaceplateTop = new(0.17f, 0.19f, 0.22f);
    private static readonly Color FaceEdge = new(0.29f, 0.32f, 0.35f);
    private static readonly Color LcdBack = new(0.09f, 0.07f, 0.04f);
    public static readonly Color Amber = new(1f, 0.70f, 0.28f);
    public static readonly Color AmberDim = new(0.79f, 0.54f, 0.21f);
    /// <summary>A lamp's red while something is being sent.</summary>
    public static readonly Color OnAir = new(0.80f, 0.17f, 0.13f);
    private static readonly Color LampInk = new(1f, 0.93f, 0.88f);
    public const float LampWidth = 62f;
    private static readonly Color CounterBack = new(0f, 0f, 0f, 0.25f);
    private static readonly Color MeterOn = new(0.56f, 0.82f, 0.44f);
    private static readonly Color MeterOff = new(0.20f, 0.23f, 0.26f);

    /// <summary>The faceplate behind everything on the panel.</summary>
    public static void Plate(Rect panel)
    {
        Widgets.DrawBoxSolid(panel, Faceplate);
        Widgets.DrawBoxSolid(new Rect(panel.x, panel.y, panel.width, panel.height * 0.4f), FaceplateTop);
        GUI.color = FaceEdge;
        Widgets.DrawBox(panel);
        GUI.color = Color.white;
    }

    /// <summary>The amber display at the panel's top: two large readings, and a dim line under them. Returns its rect; its third line, under
    /// those, is the caller's (<see cref="DisplayLine"/>).</summary>
    public static Rect Display(Rect panel, string left, string right, string smallLeft, string smallRight)
    {
        var lcd = new Rect(panel.x + Margin, panel.y + Margin, panel.width - 2f * Margin, LcdHeight);
        Widgets.DrawBoxSolid(lcd, LcdBack);
        GUI.color = Color.black;
        Widgets.DrawBox(lcd);
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperLeft, Amber))
            Widgets.Label(new Rect(lcd.x + 10f, lcd.y + 4f, lcd.width * 0.62f, 30f), left);
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperRight, Amber))
            Widgets.Label(new Rect(lcd.x, lcd.y + 4f, lcd.width - 10f, 30f), right);
        float smallWidth = smallRight.Length > 0 ? lcd.width * 0.6f : lcd.width - 20f;
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, AmberDim))
            Widgets.Label(new Rect(lcd.x + 10f, lcd.y + 32f, smallWidth, 18f), smallLeft.Truncate(smallWidth));
        if (smallRight.Length > 0)
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, AmberDim))
                Widgets.Label(new Rect(lcd.x, lcd.y + 32f, lcd.width - 10f, 18f), smallRight);
        GUI.color = Color.white;
        return lcd;
    }

    /// <summary>The display's third line.</summary>
    public static Rect DisplayLine(Rect lcd) => new(lcd.x + 10f, lcd.y + 50f, lcd.width - 20f, 22f);

    /// <summary>A lamp at the right end of the display's third line (Radio 0.143.0 on the Net tab; here since 0.145.0): filled in its colour while
    /// lit, an outline while not.</summary>
    public static void Lamp(Rect line, string label, bool lit, Color colour, string tip)
    {
        var rect = new Rect(line.xMax - LampWidth, line.y + 2f, LampWidth, 17f);
        if (lit) Widgets.DrawBoxSolid(rect, colour);
        GUI.color = lit ? LampInk : AmberDim;
        Widgets.DrawBox(rect);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, lit ? LampInk : AmberDim))
            Widgets.Label(rect, label);
        GUI.color = Color.white;
        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, tip);
    }

    /// <summary>What the station sends, through its amplifiers: "TX 400 W" in the display, the radio's own power beside it, each amplifier in
    /// the tooltip. Engineer mode adds the level in dBm.</summary>
    public static void PowerLine(CompRadio radio, Rect rect)
    {
        StationTransmit power = StationLogbook.PowerOf(radio);
        string watts = Watts(power.PeakWatts);
        string tx = RadioMod.Settings.displayMode == DisplayMode.Engineer
            ? "PhobosRadioLog_PanelPowerDbm".Translate(watts.Named("WATTS"), Decibels.FromWatts(Mathf.Max(power.PeakWatts, 0.001f)).ToString("0.0").Named("DBM")).Resolve()
            : "PhobosRadioLog_PanelPower".Translate(watts.Named("WATTS")).Resolve();
        float txWidth;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, Amber))
        {
            txWidth = Text.CalcSize(tx).x + 10f;
            Widgets.Label(new Rect(rect.x, rect.y, txWidth, rect.height), tx);
        }
        bool anyOn = power.Amplifiers.Any(a => a.Powered);
        string how = power.Amplifiers.Count == 0
            ? "PhobosRadioLog_PowerRigOnly".Translate(Watts(power.RigWatts).Named("RIG")).Resolve()
            : anyOn && power.PeakWatts > power.RigWatts
                ? "PhobosRadioLog_PowerAmplified".Translate(Watts(power.RigWatts).Named("RIG")).Resolve()
                : "PhobosRadioLog_PowerAmplifierOff".Translate(Watts(power.RigWatts).Named("RIG")).Resolve();
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, AmberDim))
            Widgets.Label(new Rect(rect.x + txWidth, rect.y, rect.width - txWidth, rect.height), how.Truncate(rect.width - txWidth));
        if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, PowerTip(power));
    }

    private static string PowerTip(StationTransmit power)
    {
        var tip = new StringBuilder();
        tip.Append("PhobosRadioLog_PowerTip".Translate(Watts(power.PeakWatts).Named("WATTS"), Watts(power.RigWatts).Named("RIG")).Resolve());
        foreach (AmplifierLine amplifier in power.Amplifiers)
        {
            tip.Append("\n\n");
            tip.Append(amplifier.Powered
                ? "PhobosRadioLog_PowerTipAmplifier".Translate(amplifier.Thing.LabelCap.Named("AMPLIFIER"), Watts(amplifier.Watts).Named("OUTPUT"),
                    Watts(amplifier.RatedWatts).Named("RATED")).Resolve()
                : "PhobosRadioLog_PowerTipAmplifierOff".Translate(amplifier.Thing.LabelCap.Named("AMPLIFIER")).Resolve());
        }
        return tip.ToString();
    }

    /// <summary>Watts as the display shows them: whole watts, or one decimal below ten (a hand-held's 5 W, a QRP rig's 0.5 W).</summary>
    public static string Watts(float watts) => watts >= 10f ? watts.ToString("0") : watts.ToString("0.#");

    /// <summary>A row of four counters under the display, each in its colour; returns the y below them.</summary>
    public static float Counters(Rect lcd, float y, params (int Count, string Label, Color Colour)[] counters)
    {
        float width = (lcd.width - (counters.Length - 1) * 6f) / counters.Length;
        for (int i = 0; i < counters.Length; i++)
        {
            var rect = new Rect(lcd.x + i * (width + 6f), y, width, CounterHeight);
            Widgets.DrawBoxSolid(rect, CounterBack);
            using (new TextBlock(GameFont.Small, TextAnchor.UpperCenter, counters[i].Colour))
                Widgets.Label(new Rect(rect.x, rect.y + 1f, rect.width, 20f), "<b>" + counters[i].Count + "</b>");
            using (new TextBlock(GameFont.Tiny, TextAnchor.LowerCenter, ColoredText.SubtleGrayColor))
                Widgets.Label(new Rect(rect.x, rect.y, rect.width, rect.height - 1f), counters[i].Label);
        }
        return y + CounterHeight;
    }

    /// <summary>The S-meter: bars, and under them the reading (Operator and Engineer) or a word (Plain, which never shows a decibel); or
    /// <paramref name="instead"/>.</summary>
    public static void Meter(Rect rect, SReading reading, string? instead = null)
    {
        PhobosRows.SegmentMeter(new Rect(rect.x, rect.y, rect.width, 14f), reading.Lit, SMeter.Segments, 9, MeterOn, PhobosWidgets.Bad, MeterOff);
        string label = instead ?? (RadioMod.Settings.displayMode == DisplayMode.Plain ? PlainWords(reading) : ReadingText(reading));
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperRight, reading.Lit > 0 ? Amber : ColoredText.SubtleGrayColor))
            Widgets.Label(new Rect(rect.x - 30f, rect.y + 15f, rect.width + 30f, 16f), label);
    }

    /// <summary>What the meter says of somebody, as a sentence at the player's depth.</summary>
    public static string MeterTip(SReading reading, string who, double receivedDbm, double mhz) => RadioMod.Settings.displayMode switch
    {
        DisplayMode.Plain => "PhobosRadioLog_MeterTipPlain".Translate(who.Named("PLACE"), PlainWords(reading).Named("WORDS")).Resolve(),
        DisplayMode.Operator => "PhobosRadioLog_MeterTipOperator".Translate(who.Named("PLACE"), ReadingText(reading).Named("READING")).Resolve(),
        _ => "PhobosRadioLog_MeterTipEngineer".Translate(who.Named("PLACE"), ReadingText(reading).Named("READING"), receivedDbm.ToString("0").Named("DBM"),
            SMeter.S9Dbm(mhz).ToString("0").Named("S9"), SMeter.DbPerUnit.ToString("0").Named("STEP")).Resolve(),
    };

    public static string ReadingText(SReading reading) =>
        reading.Units < 1 ? "PhobosRadioLog_SBelowOne".Translate().Resolve()
        : reading.OverDb > 0 ? "PhobosRadioLog_SOver".Translate(reading.OverDb.Named("OVER")).Resolve()
        : "PhobosRadioLog_SUnits".Translate(reading.Units.Named("UNITS")).Resolve();

    private static string PlainWords(SReading reading) => SMeter.PlainStrength(reading) switch
    {
        0 => "PhobosRadioLog_Plain0".Translate().Resolve(),
        1 => "PhobosRadioLog_Plain1".Translate().Resolve(),
        2 => "PhobosRadioLog_Plain2".Translate().Resolve(),
        3 => "PhobosRadioLog_Plain3".Translate().Resolve(),
        _ => "PhobosRadioLog_Plain4".Translate().Resolve(),
    };

    /// <summary>A faction's icon in its colour, as the game's Factions tab draws it.</summary>
    public static void FactionIcon(Faction? faction, Rect rect)
    {
        if (faction?.def.FactionIcon is not { } icon) return;
        GUI.color = faction.Color;
        GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit);
        GUI.color = Color.white;
    }

    /// <summary>A grey sentence where a list has nothing to show; returns the y below it.</summary>
    public static float DimLine(float width, float y, string text)
    {
        float height;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Color.gray))
        {
            height = Text.CalcHeight(text, width - 12f);
            Widgets.Label(new Rect(6f, y, width - 12f, height), text);
        }
        return y + height + 8f;
    }
}
