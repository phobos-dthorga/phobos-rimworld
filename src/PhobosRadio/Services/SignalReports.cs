using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A signal report by mail (Radio 0.305.0; docs/development/radio-mail-answers.md, MA34): asked of a town with HF, its operator writes how the colony's best HF station sounds
/// there through a day, look by look, and what would help. Every look is the real link (<see cref="HfReach.LinkTo"/>) from the colony's HF stations to the town's, with the
/// sky of that hour (<see cref="HfService.Ahead{T}"/>); <see cref="SignalReportRule"/> reads them. The letter keeps the words, so nothing is worked out again.
/// <para>Cost: when the answer comes, <see cref="Looks"/> link evaluations for each of the colony's HF stations at that home, once; nothing while it is read.</para>
/// </summary>
public static class SignalReports
{
    /// <summary>How many looks through the day, and the hours between them.</summary>
    public const int Looks = 8, HoursApart = 3;
    /// <summary>How far under the noise floor the colony's own noise may be and still be most of what it hears, in dB [A].</summary>
    const double NoiseMostOfFloorDb = 3;

    public static string? Refusal(Map home, Settlement town)
    {
        if (HfReach.HfEnds(FactionDoctors.CallEnds(home)).Count == 0) return "PhobosRadioSignal_NoHf".Translate(home.Parent.LabelCap.Named("HOME")).Resolve();
        return SettlementRadios.EndOf(town)?.End.Bands.Any(static band => band.path == BandPath.Hf) == true ? null
            : "PhobosRadioSignal_TownNoHf".Translate(town.LabelCap.Named("TOWN")).Resolve();
    }

    internal static void Answered(SatelliteMailItem item, Map home, Settlement town, string words)
    {
        List<RelayNode> ours = HfReach.HfEnds(FactionDoctors.CallEnds(home));
        RelayNode? end = SettlementRadios.EndOf(town);
        var looks = new List<SignalLook>();
        // The best look's station, where it stands away from this home: a relay of the colony's that carries it best is the first thing to tell of.
        RelayNode? bestFar = null;
        double bestMargin = double.NegativeInfinity;
        if (ours.Count > 0 && end != null)
        {
            RadioRulesDef rules = RadioRulesDef.Current;
            float longitude = Find.WorldGrid.LongLatOf(town.Tile).x;
            long now = Find.TickManager.TicksAbs;
            for (int i = 0; i < Looks; i++)
            {
                int ticks = i * HoursApart * GenDate.TicksPerHour, hour = GenDate.HourOfDay(now + ticks, longitude);
                LinkEvaluation? link = HfService.Ahead(ticks, () => HfReach.LinkTo(ours, end, rules, null));
                if (link != null && link.MarginDb > bestMargin)
                {
                    bestMargin = link.MarginDb;
                    bestFar = ours.FirstOrDefault(node => node.End == link.A) is { } from && from.Tile != home.Tile ? from : null;
                }
                looks.Add(link == null
                    ? new SignalLook(hour, LinkOutcome.NoContact, 0, "", double.NegativeInfinity, TheyHearUsWorse: true, NoiseHere: false)
                    : new SignalLook(hour, link.Outcome, link.Band.centreMHz, link.Band.LabelCap, link.MarginDb, !link.Budget.ReverseLimits,
                        link.LocalNoiseAtADbm > link.Budget.Reverse.Inputs.NoiseFloorDbm - NoiseMostOfFloorDb));
            }
        }
        double tallest = ours.Count == 0 ? 0 : ours.Max(static node => node.End.AntennaHeightMetres), watts = ours.Count == 0 ? 0 : ours.Max(static node => node.End.TransmitPowerWatts);
        SignalReport? report = SignalReportRule.Read(looks, tallest, watts);
        var lines = new List<string> { words, "", "PhobosRadioSignal_Opening".Translate(town.LabelCap.Named("TOWN")).Resolve() };
        foreach (SignalLook look in looks) lines.Add(LookLine(look));
        if (report != null)
        {
            lines.Add("");
            lines.Add(report.GoneBy is { } gone
                ? "PhobosRadioSignal_BestGone".Translate(Hour(report.Best.Hour).Named("BEST"), Hour(gone).Named("GONE")).Resolve()
                : "PhobosRadioSignal_BestAllDay".Translate(Hour(report.Best.Hour).Named("BEST")).Resolve());
            if (bestFar != null) lines.Add("PhobosRadioSignal_ByRelay".Translate(bestFar.Label.Named("RELAY")).Resolve());
            foreach (SignalAdvice advice in report.Advice) lines.Add(AdviceLine(advice, report, tallest, watts));
        }
        PhobosMessage message = RadioMail.Brought(item, SignalDefOf.PhobosRadio_SignalReport, town, home.Parent, item.ReplyBits,
            "PhobosRadioSignal_Subject".Translate(town.LabelCap.Named("TOWN")).Resolve(), string.Join("\n", lines));
        PhobosMail.Deliver(message);
        if (Seen.Wants("radio.signal-report", null, report?.Advice.FirstOrDefault().ToString()))
            Seen.Note("radio.signal-report", null, town.LabelCap + ": " + string.Join(", ", report?.Advice ?? new List<SignalAdvice>()), report?.Advice.FirstOrDefault().ToString(),
                new[] { new KeyValuePair<string, double>("looks", looks.Count) });
    }

    static string Hour(int hour) => hour.ToString("00") + ":00";

    static string LookLine(SignalLook look) => (look.Outcome switch
    {
        LinkOutcome.Clean => "PhobosRadioSignal_LookStrong",
        LinkOutcome.Workable => "PhobosRadioSignal_LookReadable",
        LinkOutcome.Marginal => "PhobosRadioSignal_LookWeak",
        _ => "PhobosRadioSignal_LookNone",
    }).Translate(Hour(look.Hour).Named("HOUR"), look.BandLabel.Named("BAND")).Resolve();

    static string AdviceLine(SignalAdvice advice, SignalReport report, double tallest, double watts) => advice switch
    {
        SignalAdvice.LowerBandAfterDark => "PhobosRadioSignal_AdviceLowerBand".Translate(report.NightBand.Named("BAND")).Resolve(),
        SignalAdvice.TallerMast => "PhobosRadioSignal_AdviceMast".Translate(((int)tallest).Named("METRES"), ((int)SignalReportRule.TallMastMetres).Named("TALL"),
            ((int)SignalReportRule.DoublingDb).Named("DB")).Resolve(),
        SignalAdvice.MorePower => "PhobosRadioSignal_AdvicePower".Translate(((int)watts).Named("WATTS"), ((int)SignalReportRule.DoublingDb).Named("DB")).Resolve(),
        SignalAdvice.QuieterHere => "PhobosRadioSignal_AdviceQuieter".Translate().Resolve(),
        _ => "PhobosRadioSignal_AdviceNothing".Translate().Resolve(),
    };
}

/// <summary>The town's operator writes how the colony sounds there.</summary>
public class SatelliteMailSignal : SatelliteMailWorker
{
    public override string? Refusal(Map home, MapParent far) => far is Settlement town ? SignalReports.Refusal(home, town) : null;
    public override void Answered(SatelliteMailItem item, Map home, Settlement town) => SignalReports.Answered(item, home, town, Reply(home, town));
}

[DefOf]
public static class SignalDefOf
{
    public static PhobosMailKindDef PhobosRadio_SignalReport = null!;

    static SignalDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SignalDefOf));
}
