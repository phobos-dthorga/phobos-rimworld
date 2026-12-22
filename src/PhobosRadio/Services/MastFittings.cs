using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Persistence;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Fitting a thing to a relay mast from a caravan's goods (fault-read 16 Dec 2026, F12): the price in words, the refusal, the paying and the button,
/// once for the beacon, the weather station and the cavity combiner, which had each kept their own copy of it; and the masts whose generators may run
/// what is fitted, once for the beacon and the listening post (Radio 0.545.0).
/// <para>Cost: nothing each tick; a look over the caravan's goods while its buttons are drawn, as before; and at most once a game hour, one walk over
/// the world's objects for the masts with generators.</para>
/// </summary>
public static class MastFittings
{
    static readonly TickCache<int, List<WorldObject_PhobosRelayMast>> withGenerators = new(GenDate.TicksPerHour, 1);

    /// <summary>
    /// The masts with generators left at them, found once a game hour for every caller to share; radar sites, whose generators run the radar, are left
    /// out. Whether a fitting runs is the mast's own to say, now. One may have been knocked down since: the caller asks.
    /// </summary>
    internal static List<WorldObject_PhobosRelayMast> WithGenerators() => withGenerators.Get(0, static _ =>
    {
        var found = new List<WorldObject_PhobosRelayMast>();
        foreach (WorldObject worldObject in Find.WorldObjects.AllWorldObjects)
            if (worldObject is WorldObject_PhobosRelayMast { Destroyed: false, PackedGenerators.Count: > 0 } mast and not WorldObject_PhobosRadarSite) found.Add(mast);
        return found;
    });

    /// <summary>Generators were left at a mast or taken from one (F13, fault-read 16 Dec 2026): they are found again at the next ask.</summary>
    internal static void Forget() => withGenerators.Empty();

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

    /// <summary>The button to fit it, greyed out with the refusal while there is one. <paramref name="picture"/>: the mast as it would look with it, where it shows.</summary>
    public static Command_Action Button(string label, string desc, Action fit, string? refusal, Texture2D? picture = null)
    {
        var button = new Command_Action
        {
            defaultLabel = label,
            defaultDesc = desc,
            icon = picture ?? Phobos.Framework.Kit.KitIcons.Get("Phobos/Radio/World/RelayMast"),
            action = fit,
        };
        if (refusal != null) button.Disable(refusal);
        return button;
    }
}
