using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// What a VLF station sends, and to whom (Radio 0.496.0; docs/development/submarine-signals.md, VL9 and VL10): to everyone of the colony's in reach, or a
/// letter to one place of its own; a grade, a subject and a few lines. It shows how long it takes on the air and whether the place is in reach. Presentation
/// only: posting is <see cref="VlfTimetable.Post"/>.
/// </summary>
public class Dialog_VlfSend : KitDialog
{
    readonly CompVlfStation station;
    readonly List<VlfListener> listeners;
    VlfListener? to;
    MailGrade grade = MailGrade.Routine;
    string subject = "", words = "";

    protected override Vector2 WantedSize => new(560f, 520f);

    protected override string? Title => "PhobosVlf_DialogTitle".Translate(station.parent.LabelCap.Named("STATION"));

    public Dialog_VlfSend(CompVlfStation station)
    {
        this.station = station;
        listeners = VlfListeners.All().Where(listener => VlfTimetable.Reaches(station, listener)).ToList();
    }

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        float y = inRect.y;
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 44f), "PhobosVlf_DialogIntro".Translate(RadioRulesDef.Current.vlf.sendsEach.Named("COUNT"),
                RadioRulesDef.Current.vlf.hoursBetweenSends.Named("HOURS")));
        y += 48f;
        // To whom.
        Widgets.Label(new Rect(inRect.x, y + 4f, 110f, 24f), "PhobosVlf_To".Translate());
        if (Widgets.ButtonText(new Rect(inRect.x + 114f, y, 320f, 30f), to?.Label ?? "PhobosVlf_ToEveryone".Translate().Resolve()))
        {
            var options = new List<FloatMenuOption> { new("PhobosVlf_ToEveryone".Translate().Resolve(), () => to = null) };
            options.AddRange(listeners.Select(listener => new FloatMenuOption(listener.Label, () => to = listener)));
            Find.WindowStack.Add(new FloatMenu(options));
        }
        y += 36f;
        // How urgent: Flash goes first.
        Widgets.Label(new Rect(inRect.x, y + 4f, 110f, 24f), "PhobosVlf_Grade".Translate());
        if (Widgets.ButtonText(new Rect(inRect.x + 114f, y, 200f, 30f), ("PhobosMail_Grade" + grade).Translate()))
            Find.WindowStack.Add(new FloatMenu(System.Enum.GetValues(typeof(MailGrade)).Cast<MailGrade>()
                .Select(each => new FloatMenuOption(("PhobosMail_Grade" + each).Translate(), () => grade = each)).ToList()));
        y += 36f;
        Widgets.Label(new Rect(inRect.x, y + 4f, 110f, 24f), "PhobosVlf_Subject".Translate());
        subject = Widgets.TextField(new Rect(inRect.x + 114f, y, inRect.width - 114f, 30f), subject);
        y += 36f;
        words = Widgets.TextArea(new Rect(inRect.x, y, inRect.width, 150f), words);
        y += 156f;
        // Its size, its time on the air, and whether it reaches.
        string reach = Reach(out bool noneOnAir);
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 60f), reach);
        y += 62f;
        string? refused = VlfTimetable.Refusal(station, subject, words, to);
        // F9 (fault-read 16 Dec 2026): it said "Ready" with every station off the air; now it says the message waits, and why this station is off.
        string status = refused ?? (noneOnAir
            ? "PhobosVlf_NoneOnAir".Translate((station.OffAirReason() ?? "").Named("WHY")).Resolve()
            : "PhobosVlf_Ready".Translate().Resolve());
        using (new TextBlock(GameFont.Small, refused == null && !noneOnAir ? KitColours.Good : KitColours.Caution))
            Widgets.Label(new Rect(inRect.x, y, inRect.width - 230f, 60f), status);
        var button = new Rect(inRect.xMax - 220f, inRect.yMax - 36f, 220f, 34f);
        bool pressed;
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            pressed = Widgets.ButtonText(button, "");
        GUI.DrawTexture(new Rect(button.x + 6f, button.y + 5f, 24f, 24f), VlfIcons.Send);
        using (new TextBlock(TextAnchor.MiddleCenter, refused == null ? Color.white : KitColours.Quiet))
            Widgets.Label(new Rect(button.x + 30f, button.y, button.width - 32f, button.height), "PhobosVlf_SendButton".Translate());
        if (!pressed) return;
        if (VlfTimetable.Post(station, grade, subject, words, to) is { } why) Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
        else Close();
    }

    /// <summary>The lines below, kept for a few frames while the message and its place stay the same: the timetable's choice weighs every station.</summary>
    string? reachText;
    bool reachNoneOnAir;
    (int Bytes, VlfListener? To, int Frame) reachFor = (-1, null, -1000);

    /// <summary>How often the lines are worked out again while nothing typed changes them, in frames (an agent default).</summary>
    const int ReachFrames = 30;

    /// <summary>
    /// The message's size and, for each mode of the station the timetable would send it from, its time on the air and whether the place it is for
    /// hears it (F9: until 16 Dec 2026 always this station's, though another may send it). <paramref name="noneOnAir"/> says no station is on the air.
    /// </summary>
    string Reach(out bool noneOnAir)
    {
        int bytes = VlfTimetable.BytesOf(subject, words), frame = Time.frameCount;
        if (reachText == null || reachFor.Bytes != bytes || reachFor.To != to || frame - reachFor.Frame >= ReachFrames || frame < reachFor.Frame)
        {
            reachFor = (bytes, to, frame);
            reachText = ReachNow(bytes, out reachNoneOnAir);
        }
        noneOnAir = reachNoneOnAir;
        return reachText;
    }

    string ReachNow(int bytes, out bool noneOnAir)
    {
        int most = RadioRulesDef.Current.vlf.mostBytes;
        var lines = new List<string> { "PhobosVlf_Size".Translate(bytes.Named("BYTES"), most.Named("MOST")).Resolve() };
        var choice = VlfTimetable.WouldSend(System.Math.Max(bytes, 1), to);
        noneOnAir = choice == null;
        CompVlfStation from = choice?.Station ?? station;
        if (choice is { } chosen && chosen.Station != station)
            lines.Add("PhobosVlf_GoesFrom".Translate(chosen.Station.parent.LabelCap.Named("STATION"), chosen.Mode.LabelCap.Named("MODE")).Resolve());
        CompProperties_VlfStation props = from.Props;
        foreach (ModeDef mode in props.modes)
        {
            if (to != null && LinkBudgetService.Vlf(from, to.Tile, mode) is { } heard)
            {
                string time = VlfTimetable.AirTimeText(Physics.VlfRule.AirSeconds(System.Math.Max(bytes, 1), heard.BitsPerSecond));
                // The Plain display never shows a decibel.
                string spare = RadioMod.Settings.displayMode == DisplayMode.Plain ? "" : "PhobosVlf_Spare".Translate(heard.MarginDb.ToString("+0;-0").Named("DB")).Resolve();
                lines.Add((heard.Heard ? "PhobosVlf_ReachThere" : "PhobosVlf_NotThere").Translate(mode.LabelCap.Named("MODE"), spare.Named("SPARE"),
                    WorldDistance.Text(heard.Km).Named("KM"), time.Named("TIME")).Resolve());
            }
            else
            {
                double bps = LinkBudgetService.VlfBitsPerSecond(props, mode, 0.0);
                string time = VlfTimetable.AirTimeText(Physics.VlfRule.AirSeconds(System.Math.Max(bytes, 1), bps));
                lines.Add("PhobosVlf_TimeOnAir".Translate(mode.LabelCap.Named("MODE"), time.Named("TIME")).Resolve());
            }
        }
        return string.Join("\n", lines);
    }
}
