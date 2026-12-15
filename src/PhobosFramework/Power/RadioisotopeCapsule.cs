using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Power;

/// <summary>
/// A sealed radioisotope capsule inside a building, as that building is hit (Framework 0.441.1; docs/development/rtg.md): the one place that says when
/// it cracks, by the player's choice (<see cref="RadioisotopeRule"/>), and that lays its dust. Its building's comp tells it of each blow before and
/// after it lands, and of the end. Used by the generators and by the cell in a building's standby power. Nothing of it is saved.
/// </summary>
public sealed class RadioisotopeCapsule
{
    const int MaxLayers = 3;
    const float FurthestDust = 4.9f;

    readonly ThingWithComps parent;

    /// <summary>What the blow now landing is, kept for a blow that destroys the building outright: the game tells it nothing of its end.</summary>
    bool blast;
    float shareBefore = 1f;
    float celsius;

    public RadioisotopeCapsule(ThingWithComps parent) => this.parent = parent;

    float HealthShare => parent.MaxHitPoints <= 0 ? 1f : (float)parent.HitPoints / parent.MaxHitPoints;

    bool Cracks => Rand.Chance((float)RadioisotopeRule.CrackChance(FrameworkMod.Settings.capsuleGrade, blast, celsius));

    /// <summary>From PostPreApplyDamage.</summary>
    public void BlowComing(in DamageInfo dinfo)
    {
        blast = dinfo.Def?.isExplosive ?? false;
        shareBefore = HealthShare;
        if (parent.Spawned) celsius = parent.AmbientTemperature;
    }

    /// <summary>From PostPostApplyDamage: whether this blow cracked it, the building still standing.</summary>
    public bool CracksFromBlow()
    {
        bool cracks = !parent.Destroyed && parent.Spawned && RadioisotopeRule.FellToBadlyDamaged(shareBefore, HealthShare) && Cracks;
        blast = false;
        return cracks;
    }

    /// <summary>From PostDeSpawn: whether it cracks as its building is destroyed, its last chance. Lay the dust from PostDestroy, when the building is
    /// wholly gone.</summary>
    public bool CracksAtTheEnd(DestroyMode mode) => mode == DestroyMode.KillFinalize && Cracks;

    /// <summary>Lays the dust round it, thickest in the middle, and tells the player. <paramref name="kind"/> is the case the seen-in-play note names.</summary>
    public void Open(Map map, ThingDef dust, int dustCells, TaggedString letterText, string kind) =>
        Open(map, parent.Position, parent.Faction, dust, dustCells, letterText, kind);

    /// <summary>
    /// Lays the dust round <paramref name="centre"/> rather than its building (Framework 0.707.0): a packed generator carried in a vehicle cracks in
    /// the wreck, and its dust lies round the wreck. The letter goes to the player when <paramref name="owner"/> is theirs or the map is their home.
    /// </summary>
    public void Open(Map map, IntVec3 centre, Faction? owner, ThingDef dust, int dustCells, TaggedString letterText, string kind)
    {
        int laid = 0;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(centre, FurthestDust, true))
        {
            if (laid >= dustCells) break;
            if (!cell.InBounds(map) || cell.Impassable(map) || !GenSight.LineOfSight(centre, cell, map, skipFirstCell: true)) continue;
            int layers = Math.Max(1, MaxLayers - Mathf.FloorToInt(cell.DistanceTo(centre)));
            if (FilthMaker.TryMakeFilth(cell, map, dust, layers, FilthSourceFlags.None, shouldPropagate: false)) laid++;
        }
        if (owner == Faction.OfPlayerSilentFail || map.IsPlayerHome)
            Find.LetterStack.ReceiveLetter("PhobosFramework_CapsuleCracked".Translate(), letterText, LetterDefOf.NegativeEvent, new TargetInfo(centre, map));
        if (Seen.Wants("framework.radioisotope.cracked", parent, kind))
            Seen.Note("framework.radioisotope.cracked", parent, null, kind, new List<KeyValuePair<string, double>> { new("cells", laid) });
    }
}
