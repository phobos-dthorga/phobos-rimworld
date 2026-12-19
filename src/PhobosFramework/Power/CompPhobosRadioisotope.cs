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
/// tick it was built; packed up it goes on ageing, and since Framework 0.707.0 a packed one carried in a vehicle gives that vehicle its power and
/// heat (<see cref="CarriedRadioisotopeRule"/>); packed anywhere else it warms nothing (a simplification).
/// </summary>
public class CompPhobosRadioisotope : CompPowerPlant, Effects.IFxWork
{
    /// <summary>Its fins shimmer while it stands, by the heat decay has left (Framework 0.810.0, FX9).</summary>
    bool Effects.IFxWork.WorkingNow => parent.Spawned && Left > 0f;
    float Effects.IFxWork.WorkShare => Left;

    const float SecondsPerRareTick = GenTicks.TickRareInterval / (float)GenTicks.TicksPerRealSecond;
    /// <summary>How far from its rating the room must move it before its inspect text says so: one per cent.</summary>
    const float RoomLineFrom = 0.01f;

    int builtTick = -1;
    bool cracked;
    bool cracksAsItFalls;
    RadioisotopeCapsule? capsule;

    new CompProperties_PhobosRadioisotope Props => (CompProperties_PhobosRadioisotope)props;

    public bool Cracked => cracked;
    public double Years => builtTick < 0 ? 0 : (Find.TickManager.TicksGame - builtTick) / (double)GenDate.TicksPerYear;
    /// <summary>The share of its first power and heat it still gives; none once cracked.</summary>
    public float Left => cracked ? 0f : (float)RadioisotopeRule.Left(Years);

    /// <summary>What it makes now, in watts, packed or standing (Framework 0.447.0): a packed one can give a far site its power.</summary>
    public float WattsNow => Mathf.Max(0f, -Props.PowerConsumption) * Left;

    /// <summary>The heat it gives now, in the game's units a second, packed or standing (Framework 0.707.0: a carried one warms what it is in).</summary>
    public float HeatNow => Props.heatPerSecond * Left;

    /// <summary>Whether it is small enough for a vehicle's cradle (Framework 0.707.0): the 1-by-1 sizes only.</summary>
    public bool FitsCradle => parent.def.size.x <= 1 && parent.def.size.z <= 1;

    /// <summary>The generator inside a carried thing: a packed one's, or the thing's own; null for anything else.</summary>
    public static CompPhobosRadioisotope? In(Thing thing) =>
        (thing is MinifiedThing { InnerThing: { } inside } ? inside : thing).TryGetComp<CompPhobosRadioisotope>();

    /// <summary>
    /// The share of its output for its age that its room lets it give (Framework 0.797.0; the owner's card ms-rtg-hot-room): a little less in
    /// a hot room, a little more in a cold one (<see cref="RadioisotopeRule.RoomShare"/>). Standing only: packed or carried it gives its rating.
    /// </summary>
    public float RoomShare => parent.Spawned ? (float)RadioisotopeRule.RoomShare(parent.AmbientTemperature) : 1f;

    protected override float DesiredPowerOutput => base.DesiredPowerOutput * Left * RoomShare;

