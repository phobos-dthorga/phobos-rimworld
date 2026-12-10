using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.Upgrades;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Phobos.Framework.Space;

namespace Phobos.Radio.Services;

/// <summary>A relay standing on the world map that can be made a ground station for satellites: it holds one packed sky antenna, and a radio for it.</summary>
public interface IGroundSite : IDishSite
{
    /// <summary>Whether its satellite radio is fitted; it stays when the antenna is taken away.</summary>
    bool GroundRadio { get; }
    void FitGroundRadio();
    /// <summary>The packed antenna it listens to the sky with, or null.</summary>
    Thing? PackedSky { get; }
    void AddSky(Thing packed);
    Thing? TakeSky();
    /// <summary>It as a relay now, or null while it does not work.</summary>
    RelayNode? Node();
}

/// <summary>
/// Far ground stations (Radio 0.179.0; docs/development/radio-data-links.md, DL24, slice 6): a relay mast or a relay post fitted with one of the colony's own
/// sky antennas and a satellite radio. It takes satellite mail down, and sends it up, on its own passes and with none of the colony's noise, and the colony's
/// microwave links carry it between there and home. <see cref="SatelliteSky"/> reads what each can do.
/// <para>The radio: the satellites' own two bands and both data modems, 50 W, a quiet receiver, and it follows a satellite's shift [authored]. It takes what a
/// station's wide data modem takes, read from that Def. Its power is the site's own solar panel's, a turning mount's too [simplification].</para>
/// <para>Calls through satellites too, since Radio 0.181.0 (the owner's card of 4 Dec 2026, "Voice calls too"): between such a relay and a satellite a call goes by this
/// radio and antenna, never by the relay's own (<see cref="Facing"/>), so every search for a way by relays finds them, and far towns are looked for from here as well.</para>
/// <para>Cost: nothing until asked; then one link budget a site and kind of satellite, once a game hour for mail. A call's hops to satellites cost what they did.</para>
/// </summary>
public static class GroundStations
{
    static PhobosBuildingUpgradeDef Kit => GroundStationDefOf.PhobosRadio_UpgradeWideDataModem;

    static bool? anyAntenna;
    static CompRadio? unit;

    /// <summary>Whether there is anything to fit and anything to hear: an antenna that looks up, dishes to send home by, and mail satellites to be had.</summary>
    public static bool Offered => CanExist && SatelliteMail.BySatellite;

    /// <summary>
    /// Whether this game holds the parts of one at all: an antenna that looks up and dishes to send home by. Without them the button is hidden, the strong reason the
    /// shared rule asks for (phobos-modkit rules/designs.md, "What is possible stays in view"); research not yet done only greys it out.
    /// </summary>
    static bool CanExist => (anyAntenna ??= DefDatabase<ThingDef>.AllDefsListForReading.Any(Suits)) && Backbone.Available;

    static bool Suits(ThingDef def) =>
        def.Minifiable && def.GetCompProperties<CompProperties_Antenna>() is { LooksUp: true } antenna && antenna.bands.Any(Unit.Props.bands.Contains);

    /// <summary>Whether a thing is a packed antenna a ground station can use.</summary>
    public static bool IsSky(Thing thing) => thing is MinifiedThing { InnerThing: { } inner } && Suits(inner.def);

    static CompProperties_Antenna? AntennaOf(Thing packed) => PackedThings.CountsAs(packed)?.GetCompProperties<CompProperties_Antenna>();

    /// <summary>The best of some packed antennas toward the sky, or null.</summary>
    public static Thing? Best(IEnumerable<Thing> things) => things.Where(IsSky).OrderByDescending(thing => AntennaOf(thing)!.skyGainDbi ?? 0f).FirstOrDefault();

    /// <summary>The radio every such site has: made once, never on a map.</summary>
    static CompRadio Unit => unit ??= ThingMaker.MakeThing(GroundStationDefOf.PhobosRadio_GroundStationUnit).TryGetComp<CompRadio>()!;

    /// <summary>Every site that could hear a satellite: antenna and radio both there.</summary>
    public static IEnumerable<IGroundSite> Sites()
    {
        foreach (WorldObject place in Backbone.Places())
            if (place is IGroundSite { GroundRadio: true, PackedSky: not null } site) yield return site;
    }

