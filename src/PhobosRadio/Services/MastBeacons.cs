using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Persistence;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A radio beacon at a repeater mast (Radio 0.495.0; docs/development/way-finding.md, WF8 to WF10, slice 2; the owner's card wf-beacon-reach of
/// 15 Dec 2026, "By our radio physics, to a radio aboard"). A caravan fits it as it fits a weather station; the mast's generators run it, after the
/// weather station. A caravan of the colony's with a radio that hears it is sure of its way in the dark (<see cref="MastBeaconWay"/>).
/// <para>Its reach is the link budget's, one way: the mast's own antenna sends at the beacon's power, the radio aboard hears, with the hills, the
/// distance, the noise and any jamming at that radio counted. A simplification [A]: it is measured as the mast's own spoken signal at the beacon's
/// power, so a radio that could just hear the mast speak hears the beacon; a real beacon's narrow tone carries a little further.</para>
/// <para>Cost: once a game hour, one walk over the world's objects for the beacons that run; then, once a game hour for each moving caravan of
/// the colony's, one link worked out per beacon within the search distance, per radio aboard, stopping at the first heard. Nothing each tick.</para>
/// </summary>
public static class MastBeacons
{
    static RadioRulesDef Rules => RadioRulesDef.Current;

    /// <summary>The masts whose beacons run now, found once a game hour for every caravan to share.</summary>
    static readonly TickCache<int, List<WorldObject_PhobosRelayMast>> running = new(GenDate.TicksPerHour, 1);

    static List<WorldObject_PhobosRelayMast> Running() => running.Get(0, static _ =>
    {
        var found = new List<WorldObject_PhobosRelayMast>();
        foreach (WorldObject worldObject in Find.WorldObjects.AllWorldObjects)
            if (worldObject is WorldObject_PhobosRelayMast { Destroyed: false, BeaconRuns: true } mast and not WorldObject_PhobosRadarSite) found.Add(mast);
        return found;
    });

    /// <summary>What one beacon has to spare at one radio, in dB, or null where they share no band or a layer: the mast's own way to it, at the beacon's power.</summary>
    public static double? MarginAt(WorldObject_PhobosRelayMast mast, RelayNode end)
    {
        if (mast.Node() is not { } node || mast.Radio is not { } radio) return null;
        if (LinkBudgetService.EvaluateWorld(node, end, Rules) is not { } link) return null;
        float radioWatts = radio.Props.transmitPowerWatts;
        double powerDb = radioWatts > 0f ? 10.0 * Math.Log10(Rules.mastBeaconWatts / radioWatts) : 0.0;
        return link.Budget.Forward.MarginDb + powerDb;
    }

    /// <summary>The first running beacon one of these radios hears, or null. <paramref name="tile"/> is where they are, for the search distance.</summary>
    public static WorldObject_PhobosRelayMast? Heard(PlanetTile tile, IReadOnlyList<RelayNode> ends)
    {
        if (ends.Count == 0 || !tile.Valid) return null;
        foreach (WorldObject_PhobosRelayMast mast in Running())
        {
            if (!WorldPlaces.SameLayer(tile, mast.Tile) || Find.WorldGrid.ApproxDistanceInTiles(tile, mast.Tile) > Rules.mastBeaconSearchTiles) continue;
            foreach (RelayNode end in ends)
                if (MarginAt(mast, end) is { } margin && Rules.MarginBands.Classify(margin) != LinkOutcome.NoContact) return mast;
        }
        return null;
    }

    // ---- Fitting it ----

    static string CostText() => Rules.mastBeaconCosts.Select(static line => line.Summary).ToCommaList(useAnd: true);

    /// <summary>Why a caravan cannot fit a beacon to this mast now, or null.</summary>
    public static string? Refusal(Caravan caravan, WorldObject_PhobosRelayMast mast)
    {
        if (mast.Beacon) return "PhobosRadio_MastBeaconFittedAlready".Translate().Resolve();
        return Rules.mastBeaconCosts.Any(line => Stacks.Count(CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == line.thingDef)) < line.count)
            ? "PhobosRadio_DataRelayShort".Translate(CostText().Named("COST")).Resolve() : null;
    }

    static void Fit(Caravan caravan, WorldObject_PhobosRelayMast mast)
    {
        if (Refusal(caravan, mast) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        foreach (ThingDefCountClass line in Rules.mastBeaconCosts)
            Stacks.Spend(CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == line.thingDef), line.count);
        mast.FitBeacon();
        running.Empty();
        Messages.Message("PhobosRadio_MastBeaconFitted".Translate(mast.LabelCap.Named("MAST")), mast, MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.mast-beacon", null, "fitted")) Seen.Note("radio.mast-beacon", null, mast.LabelCap, "fitted");
    }

    /// <summary>The button to fit a beacon, at a mast that is not a radar site; once fitted it stays, greyed out, saying so.</summary>
    public static IEnumerable<Gizmo> Button(Caravan caravan, WorldObject_PhobosRelayMast mast)
    {
        // Hidden at a radar site: its generators run the radar, and it offers no beacon (a state the thing is not in, as the weather station).
        if (!caravan.IsPlayerControlled || mast is WorldObject_PhobosRadarSite) yield break;
        var fit = new Command_Action
        {
            defaultLabel = "PhobosRadio_MastBeaconFit".Translate(),
            defaultDesc = "PhobosRadio_MastBeaconFitDesc".Translate(mast.LabelCap.Named("MAST"), CostText().Named("COST"), Rules.mastBeaconWatts.ToString("0").Named("WATTS")),
            icon = Phobos.Framework.Kit.KitIcons.Get("Phobos/Radio/World/RelayMast"),
            action = () => Fit(caravan, mast),
        };
        if (Refusal(caravan, mast) is { } why) fit.Disable(why);
        yield return fit;
    }

    /// <summary>The mast's line about its beacon once it has one.</summary>
    public static string? Line(WorldObject_PhobosRelayMast mast) => !mast.Beacon ? null
        : (mast.BeaconRuns ? "PhobosRadio_MastBeaconLine" : "PhobosRadio_MastBeaconNoPower").Translate(mast.ExtrasWatts.ToString("0").Named("WATTS")).Resolve();
}

/// <summary>
/// A caravan of the colony's that hears a beacon is sure of its way (Radio 0.495.0; way-finding WF8, WF10). Asked by D'thorga Framework's way-finding
/// once a game hour for each caravan, and only while it would be lost. Other factions' caravans are left out [A]: the record's cost is stated for
/// the colony's travellers, and their radios are not followed hour by hour.
/// </summary>
[StaticConstructorOnStartup]
internal static class MastBeaconWay
{
    static MastBeaconWay() => WayFinding.AddSureSource(Sure);

    static bool Sure(Caravan caravan)
    {
        if (!caravan.IsPlayerControlled || RadioDuties.CaravanEnds(caravan) is not { Count: > 0 } ends) return false;
        if (MastBeacons.Heard(caravan.Tile, ends) is not { } mast) return false;
        if (Seen.Wants("radio.mast-beacon", null, "caravan")) Seen.Note("radio.mast-beacon", null, caravan.LabelCap + " by " + mast.LabelCap, "caravan");
        return true;
    }
}
