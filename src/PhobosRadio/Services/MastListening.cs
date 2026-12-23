using System;
using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What a listening post listens with (Radio 0.545.0; the owner's card rc-post-antenna of 22 Dec 2026, "So two options!").</summary>
public enum ListeningAerial
{
    /// <summary>A mast of its own, higher than the repeater's: VHF and UHF, as far as the horizon.</summary>
    Tall,
    /// <summary>A long wire: HF, by the sky, from far-off towns.</summary>
    Wire,
}

/// <summary>A town's net made out by a listening post, with the word carried home: which mast, by which antenna, who took it, and what the town had to spare there.</summary>
public readonly record struct PostHeard(WorldObject_PhobosRelayMast Mast, ListeningAerial By, Pawn Listener, double MarginDb);

/// <summary>
/// The colony's places that hear a town's net, its homes' stations and its listening posts, in one place (Radio 0.545.0; docs/development/rtg-carried.md,
/// RC23): asked by <see cref="PlanSigns"/> of a town gathering and by <see cref="TownLossNews"/> of a weakened one.
/// </summary>
public static class TownEars
{
    /// <summary>The first home whose stations hear this net well enough for <paramref name="enough"/>, with somebody listening there, and how well; or null.</summary>
    public static (Pawn Listener, LinkOutcome How)? AtHome(RelayNode net, Predicate<LinkOutcome> enough)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome) continue;
            LinkOutcome best = LinkOutcome.NoContact;
            foreach (RelayNode station in FactionDoctors.StationEnds(map))
                if (LinkBudgetService.EvaluateWorld(station, net, rules) is { } link && link.Outcome > best) best = link.Outcome;
            if (enough(best) && RadioWatch.Reaches(map) is { } listener) return (listener, best);
        }
        return null;
    }

    /// <summary>
    /// The first listening post that makes this net out and has a way home by radio to somebody listening, or null.
    /// <paramref name="wholeDay"/>: what a wire heard at any time in the last day counts, for a caller that asks once a day.
    /// </summary>
    public static PostHeard? AtPost(RelayNode net, bool wholeDay)
    {
        List<(Pawn Listener, List<RelayNode> Ends)>? homes = null;
        foreach (WorldObject_PhobosRelayMast mast in MastFittings.WithGenerators())
        {
            if (mast.Destroyed || !mast.ListeningRuns || MastListening.MadeOut(mast, net, wholeDay) is not { } heard) continue;
            if (mast.Node() is not { } node) continue;
            homes ??= Listening();
            foreach ((Pawn listener, List<RelayNode> ends) in homes)
                if (CarriesHome(ends, new[] { node }, (mast, "PhobosRadioMastListening")))
                    return new PostHeard(mast, heard.By, listener, heard.MarginDb);
            if (Seen.Wants("radio.mast-listening", null, "no way home")) Seen.Note("radio.mast-listening", null, mast.LabelCap + " heard " + net.Label, "no way home");
        }
        return null;
    }

    /// <summary>Whether word from far off gets to a home by radio, through the repeaters (Radio 0.546.0: one search for a post, a picket and another home of ours).</summary>
    /// <param name="leaseHolder">Whose places at the repeaters it takes (<see cref="RelayNodes"/>).</param>
    internal static bool CarriesHome(IReadOnlyList<RelayNode> homeEnds, IReadOnlyList<RelayNode> farEnds, object leaseHolder) =>
        homeEnds.Count > 0 && farEnds.Count > 0 && RelayNodes.BestChain(homeEnds, farEnds, RelayNodes.All(), leaseHolder) != null;

    /// <summary>The homes with a station and somebody, or a subpersona, listening.</summary>
    static List<(Pawn Listener, List<RelayNode> Ends)> Listening()
    {
        var found = new List<(Pawn, List<RelayNode>)>();
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && FactionDoctors.CallEnds(map) is { Count: > 0 } ends && RadioWatch.Reaches(map) is { } listener) found.Add((listener, ends));
        return found;
    }
}

