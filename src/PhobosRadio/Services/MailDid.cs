using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>How far back "what our mail did" looks: this season, this year, or all that is kept.</summary>
public enum MailDidSpan
{
    Season,
    Year,
    All,
}

/// <summary>What was sent, of one kind (or the letters that came unasked), and how many results came of it.</summary>
public sealed record MailDidSource(string Label, bool Unasked, int Results);

/// <summary>A kind of result, summed: how many, the amount in all (signed), and the days they lasted in all.</summary>
public sealed record MailDidOutcome(PhobosMailResultDef Kind, int Results, double Amount, double Days);

/// <summary>A band: from a source to an outcome, its size in the picture, and the amount it carries.</summary>
public readonly record struct MailDidBand(int Source, int Outcome, double Size, double Amount, int Results);

public sealed record MailDidPicture(IReadOnlyList<MailDidSource> Sources, IReadOnlyList<MailDidOutcome> Outcomes, IReadOnlyList<MailDidBand> Bands);

/// <summary>
/// What the colony's mail did (Radio 0.281.0; docs/development/radio-mail-answers.md, MA65): every result kept in the span, by what was sent (the sent piece's kind, its answer's
/// results counted with it) or, for letters nobody asked for, together as one; and by kind of result. **How tall** an outcome is, is how many results of that kind came, as
/// mood-days, goodwill and silver have no measure in common; **how a kind is shared** among the sources is by the amount each brought. Labelled as such where it is shown.
/// <para>Cost: read when its window opens, and again only when the mail changes or the span is changed; one pass over the sent records and the kept letters.</para>
/// </summary>
public static class MailDid
{
    /// <summary>When the span begins, in ticks since the year nought, at <paramref name="longitude"/>.</summary>
    public static long From(MailDidSpan span, long now, float longitude)
    {
        long intoDay = (long)GenDate.HourOfDay(now, longitude) * GenDate.TicksPerHour;
        return span switch
        {
            MailDidSpan.Season => now - (long)GenDate.DayOfQuadrum(now, longitude) * GenDate.TicksPerDay - intoDay,
            MailDidSpan.Year => now - (long)GenDate.DayOfYear(now, longitude) * GenDate.TicksPerDay - intoDay,
            _ => long.MinValue,
        };
    }

    public static MailDidPicture Read(long from)
    {
        var sources = new List<string>();
        var unasked = new List<bool>();
        var outcomes = new List<PhobosMailResultDef>();
        // Per source and kind of result: how many and the amount in all.
        var carried = new Dictionary<(int Source, int Outcome), (int Results, double Amount, double Size)>();
        var days = new Dictionary<int, double>();

        int SourceOf(string label, bool isUnasked)
        {
            int at = sources.IndexOf(label);
            if (at >= 0) return at;
            sources.Add(label);
            unasked.Add(isUnasked);
            return sources.Count - 1;
        }
        void Add(int source, IEnumerable<MailResult> results)
        {
            foreach (MailResult result in results)
            {
                if (result.kind is not { } kind || result.at < from) continue;
                int outcome = outcomes.IndexOf(kind);
                if (outcome < 0)
                {
                    outcomes.Add(kind);
                    outcome = outcomes.Count - 1;
                }
                double amount = result.amount * System.Math.Max(1, result.count);
                carried.TryGetValue((source, outcome), out var held);
                carried[(source, outcome)] = (held.Results + 1, held.Amount + amount, held.Size + System.Math.Abs(amount));
                days[outcome] = (days.TryGetValue(outcome, out double before) ? before : 0) + result.days;
            }
        }

        var answers = new HashSet<PhobosMessage>();
        foreach (MailSent record in PhobosMail.Sent)
        {
            PhobosMessage? answer = PhobosMail.AnswerTo(record);
            if (answer != null) answers.Add(answer);
            if (record.results.Count == 0 && (answer == null || answer.results.Count == 0)) continue;
            int source = SourceOf(record.kindName.Length > 0 ? record.kindName.CapitalizeFirst() : record.what.CapitalizeFirst(), false);
            Add(source, record.results);
            if (answer != null) Add(source, answer.results);
        }
        string unaskedLabel = "PhobosRadioDid_Unasked".Translate().Resolve();
        foreach (PhobosMessage message in PhobosMail.Messages)
            if (!answers.Contains(message) && message.results.Count > 0) Add(SourceOf(unaskedLabel, true), message.results);

        // An outcome as tall as its results; shared among its sources by the amount each brought (by results where nothing has an amount).
        var bands = new List<MailDidBand>();
        var outcomeResults = new int[outcomes.Count];
        var outcomeAmount = new double[outcomes.Count];
        var outcomeSize = new double[outcomes.Count];
        foreach (((int _, int outcome), (int results, double amount, double size)) in carried)
        {
            outcomeResults[outcome] += results;
            outcomeAmount[outcome] += amount;
            outcomeSize[outcome] += size;
        }
        var sourceResults = new int[sources.Count];
        foreach (((int source, int outcome), (int results, double amount, double size)) in carried.OrderBy(static each => each.Key.Source).ThenBy(static each => each.Key.Outcome))
        {
            double share = outcomeSize[outcome] > 0 ? size / outcomeSize[outcome] : results / (double)outcomeResults[outcome];
            bands.Add(new MailDidBand(source, outcome, outcomeResults[outcome] * share, amount, results));
            sourceResults[source] += results;
        }
        return new MailDidPicture(
            sources.Select((label, i) => new MailDidSource(label, unasked[i], sourceResults[i])).ToList(),
            outcomes.Select((kind, i) => new MailDidOutcome(kind, outcomeResults[i], outcomeAmount[i], days.TryGetValue(i, out double d) ? d : 0)).ToList(),
            bands);
    }
}
