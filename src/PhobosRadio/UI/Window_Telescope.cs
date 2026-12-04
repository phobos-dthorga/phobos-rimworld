using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Radio.UI;

/// <summary>The telescopes' screens, in the order of their tabs and number keys.</summary>
public enum TelescopeScreen { Sky, Pulsars, Chemistry, Rocks, Galaxy, Odd, Book, Valley }

/// <summary>
/// The telescopes' desk (Radio 0.193.0; docs/development/radio-huge-telescopes.md, "How it looks"; the owner's wish: "visually striking with its UIs as well, perhaps in more ways than one"):
/// the sky over the telescope, a pulsar's ridge, chemistry between the stars, a rock on its way, another galaxy speed by speed, the signal that is not natural, and the book of finds.
/// Presentation only: <see cref="Telescopes"/> and <see cref="TelescopeFinds"/> hold and decide. Number keys change screens; up and down choose a dial, left and right turn it.
/// <para>Cost: nothing while shut. Open, only the screen that is looked at is worked out, and its moving pictures 12 times a second at the most; the one heavy sum, another galaxy's gas, runs
/// beside the game and is thrown away on closing.</para>
/// </summary>
public partial class Window_Telescope : Window
{
    const string Key = "The telescope window";
    const float SideWide = 290f, Gap = 10f, PictureGap = 8f;
    static readonly Color Soft = new(0.74f, 0.77f, 0.79f), Ink = new(1f, 0.85f, 0.5f), Back = new(0.016f, 0.024f, 0.055f), Edge = new(1f, 1f, 1f, 0.16f), Mark = new(0.55f, 0.95f, 0.95f);

    static TelescopeScreen screen;
    ITelescope? telescope;
    /// <summary>What was picked on the sky.</summary>
    SkyJob? chosen;

    // The dials of the screen drawn last, for the keys.
    int dial, dials, nudge;
    readonly List<(Building Machine, double Share)> loudest = new();
    int loudestAt = -9999;
    float movedAt;
    Vector2 scroll;

    public Window_Telescope()
    {
        doCloseX = true;
        draggable = true;
        closeOnClickedOutside = false;
        absorbInputAroundWindow = false;
        preventCameraMotion = true;
        forcePause = false;
    }

    public override Vector2 InitialSize => new(Mathf.Min(1090f, Verse.UI.screenWidth - 10f), Mathf.Min(790f, Verse.UI.screenHeight - 40f));

    public static void Open(ITelescope telescope) =>
        Open(telescope, telescope is Outpost_PhobosValley { Finished: false } ? TelescopeScreen.Valley : screen == TelescopeScreen.Valley ? TelescopeScreen.Sky : screen);

    public static void Open(TelescopeScreen on) => Open(Telescopes.All.FirstOrDefault(one => one.Stopped == null) ?? Telescopes.All.FirstOrDefault(), on);

    /// <summary>The station's button: the same window from any radio station, also with no telescope left to select.</summary>
    public static Command_Action Button() => new()
    {
        defaultLabel = "PhobosRadioTelescope_Open".Translate(),
        defaultDesc = "PhobosRadioTelescope_OpenDesc".Translate(),
        icon = CompTelescope.OpenIcon.Texture,
        action = static () => Open(Telescopes.All.Count == 0 ? TelescopeScreen.Book : screen),
    };

    static void Open(ITelescope? telescope, TelescopeScreen on)
    {
        Find.WindowStack.TryRemove(typeof(Window_Telescope), doCloseSound: false);
        screen = on;
        Find.WindowStack.Add(new Window_Telescope { telescope = telescope });
        Saw();
    }

    /// <summary>For the test list: which screens were looked at.</summary>
    static void Saw()
    {
        if (Seen.Wants("radio.telescope-window", null, screen.ToString())) Seen.Note("radio.telescope-window", null, null, screen.ToString());
    }

    public override void PostClose()
    {
        base.PostClose();
        Hush();
        foreach (PixelSheet sheet in sheets.Values) sheet.Drop();
        sheets.Clear();
        DropGalaxy();
    }

    // ---- Its pictures ----

