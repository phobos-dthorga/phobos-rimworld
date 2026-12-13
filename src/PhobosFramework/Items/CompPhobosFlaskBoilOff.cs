using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Items;

/// <summary>A cold liquid's flasks, which lose a share of what they hold each day (Framework 0.669.0; <see cref="BoilOffRule"/>).</summary>
public class CompProperties_PhobosFlaskBoilOff : CompProperties
{
    /// <summary>The share of what is held lost each day: a flask maker's normal evaporation rate.</summary>
    public float sharePerDay = 0.015f;

    public CompProperties_PhobosFlaskBoilOff() => compClass = typeof(CompPhobosFlaskBoilOff);
}

/// <summary>
/// Liquid oxygen boiling off its flasks (Framework 0.669.0; docs/development/fractional-distillation.md, FD2). At every long tick a stack loses its share for the time
/// since the last, carrying any part of a flask to the next time; the thing needs tickerType Long. Only where the game ticks it: a caravan's flasks on the world map
/// are not counted [A, a simplification].
/// </summary>
public class CompPhobosFlaskBoilOff : ThingComp
{
    double carry;

    public CompProperties_PhobosFlaskBoilOff Props => (CompProperties_PhobosFlaskBoilOff)props;

    public override void CompTickLong()
    {
        base.CompTickLong();
        (int lost, double left) = BoilOffRule.Lose(parent.stackCount, Props.sharePerDay, GenTicks.TickLongInterval / (double)GenDate.TicksPerDay, carry);
        carry = left;
        if (lost <= 0) return;
        if (Seen.Wants("framework.boil-off", parent)) Seen.Note("framework.boil-off", parent, lost + " of " + parent.stackCount + " " + parent.def.label);
        if (lost >= parent.stackCount) parent.Destroy();
        else parent.stackCount -= lost;
    }

    public override string CompInspectStringExtra() =>
        "PhobosFramework_BoilOff".Translate((Props.sharePerDay * 100f).ToString("0.#").Named("SHARE"),
            BoilOffRule.DaysPerUnit(parent.stackCount, Props.sharePerDay).ToString("0.#").Named("DAYS")).Resolve();

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref carry, "PhobosBoilOffCarry");
    }
}
