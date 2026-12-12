using System.Collections.Generic;
using Phobos.Framework.Notices;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

[DefOf]
public static class LaunchTelemetryDefOf
{
    /// <summary>The rocket's telemetry set: S-band and UHF, never on a map.</summary>
    public static ThingDef PhobosRadio_RocketTelemetryRadio = null!;
    public static PhobosNoticeKindDef PhobosRadio_LaunchTelemetry = null!;

    static LaunchTelemetryDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(LaunchTelemetryDefOf));
}

/// <summary>
/// A launched rocket's telemetry, listened for by its home's stations (Radio 0.442.0; docs/development/launch-kit.md, "Launch telemetry"; the owner's
/// card of 13 Dec 2026: "S/X Dual Feed with the option for UHF Telemetry for those with lesser technology", and "Notice layer, quiet"). The rocket
/// sends on S-band and on UHF (<see cref="LaunchTelemetryDefOf.PhobosRadio_RocketTelemetryRadio"/>). A home's stations hear whichever band they share
/// with it, each by the one link budget, as a satellite overhead at the rocket's distance (<see cref="LinkBudgetService.EvaluateOverhead"/>): a
/// powered station hears the UHF beacon by its own antenna, and one with the X-band receiver and a dish with an X-band feed, which also cover S-band,
/// hears the S-band one by the dish. The rocket's flight is <see cref="TelemetryRule"/>'s. The colony is told once when it is first heard and once
/// when it is lost, or once that no station heard it.
/// <para>Simplifications, labelled: only the home that launched it listens; its antennas are counted as if it stood overhead, whatever its angle;
/// only the downlink is weighed, as the rocket listens to nothing. Nothing is saved: a game loaded during a flight hears no more of it.</para>
/// <para>Cost: nothing while no rocket flies. During a flight of about two minutes at normal speed, every <see cref="TelemetryRule.LookEveryTicks"/>
/// ticks one link budget for each of the home's powered stations, about 30 looks a launch.</para>
/// </summary>
public static class LaunchTelemetry
{
    sealed class Flight
    {
        public Map Home = null!;
        public string Call = "";
        public int Start;
        public bool Heard;
        public List<RelayNode>? Ends;
    }

    static readonly List<Flight> flights = new();

    /// <summary>A rocket has left a silo on <paramref name="home"/> carrying <paramref name="call"/>: its telemetry is listened for from now.</summary>
    public static void Start(Map home, string call) => flights.Add(new Flight { Home = home, Call = call, Start = Find.TickManager.TicksGame });

    /// <summary>One look at each rocket in flight, every <see cref="TelemetryRule.LookEveryTicks"/> ticks: nothing at all while none flies.</summary>
    public static void Look()
    {
        if (flights.Count == 0) return;
        for (int i = flights.Count - 1; i >= 0; i--)
            if (Step(flights[i])) flights.RemoveAt(i);
    }

    /// <summary>One look at one flight; true when it is done with.</summary>
    static bool Step(Flight flight)
    {
        if (!Find.Maps.Contains(flight.Home)) return true;
        int ticks = Find.TickManager.TicksGame - flight.Start;
        double seconds = TelemetryRule.FlightSeconds(ticks), slant = TelemetryRule.SlantMetres(seconds);
        bool inSight = TelemetryRule.ElevationDegrees(seconds) > 0, over = ticks >= TelemetryRule.MostTicks;
        (LinkEvaluation Link, RelayNode End)? best = inSight ? Best(flight, slant) : null;
        string km = (slant / 1000).ToString("0");
        switch (TelemetryRule.Step(flight.Heard, best != null, over))
        {
            case TelemetryChange.Heard when best is { } heard:
                flight.Heard = true;
                string dbm = heard.Link.Budget.Reverse.ReceivedDbm.ToString("0");
                Tell("PhobosRadioTelemetry_Heard".Translate(heard.End.End.Thing.LabelShort.Named("STATION"), flight.Call.Named("CALL"),
                    heard.Link.Band.LabelCap.Named("BAND"), dbm.Named("DBM"), km.Named("KM")).Resolve(), flight, heard.End.End.Thing,
                    new RadioLogContact(flight.Call, heard.Link.Band, heard.Link.Mode, dbm + " dBm", 0f, null));
                if (Seen.Wants("radio.launch-telemetry", null, heard.Link.Band.defName))
                    Seen.Note("radio.launch-telemetry", null, "heard on " + heard.Link.Band.defName + " at " + km + " km", heard.Link.Band.defName,
                        new[] { new KeyValuePair<string, double>("heardKm", slant / 1000) });
                return false;
            case TelemetryChange.Lost:
                string why = (inSight ? "PhobosRadioTelemetry_WhyFaint" : "PhobosRadioTelemetry_WhyHorizon").Translate().Resolve();
                Tell("PhobosRadioTelemetry_Lost".Translate(flight.Call.Named("CALL"), (seconds / 60).ToString("0.0").Named("MINUTES"), km.Named("KM"),
                    (TelemetryRule.HeightMetres(seconds) / 1000).ToString("0").Named("UP"), why.Named("WHY")).Resolve(), flight, null, default);
                if (Seen.Wants("radio.launch-telemetry-lost", null, inSight ? "faint" : "horizon"))
                    Seen.Note("radio.launch-telemetry-lost", null, "lost at " + km + " km", inSight ? "faint" : "horizon",
                        new[] { new KeyValuePair<string, double>("lostKm", slant / 1000) });
                return true;
            default:
                if (flight.Heard || (inSight && !over)) return false;
                Tell("PhobosRadioTelemetry_NotHeard".Translate(flight.Call.Named("CALL")).Resolve(), flight, null, default);
                return true;
        }
    }

    /// <summary>The home's station that hears the rocket best at this distance, by the downlink's margin, and its link; null when none hears it.</summary>
    static (LinkEvaluation, RelayNode)? Best(Flight flight, double slantMetres)
    {
        if (SettlementRadios.EndFor(LaunchTelemetryDefOf.PhobosRadio_RocketTelemetryRadio) is not { } rocket) return null;
        // The home's powered stations, read once a flight: they do not change in the two minutes it lasts.
        flight.Ends ??= FactionDoctors.MailEnds(flight.Home, called: false);
        RadioRulesDef rules = RadioRulesDef.Current;
        (LinkEvaluation, RelayNode)? best = null;
        double most = double.NegativeInfinity;
        foreach (RelayNode end in flight.Ends)
        {
            if (LinkBudgetService.EvaluateOverhead(end, rocket, slantMetres, rules) is not { } link) continue;
            double margin = link.Budget.Reverse.MarginDb;
            if (margin < SpeechLines.LeastDb(link.Mode, rules) || margin <= most) continue;
            (best, most) = ((link, end), margin);
        }
        return best;
    }

    static void Tell(string line, Flight flight, Thing? station, RadioLogContact contact)
    {
        RadioLog.Add(RadioLogKind.Watch, line, contact);
        PhobosNotices.Send(LaunchTelemetryDefOf.PhobosRadio_LaunchTelemetry, line, station, home: flight.Home.Parent);
    }
}
