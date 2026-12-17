using IRBM;
using Phobos.Framework.Strikes;
using Verse;

namespace Phobos.MissilePatches.Strike;

/// <summary>
/// D'thorga's strike on one map for the missile mod's warheads (D'thorga Patches 0.9.0). The strike itself is D'thorga Framework's
/// <see cref="NuclearStrikeWork"/> since Patches 0.64.0 (Framework 0.757.0), shared with a warhead of ours; what this adds is the missile
/// mod's: its warhead's core damage, penetration and roof rule, its damage context and weapon, Dubs Rimatomics' dose and flash blindness, the
/// town memory an ally's assault reads (RimPacts), and this mod's settings and log.
/// </summary>
public sealed class StrikeWork : NuclearStrikeWork
{
    readonly bool rimatomics;
    bool previousIgnore;
    string? previousLabel;

    public StrikeWork(Map map, WorldObjectCompProperties_StrategicPayload props, PhobosStrikeExtension zones, bool full, bool isTarget,
        Thing? launcher, string? sourceLabel)
        : base(map, zones, PhobosStrikeRulesDef.Rules, MissilePatchesMod.StrikeOptions(zones), full, isTarget, launcher, sourceLabel,
            IRBM_DefOf.IRBM_MissileWeapon, props.damageAmount, props.armorPenetration, props.penetrateThickRoof)
    {
        rimatomics = MissilePatchesMod.Settings.fallout == FalloutMode.Automatic && zones.fallout && RimatomicsTieIn.Active;
    }

    /// <summary>Before anything is harmed: the town's garrison, for an ally's assault that follows (RimPacts sizes it to who is standing).</summary>
    protected override void BeforeStrike()
    {
        if (Full) StrikeMemory.RecordBeforeStrike(Map);
    }

    protected override HediffDef? FlashBlindness => rimatomics ? RimatomicsTieIn.FlashBlindness : null;

    /// <summary>Rimatomics' radiation where D'thorga Medical's model did not take the dose.</summary>
    protected override bool IrradiateOther(Pawn pawn, float strength) =>
        rimatomics && RimatomicsTieIn.Irradiate(pawn, PhobosStrikeRulesDef.Rules.radiationStrength * strength);

    /// <summary>The missile mod's damage context for each slice: no damage multipliers, the missile's name in the logs.</summary>
    protected override void OpenSlice()
    {
        previousIgnore = IRBM_DamageContext.ignoreDamageMultipliers;
        previousLabel = IRBM_DamageContext.currentDamageSourceLabel;
        IRBM_DamageContext.ignoreDamageMultipliers = true;
        IRBM_DamageContext.currentDamageSourceLabel = SourceLabel;
        if (IRBM_DefOf.IRBM_MissileWeapon != null && !SourceLabel.NullOrEmpty()) IRBM_DefOf.IRBM_MissileWeapon.label = SourceLabel;
    }

    protected override void CloseSlice()
    {
        IRBM_DamageContext.ignoreDamageMultipliers = previousIgnore;
        IRBM_DamageContext.currentDamageSourceLabel = previousLabel;
    }

    protected override void Report(string line, bool warn)
    {
        if (warn) MissilePatchesMod.Logger.Warn(line); else MissilePatchesMod.Logger.Info(line);
    }
}