    RadioisotopeCapsule Capsule => capsule ??= new RadioisotopeCapsule(parent);

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref builtTick, "phobosRadioisotopeBuilt", -1);
        Scribe_Values.Look(ref cracked, "phobosRadioisotopeCracked");
    }

    /// <summary>
    /// Its age starts when it is made (fault-read of 16 Dec 2026, G6): one bought from a trader, or kept packed, is never spawned until it is put down,
    /// so it gave full power and heat for ever and started ageing only once installed. A save from before keeps the old start at its first spawn.
    /// </summary>
    public override void PostPostMake()
    {
        base.PostPostMake();
        if (builtTick < 0 && Current.Game is { } game) builtTick = game.tickManager.TicksGame;
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        // The old start, for one made before the fault-read's fix and kept packed since.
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
        float room = RoomShare;
        if (Mathf.Abs(room - 1f) >= RoomLineFrom && Seen.Wants("framework.radioisotope.room", parent, room < 1f ? "hot" : "cold"))
            Seen.Note("framework.radioisotope.room", parent, room.ToStringPercent(), room < 1f ? "hot" : "cold",
                new List<KeyValuePair<string, double>> { new("share", room), new("celsius", parent.AmbientTemperature) });
        if (Seen.Wants("framework.radioisotope.gives", parent, parent.def.defName))
            Seen.Note("framework.radioisotope.gives", parent, PowerOutput.ToString("0") + " W", parent.def.defName,
                new List<KeyValuePair<string, double>> { new("watts", PowerOutput) });
    }

    public override void PostPreApplyDamage(ref DamageInfo dinfo, out bool absorbed)
    {
        base.PostPreApplyDamage(ref dinfo, out absorbed);
        Capsule.BlowComing(dinfo);
    }

    public override void PostPostApplyDamage(DamageInfo dinfo, float totalDamageDealt)
    {
        base.PostPostApplyDamage(dinfo, totalDamageDealt);
        if (Capsule.CracksFromBlow() && !cracked) Crack(parent.Map);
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
        if (!cracked && Capsule.CracksAtTheEnd(mode)) cracked = cracksAsItFalls = true;
    }

    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        if (cracksAsItFalls && previousMap != null) Crack(previousMap);
    }

    /// <summary>Opens the capsule: dust round it, no more power or heat, and no fuel to take back.</summary>
    public void Crack(Map map)
    {
        cracked = true;
        if (parent.Spawned) UpdateDesiredPowerOutput();
        Capsule.Open(map, Props.dust, Props.dustCells, "PhobosFramework_CapsuleCrackedText".Translate(parent.LabelNoCount.CapitalizeFirst().Named("THING")), "generator");
    }

    /// <summary>
    /// Carried in a vehicle that was wrecked (Framework 0.707.0; docs/development/rtg-carried.md, RC8): its one chance to crack, by the same rule and
    /// setting as a standing one's end (<see cref="RadioisotopeRule.CrackChance"/>, Realistic by default: a blast, one time in ten). A chance, not the
    /// game's data, because the game holds nothing of a capsule's own flaws; the owner chose the grades on 4 Dec 2026. Cracked, its dust lies round
    /// the wreck at <paramref name="at"/>. Whether it cracked.
    /// </summary>
    public bool CrackInWreck(Map map, IntVec3 at, Faction? owner, bool blast, float celsius)
    {
        if (cracked || !Rand.Chance((float)RadioisotopeRule.CrackChance(FrameworkMod.Settings.capsuleGrade, blast, celsius))) return false;
        cracked = true;
        Capsule.Open(map, at, owner, Props.dust, Props.dustCells,
            "PhobosFramework_CapsuleCrackedText".Translate(parent.LabelNoCount.CapitalizeFirst().Named("THING")), "carried");
        return true;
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
        float room = RoomShare;
        if (!cracked && Mathf.Abs(room - 1f) >= RoomLineFrom)
            state += "\n" + (room < 1f ? "PhobosFramework_RadioisotopeRoomHot" : "PhobosFramework_RadioisotopeRoomCold").Translate(
                parent.AmbientTemperature.ToStringTemperature("F0").Named("TEMP"), Mathf.Abs(room - 1f).ToStringPercent("0").Named("SHARE"));
        // On the machine model (Framework 0.795.0) its machine gives the power line, with its net's share in use: one line, not two.
        string power = cracked || parent.GetComp<Machines.CompPhobosMachine>() != null ? "" : base.CompInspectStringExtra();
        return power.NullOrEmpty() ? state : state + "\n" + power;
    }
}

/// <summary>
/// The share of a radioisotope generator's first power and heat still in its fuel, 0 to 1, for its machine's readings (Framework 0.795.0;
/// docs/development/machine-systems.md, the finishing plan's step 2): its slow decline, by plutonium-238's half-life, and nothing once cracked.
/// Its age stays the generator's own (<see cref="CompPhobosRadioisotope"/>), saved where it always was; the reading is worked out from it.
/// </summary>
public class Input_RadioisotopeLeft : Machines.MachineInput
{
    protected override float Raw(Machines.MachineContext context)
    {
        if (context.Host.Thing is not ThingWithComps thing || thing.GetComp<CompPhobosRadioisotope>() is not { } generator) return 0f;
        float left = generator.Left;
        if (Seen.Wants("machines.radioisotope", thing))
            Seen.Note("machines.radioisotope", thing, left.ToStringPercent("0.#"), thing.def.defName, new List<KeyValuePair<string, double>> { new("left", left) });
        return left;
    }
}