/// <summary>
/// A listening post at a repeater mast (Radio 0.545.0; docs/development/rtg-carried.md, RC17 to RC24): a receiver with an antenna of its own, a taller one
/// or a long HF wire, that hears how busy a town's net is, never what is said. A caravan fits it as it fits a weather station; the mast's generators run it,
/// after the weather station and before the beacon. What it hears goes home by radio through the repeaters.
/// <para>Its reach is the link budget's, one way: the town sends, the post hears, with the hills, the distance, the noise and any jamming at the mast
/// counted. Speech must be workable there, though telling how busy a net is would take less [a simplification].</para>
/// <para>Cost: nothing each tick. Asked once a game day for each plan with something new to tell (one link for a tall antenna near enough, up to
/// <see cref="RadioRulesDef.mastListeningDayLooks"/> for a wire), and once a game hour for each weakened town not yet told of (one link each); then a
/// search for a way home only once a net is made out.</para>
/// </summary>
public static class MastListening
{
    static RadioRulesDef Rules => RadioRulesDef.Current;

    /// <summary>The town's net as this mast's post makes it out, by its tall antenna first, or null.</summary>
    internal static (ListeningAerial By, double MarginDb)? MadeOut(WorldObject_PhobosRelayMast mast, RelayNode net, bool wholeDay)
    {
        if (!WorldPlaces.SameLayer(mast.Tile, net.Tile)) return null;
        if (mast.HasAerial(ListeningAerial.Tall) && WorldPlaces.TilesApart(mast.Tile, net.Tile) <= Rules.mastListeningSearchTiles
            && End(mast, ListeningAerial.Tall) is { } tall && Heard(net, tall) is { } near) return (ListeningAerial.Tall, near);
        if (!mast.HasAerial(ListeningAerial.Wire) || !HfReach.HasHf(net.End) || !WorldPlaces.OnSurface(mast.Tile) || End(mast, ListeningAerial.Wire) is not { } wire) return null;
        // The wire listens round the clock, and HF opens and shuts with the hour: a day's look asks of hours spread over the day gone by.
        int looks = wholeDay ? Mathf.Max(1, Rules.mastListeningDayLooks) : 1;
        for (int i = 0; i < looks; i++)
        {
            int ago = i * GenDate.TicksPerDay / looks;
            if ((ago == 0 ? Heard(net, wire) : HfService.Ahead(-ago, () => Heard(net, wire))) is { } far) return (ListeningAerial.Wire, far);
        }
        return null;
    }

    /// <summary>What the town has to spare at the post, in dB, where its net is made out; or null.</summary>
    internal static double? Heard(RelayNode net, RelayNode post) =>
        LinkBudgetService.EvaluateOneWay(net, post, Rules) is { } link && NetworkRule.MadeOut(Rules.MarginBands.Classify(link.Budget.Forward.MarginDb))
            ? link.Budget.Forward.MarginDb : null;

    /// <summary>The post's receiver at this mast, on one of its antennas.</summary>
    internal static RelayNode? End(WorldObject_PhobosRelayMast mast, ListeningAerial by) =>
        SettlementRadios.EndFor(by == ListeningAerial.Tall ? RelayDefOf.PhobosRadio_ListeningTallUnit : RelayDefOf.PhobosRadio_ListeningWireUnit) is { } end
            ? new RelayNode(end, mast.Tile, mast.LabelCap, mast, SiteMetres: RelayNode.SiteOf(mast.Tile)) : null;

    // ---- Its picture ----

    /// <summary>The mast's picture with these antennas, on the world map and on the button that fits one.</summary>
    public static Texture2D Picture(bool tall, bool wire) => Phobos.Framework.Kit.KitIcons.Get(
        tall && wire ? "Phobos/Radio/World/RelayMastTallWire" : tall ? "Phobos/Radio/World/RelayMastTall" : wire ? "Phobos/Radio/World/RelayMastWire" : "Phobos/Radio/World/RelayMast",
        "Phobos/Radio/World/RelayMast");

