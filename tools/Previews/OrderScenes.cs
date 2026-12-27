using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>
/// The order window (<see cref="Dialog_PhobosOrder"/>) as an aircraft's mission fills it: over a place of enemies not open yet, over a friendly
/// town, and with too little fuel for the time chosen. The aircraft and its figures are made up here, since the vehicle part needs Vehicle
/// Framework; the words are the mod's own.
/// </summary>
public sealed class OrderScenes : IScenes
{
    static readonly int[] Hours = { 1, 2, 4, 8 };

    public void Add(SceneList scenes)
    {
        scenes.Window("order-open", "Sending an aircraft over a place that is not open yet", () => Mission(1, 900, false));
        scenes.Window("order-friendly", "The same over a town that is not an enemy", () => Mission(0, 900, true));
        scenes.Window("order-short", "With too little fuel for the time last chosen", () => Mission(3, 470, false));
    }

    static Dialog_PhobosOrder Mission(int chosen, double aboard, bool friendly)
    {
        NamedArgument who = "Osprey".Named("VEHICLE");
        return new Dialog_PhobosOrder("PhobosMission_AskTitle".Translate("Rattlesnake Hollow".Named("PLACE")).Resolve(), "PhobosMission_AskTime".Translate().Resolve(),
            Hours.Select(HoursText).ToList(), chosen, i => Order(Hours[i], aboard, friendly, who), "PhobosMission_AskGo".Translate(who).Resolve(), _ => { });
    }

    static string HoursText(int hours) => hours == 1 ? "PhobosMission_HourOne".Translate().Resolve() : "PhobosMission_Hours".Translate(hours.Named("HOURS")).Resolve();

    static string Fuel(double fuel) => "PhobosMission_Fuel".Translate(Mathf.CeilToInt((float)fuel).Named("FUEL")).Resolve();

    static KitOrder Order(int hours, double aboard, bool friendly, NamedArgument who)
    {
        const double There = 118, Home = 214, PerHour = 21;
        double left = aboard - There - Home - hours * PerHour;
        NamedArgument distance = "620 km".Named("DISTANCE"), held = Mathf.FloorToInt((float)aboard).Named("ABOARD");
        return new KitOrder
        {
            Lead = "PhobosMission_AskOpen".Translate(who).Resolve(),
            Rows = new List<KitOrderRow>
            {
                new("PhobosMission_SumThere".Translate(distance).Resolve(), Fuel(There)),
                new("PhobosMission_SumOver".Translate(HoursText(hours).Named("TIME")).Resolve(), Fuel(hours * PerHour)),
                new("PhobosMission_SumHome".Translate(distance).Resolve(), Fuel(Home)),
            },
            Total = left >= 0 ? new KitOrderRow("PhobosMission_SumLeft".Translate(held).Resolve(), Fuel(left)) : new KitOrderRow("PhobosMission_SumShort".Translate(held).Resolve(), Fuel(-left)),
            Refused = left >= 0 ? null : "PhobosMission_AskShort".Translate(who, HoursText(hours).Named("TIME"), Mathf.CeilToInt((float)-left).Named("SHORT")).Resolve(),
            Notes = new[] { friendly ? "PhobosMission_AskOpenFriendly".Translate(who, "The Hollow Union".Named("FACTION")).Resolve() : "PhobosMission_AskAttack".Translate().Resolve() },
        };
    }
}
