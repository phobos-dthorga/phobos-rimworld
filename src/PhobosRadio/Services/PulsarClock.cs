using System.Text;
using HarmonyLib;
using Phobos.Framework.Persistence;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What the pulsar clock is good for (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HT5 and HT6): four beats of the sky that nobody can jam. Radar and the search for hidden stations
/// measure finer by it, and caravans in touch by radio always know where they are, so they go straighter.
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
/// A caravan that the clock guides moves on a little sooner. A postfix, since the game works the pace of a caravan out in this one place and keeps no list of factors.
/// Cost: with no telescope, one count read each time the game works a pace out.
/// </summary>
[HarmonyPatch(typeof(CaravanTicksPerMoveUtility), nameof(CaravanTicksPerMoveUtility.GetTicksPerMove), typeof(Caravan), typeof(StringBuilder))]
internal static class Patch_CaravanTicksPerMoveUtility_PulsarClock
{
    static void Postfix(Caravan caravan, StringBuilder explanation, ref int __result)
    {
        if (Telescopes.All.Count == 0 || caravan == null || __result <= 1 || !PulsarClock.Guides(caravan)) return;
        float share = TelescopeRulesDef.Current.clockCaravanShare;
        __result = Mathf.Max(1, Mathf.RoundToInt(__result / (1f + share)));
        if (explanation != null)
        {
            explanation.AppendLine();
            explanation.Append("  " + "PhobosRadioTelescope_ClockPace".Translate() + ": +" + share.ToStringPercent());
        }
        if (Seen.Wants("radio.pulsar-clock", null, "caravan")) Seen.Note("radio.pulsar-clock", null, caravan.LabelCap + ", " + __result + " ticks a tile", "caravan");
    }
}