    // ---- Fitting it ----

    static List<ThingDefCountClass> Costs(ListeningAerial aerial) => aerial == ListeningAerial.Tall ? Rules.mastListeningTallCosts : Rules.mastListeningWireCosts;

    /// <summary>Why a caravan cannot fit a post with this antenna to this mast now, or null.</summary>
    public static string? Refusal(Caravan caravan, WorldObject_PhobosRelayMast mast, ListeningAerial aerial) => MastFittings.Refusal(caravan, mast.HasAerial(aerial),
        aerial == ListeningAerial.Tall ? "PhobosRadio_MastListeningTallAlready" : "PhobosRadio_MastListeningWireAlready", Costs(aerial));

    static void Fit(Caravan caravan, WorldObject_PhobosRelayMast mast, ListeningAerial aerial)
    {
        if (!MastFittings.Pay(caravan, Refusal(caravan, mast, aerial), Costs(aerial))) return;
        mast.FitAerial(aerial);
        Messages.Message((aerial == ListeningAerial.Tall ? "PhobosRadio_MastListeningTallFitted" : "PhobosRadio_MastListeningWireFitted").Translate(mast.LabelCap.Named("MAST")), mast,
            MessageTypeDefOf.TaskCompletion, historical: false);
        string kind = aerial == ListeningAerial.Tall ? "fitted tall" : "fitted wire";
        if (Seen.Wants("radio.mast-listening", null, kind)) Seen.Note("radio.mast-listening", null, mast.LabelCap, kind);
    }

    /// <summary>The buttons to fit a post with either antenna, at a mast that is not a radar site; one fitted stays, greyed out, saying so.</summary>
    public static IEnumerable<Gizmo> Buttons(Caravan caravan, WorldObject_PhobosRelayMast mast)
    {
        // Hidden at a radar site: its generators run the radar, and it offers no post (a state the thing is not in, as the weather station).
        if (!caravan.IsPlayerControlled || mast is WorldObject_PhobosRadarSite) yield break;
        NamedArgument where = mast.LabelCap.Named("MAST"), watts = Rules.mastListeningWatts.ToString("0").Named("WATTS");
        yield return MastFittings.Button("PhobosRadio_MastListeningTallFit".Translate(),
            "PhobosRadio_MastListeningTallFitDesc".Translate(where, watts, MastFittings.CostText(Costs(ListeningAerial.Tall)).Named("COST"),
                Rules.raidPostMostHours.ToString("0.#").Named("HOURS")),
            () => Fit(caravan, mast, ListeningAerial.Tall), Refusal(caravan, mast, ListeningAerial.Tall), Picture(true, mast.HasAerial(ListeningAerial.Wire)));
        yield return MastFittings.Button("PhobosRadio_MastListeningWireFit".Translate(),
            "PhobosRadio_MastListeningWireFitDesc".Translate(where, watts, MastFittings.CostText(Costs(ListeningAerial.Wire)).Named("COST")),
            () => Fit(caravan, mast, ListeningAerial.Wire), Refusal(caravan, mast, ListeningAerial.Wire), Picture(mast.HasAerial(ListeningAerial.Tall), true));
    }

    /// <summary>The mast's line about its listening post once it has one.</summary>
    public static string? Line(WorldObject_PhobosRelayMast mast)
    {
        bool tall = mast.HasAerial(ListeningAerial.Tall), wire = mast.HasAerial(ListeningAerial.Wire);
        if (!tall && !wire) return null;
        if (!mast.ListeningRuns) return "PhobosRadio_MastListeningNoPower".Translate(mast.WattsThroughListening.ToString("0").Named("WATTS")).Resolve();
        NamedArgument watts = mast.ListeningWatts.ToString("0").Named("WATTS");
        return (tall && wire ? "PhobosRadio_MastListeningBothLine".Translate(watts) : tall ? "PhobosRadio_MastListeningTallLine".Translate(watts)
            : "PhobosRadio_MastListeningWireLine".Translate(watts)).Resolve();
    }
}
