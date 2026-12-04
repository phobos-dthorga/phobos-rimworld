using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Power;

/// <summary>A radioisotope generator's figures beside its power (basePowerConsumption, negative, is what it makes when new).</summary>
public class CompProperties_PhobosRadioisotope : CompProperties_Power
{
    /// <summary>The heat it gives its room when new, in the game's units a second (a heater gives 21).</summary>
    public float heatPerSecond = 21f;
    /// <summary>It warms its room no further than this, in degrees Celsius.</summary>
    public float heatPushMaxTemperature = 150f;
    /// <summary>The cells a cracked capsule's dust lies in.</summary>
    public int dustCells = 5;
    public ThingDef dust = null!;

    public CompProperties_PhobosRadioisotope() => compClass = typeof(CompPhobosRadioisotope);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (dust == null) yield return "a radioisotope generator needs its dust";
        if (parentDef.tickerType != TickerType.Rare) yield return "a radioisotope generator needs tickerType Rare";
        if (parentDef.building?.forcedCostLeavings.NullOrEmpty() != false) yield return "a radioisotope generator names its fuel in forcedCostLeavings, so that it comes back whole";
    }
}

/// <summary>
/// A generator with nothing that moves and nothing to fill (Framework 0.441.0; docs/development/rtg.md; the owner's cards of 4 Dec 2026): it is built
/// with its fuel inside, gives power and heat that fall with the years, and gives its fuel back whole when it is taken down or destroyed, unless
/// its capsule cracked (<see cref="RadioisotopeRule"/>). The fuel is whatever its Def lists under forcedCostLeavings. Its age is worked out from the
/// tick it was built; packed up it goes on ageing and warms nothing (a simplification).
/// </summary>
public class CompPhobosRadioisotope : CompPowerPlant
{
    const float SecondsPerRareTick = GenTicks.TickRareInterval / (float)GenTicks.TicksPerRealSecond;
    const int MaxLayers = 3;

    int builtTick = -1;
    bool cracked;
    /// <summary>What the blow now landing is, for a blow that destroys it outright: the game tells a destroyed building nothing of its end.</summary>
    bool blast;
    bool cracksAsItFalls;
    float shareBefore = 1f;
    float celsius;

    new CompProperties_PhobosRadioisotope Props => (CompProperties_PhobosRadioisotope)props;

    public bool Cracked => cracked;
    public double Years => builtTick < 0 ? 0 : (Find.TickManager.TicksGame - builtTick) / (double)GenDate.TicksPerYear;
    /// <summary>The share of its first power and heat it still gives; none once cracked.</summary>
    public float Left => cracked ? 0f : (float)RadioisotopeRule.Left(Years);

    protected override float DesiredPowerOutput => base.DesiredPowerOutput * Left;

