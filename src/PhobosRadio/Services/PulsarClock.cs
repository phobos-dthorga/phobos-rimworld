using Phobos.Framework.Persistence;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What the pulsar clock is good for (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HT5 and HT6): four beats of the sky that nobody can jam. Radar and the search for hidden stations
/// measure finer by it, and caravans in touch by radio always know where they are, so they never lose their way in the dark (way-finding).
/// </summary>
public static class PulsarClock
{
    /// <summary>What is left of a doubt in a measured number: 1 with no clock.</summary>
    public static float BlurShare => TelescopeFinds.ClockRuns ? TelescopeRulesDef.Current.clockBlurShare : 1f;

    /// <summary>How many nights of listening find a hidden station.</summary>
    public static int Nights(int nights) => TelescopeFinds.ClockRuns ? Mathf.Max(1, nights - TelescopeRulesDef.Current.clockNightsSaved) : nights;

    static readonly TickCache<Caravan, bool> guided = new(GenDate.TicksPerHour, 64);

    /// <summary>Whether a caravan of ours goes by the clock: somebody in it reaches home by radio.</summary>
    public static bool Guides(Caravan caravan) => Telescopes.All.Count > 0 && caravan.IsPlayerControlled && TelescopeFinds.ClockRuns && guided.Get(caravan, static one =>
    {
        foreach (Pawn pawn in one.PawnsListForReading)
        {
            if (!pawn.IsColonist) continue;
            foreach (RemoteHome home in RemoteReach.Of(pawn))
                if (RadioRulesDef.Current.MarginBands.Classify(home.MarginDb) != Physics.LinkOutcome.NoContact) return true;
        }
        return false;
    });
}

/// <summary>
/// A caravan the clock guides is sure of its way (Radio 0.493.0; docs/development/way-finding.md, WF6; the owner's card wf-clock of 15 Dec 2026,
/// "Yes, fold it in"). It was a flat 6% faster pace from Radio 0.193.0; under way-finding it takes away only what a caravan loses in the dark with
/// nothing to steer by, so it no longer speeds a caravan on a road in daylight, where nobody was lost.
/// </summary>
[StaticConstructorOnStartup]
internal static class PulsarClockWay
{
    static PulsarClockWay() => Phobos.Framework.WorldMap.WayFinding.AddSureSource(Sure);

    static bool Sure(Caravan caravan)
    {
        if (Telescopes.All.Count == 0 || !PulsarClock.Guides(caravan)) return false;
        if (Seen.Wants("radio.pulsar-clock", null, "caravan")) Seen.Note("radio.pulsar-clock", null, caravan.LabelCap, "caravan");
        return true;
    }
}
