using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>
/// The power lines themselves (Framework 0.455.0; RP1 and RP9; the owner's card: "Plan a route, then lay it"): the first user of the kit for anything laid across the world map
/// (<see cref="WorldLineNet{TStretch}"/>, Framework 0.849.0 and 0.853.0), and written in XML as any other (<c>PhobosFramework_PowerLine</c>). This says only what is particular to them: what a wire loses, the
/// towns whose land it crosses, fires, and taps.
/// </summary>
public sealed class PowerLineWorks : WorldLineNet<PowerSpan>
{
    readonly WorldComponent_PhobosPowerLines lines;

    public PowerLineWorks(WorldComponent_PhobosPowerLines lines) => this.lines = lines;

    public override PhobosWorldLineDef Kind => PowerLineDefOf.PhobosFramework_PowerLine;
    public override IReadOnlyList<PhobosWorldLineMaterialDef> Materials => PhobosPowerWireDef.All;

    /// <summary>What flows is worked out again at the next step.</summary>
    public override void Changed()
    {
        base.Changed();
        lines.FlowChanged();
    }

    /// <summary>What flows has been worked out: whatever keeps what it read reads it again.</summary>
    internal void Settled() => Version++;

    // One somebody has tapped is never too new to be looked at: nobody who goes over a line passes that by.
    protected override bool AlwaysTended(PowerSpan span) => span.tappedBy != null;

    protected override bool CanTend => true;

    protected override bool EndsAt(PlanetTile tile) => lines.At(tile) != null;

    public override string PlaceName(PlanetTile tile) => PowerLinePlaces.Name(tile);

    protected override void Worked(PowerSpan span, LineWorkKind kind, Caravan? caravan)
    {
        PowerLineDangers.Look(lines, span);
        if (kind == LineWorkKind.Lay) PowerTowns.Crossed(lines, span);
        if (Seen.Wants("framework.power-line", null, kind.ToString())) Seen.Note("framework.power-line", null, WorldPlaces.Describe(span.a), kind.ToString());
    }

    /// <summary>It may set the country alight (<see cref="PowerLineDangers"/>).</summary>
    protected override (string? Title, string? Text) WhatElse(PowerSpan span, Settlement? cutBy, bool worst) =>
        PowerLineDangers.Burn(lines, span, span.flow is { Flow: > 0 }, certain: worst) is { } fire ? (Texts.Of("FireLabel"), fire) : (null, null);

    protected override void Fallen(PowerSpan span, Settlement? cutBy)
    {
        lines.Settle();
        string how = cutBy == null ? "fell" : "cut";
        if (Seen.Wants("framework.power-line", null, how)) Seen.Note("framework.power-line", null, WorldPlaces.Describe(span.a), how);
    }

    // ---- Planning ----

    /// <summary>The best route to a place from the nearest transformer or standing line of the colony's, with nothing to pick.</summary>
    public void PlanTo(PlanetTile to) => WorldLinePlanner.PlanTo(this, to, lines.Transformers.Select(static one => one.Tile));

    protected override string MaterialText(PhobosWorldLineMaterialDef material, WorldLineFigures figures)
    {
        NamedArgument wire = material.LabelCap.Named("WIRE"), cost = WorldLineTexts.Cost(figures.Cost).Named("COST");
        if (material is not PhobosPowerWireDef { carriesPower: true }) return "PhobosLine_RouteWireNoPower".Translate(wire, cost).Resolve();
        double volts = PhobosPowerLineRulesDef.Current.volts, ohms = figures.Way.Sum(static stretch => ((PowerSpan)stretch).Wire?.OhmsPerTile ?? 0);
        return "PhobosLine_RouteWire".Translate(wire, cost,
            new[] { 1000, 5000, 20000 }.Select(sent => LineText.Watts(sent) + " → " + LineText.Watts((float)PowerLineRule.Arrives(sent, ohms, volts))).ToCommaList().Named("ARRIVES")).Resolve();
    }

    protected override IEnumerable<string> RouteNotes(WorldLineFigures figures)
    {
        static NamedArgument Names(IEnumerable<Settlement> towns) => towns.Select(static town => (string)town.LabelCap).ToCommaList(useAnd: true).Named("TOWNS");
        List<Settlement> near = PowerTowns.Near(figures.Fresh), neutral = near.Where(town => PowerTowns.MustAsk(lines, town)).ToList(),
            hostile = near.Where(static town => town.Faction.HostileTo(Faction.OfPlayer)).ToList();
        if (neutral.Count > 0) yield return "PhobosLine_RouteAsk".Translate(Names(neutral), (-PhobosPowerLineRulesDef.Current.crossedGoodwill).Named("GOODWILL")).Resolve();
        if (hostile.Count > 0) yield return "PhobosLine_RouteHostile".Translate(Names(hostile)).Resolve();
    }

    public override void Planned(int count, PhobosWorldLineMaterialDef material)
    {
        if (Seen.Wants("framework.power-line", null, "planned")) Seen.Note("framework.power-line", null, count + " stretches of " + material.label, "planned");
        if (PowerTowns.ToAsk(lines).Count > 0) Window_PhobosPowerLines.Open();
    }
}