    /// <summary>A site's radio as an end of a link to a satellite, through its antenna's own figures; null with none.</summary>
    public static RelayNode? EndOf(IGroundSite site)
    {
        if (!site.GroundRadio || site.PackedSky is not MinifiedThing { InnerThing: { } antenna } || antenna.def.GetCompProperties<CompProperties_Antenna>() is not { } figures) return null;
        var place = (WorldObject)site;
        List<BandDef> bands = Unit.Props.bands.Where(figures.bands.Contains).ToList();
        var end = new RadioEndpoint(Unit.parent, IntVec3.Zero, Unit, bands, figures.heightMetres, figures.gainDbi, new List<FeedSegment>(), antenna.LabelCap)
        {
            SkyGainDbi = figures.skyGainDbi, SkyGainByBand = figures.skyGainByBand.Count > 0 ? figures.skyGainByBand : null, SkyEdgeLossDb = figures.skyEdgeLossDb,
            Circular = true, LooksUp = true, SkyShape = figures.skyEdgeLossDb > 0 ? SkyShape.Domed : SkyShape.Even, TracksDoppler = true,
            AntennaPreampDb = RadioUpgrades.Figure(antenna, RadioUpgrades.AntennaPreampDb, 0f), PreampNoiseFigureDb = RadioEndpoint.PreampFigureOf(antenna),
        };
        return new RelayNode(end, place.Tile, place.LabelCap, place, SiteMetres: RelayNode.SiteOf(place.Tile));
    }

    static readonly Phobos.Framework.Persistence.TickCache<IGroundSite, RelayNode?> ends = new(GenDate.TicksPerHour, 64);

    /// <summary>
    /// A place as it faces another (Radio 0.181.0): a ground station turns its own radio and antenna to a satellite with a band of theirs, and its relay's to anything else.
    /// </summary>
    public static RelayNode Facing(RelayNode node, RelayNode other) => UsedFor(node, other) is { } end ? node with { End = end } : node;

    /// <summary>The ground station's end that a hop from here to there is made by, or null where the relay's own radio makes it.</summary>
    public static RadioEndpoint? UsedFor(RelayNode node, RelayNode other) =>
        other.Owner is ISpaceNode && node.Owner is IGroundSite { GroundRadio: true, PackedSky: not null } site && ends.Get(site, EndOf) is { } ground
            && ground.End.Bands.Any(other.End.Bands.Contains) ? ground.End : null;

    /// <summary>Every ground station that works as a relay now, as its relay.</summary>
    public static IEnumerable<RelayNode> Relays()
    {
        foreach (IGroundSite site in Sites())
            if (site.Node() is { } node) yield return node;
    }

    /// <summary>An antenna or a radio was fitted or taken away: what each hears is worked out again.</summary>
    static void Changed()
    {
        ends.Empty();
        SatelliteSky.ForgetGrounds();
    }

    // ---- What a caravan does ----

    static List<Thing> Carried(Caravan caravan) => CaravanInventoryUtility.AllInventoryItems(caravan);

    /// <summary>The packed sky antennas a caravan carries, one of each kind, the best first.</summary>
    public static List<Thing> Antennas(Caravan caravan) =>
        Carried(caravan).Where(IsSky).GroupBy(PackedThings.CountsAs).Select(kind => kind.First()).OrderByDescending(thing => AntennaOf(thing)!.skyGainDbi ?? 0f).ToList();

    /// <summary>Why a caravan cannot set one up now, or null.</summary>
    public static string? Refusal(Caravan caravan, IGroundSite site)
    {
        if (site.PackedSky != null && site.GroundRadio) return "PhobosRadioGround_FittedAlready".Translate().Resolve();
        if (!SatelliteMail.BySatellite) return "PhobosRadio_DataRelayResearch".Translate(RadioSatelliteDefOf.PhobosRadio_Satellites.LabelCap.Named("RESEARCH")).Resolve();
        if (site.PackedSky == null && Antennas(caravan).Count == 0) return "PhobosRadioGround_NoAntenna".Translate().Resolve();
        if (site.GroundRadio) return null;
        if (!Kit.Researched) return "PhobosRadio_DataRelayResearch".Translate(Kit.researchPrerequisite!.LabelCap.Named("RESEARCH")).Resolve();
        return Kit.Cost.Any(line => Stacks.Count(Carried(caravan).Where(thing => thing.def == line.what)) < line.count)
            ? "PhobosRadio_DataRelayShort".Translate(Kit.CostText.Named("COST")).Resolve() : null;
    }

