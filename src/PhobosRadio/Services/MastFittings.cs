using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Fitting a thing to a relay mast from a caravan's goods (fault-read 16 Dec 2026, F12): the price in words, the refusal, the paying and the button,
/// once for the beacon, the weather station and the cavity combiner, which had each kept their own copy of it.
/// <para>Cost: nothing each tick; a look over the caravan's goods while its buttons are drawn, as before.</para>
/// </summary>
public static class MastFittings
{
    /// <summary>A price as players read it: "2 steel, 1 component".</summary>
    public static string CostText(IEnumerable<ThingDefCountClass> cost) => cost.Select(static line => line.Summary).ToCommaList(useAnd: true);

    static IEnumerable<Thing> Carried(Caravan caravan, ThingDef what) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == what);

    /// <summary>Why a caravan cannot fit it: <paramref name="fittedAlready"/>'s words when it is fitted already, the price when it is short; or null.</summary>
    public static string? Refusal(Caravan caravan, bool fitted, string fittedAlready, List<ThingDefCountClass> cost)
    {
        if (fitted) return fittedAlready.Translate().Resolve();
        return cost.Any(line => Stacks.Count(Carried(caravan, line.thingDef)) < line.count)
            ? "PhobosRadio_DataRelayShort".Translate(CostText(cost).Named("COST")).Resolve() : null;
    }

    /// <summary>Pays the price from the caravan's goods, or says why it cannot and pays nothing. True once paid.</summary>
    public static bool Pay(Caravan caravan, string? refusal, List<ThingDefCountClass> cost)
    {
        if (refusal != null)
        {
            Messages.Message(refusal, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        foreach (ThingDefCountClass line in cost) Stacks.Spend(Carried(caravan, line.thingDef), line.count);
        return true;
    }

    /// <summary>The button to fit it, greyed out with the refusal while there is one.</summary>
    public static Command_Action Button(string label, string desc, Action fit, string? refusal)
    {
        var button = new Command_Action
        {
            defaultLabel = label,
            defaultDesc = desc,
            icon = Phobos.Framework.Kit.KitIcons.Get("Phobos/Radio/World/RelayMast"),
            action = fit,
        };
        if (refusal != null) button.Disable(refusal);
        return button;
    }
}