    float HealthShare => parent.MaxHitPoints <= 0 ? 1f : (float)parent.HitPoints / parent.MaxHitPoints;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref builtTick, "phobosRadioisotopeBuilt", -1);
        Scribe_Values.Look(ref cracked, "phobosRadioisotopeCracked");
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        if (builtTick < 0) builtTick = Find.TickManager.TicksGame;
        base.PostSpawnSetup(respawningAfterLoad);
        UpdateDesiredPowerOutput();
    }

    /// <summary>The game sets the output back to the Def's here, each time it joins a power net.</summary>
    public override void SetUpPowerVars()
    {
        base.SetUpPowerVars();
        UpdateDesiredPowerOutput();
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        UpdateDesiredPowerOutput();
        float left = Left;
        if (left <= 0f || !parent.Spawned || parent.AmbientTemperature >= Props.heatPushMaxTemperature) return;
        GenTemperature.PushHeat(parent, Props.heatPerSecond * left * SecondsPerRareTick);
        if (Seen.Wants("framework.radioisotope.gives", parent, parent.def.defName))
            Seen.Note("framework.radioisotope.gives", parent, PowerOutput.ToString("0") + " W", parent.def.defName,
                new List<KeyValuePair<string, double>> { new("watts", PowerOutput) });
    }

    public override void PostPreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
    {
        base.PostPreApplyDamage(ref dinfo, out absorbed);
        blast = dinfo.Def?.isExplosive ?? false;
        shareBefore = HealthShare;
        if (parent.Spawned) celsius = parent.AmbientTemperature;
    }

    public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
    {
        base.PostPostApplyDamage(dinfo, totalDamageDealt);
        if (!parent.Destroyed && parent.Spawned && RadioisotopeRule.FellToBadlyDamaged(shareBefore, HealthShare) && Cracks()) Crack(parent.Map);
        blast = false;
    }

    public override void Notify_KilledLeavingsLeft(List<Thing> leavings)
    {
        base.Notify_KilledLeavingsLeft(leavings);
        if (cracked) TakeFuelFrom(leavings);
    }

    /// <summary>Destroyed: its last chance to crack. Settled here because what is left of it is laid out next, and a cracked one leaves no fuel; the
    /// dust waits for <see cref="PostDestroy"/>, when the building is wholly gone.</summary>
    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        if (mode == DestroyMode.KillFinalize && Cracks()) cracked = cracksAsItFalls = true;
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        if (cracksAsItFalls && previousMap != null) Crack(previousMap);
    }

    bool Cracks() => !cracked && Rand.Chance((float)RadioisotopeRule.CrackChance(FrameworkMod.Settings.capsuleGrade, blast, celsius));

    /// <summary>Opens the capsule: dust round it, no more power or heat, and no fuel to take back.</summary>
    public void Crack(Map map)
    {
        cracked = true;
        if (parent.Spawned) UpdateDesiredPowerOutput();
        int laid = 0;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(parent.Position, 4.9f, true))
        {
            if (laid >= Props.dustCells) break;
            if (!cell.InBounds(map) || cell.Impassable(map) || !GenSight.LineOfSight(parent.Position, cell, map, skipFirstCell: true)) continue;
            // Thickest in the middle.
            int layers = Math.Max(1, MaxLayers - Mathf.FloorToInt(cell.DistanceTo(parent.Position)));
            if (FilthMaker.TryMakeFilth(cell, map, Props.dust, layers, FilthSourceFlags.None, shouldPropagate: false)) laid++;
        }
        if (parent.Faction == Faction.OfPlayerSilentFail || map.IsPlayerHome)
            Find.LetterStack.ReceiveLetter("PhobosFramework_CapsuleCracked".Translate(), "PhobosFramework_CapsuleCrackedText".Translate(parent.LabelNoCount.CapitalizeFirst().Named("THING")),
                LetterDefOf.NegativeEvent, new TargetInfo(parent.Position, map));
        if (Seen.Wants("framework.radioisotope.cracked", parent))
            Seen.Note("framework.radioisotope.cracked", parent, null, values: new List<KeyValuePair<string, double>> { new("cells", laid) });
    }

    /// <summary>Takes its fuel out of what is left of it, and no more than it held: what is left may have joined a pile that lay there already.</summary>
    void TakeFuelFrom(List<Thing> leavings)
    {
        foreach (ThingDefCountClass cost in parent.def.CostList ?? new List<ThingDefCountClass>())
        {
            if (!parent.def.building.forcedCostLeavings.Contains(cost.thingDef)) continue;
            Stacks.Spend(leavings.Where(left => left is { Destroyed: false } && left.def == cost.thingDef).Distinct(), cost.count);
        }
        leavings.RemoveAll(left => left == null || left.Destroyed);
    }

    public override string CompInspectStringExtra()
    {
        string state = cracked
            ? "PhobosFramework_RadioisotopeCracked".Translate()
            : "PhobosFramework_RadioisotopeLeft".Translate(Left.ToStringPercent("0.#").Named("SHARE"), Years.ToString("0.#").Named("YEARS"));
        string power = cracked ? "" : base.CompInspectStringExtra();
        return power.NullOrEmpty() ? state : state + "\n" + power;
    }
}
