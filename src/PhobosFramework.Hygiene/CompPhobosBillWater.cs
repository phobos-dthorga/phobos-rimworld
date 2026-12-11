using Phobos.Framework.Buildings;
using RimWorld;
using Verse;

namespace Phobos.Framework.Hygiene;

/// <summary>A work table whose bills use water from Dubs Bad Hygiene's plumbing (Framework 0.619.0; the pulp vat, docs/development/colony-gazette.md, GZ23).</summary>
public class CompProperties_PhobosBillWater : CompProperties
{
    /// <summary>Litres an hour of work [A, per Def].</summary>
    public float litresPerHour = 20f;

    public CompProperties_PhobosBillWater() => compClass = typeof(CompPhobosBillWater);
}

/// <summary>
/// Water for a work table's bills from the plumbing under it or against its side (Framework 0.619.0). While a colonist works at it, the water is drawn at
/// each look for the work done since; with no plumbing, or the towers empty, its bills wait (<see cref="IPhobosBillGate"/>) and its inspect text says why. In
/// Dubs' lite mode, which has no plumbing, water is taken as there. Added by a patch on the table only while Dubs Bad Hygiene is active, with its own hidden pipes
/// beneath it (<see cref="CompProperties_PhobosPipeUnderlay"/>); the table must be a <see cref="Building_PhobosWorkTable"/> with a rare ticker.
/// </summary>
public class CompPhobosBillWater : ThingComp, IPhobosBillGate, IPhobosWorkUse
{
    const int TicksPerHour = 2500;

    readonly PlumbingFeed feed = new();
    /// <summary>What the last draw or look found; derived, so never saved. Starts flowing, so a loaded table is not held back before its first look.</summary>
    WaterDraw supply = WaterDraw.Flowing;
    int workedTicks;

    CompProperties_PhobosBillWater Props => (CompProperties_PhobosBillWater)props;

    public bool AllowsBills => PlumbingFeed.LiteMode || supply == WaterDraw.Flowing;

    public void WorkUsed() => workedTicks++;

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (PlumbingFeed.LiteMode || !parent.Spawned) return;
        if (workedTicks > 0)
        {
            float litres = Props.litresPerHour * workedTicks / TicksPerHour;
            workedTicks = 0;
            supply = feed.TryPull(parent, litres, out _);
            if (supply == WaterDraw.Flowing && Seen.Wants("framework.bill-water", parent, "drawn"))
                Seen.Note("framework.bill-water", parent, litres.ToString("0.#") + " L", "drawn");
        }
        else
        {
            supply = feed.Check(parent, Props.litresPerHour * GenTicks.TickRareInterval / TicksPerHour);
        }
        if (supply != WaterDraw.Flowing) Seen.Note("framework.bill-water", parent, null, "waits");
    }

    public override string? CompInspectStringExtra()
    {
        if (PlumbingFeed.LiteMode) return null;
        return supply switch
        {
            WaterDraw.NoPlumbing => "PhobosFramework_BillWaterNoPlumbing".Translate().Resolve(),
            WaterDraw.TowersEmpty => "PhobosFramework_BillWaterTowersEmpty".Translate().Resolve(),
            _ => "PhobosFramework_BillWaterFlowing".Translate(Props.litresPerHour.ToString("0.#").Named("LITRES")).Resolve(),
        };
    }
}
