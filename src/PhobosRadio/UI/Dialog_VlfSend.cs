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
        Map? home = station.parent.Map;
        listeners = VlfListeners.All().Where(listener => listener.Map == null || listener.Map != home).ToList();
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
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
            Widgets.Label(new Rect(inRect.x, y, inRect.width, 60f), Reach());
        y += 62f;
        string? refused = VlfTimetable.Refusal(station, subject, words, to);
        using (new TextBlock(GameFont.Small, refused == null ? KitColours.Good : KitColours.Caution))
            Widgets.Label(new Rect(inRect.x, y, inRect.width - 230f, 40f), refused ?? "PhobosVlf_Ready".Translate().Resolve());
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

    /// <summary>The message's size and, for each of the station's modes, its time on the air and whether the place it is for hears it.</summary>
    string Reach()
    {
        int bytes = VlfTimetable.BytesOf(subject, words), most = RadioRulesDef.Current.vlf.mostBytes;
        var lines = new List<string> { "PhobosVlf_Size".Translate(bytes.Named("BYTES"), most.Named("MOST")).Resolve() };
        CompProperties_VlfStation props = station.Props;
        foreach (ModeDef mode in props.modes)
        {
            if (to != null && LinkBudgetService.Vlf(props, station.parent.Map.Tile, to.Tile, mode) is { } heard)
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
