using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Operations;

/// <summary>
/// The one question callers ask of the reasons (Framework 0.701.0; FA10 to FA20 in docs/development/faction-attacks.md): the cause a faction holds
/// against the colony now, for a raid from one of its towns, or none. Every <see cref="PhobosAttackReasonDef"/> is asked for its matters, and
/// <see cref="AttackReasonRule"/> names one: the most strongly felt, then the nearest to the raid's town, then the oldest. <b>No dice.</b>
/// <para>A faction that lives by raiding (the game's permanent enemies), or one with no goodwill to lose, holds no cause here (the owner's card 3:
/// a cause is a deed of yours "except factions that live by raiding"); its raids stay as they are. Every cause here is the colony's own deed or a
/// public fact, so the colony always knows it, except hunger, which Signals and Society names only where the colony has heard of that town's
/// economy. Hiding a cause the colony has not learned is the knowledge kit's, in the second half of the slice.</para>
/// <para>It only names a cause: nothing here aims, sizes, times, adds or cancels a raid (src/AGENTS.md, the storyteller rule).</para>
/// <para>Cost: once per raid letter, a look along a few short lists (the wrongs, the losses, the colony's world objects). Nothing per tick, nothing
/// saved.</para>
/// </summary>
public static class AttackReasons
{
    static readonly List<AttackMatter> matters = new();
    static readonly List<HeldReason> held = new();
    static readonly List<(PhobosAttackReasonDef Def, AttackMatter Matter)> found = new();

    /// <summary>Whether a faction could hold a cause against the colony: people with goodwill who could make peace, never one that lives by raiding.</summary>
    public static bool MayHoldCause(Faction? faction) => faction is { IsPlayer: false, defeated: false, HasGoodwill: true, def.permanentEnemy: false }
        && faction.def.humanlikeFaction;

    /// <summary>The cause this faction holds against the colony now, for a raid from <paramref name="from"/> (null: no town), or null for none.</summary>
    public static AttackCause? CauseOf(Faction? faction, Settlement? from)
    {
        if (!MayHoldCause(faction) || Current.Game == null) return null;
        int now = Find.TickManager.TicksGame;
        found.Clear();
        held.Clear();
        foreach (PhobosAttackReasonDef reason in DefDatabase<PhobosAttackReasonDef>.AllDefsListForReading)
        {
            matters.Clear();
            try
            {
                reason.Worker.Held(faction!, from, matters);
            }
            catch (Exception e)
            {
                FrameworkMod.Logger.WarnOnce("the reason " + reason.defName + " could not say what " + faction!.Name + " holds against the colony, and is left out: " + e.Message);
                continue;
            }
            foreach (AttackMatter matter in matters)
            {
                if (matter.Share <= 0f || string.IsNullOrEmpty(matter.Words)) continue;
                float tiles = from != null && matter.Where.Valid ? WorldPlaces.TilesApart(from.Tile, matter.Where) : float.PositiveInfinity;
                int lasts = matter.Standing ? AttackReasonRule.ForGood : reason.LastsTicks;
                held.Add(new HeldReason(found.Count, reason.strength * matter.Share, matter.Since, lasts, tiles));
                found.Add((reason, matter));
            }
        }
        matters.Clear();
        int at = AttackReasonRule.Pick(held, now);
        AttackCause? cause = at < 0 ? null : new AttackCause(found[at].Def, found[at].Matter.Words, found[at].Matter.Since, found[at].Matter.Where);
        found.Clear();
        held.Clear();
        return cause;
    }

    /// <summary>A town's name for a reason's words: its label while it stands, else the words for a town of theirs that is gone.</summary>
    public static string TownWords(int townId)
    {
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (town.ID == townId) return town.LabelCap;
        return "PhobosAttackReason_TownGone".Translate().Resolve();
    }
}
