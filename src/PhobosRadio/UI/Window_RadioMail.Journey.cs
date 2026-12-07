using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A letter's journey (Radio 0.279.0; docs/development/radio-mail-answers.md, MA63): "How it came", drawn. Each hop between its postmarks is a piece of a strip in its way's
/// colour, as wide as it took, with its hours inside and the place it reached under its end; where it waited for a satellite's pass or an opening on the band before it left,
/// that part is drawn pale. The words stay a click away. Drawn with the kit's hop strip (<see cref="KitHopStrip"/>).
/// <para>Cost: its hops are made again only when another letter is shown; a box or two a hop while drawn.</para>
/// </summary>
public sealed partial class Window_RadioMail
{
    /// <summary>Whether "How it came" is drawn, for every letter, until switched back to words.</summary>
    bool routeDrawn = true;
    readonly List<KitHop> journey = new();
    PhobosMessage? journeyOf;
    int journeyMarks = -1;

    /// <summary>How high the way it came is, for this letter: its words, or its strip.</summary>
    float RouteHigh(PhobosMessage message) => routeDrawn && message.marks.Count > 1 ? 22f + KitHopStrip.Height : 20f;

    /// <summary>The way it came in <paramref name="rect"/>: its words in a line, the switch, and its strip under them when drawn.</summary>
    void HowItCame(Rect rect, PhobosMessage message)
    {
        bool can = message.marks.Count > 1;
        Route(new Rect(rect.x, rect.y, rect.width - (can ? 92f : 0f), 20f), message);
        if (!can) return;
        if (KitRows.Toggle(new Rect(rect.xMax - 88f, rect.y, 88f, 20f), (routeDrawn ? "PhobosRadioPost_RouteWords" : "PhobosRadioPost_RouteDrawn").Translate().Resolve(), false,
                "PhobosRadioPost_RouteSwitchTip".Translate().Resolve()))
            routeDrawn = !routeDrawn;
        if (!routeDrawn) return;
        ReadJourney(message);
        KitHopStrip.Draw(new Rect(rect.x + 4f, rect.y + 22f, rect.width - 8f, KitHopStrip.Height), message.marks[0].place, journey);
    }

    void ReadJourney(PhobosMessage message)
    {
        if (journeyOf == message && journeyMarks == message.marks.Count) return;
        (journeyOf, journeyMarks) = (message, message.marks.Count);
        journey.Clear();
        bool waited = false;
        for (int i = 1; i < message.marks.Count; i++)
        {
            MailPostmark from = message.marks[i - 1], to = message.marks[i];
            long ticks = System.Math.Max(0L, to.at - from.at), wait = System.Math.Min(ticks, System.Math.Max(0L, to.waited));
            string hours = Hours(ticks);
            string tip = to.WayLabel.Length > 0
                ? "PhobosRadioPost_HopTip".Translate(to.place.Named("PLACE"), to.WayLabel.Named("WAY"), hours.Named("HOURS")).Resolve()
                : "PhobosRadioPost_HopTipNoWay".Translate(to.place.Named("PLACE"), hours.Named("HOURS")).Resolve();
            if (wait > 0)
            {
                waited = true;
                tip += " " + (to.way == RadioMailDefOf.PhobosRadio_BySatellite ? "PhobosRadioPost_HopWaitPass" : "PhobosRadioPost_HopWaitOpening").Translate(Hours(wait).Named("HOURS")).Resolve();
            }
            // Radio 0.311.0 (MA26): a hop that jamming slowed says so.
            if (to.jammedDb > 0f) tip += " " + "PhobosRadioPost_HopJammed".Translate(((int)System.Math.Round(to.jammedDb)).Named("DB")).Resolve();
            journey.Add(new KitHop(to.place, ticks, ticks > 0 ? wait / (float)ticks : 0f, to.way?.colour ?? Soft,
                "PhobosRadioPost_HopHours".Translate(hours.Named("HOURS")).Resolve(), tip, to.jammedDb > 0f));
        }
        if (Seen.Wants("radio.mail-journey", null, waited ? "waited" : "hops"))
            Seen.Note("radio.mail-journey", null, message.subject + ": " + journey.Count + " hops", waited ? "waited" : "hops");
    }

    /// <summary>Hours, to a tenth under ten and whole above.</summary>
    static string Hours(long ticks)
    {
        float hours = ticks / (float)GenDate.TicksPerHour;
        return hours < 10f ? hours.ToString("0.#") : Mathf.RoundToInt(hours).ToString();
    }
}