    /// <summary>A caravan fits what the site still lacks: its radio, for the goods, and this antenna.</summary>
    public static void Fit(Caravan caravan, IGroundSite site, Thing? packed)
    {
        if (Refusal(caravan, site) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (!site.GroundRadio)
        {
            foreach ((ThingDef what, int count) in Kit.Cost) Stacks.Spend(Carried(caravan).Where(thing => thing.def == what), count);
            site.FitGroundRadio();
        }
        if (site.PackedSky == null && packed != null)
        {
            Thing one = packed.SplitOff(1);
            one.holdingOwner?.Remove(one);
            site.AddSky(one);
        }
        Changed();
        var place = (WorldObject)site;
        Messages.Message("PhobosRadioGround_Fitted".Translate(place.LabelCap.Named("PLACE"), Line(site).Named("LINE")), place, MessageTypeDefOf.TaskCompletion, historical: false);
        string at = place is WorldObject_PhobosRelayMast ? "mast" : "post";
        if (Seen.Wants("radio.ground-station", null, at)) Seen.Note("radio.ground-station", null, place.Label + ", " + (site.PackedSky?.LabelNoCount ?? "?"), at);
    }

    public static void TakeDown(Caravan caravan, IGroundSite site)
    {
        if (site.TakeSky() is not { } packed) return;
        string label = packed.LabelNoCount.CapitalizeFirst();
        CaravanInventoryUtility.GiveThing(caravan, packed);
        Changed();
        Messages.Message("PhobosRadioMw_TakenDown".Translate(label.Named("DISH"), ((WorldObject)site).LabelCap.Named("PLACE")), caravan, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>The buttons a caravan of the colony's has on its tile.</summary>
    public static IEnumerable<Gizmo> ForCaravan(Caravan caravan, IGroundSite site)
    {
        if (!caravan.IsPlayerControlled) yield break;
        NamedArgument place = ((WorldObject)site).LabelCap.Named("PLACE");
        // Stays in view, greyed out with its reason, once fitted out and before the research (Radio 0.248.1; the shared rule above).
        if (CanExist)
        {
            var fit = new Command_Action
            {
                defaultLabel = "PhobosRadioGround_Fit".Translate(),
                defaultDesc = "PhobosRadioGround_FitDesc".Translate(place, (site.GroundRadio ? "PhobosRadioGround_FitHasRadio".Translate() : "PhobosRadioGround_FitCost".Translate(Kit.CostText.Named("COST"))).Named("COST")),
                icon = UI.SatelliteTextures.Passes,
                action = () =>
                {
                    List<Thing> antennas = site.PackedSky == null ? Antennas(caravan) : new List<Thing>();
                    if (antennas.Count <= 1) Fit(caravan, site, antennas.FirstOrDefault());
                    else Find.WindowStack.Add(new FloatMenu(antennas.Select(packed => new FloatMenuOption(packed.LabelNoCount.CapitalizeFirst(), () => Fit(caravan, site, packed))).ToList()));
                },
            };
            if (Refusal(caravan, site) is { } why) fit.Disable(why);
            yield return fit;
        }
        if (site.PackedSky is { } held)
            yield return new Command_Action
            {
                defaultLabel = "PhobosRadioGround_TakeDown".Translate(),
                defaultDesc = "PhobosRadioGround_TakeDownDesc".Translate(held.LabelNoCount.Named("ANTENNA"), place),
                icon = UI.BackboneTextures.TakeDown,
                action = () => TakeDown(caravan, site),
            };
    }

    // ---- Words ----

    /// <summary>The site's own line: what it has, and what it still needs; null for a relay with nothing of a ground station.</summary>
    public static string? InspectLine(IGroundSite site) => site.PackedSky == null && !site.GroundRadio ? null : Line(site);

    static string Line(IGroundSite site)
    {
        if (site.PackedSky is not { } packed) return "PhobosRadioGround_LineNoAntenna".Translate().Resolve();
        NamedArgument antenna = packed.LabelNoCount.Named("ANTENNA");
        if (!site.GroundRadio) return "PhobosRadioGround_LineNoRadio".Translate(antenna).Resolve();
        return HomeOf(site) is ({ } home, { } way)
            ? "PhobosRadioGround_LineWorks".Translate(antenna, home.Parent.LabelCap.Named("HOME"), RadioData.Speed(way.Worth).Named("SPEED")).Resolve()
            : "PhobosRadioGround_LineNoWay".Translate(antenna).Resolve();
    }

    /// <summary>The home of the colony's its microwave links reach fastest, or nothing.</summary>
    public static (Map? Home, BackboneWay? Way) HomeOf(IGroundSite site)
    {
        (Map?, BackboneWay?) best = (null, null);
        foreach (Map map in Find.Maps)
            if (WorldPlaces.PlayersPlace(map) && map.Parent != null && Backbone.Fastest((WorldObject)site, map.Parent) is { Worth: > 0 } way && (best.Item2 == null || way.Worth > best.Item2.Worth))
                best = (map, way);
        return best;
    }
}

[DefOf]
public static class GroundStationDefOf
{
    public static ThingDef PhobosRadio_GroundStationUnit = null!;
    /// <summary>The station's wide data modem, whose cost and research the satellite radio takes.</summary>
    public static PhobosBuildingUpgradeDef PhobosRadio_UpgradeWideDataModem = null!;

    static GroundStationDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(GroundStationDefOf));
}
