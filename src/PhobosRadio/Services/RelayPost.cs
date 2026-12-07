using System.Collections.Generic;
using System.Linq;
using Outposts;
using Phobos.Radio.Physics;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A relay post's figures, from its Def. All authored, for the owner to revise.</summary>
public class PhobosRelayPostExtension : OutpostExtension
{
    /// <summary>The post's relay radio: a ThingDef with a radio comp, never on a map.</summary>
    public ThingDef? radio;
    /// <summary>The same radio with a data modem, once a data relay is fitted (Radio 0.174.0).</summary>
    public ThingDef? dataRadio;
    /// <summary>How many 25 kHz channels it relays on: two repeaters' worth.</summary>
    public int channels = 4;
}

/// <summary>
/// A radio relay post (Radio 0.24.0; the owner's card of 27 Nov 2026, "Our own relay post": a world outpost as one of the four relay sites):
/// an outpost of Vanilla Expanded Framework's, founded from its own "create outpost" window like any other and staffed by colonists, that
/// produces nothing and passes radio calls on from its tile. Its relay radio is made from its Def when first asked for and never saved,
/// since nothing about it changes (derived state). A post relays while anyone is there to keep it.
/// </summary>
public class Outpost_PhobosRelayPost : Outpost, IGroundSite, IDataRelaySite, IMailboxSite
{
    // Radio 0.188.0 (docs/development/radio-mail.md, ML9): a mailbox that holds the colony's mail and sends it on.
    bool mailbox;
    public bool Mailbox => mailbox;
    public void FitMailbox() => mailbox = true;

    // Radio 0.174.0 (docs/development/radio-data-links.md, DL27): a data relay stays with the post.
    bool dataRelay;
    public bool CarriesData => dataRelay && Figures.dataRadio != null;

    public void FitDataRelay()
    {
        dataRelay = true;
        radioUnit = null;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref dataRelay, "PhobosRadio_DataRelay");
        Scribe_Values.Look(ref groundRadio, "PhobosRadio_GroundRadio");
        Scribe_Values.Look(ref mailbox, "PhobosRadio_Mailbox");
    }

    // Radio 0.179.0 (docs/development/radio-data-links.md, DL24): a satellite radio stays with the post; its sky antenna is among its own things, as its dishes are.
    bool groundRadio;
    public bool GroundRadio => groundRadio;
    public void FitGroundRadio() => groundRadio = true;
    public Thing? PackedSky => GroundStations.Best(Things);
    public void AddSky(Thing packed) => AddItem(packed);
    public Thing? TakeSky() => PackedSky is { } packed ? TakeItem(packed) : null;

    // Radio 0.151.0 (docs/development/radio-data-links.md, DL23): its microwave dishes are among its own things, so they come home with it when it packs up,
    // and its own window gives and takes them too.
    /// <summary>The most dishes a post's own buttons fit [authored]: twice a mast's.</summary>
    int MostDishes => 2 * RadioRulesDef.Current.backboneDishesPerMast;
    public double DishMetres => Radio?.Props.antennaHeightMetres ?? 0f;
    public int DishRoom => MostDishes - PackedDishes.Count();
    public IEnumerable<Thing> PackedDishes => Things.Where(thing => Backbone.KindOf(thing) != null);
    public BackboneState? DishFault => Manned ? null : BackboneState.Unmanned;
    public void AddDish(Thing packed) => AddItem(packed);

    public Thing? TakeDish(Thing packed) => Things.Contains(packed) ? TakeItem(packed) : null;
    public bool PowersScatter => true;

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        foreach (Gizmo gizmo in UI.BackboneButtons.ForPlace(this)) yield return gizmo;
    }

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        foreach (Gizmo gizmo in base.GetCaravanGizmos(caravan)) yield return gizmo;
        foreach (Gizmo gizmo in UI.BackboneButtons.ForCaravan(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in DataRelays.ForCaravan(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in GroundStations.ForCaravan(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in Mailboxes.ForCaravan(caravan, this)) yield return gizmo;
        foreach (Gizmo gizmo in RadioPulse.ForCaravan(caravan, this)) yield return gizmo;
    }

    static readonly PhobosRelayPostExtension Defaults = new();
    Thing? radioUnit;

    public PhobosRelayPostExtension Figures => Ext as PhobosRelayPostExtension ?? Defaults;

    /// <summary>The post's relay radio, or null when its Def names none.</summary>
    public CompRadio? Radio
    {
        get
        {
            if (radioUnit == null && (CarriesData ? Figures.dataRadio : Figures.radio) is { } def) radioUnit = ThingMaker.MakeThing(def);
            return radioUnit?.TryGetComp<CompRadio>();
        }
    }

    /// <summary>It relays only while someone keeps it.</summary>
    public bool Manned => PawnCount > 0;

    /// <summary>The post as a relay, while it is the player's and manned, or null: what the relay search and the world map's pictures both read.</summary>
    public RelayNode? Node() => !Destroyed && Manned && Faction is { IsPlayer: true } && Radio is { } radio
        ? new RelayNode(RadioEndpoint.BuiltIn(radio.parent, IntVec3.Zero, radio), Tile, LabelCap, this, Repeater: true,
            SiteMetres: RelayNode.SiteOf(Tile), Channels: Figures.channels)
        : null;

    public override void Produce() { }

    public override string ProductionString()
    {
        if (!Manned) return "PhobosRadio_RelayPostUnmanned".Translate().Resolve();
        string line = "PhobosRadio_RelayPostLine".Translate((Radio?.Props.antennaHeightMetres ?? 0f).ToString("0").Named("METRES"),
            Figures.channels.Named("CHANNELS")).Resolve();
        line += "\n" + DataRelays.Line(this);
        if (GroundStations.InspectLine(this) is { } ground) line += "\n" + ground;
        if (Mailboxes.Line(this) is { } post) line += "\n" + post;
        if (RelayNodes.UseLine(this, Figures.channels) is { } use) line += "\n" + use;
        return UI.BackboneText.Lines(this) is { } beams ? line + "\n" + beams : line;
    }
}

/// <summary>Every manned relay post of the player's, as relays.</summary>
public sealed class RelayPostSource : IRelaySource
{
    public IEnumerable<RelayNode> Nodes()
    {
        if (Find.WorldObjects == null) yield break;
        foreach (WorldObject place in Find.WorldObjects.AllWorldObjects)
        {
            if (place is Outpost_PhobosRelayPost post && post.Node() is { } node) yield return node;
        }
    }
}
