using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What an over-the-horizon radar watches: one thing at a time (Radio 0.205.0, OH4). What a save without one has is the first.</summary>
public enum RadarJob
{
    /// <summary>Aircraft, missiles and drop pods, and raids by air.</summary>
    Air,
    /// <summary>The sky itself, for HF.</summary>
    Bands,
}

/// <summary>One of the jobs a radar can be given: for good, or for some hours and then back to the air.</summary>
public readonly record struct RadarJobChoice(RadarJob Job, int Hours);

/// <summary>
/// An over-the-horizon radar's job (Radio 0.205.0; docs/development/radio-over-the-horizon.md, OH4; the owner's card of 4 Dec 2026: one job at a time): which there are, whether it can be told, and in
/// words what it does and leaves undone. It is the receiver's own, so two receivers of one sender may do different work. <see cref="WorldObject_PhobosRadarSite.Take"/> gives it.
/// </summary>
public static class RadarJobs
{
    static readonly int[] HoursOffered = { 3, 6 };

    public static IEnumerable<RadarJobChoice> Choices(WorldObject_PhobosRadarSite receiver)
    {
        yield return new RadarJobChoice(RadarJob.Air, 0);
        yield return new RadarJobChoice(RadarJob.Bands, 0);
        foreach (int hours in HoursOffered) yield return new RadarJobChoice(RadarJob.Bands, hours);
    }

    /// <summary>Whether a choice is what it does already.</summary>
    public static bool IsNow(WorldObject_PhobosRadarSite receiver, RadarJobChoice choice) => receiver.Job == choice.Job && choice.Hours == 0 && receiver.AirAgainTicks == 0;

    /// <summary>Why a receiver cannot be given another job now, or null: somebody must be there, or a home must reach it.</summary>
    public static string? Refusal(WorldObject_PhobosRadarSite receiver) => receiver.People.Count > 0
        || Find.Maps.Any(map => map.IsPlayerHome && !map.IsPocketMap && OverHorizon.WayHome(receiver, map).By != RadarWayHome.None) ? null : "PhobosRadarJob_NobodyReachesIt".Translate().Resolve();

    public static string Name(RadarJob job) => ("PhobosRadarJob_" + job).Translate().Resolve();

    public static string Words(RadarJobChoice choice) => choice.Hours == 0 ? Name(choice.Job).CapitalizeFirst()
        : "PhobosRadarJob_ForHours".Translate(Name(choice.Job).CapitalizeFirst().Named("JOB"), choice.Hours.Named("HOURS")).Resolve();

    /// <summary>What a job gives and what is left undone meanwhile.</summary>
    public static string Tip(RadarJob job) => ("PhobosRadarJob_" + job + "Tip").Translate(OverHorizonRulesDef.Current.clearChannelDb.ToString("0.#").Named("DB"),
        ((int)(OverHorizonRulesDef.Current.jobChangeHours * GenDate.TicksPerHour)).ToStringTicksToPeriod().Named("TIME")).Resolve();

    /// <summary>What a working receiver does when it does not watch the air, or null while it does.</summary>
    public static string? Instead(WorldObject_PhobosRadarSite receiver)
    {
        if (receiver.ChangingTicks > 0) return "PhobosRadarJob_Changing".Translate(Name(receiver.Job).Named("JOB"), receiver.ChangingTicks.ToStringTicksToPeriod().Named("TIME")).Resolve();
        if (receiver.Job == RadarJob.Air) return null;
        string line = "PhobosRadarJob_ListensToBands".Translate(RadarWarning.CompassOf(receiver.Facing).Named("SIDE")).Resolve();
        return receiver.AirAgainTicks == 0 ? line : line + " " + "PhobosRadarJob_AirAgain".Translate(receiver.AirAgainTicks.ToStringTicksToPeriod().Named("TIME")).Resolve();
    }
}
