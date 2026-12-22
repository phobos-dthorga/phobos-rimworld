using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.PowerLines;

/// <summary>
/// Laying, mending, going over and taking down a power line (Framework 0.455.0; RP1 and RP9; the owner's card: "Plan a route, then lay it"). What the caravans do is every line's
/// (<see cref="WorldLineWorks{TStretch}"/>, Framework 0.849.0); this says what a stretch of power line wants, takes and becomes.
/// </summary>
public sealed class PowerLineWorks : WorldLineWorks<PowerSpan>
{
    readonly WorldComponent_PhobosPowerLines lines;

    public PowerLineWorks(WorldComponent_PhobosPowerLines lines) => this.lines = lines;

    public override List<LineJob> Jobs => lines.Jobs;
    public override IEnumerable<PowerSpan> Stretches => lines.Spans;
    protected override WorldLineTexts Texts { get; } = new("PhobosLine_", "PhobosLine_Work", "PhobosLine_Done", "PhobosLine_Job");
    public override void Changed() => lines.Changed();

    public override bool Wants(LineWorkKind kind, PowerSpan span, int startedTick) => kind switch
    {
        LineWorkKind.Lay => !span.built,
        LineWorkKind.Mend => span.built && span.down && !span.takeDown,
        // One somebody has tapped is never too new to be looked at: nobody who goes over a line passes that by.
        LineWorkKind.Tend => span.Live && !span.takeDown && span.tendedTick < startedTick
            && (span.tappedBy != null || startedTick - span.tendedTick > PhobosPowerLineRulesDef.Current.tendAfterDays * GenDate.TicksPerDay),
        _ => span.built && span.takeDown,
    };

    public override IEnumerable<ThingDefCountClass> CostOf(LineWorkKind kind, PowerSpan span) => kind switch
    {
        LineWorkKind.Lay => span.Cost,
        LineWorkKind.Mend => PhobosPowerLineRulesDef.Current.mendCost,
        _ => Enumerable.Empty<ThingDefCountClass>(),
    };

    public override float HoursOf(LineWorkKind kind, PowerSpan span) => HoursFor(kind, span);

    /// <summary>The hours by hand, for a stretch that need not be planned yet.</summary>
    public static float HoursFor(LineWorkKind kind, PowerSpan span)
    {
        var rules = PhobosPowerLineRulesDef.Current;
        float hours = kind switch { LineWorkKind.Lay => rules.layHours, LineWorkKind.Mend => rules.mendHours, LineWorkKind.Tend => rules.tendHours, _ => rules.takeDownHours };
        return hours * (float)PowerLineRule.WorkFactor(Mathf.Max(Steepness(span.a), Steepness(span.b)));
    }

    static int Steepness(PlanetTile tile) => Find.WorldGrid[tile]?.hilliness switch { Hilliness.SmallHills => 1, Hilliness.LargeHills => 2, Hilliness.Mountainous or Hilliness.Impassable => 3, _ => 0 };

    protected override void Finish(PowerSpan span, LineWorkKind kind, Caravan? caravan)
    {
        span.tendedTick = Find.TickManager.TicksGame;
        PowerLineDangers.Look(lines, span);
        switch (kind)
        {
            case LineWorkKind.Lay:
                span.built = true;
                PowerTowns.Crossed(lines, span);
                break;
            case LineWorkKind.Mend:
                span.down = false;
                break;
            case LineWorkKind.TakeDown:
                lines.Gone(span);
                foreach (ThingDefCountClass cost in span.Cost)
                {
                    int back = Mathf.FloorToInt(cost.count * PhobosPowerLineRulesDef.Current.takeDownReturns);
                    if (caravan == null || back <= 0) continue;
                    Thing thing = ThingMaker.MakeThing(cost.thingDef);
                    thing.stackCount = back;
                    CaravanInventoryUtility.GiveThing(caravan, thing);
                }
                break;
        }
        if (kind == LineWorkKind.Tend) lines.Changed();
        else lines.LinesChanged();
        if (Seen.Wants("framework.power-line", null, kind.ToString())) Seen.Note("framework.power-line", null, WorldPlaces.Describe(span.a), kind.ToString());
    }
}
