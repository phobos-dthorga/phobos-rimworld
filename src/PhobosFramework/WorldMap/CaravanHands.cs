using System;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Who in a caravan can be put to work (Framework 0.399.0; the owner's card of 1 Dec 2026, "colonists and slaves"): one rule for road work,
/// contracts, repairs, jump-starts and cooking on the road, which five copies had answered five ways. A person of the player's faction (a free
/// colonist or a slave), alive and not downed; never a prisoner, a guest or an animal travelling with them. What the work adds (a skill, a work
/// type, the driving seats left free) is the caller's.
/// </summary>
public static class CaravanHands
{
    /// <summary>Whether this caravan member can be put to work.</summary>
    public static bool CanWork(Pawn pawn) => pawn.RaceProps.Humanlike && pawn.Faction == Faction.OfPlayer && !pawn.Dead && !pawn.Downed;

    /// <summary>The caravan's best hand: one who can work and whose <paramref name="skill"/> is not disabled, the most skilled first (with no
    /// skill, the first); <paramref name="also"/> narrows it further. Null with nobody.</summary>
    public static Pawn? Best(Caravan caravan, SkillDef? skill, Func<Pawn, bool>? also = null) => caravan.PawnsListForReading
        .Where(p => CanWork(p) && (skill == null || p.skills?.GetSkill(skill) is { TotallyDisabled: false }) && (also == null || also(p)))
        .OrderByDescending(p => skill == null ? 0 : p.skills!.GetSkill(skill).Level)
        .FirstOrDefault();
}
