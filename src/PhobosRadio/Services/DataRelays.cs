using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Upgrades;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A relay standing on the world map that can be given a data modem, so that it sends data on too.</summary>
public interface IDataRelaySite
{
    /// <summary>Whether it has one.</summary>
    bool CarriesData { get; }

    /// <summary>Its radio is changed for the one with a modem.</summary>
    void FitDataRelay();
}

/// <summary>
/// The data relay (Radio 0.174.0; docs/development/radio-data-links.md, DL27): a relay mast or a relay post passes speech alone until a caravan on its tile
/// fits it a data modem, for the goods and the research a station's data modem takes [authored: that upgrade's own cost, read from its Def]. It stays until the relay does not.
/// A home station needs nothing of this kind: with the repeater and a data modem it sends data on by itself.
/// </summary>
public static class DataRelays
{
    static PhobosBuildingUpgradeDef Kit => RelayDefOf.PhobosRadio_UpgradeDataModem;

    /// <summary>A station's data modem's price, which one radio's data relay takes.</summary>
    public static IEnumerable<(ThingDef what, int count)> KitCost => Kit.Cost;

    /// <summary>What fitting one at this site takes: a modem for each relay radio it has (Radio 0.250.0: two at a mast with a second radio).</summary>
    static List<(ThingDef what, int count)> CostAt(IDataRelaySite site)
    {
        int radios = site is WorldObject_PhobosRelayMast mast ? mast.RadioCount : 1;
        return Kit.Cost.Select(line => (line.what, line.count * radios)).ToList();
    }

    public static string CostTextAt(IDataRelaySite site) => CostAt(site).Select(static line => new ThingDefCountClass(line.what, line.count).Summary).ToCommaList(useAnd: true);

    static IEnumerable<Thing> Carried(Caravan caravan, ThingDef what) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == what);

    /// <summary>The research it still waits for, or null.</summary>
    public static ResearchProjectDef? Awaits => Kit.Researched ? null : Kit.researchPrerequisite;

    /// <summary>Why a caravan cannot fit one now, or null.</summary>
    public static string? Refusal(Caravan caravan, IDataRelaySite site)
    {
        if (site.CarriesData) return "PhobosRadio_DataRelayFittedAlready".Translate().Resolve();
        if (!Kit.Researched) return "PhobosRadio_DataRelayResearch".Translate(Kit.researchPrerequisite!.LabelCap.Named("RESEARCH")).Resolve();
        return CostAt(site).Any(line => Stacks.Count(Carried(caravan, line.what)) < line.count)
            ? "PhobosRadio_DataRelayShort".Translate(CostTextAt(site).Named("COST")).Resolve() : null;
    }

    public static void Fit(Caravan caravan, IDataRelaySite site)
    {
        if (Refusal(caravan, site) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        foreach ((ThingDef what, int count) in CostAt(site)) Stacks.Spend(Carried(caravan, what), count);
        site.FitDataRelay();
        DataWays.Forget();
        var place = (WorldObject)site;
        Messages.Message("PhobosRadio_DataRelayFitted".Translate(place.LabelCap.Named("PLACE")), place, MessageTypeDefOf.TaskCompletion, historical: false);
        string at = place is WorldObject_PhobosRelayMast ? "mast" : "post";
        if (Seen.Wants("radio.data-relay", null, at)) Seen.Note("radio.data-relay", null, place.Label, at);
    }

    /// <summary>
    /// The button a caravan of the colony's has on its tile. Once fitted it stays, greyed out, saying so (Radio 0.248.1: it had vanished, which read as a fault;
    /// phobos-modkit rules/designs.md, "What is possible stays in view").
    /// </summary>
    public static IEnumerable<Gizmo> ForCaravan(Caravan caravan, IDataRelaySite site)
    {
        if (!caravan.IsPlayerControlled) yield break;
        var fit = new Command_Action
        {
            defaultLabel = "PhobosRadio_DataRelayFit".Translate(),
            defaultDesc = "PhobosRadio_DataRelayFitDesc".Translate(((WorldObject)site).LabelCap.Named("PLACE"), CostTextAt(site).Named("COST")),
            icon = UI.RadioTextures.FitDataRelay,
            action = () => Fit(caravan, site),
        };
        if (Refusal(caravan, site) is { } why) fit.Disable(why);
        yield return fit;
    }

    /// <summary>The relay's own line: whether it sends data on.</summary>
    public static string Line(IDataRelaySite site) =>
        (site.CarriesData ? "PhobosRadio_DataRelayLine" : "PhobosRadio_DataRelayNone").Translate().Resolve();
}
