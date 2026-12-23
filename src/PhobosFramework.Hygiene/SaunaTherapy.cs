using System.Collections.Generic;
using DubsBadHygiene;
using Phobos.Framework.Buildings;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Hygiene;

/// <summary>
/// A sauna of ours that does for a body what Dubs Bad Hygiene's own does (Framework 0.862.0; the owner's words on the submarine's sauna, 23 Dec 2026: "make it
/// a tie-in with the Dub's Hygiene one, if so, but meant for our submarine"): his hydrotherapy, which heals wounds and in time old scars, rest while sitting, and a
/// little off a blocked heart artery. His own job needs a room of its own round his heater, which no boat has the floor for, so ours is a cabin people go into. A
/// mod points its sauna's JobDef here by patch, from a folder loaded only with his mod.
/// </summary>
public class JobDriver_PhobosHydrotherapy : JobDriver_PhobosUseInPlace
{
    /// <summary>What a whole session takes off a blocked heart artery, and how well sitting there rests: both as in Dubs' own sauna (1.7, read 23 Dec 2026).</summary>
    const float ArteryASession = 0.025f, RestEffectiveness = 0.8f;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        List<Toil> toils = [.. base.MakeNewToils()];
        Toil sitting = toils[^1];
        // Every tick, not by interval: Dubs' method does its work on ticks of its own choosing, and would miss them.
        sitting.AddPreTickAction(() =>
        {
            if (TargetA.Thing is ThingWithComps sauna) SanitationUtil.Hydrotherapy(pawn, sauna, healscars: true);
            pawn.needs?.rest?.TickResting(RestEffectiveness);
        });
        sitting.AddFinishAction(() =>
        {
            float share = Mathf.Clamp01(TicksInUse / (float)job.def.joyDuration);
            if (share > 0f && DubDef.HeartArteryBlockage != null && pawn.health.hediffSet.HasHediff(DubDef.HeartArteryBlockage, mustBeVisible: true))
                HealthUtility.AdjustSeverity(pawn, DubDef.HeartArteryBlockage, -ArteryASession * share);
            if (Seen.Wants("hygiene.sauna-therapy", TargetA.Thing)) Seen.Note("hygiene.sauna-therapy", TargetA.Thing, pawn.LabelShort);
        });
        return toils;
    }
}
