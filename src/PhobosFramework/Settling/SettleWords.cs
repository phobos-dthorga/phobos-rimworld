using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Settling;

/// <summary>The settled and waiting list in the player's words (SB4, PS14): one literal key a line, so the layout check can read each. Presentation only.</summary>
public static class SettleWords
{
    public static string Line(SettleLines line) => line switch
    {
        SettleLines.Spoil => "PhobosSettle_LineSpoil".Translate().Resolve(),
        SettleLines.PeopleEat => "PhobosSettle_LinePeopleEat".Translate().Resolve(),
        SettleLines.AnimalsEat => "PhobosSettle_LineAnimalsEat".Translate().Resolve(),
        SettleLines.Healing => "PhobosSettle_LineHealing".Translate().Resolve(),
        SettleLines.Ageing => "PhobosSettle_LineAgeing".Translate().Resolve(),
        SettleLines.Gatherables => "PhobosSettle_LineGatherables".Translate().Resolve(),
        SettleLines.PlantsGrow => "PhobosSettle_LinePlantsGrow".Translate().Resolve(),
        SettleLines.Frost => "PhobosSettle_LineFrost".Translate().Resolve(),
        SettleLines.FuelAndCharge => "PhobosSettle_LineFuelAndCharge".Translate().Resolve(),
        SettleLines.Rest => "PhobosSettle_LineRest".Translate().Resolve(),
        SettleLines.Recreation => "PhobosSettle_LineRecreation".Translate().Resolve(),
        SettleLines.Outdoors => "PhobosSettle_LineOutdoors".Translate().Resolve(),
        SettleLines.Memories => "PhobosSettle_LineMemories".Translate().Resolve(),
        _ => line.ToString(),
    };

    public static string Waiting(WaitingLine line) => line switch
    {
        WaitingLine.Work => "PhobosSettle_WaitWork".Translate().Resolve(),
        WaitingLine.Births => "PhobosSettle_WaitBirths".Translate().Resolve(),
        WaitingLine.Wildlife => "PhobosSettle_WaitWildlife".Translate().Resolve(),
        WaitingLine.Weather => "PhobosSettle_WaitWeather".Translate().Resolve(),
        WaitingLine.OtherMachines => "PhobosSettle_WaitOtherMachines".Translate().Resolve(),
        WaitingLine.MindAndSickness => "PhobosSettle_WaitMindAndSickness".Translate().Resolve(),
        WaitingLine.PlantsIndoors => "PhobosSettle_WaitPlantsIndoors".Translate().Resolve(),
        _ => line.ToString(),
    };

    /// <summary>"Food for 12.5 days for 3 people", or that there is none, or nothing when nobody eats there.</summary>
    public static string? Food(RoomCensus census)
    {
        if (census.People <= 0) return null;
        double days = census.DaysOfFood ?? 0.0;
        return days <= 0.0
            ? "PhobosSettle_NoFood".Translate(census.People.Named("PEOPLE")).Resolve()
            : "PhobosSettle_DaysOfFood".Translate(days.ToString("0.#").Named("DAYS"), census.People.Named("PEOPLE")).Resolve();
    }

    /// <summary>"Feed for 4 days for 6 animals, besides grazing", or nothing when there are none.</summary>
    public static string? Feed(RoomCensus census)
    {
        if (census.Animals <= 0) return null;
        return "PhobosSettle_DaysOfFeed".Translate((census.DaysOfFeed ?? 0.0).ToString("0.#").Named("DAYS"), census.Animals.Named("ANIMALS")).Resolve();
    }
}
