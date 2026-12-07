using System.Collections.Generic;
using System.Linq;

namespace Phobos.Radio.Physics;

/// <summary>One look at the link from a far station at an hour of its day: how it went, on which band, the margin, which way limits it, and whether noise at the colony's end does.</summary>
public readonly record struct SignalLook(int Hour, LinkOutcome Outcome, double BandMHz, string BandLabel, double MarginDb, bool TheyHearUsWorse, bool NoiseHere);

/// <summary>What would help most, as a far operator would put it.</summary>
public enum SignalAdvice
{
    LowerBandAfterDark,
    TallerMast,
    MorePower,
    QuieterHere,
    NothingNeeded,
}

/// <summary>A day's looks read as a signal report: the best hour, when it goes, and what would help.</summary>
public sealed record SignalReport(SignalLook Best, int? GoneBy, IReadOnlyList<SignalAdvice> Advice, string NightBand);

/// <summary>
/// A signal report from a day of real link figures, game-free (Radio 0.305.0; docs/development/radio-mail-answers.md, MA34). Every word of it is read from the looks the link
/// budget gives: no figure is invented. **What helps** is the agent's reading, for the owner to revise, of what an operator would say:
/// <list type="bullet">
/// <item>where after dark the link is carried on a lower band than by day, try that band after dark (the sky's own daily change of band);</item>
/// <item>where it fails at some hour, short by the path, and the colony's tallest aerial is below <see cref="TallMastMetres"/>, a taller mast does more than power (at HF a low
/// aerial throws much of its signal upward, an approximation the link budget's own height figure already carries; doubling power gives only <see cref="DoublingDb"/>);</item>
/// <item>else, short by the path with power below <see cref="ManyWatts"/>, more power;</item>
/// <item>where the colony's end hears worse because of its own noise, quieter machines near the aerial; and where it never fails, nothing.</item>
/// </list>
/// Night is from <see cref="DuskHour"/> to <see cref="DawnHour"/> by the far station's clock, a simplification of the sun's own hours.
/// </summary>
public static class SignalReportRule
{
    public const double TallMastMetres = 15, ManyWatts = 400, DoublingDb = 3;
    public const int DuskHour = 18, DawnHour = 6;

    public static bool Night(int hour) => hour >= DuskHour || hour < DawnHour;

    /// <summary>The report of a day's looks, in the order of the day; null with no looks.</summary>
    public static SignalReport? Read(IReadOnlyList<SignalLook> looks, double tallestMetres, double watts)
    {
        if (looks.Count == 0) return null;
        SignalLook best = looks.OrderByDescending(static look => look.Outcome).ThenByDescending(static look => look.MarginDb).First();
        int at = IndexOf(looks, best);
        // The first hour after the best when nothing gets through.
        int? goneBy = null;
        for (int step = 1; step < looks.Count; step++)
        {
            SignalLook look = looks[(at + step) % looks.Count];
            if (look.Outcome != LinkOutcome.NoContact) continue;
            goneBy = look.Hour;
            break;
        }
        var advice = new List<SignalAdvice>();
        List<SignalLook> day = looks.Where(static look => !Night(look.Hour) && look.Outcome != LinkOutcome.NoContact).ToList();
        List<SignalLook> night = looks.Where(static look => Night(look.Hour) && look.Outcome != LinkOutcome.NoContact).ToList();
        string nightBand = "";
        if (day.Count > 0 && night.Count > 0)
        {
            SignalLook dayBest = day.OrderByDescending(static look => look.MarginDb).First(), nightBest = night.OrderByDescending(static look => look.MarginDb).First();
            if (nightBest.BandMHz < dayBest.BandMHz)
            {
                advice.Add(SignalAdvice.LowerBandAfterDark);
                nightBand = nightBest.BandLabel;
            }
        }
        List<SignalLook> failing = looks.Where(static look => look.Outcome <= LinkOutcome.Marginal).ToList();
        if (failing.Count > 0)
        {
            if (failing.Any(static look => !look.TheyHearUsWorse && look.NoiseHere)) advice.Add(SignalAdvice.QuieterHere);
            else if (tallestMetres < TallMastMetres) advice.Add(SignalAdvice.TallerMast);
            else if (watts < ManyWatts) advice.Add(SignalAdvice.MorePower);
        }
        if (advice.Count == 0) advice.Add(SignalAdvice.NothingNeeded);
        return new SignalReport(best, goneBy, advice, nightBand);
    }

    static int IndexOf(IReadOnlyList<SignalLook> looks, SignalLook wanted)
    {
        for (int i = 0; i < looks.Count; i++)
            if (looks[i].Equals(wanted)) return i;
        return 0;
    }
}
