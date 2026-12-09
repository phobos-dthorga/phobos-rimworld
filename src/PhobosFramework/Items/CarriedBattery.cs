using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Items;

/// <summary>
/// The battery of a thing somebody carries (Framework 0.565.0; docs/development/radio-pocket-computers.md, PT3): a laptop first, a
/// pocket terminal later. The mod that owns the thing says when it is in use (<see cref="CompPhobosCarriedBattery.Use"/>); this comp
/// charges it while it lies spawned beside anything on a power net that has power, and keeps the arithmetic in
/// <see cref="CarriedBatteryRule"/>. Under the shared rule "stored charge is never flattened by surprise" it warns at
/// <see cref="warnShare"/> and will not run at or below <see cref="floorShare"/>.
/// <para>Simplification [A]: charging takes nothing from the net. A laptop draws tens of watts, too little to show on a colony's.</para>
/// <para>Cost: nothing in a pack or an inventory (things there do not tick). Spawned, one look at its own and neighbouring cells a rare tick
/// (the Def's tickerType must be Rare).</para>
/// </summary>
public class CompProperties_PhobosCarriedBattery : CompProperties
{
    /// <summary>Hours of use from full to flat (authored: a day and a half, the design's PT3).</summary>
    public float hoursOfUse = 36f;
    /// <summary>Hours of charging from flat to full (authored).</summary>
    public float hoursToCharge = 4f;
    /// <summary>At or below this share it warns (authored).</summary>
    public float warnShare = 0.2f;
    /// <summary>At or below this share it shuts itself and will not open (authored): kept so it is never run to nothing.</summary>
    public float floorShare = 0.05f;

    public CompProperties_PhobosCarriedBattery() => compClass = typeof(CompPhobosCarriedBattery);
}

public class CompPhobosCarriedBattery : ThingComp
{
    float share = 1f;
    int chargedAt = -99999;

    public CompProperties_PhobosCarriedBattery Props => (CompProperties_PhobosCarriedBattery)props;

    /// <summary>How full it is, nought to whole.</summary>
    public float Share => share;

    /// <summary>Whether it may be switched on now: above its floor.</summary>
    public bool MayRun => CarriedBatteryRule.MayRun(share, Props.floorShare);

    /// <summary>Whether it is low enough to warn of.</summary>
    public bool Low => CarriedBatteryRule.Warns(share, Props.warnShare, Props.floorShare);

    /// <summary>Hours of use left before it shuts itself.</summary>
    public float HoursLeft => (float)CarriedBatteryRule.HoursLeft(share, Props.floorShare, Props.hoursOfUse);

    /// <summary>Whether it charged at its last look.</summary>
    public bool Charging => Find.TickManager != null && Find.TickManager.TicksGame - chargedAt <= GenTicks.TickRareInterval;

    /// <summary>Spends some hours of use. False once it is at its floor: the caller shuts what it was running and says so.</summary>
    public bool Use(float hours)
    {
        share = (float)System.Math.Max(Props.floorShare, CarriedBatteryRule.Used(share, hours, Props.hoursOfUse));
        return MayRun;
    }

    /// <summary>Sets how full it is, for dev actions.</summary>
    public void DebugSet(float value) => share = System.Math.Max(0f, System.Math.Min(1f, value));

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (share >= 1f || !parent.Spawned || !NearPower(parent)) return;
        share = (float)CarriedBatteryRule.Charged(share, GenTicks.TickRareInterval / (double)GenDate.TicksPerHour, Props.hoursToCharge);
        chargedAt = Find.TickManager.TicksGame;
    }

    /// <summary>Whether anything on a power net with power stands on or beside the thing's cell: a conduit, a lamp, a bench, a battery.</summary>
    public static bool NearPower(Thing thing)
    {
        Map map = thing.Map;
        foreach (IntVec3 cell in GenAdjFast.AdjacentCellsCardinal(thing.Position))
            if (Powered(cell, map)) return true;
        return Powered(thing.Position, map);
    }

    static bool Powered(IntVec3 cell, Map map)
    {
        if (!cell.InBounds(map)) return false;
        foreach (Thing there in cell.GetThingList(map))
            if (there.TryGetComp<CompPower>() is { PowerNet: { } net } && (net.CurrentEnergyGainRate() > 0f || net.CurrentStoredEnergy() > 0f)) return true;
        return false;
    }

    /// <summary>A stack never forms: each battery is its own.</summary>
    public override bool AllowStackWith(Thing other) => false;

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref share, "PhobosFramework_BatteryShare", 1f);
    }

    public override string CompInspectStringExtra()
    {
        if (!MayRun) return "PhobosFramework_BatteryFlat".Translate().Resolve();
        string line = "PhobosFramework_Battery".Translate(share.ToStringPercent().Named("SHARE"), HoursLeft.ToString("0").Named("HOURS")).Resolve();
        return Charging ? line + " " + "PhobosFramework_BatteryCharging".Translate().Resolve() : line;
    }
}