    readonly Dictionary<string, PixelSheet> sheets = new();
    /// <summary>What each picture was last drawn from, so a still one is drawn once.</summary>
    readonly Dictionary<string, int> drawn = new();

    /// <summary>A picture of this window's, made the first time it is asked for at a size.</summary>
    PixelSheet Sheet(string name, int width, int height)
    {
        if (sheets.TryGetValue(name, out PixelSheet? sheet) && sheet.Width == width && sheet.Height == height) return sheet;
        sheet?.Drop();
        drawn.Remove(name);
        return sheets[name] = new PixelSheet(width, height);
    }

    /// <summary>Whether a picture must be drawn again: what it shows is another thing than it was.</summary>
    bool Changed(string name, int of)
    {
        if (drawn.TryGetValue(name, out int was) && was == of) return false;
        drawn[name] = of;
        return true;
    }

    /// <summary>Whether the moving pictures move on in this frame: 12 times a second.</summary>
    bool moves;

    // ---- The window itself ----

    public override void DoWindowContents(Rect inRect)
    {
        if (UiGuard.Resting(Key)) { UiGuard.Fallback(inRect); return; }
        try { Draw(inRect); } catch (Exception e) { UiGuard.Report(Key, e); }
    }

    void Draw(Rect inRect)
    {
        if (telescope != null && !Telescopes.All.Contains(telescope)) telescope = null;
        telescope ??= Telescopes.All.FirstOrDefault();
        if (screen == TelescopeScreen.Valley && telescope is not Outpost_PhobosValley) screen = TelescopeScreen.Sky;
        Keys();
        moves = Event.current.type == EventType.Repaint && Time.realtimeSinceStartup - movedAt >= 1f / 12f;
        if (moves) movedAt = Time.realtimeSinceStartup;
        Picker(new Rect(inRect.x, inRect.y, inRect.width - 30f, 32f));
        Tabs(new Rect(inRect.x, inRect.y + 38f, inRect.width, 28f));
        var body = new Rect(inRect.x, inRect.y + 74f, inRect.width, inRect.height - 74f - 20f);
        var picture = new Rect(body.x, body.y, body.width - SideWide - Gap, body.height);
        var side = new Rect(picture.xMax + Gap, body.y, SideWide, body.height);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Soft)) Widgets.Label(new Rect(inRect.x, inRect.yMax - 18f, inRect.width, 18f), "PhobosRadioTelescopeUi_Keys".Translate());

        dials = 0;
        InGroup(picture, rect => Page(rect, picture: true));
        float statusHigh = telescope == null ? 0f : 252f;
        InGroup(new Rect(side.x, side.y, side.width, side.height - statusHigh), rect => Page(rect, picture: false));
        if (telescope is { } one) InGroup(new Rect(side.x, side.yMax - statusHigh, side.width, statusHigh), rect => Status(rect, one));
        dial = Mathf.Clamp(dial, 0, Mathf.Max(0, dials - 1));
        nudge = 0;
    }

    void Page(Rect rect, bool picture)
    {
        switch (screen)
        {
            case TelescopeScreen.Sky: if (picture) SkyPicture(rect); else SkySide(rect); break;
            case TelescopeScreen.Pulsars: if (picture) PulsarPicture(rect); else PulsarSide(rect); break;
            case TelescopeScreen.Chemistry: if (picture) ChemistryPicture(rect); else ChemistrySide(rect); break;
            case TelescopeScreen.Rocks: if (picture) RockPicture(rect); else RockSide(rect); break;
            case TelescopeScreen.Galaxy: if (picture) GalaxyPicture(rect); else GalaxySide(rect); break;
            case TelescopeScreen.Odd: if (picture) OddPicture(rect); else OddSide(rect); break;
            case TelescopeScreen.Book: if (picture) BookPicture(rect); else BookSide(rect); break;
            default: if (picture) ValleyPicture(rect); else ValleySide(rect); break;
        }
    }

    static void InGroup(Rect rect, Action<Rect> draw)
    {
        Widgets.BeginGroup(rect);
        try { draw(new Rect(0f, 0f, rect.width, rect.height)); }
        finally { Widgets.EndGroup(); }
    }

    /// <summary>Which telescope is looked at, and what it is doing.</summary>
    void Picker(Rect rect)
    {
        string name = telescope?.TelescopeLabel.CapitalizeFirst() ?? "PhobosRadioTelescopeUi_NoTelescope".Translate().Resolve();
        float wide;
        using (new TextBlock(GameFont.Medium, TextAnchor.MiddleLeft))
        {
            wide = Mathf.Min(Text.CalcSize(name).x + 6f, 420f);
            Widgets.Label(new Rect(rect.x, rect.y, wide, rect.height), name.Truncate(wide));
        }
        float x = rect.x + wide + 8f;
        if (Telescopes.All.Count > 1)
        {
            if (Widgets.ButtonText(new Rect(x, rect.y + 4f, 90f, 24f), "PhobosRadioTelescopeUi_Another".Translate()))
                Find.WindowStack.Add(new FloatMenu(Telescopes.All.Select(one => new FloatMenuOption(one.TelescopeLabel.CapitalizeFirst() + ": " + Telescopes.Doing(one), () => Take(one))).ToList()));
            x += 98f;
        }
        if (telescope == null) return;
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, telescope.Stopped == null ? Mark : PhobosWidgets.Caution))
        {
            string doing = Telescopes.Doing(telescope);
            var at = new Rect(x, rect.y, rect.xMax - x, rect.height);
            Widgets.Label(at, doing.Truncate(at.width));
            TooltipHandler.TipRegion(at, doing);
        }
    }

    void Take(ITelescope one)
    {
        telescope = one;
        loudestAt = -9999;
        if (one is Outpost_PhobosValley { Finished: false }) screen = TelescopeScreen.Valley;
        drawn.Remove("dome");
    }

    static string TabLabel(TelescopeScreen of) => of switch
    {
        TelescopeScreen.Sky => "PhobosRadioTelescopeUi_TabSky".Translate().Resolve(),
        TelescopeScreen.Pulsars => "PhobosRadioTelescopeUi_TabPulsars".Translate().Resolve(),
        TelescopeScreen.Chemistry => "PhobosRadioTelescopeUi_TabChemistry".Translate().Resolve(),
        TelescopeScreen.Rocks => "PhobosRadioTelescopeUi_TabRocks".Translate().Resolve(),
        TelescopeScreen.Galaxy => "PhobosRadioTelescopeUi_TabGalaxy".Translate().Resolve(),
        TelescopeScreen.Odd => "PhobosRadioTelescopeUi_TabOdd".Translate().Resolve(),
        TelescopeScreen.Book => "PhobosRadioTelescopeUi_TabBook".Translate().Resolve(),
        _ => "PhobosRadioTelescopeUi_TabValley".Translate().Resolve(),
    };

    int TabCount => telescope is Outpost_PhobosValley ? 8 : 7;

    void Tabs(Rect rect)
    {
        int count = TabCount;
        float wide = (rect.width - (count - 1) * 4f) / count;
        for (int i = 0; i < count; i++)
            if (PhobosRows.Toggle(new Rect(rect.x + i * (wide + 4f), rect.y, wide, rect.height), (i + 1) + "  " + TabLabel((TelescopeScreen)i), (int)screen == i)) Go((TelescopeScreen)i);
    }

    void Go(TelescopeScreen to)
    {
        if (screen == to) return;
        screen = to;
        (dial, scroll) = (0, Vector2.zero);
        Hush();
        SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
        Saw();
    }

    /// <summary>The window has the keys first while it is the one in front, so the game's own speed keys do not act as well.</summary>
    void Keys()
    {
        Event e = Event.current;
        if (e.type != EventType.KeyDown || e.control || e.alt || e.command) return;
        if (e.keyCode is >= KeyCode.Alpha1 and <= KeyCode.Alpha8)
        {
            if (e.keyCode - KeyCode.Alpha1 < TabCount) Go((TelescopeScreen)(e.keyCode - KeyCode.Alpha1));
            e.Use();
        }
        else if (e.keyCode is KeyCode.UpArrow or KeyCode.DownArrow && dials > 0)
        {
            dial = (dial + (e.keyCode == KeyCode.DownArrow ? 1 : dials - 1)) % dials;
            e.Use();
        }
        // The step is taken by the dial itself, further on in this same event.
        else if (e.keyCode is KeyCode.LeftArrow or KeyCode.RightArrow && dials > 0) nudge = (e.keyCode == KeyCode.RightArrow ? 1 : -1) * (e.shift ? 10 : 1);
    }

    // ---- What the pages are put together from ----

    /// <summary>A dial: its name, its figure and a slider. The one the keys turn has a mark at its side.</summary>
    float Dial(ref float y, float width, string label, string figure, float value, float least, float most, float step, string? tip = null)
    {
        int mine = dials++;
        var rect = new Rect(0f, y, width, 42f);
        if (mine == dial) Widgets.DrawBoxSolid(new Rect(0f, y + 2f, 3f, 36f), Ink);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, mine == dial ? Color.white : Soft)) Widgets.Label(new Rect(8f, y, width - 8f, 22f), label);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleRight, Ink)) Widgets.Label(new Rect(8f, y, width - 8f, 22f), figure);
        float now = Widgets.HorizontalSlider(new Rect(8f, y + 24f, width - 12f, 14f), value, least, most, middleAlignment: true);
        if (Mathf.Abs(now - value) > step * 0.25f)
        {
            now = Mathf.Round(now / step) * step;
            dial = mine;
        }
        else now = value;
        if (mine == dial && nudge != 0 && Event.current.type == EventType.KeyDown)
        {
            now = Mathf.Round(value / step + nudge) * step;
            Event.current.Use();
            nudge = 0;
        }
        if (tip != null) TooltipHandler.TipRegion(rect, tip);
        y += rect.height + 4f;
        return Mathf.Clamp(now, least, most);
    }

    static void Say(ref float y, float width, string text, Color? colour = null, GameFont font = GameFont.Small)
    {
        using var block = new TextBlock(font, TextAnchor.UpperLeft, colour ?? Color.white);
        float high = Text.CalcHeight(text, width - 8f);
        Widgets.Label(new Rect(4f, y, width - 8f, high), text);
        y += high + 5f;
    }

    static bool Button(ref float y, float width, string label, string? tip = null, bool active = true)
    {
        var rect = new Rect(4f, y, width - 8f, 28f);
        if (tip != null) TooltipHandler.TipRegion(rect, tip);
        y += 32f;
        if (active) return Widgets.ButtonText(rect, label);
        Widgets.ButtonText(rect, label, drawBackground: true, doMouseoverSound: false, textColor: Widgets.InactiveColor, active: false);
        return false;
    }

    /// <summary>The same two buttons on every page: listen to this, and leave it to the astronomer.</summary>
    void ListenButtons(ref float y, float width, SkyJob? job)
    {
        if (telescope is not { } one) return;
        if (job is { } wanted)
        {
            bool asked = Telescopes.Wished(one, wanted);
            string? why = asked ? "PhobosRadioTelescopeUi_ListenAsked".Translate().Resolve() : CannotHear(one, wanted);
            if (Button(ref y, width, "PhobosRadioTelescopeUi_Listen".Translate(), why ?? "PhobosRadioTelescopeUi_ListenTip".Translate(TelescopeSky.JobText(wanted).Named("WHAT")).Resolve(), why == null))
            {
                Telescopes.Wish(one, wanted);
                SoundDefOf.Tick_High.PlayOneShotOnCamera();
            }
            if (why != null && !asked) Say(ref y, width, why, PhobosWidgets.Caution, GameFont.Tiny);
        }
        if (one.State.wish != TelescopeSubject.Astronomer && Button(ref y, width, "PhobosRadioTelescopeUi_Leave".Translate(), "PhobosRadioTelescopeUi_LeaveTip".Translate()))
        {
            Telescopes.Wish(one, new SkyJob(TelescopeSubject.Astronomer));
            SoundDefOf.Tick_Low.PlayOneShotOnCamera();
        }
    }

    /// <summary>Why a telescope would not learn anything from it, in words, or null.</summary>
    static string? CannotHear(ITelescope one, SkyJob job)
    {
        if (job.Subject == TelescopeSubject.Survey) return Telescopes.StripInReach(one, job.Target) ? null : "PhobosRadioTelescopeUi_NeverUp".Translate().Resolve();
        if (TelescopeSky.DirectionOf(job) is { } there && Telescopes.ShareOfDay(one, there) <= 0) return "PhobosRadioTelescopeUi_NeverUp".Translate().Resolve();
        if (job.Subject == TelescopeSubject.Chemistry && DefDatabase<SkyMoleculeDef>.GetNamedSilentFail(job.Molecule) is { } molecule && molecule.LowestMHz > one.Figures.topMHz)
            return "PhobosRadioTelescopeUi_TooHigh".Translate((molecule.LowestMHz / 1000f).ToString("0.0").Named("NOTE"), (one.Figures.topMHz / 1000f).ToString("0.0").Named("MOST")).Resolve();
        if (Telescopes.EnoughWait(one, job)) return "PhobosRadioTelescopeUi_EnoughWait".Translate().Resolve();
        return Telescopes.Gains(one, job) ? null : "PhobosRadioTelescopeUi_NothingNew".Translate().Resolve();
    }

    static void Frame(Rect rect)
    {
        GUI.color = Edge;
        Widgets.DrawBox(rect);
        GUI.color = Color.white;
    }

    /// <summary>A panel with words in its middle, where there is no picture yet.</summary>
    static void Empty(Rect rect, string text)
    {
        Widgets.DrawBoxSolid(rect, Back);
        Frame(rect);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Soft)) Widgets.Label(rect.ContractedBy(Mathf.Min(60f, rect.width / 8f), 10f), text);
    }

    static void Caption(Rect rect, string text, TextAnchor anchor = TextAnchor.UpperLeft, Color? colour = null)
    {
        using (new TextBlock(GameFont.Tiny, anchor, colour ?? Soft)) Widgets.Label(rect.ContractedBy(6f, 3f), text);
    }

    /// <summary>A list to pick from: a mark before each row, with its own shape as well as its colour.</summary>
    static void Pick<T>(Rect rect, IReadOnlyList<T> rows, Func<T, bool> lit, Func<T, (string Label, string Mark, Color Colour)> show, Action<T> picked, ref Vector2 at)
    {
        const float High = 26f;
        Widgets.DrawBoxSolid(rect, new Color(0f, 0f, 0f, 0.25f));
        var inner = new Rect(0f, 0f, rect.width - (rows.Count * High > rect.height ? 16f : 0f), rows.Count * High);
        Widgets.BeginScrollView(rect, ref at, inner);
        for (int i = 0; i < rows.Count; i++)
        {
            var row = new Rect(0f, i * High, inner.width, High);
            if (row.yMax < at.y || row.y > at.y + rect.height) continue;
            (string label, string mark, Color colour) = show(rows[i]);
            if (lit(rows[i])) Widgets.DrawHighlightSelected(row);
            Widgets.DrawHighlightIfMouseover(row);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, colour)) Widgets.Label(new Rect(6f, row.y, 18f, High), mark);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(24f, row.y, row.width - 28f, High), label.Truncate(row.width - 28f));
            if (Widgets.ButtonInvisible(row)) picked(rows[i]);
        }
        Widgets.EndScrollView();
    }

    // ---- The telescope itself, on every page ----

    void Status(Rect rect, ITelescope one)
    {
        float y = PhobosRows.SectionBar(0f, rect.width, null, "PhobosRadioTelescopeUi_Telescope".Translate());
        if (one.State.now is { } tape && one.Stopped == null)
        {
            PhobosRows.ThinBar(new Rect(4f, y, rect.width - 8f, 5f), tape.hours / TelescopeRulesDef.Current.tapeHours, Ink);
            y += 9f;
        }
        Say(ref y, rect.width, Telescopes.TapesText(one) ?? "PhobosRadioTelescopeUi_NoTapes".Translate().Resolve(), Soft, GameFont.Tiny);
        double kelvin = Telescopes.SystemK(one, SkySurveyRule.LineMHz);
        Row(ref y, rect.width, "PhobosRadioTelescopeUi_Noise".Translate(), "PhobosRadioTelescopeUi_Kelvin".Translate(kelvin.ToString("N0").Named("KELVIN")).Resolve(),
            kelvin < 60 ? PhobosWidgets.Good : kelvin < 400 ? PhobosWidgets.Caution : PhobosWidgets.Bad, "PhobosRadioTelescopeUi_NoiseTip".Translate());
        if (one.TelescopeMap is { } map && one.Where.Thing is { } thing)
        {
            Loudest(map, thing.Position);
            string machines = loudest.Count == 0 ? "PhobosRadioTelescopeUi_LoudestNone".Translate().Resolve()
                : "PhobosRadioTelescopeUi_Loudest".Translate(loudest.Select(static loud => loud.Machine.LabelShort + " " + ((float)loud.Share).ToStringPercent()).ToCommaList().Named("MACHINES")).Resolve();
            float top = y;
            Say(ref y, rect.width, machines, Soft, GameFont.Tiny);
            var line = new Rect(0f, top, rect.width, y - top);
            TooltipHandler.TipRegion(line, "PhobosRadioTelescopeUi_LoudestTip".Translate());
            if (loudest.Count > 0 && Widgets.ButtonInvisible(line)) CameraJumper.TryJumpAndSelect(loudest[0].Machine);
            if (QuietHours.For(map) is { } quiet)
            {
                var box = new Rect(4f, y, rect.width - 8f, 26f);
                TooltipHandler.TipRegion(box, "PhobosRadioTelescopeUi_QuietTip".Translate());
                if (Widgets.ButtonText(box, "PhobosRadioTelescopeUi_Quiet".Translate(QuietHours.Text(quiet.From, quiet.To).Named("HOURS"))))
                    Find.WindowStack.Add(new FloatMenu(QuietHours.Choices.Select(choice => new FloatMenuOption(QuietHours.Text(choice.From, choice.To).CapitalizeFirst(), () => quiet.Set(choice.From, choice.To))).ToList()));
                y += 30f;
            }
        }
        if (one is not Outpost_PhobosValley { Finished: false })
        {
            if (PhobosRows.Switch(new Rect(4f, y, rect.width - 8f, 26f), (one.State.radar ? "PhobosRadioTelescopeUi_RadarOn" : "PhobosRadioTelescopeUi_RadarOff").Translate(), one.State.radar,
                    "PhobosRadioTelescopeUi_RadarTip".Translate(TelescopeRulesDef.Current.radarShare.ToStringPercent().Named("SHARE")).Resolve()))
            {
                Telescopes.SetRadar(one, !one.State.radar);
                SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
            }
            y += 30f;
        }
        Say(ref y, rect.width, one.State.wish == TelescopeSubject.Astronomer ? "PhobosRadioTelescopeUi_WishNone".Translate().Resolve()
            : "PhobosRadioTelescopeUi_Wish".Translate(TelescopeSky.JobText(new SkyJob(one.State.wish, one.State.wishTarget, one.State.wishMolecule)).Named("WHAT")).Resolve(), Soft, GameFont.Tiny);
    }

    static void Row(ref float y, float width, string label, string figure, Color? colour = null, string? tip = null)
    {
        Rect row = PhobosWidgets.FigureRow(ref y, 0f, width, label, figure, colour: colour);
        if (tip != null) TooltipHandler.TipRegion(row, tip);
    }

    /// <summary>The three loudest machines, looked for again every few seconds of the game.</summary>
    void Loudest(Map map, IntVec3 cell)
    {
        if (Math.Abs(Find.TickManager.TicksGame - loudestAt) < 250) return;
        loudestAt = Find.TickManager.TicksGame;
        loudest.Clear();
        QuietHours.Loudest(map, cell, SkySurveyRule.LineMHz, 3, loudest);
    }

    static string DateText(int tick) =>
        GenDate.DateFullStringAt(GenDate.TickGameToAbs(tick), Find.AnyPlayerHomeMap is { } home ? Find.WorldGrid.LongLatOf(home.Tile) : Vector2.zero);
}
