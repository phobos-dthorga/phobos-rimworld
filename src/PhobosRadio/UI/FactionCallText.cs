using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// What every menu of calls to other factions says (Radio 0.137.0; docs/development/radio-hf-planet.md): one line a faction, the same at a desk, on a
/// hand-held and in a convoy: how the call would go (band, antenna, relays, how good the line is), or why it cannot be made. Presentation only.
/// </summary>
public static class FactionCallText
{
    /// <summary>"Call Ryūmon at Kita (477 km) on HF (20 m) by the Yagi beam: a clean line".</summary>
    public static string Call(FactionDoctorLink link, RimWorld.Planet.PlanetTile from)
    {
        // Radio 0.252.0 (MC12): a satellite by its name only beyond Plain mode, where the name says nothing to a newcomer.
        bool plain = RadioMod.Settings.displayMode == DisplayMode.Plain;
        string how = link.ByCable ? "PhobosRadioCable_How".Translate().Resolve()
            : link.Band == null ? ""
            : link.Way is { Ground: { } ground } far ? plain
                ? "PhobosRadioCall_HowGroundStationPlain".Translate(link.Band.label.Named("BAND"), ground.Label.Named("PLACE")).Resolve()
                : "PhobosRadioCall_HowGroundStation".Translate(link.Band.label.Named("BAND"), far.Names.Named("SATELLITES"), ground.Label.Named("PLACE")).Resolve()
            : link.Way is { } way ? plain
                ? "PhobosRadioCall_HowSatellitePlain".Translate(link.Band.label.Named("BAND")).Resolve()
                : "PhobosRadioCall_HowSatellite".Translate(link.Band.label.Named("BAND"), way.Names.Named("SATELLITES")).Resolve()
            : link.Relays > 0
            ? "PhobosRadioCall_HowRelayed".Translate(link.Band.label.Named("BAND"), link.Relays.Named("RELAYS")).Resolve()
            : "PhobosRadioCall_How".Translate(link.Band.label.Named("BAND"), (link.Our?.AntennaLabel ?? "?").Named("ANTENNA")).Resolve();
        if (RadioMorse.IsMorse(link.Mode) || RadioDigital.IsDigital(link.Mode))
            how += " " + "PhobosRadioCall_HowMode".Translate(link.Mode!.label.Named("MODE")).Resolve();
        string town = SettlementRadios.IsMain(link.Settlement)
            ? "PhobosRadioCall_MainStation".Translate(link.Settlement.LabelCap.Named("SETTLEMENT")).Resolve()
            : link.Settlement.LabelCap;
        string call = "PhobosRadioCall_MenuCall".Translate(link.Faction.Name.Named("FACTION"), town.Named("SETTLEMENT"),
            WorldDistance.Text(WorldDistance.Km(from, link.Settlement.Tile)).Named("KM"), how.Named("HOW"),
            LinkText.OutcomeLabel(RadioDiplomacy.Line(link)).Named("LINE")).Resolve();
        // Radio 0.138.0 (HP4): said plainly, as a call to them is another matter.
        return link.Faction.HostileTo(Faction.OfPlayer) ? "PhobosRadioCall_MenuHostile".Translate(call.Named("CALL")).Resolve() : call;
    }

    /// <summary>
    /// A faction's short line (Radio 0.252.0, MC9): "Hinistia, Logistic-17: 5,345 km, workable", "Hostile: " first where they are. How the call
    /// goes (band, antenna, relays, the station carrying it) is the line's tooltip, <see cref="Call"/>.
    /// </summary>
    public static string Short(FactionDoctorLink link, RimWorld.Planet.PlanetTile from)
    {
        string line = "PhobosRadioCall_Short".Translate(link.Faction.Name.Named("FACTION"), link.Settlement.LabelCap.Named("SETTLEMENT"),
            WorldDistance.Text(WorldDistance.Km(from, link.Settlement.Tile)).Named("KM"), LinkText.OutcomeLabel(RadioDiplomacy.Line(link)).Named("LINE")).Resolve();
        return link.Faction.HostileTo(Faction.OfPlayer) ? "PhobosRadioCall_ShortHostile".Translate(line.Named("CALL")).Resolve() : line;
    }

    /// <summary>The factions a call menu lists greyed, each with why it cannot be called from this map now: those who would talk, and those with
    /// no radio. A hostile faction, or one with no town, is left out.</summary>
    public static IEnumerable<FloatMenuOption> Unreached(Map map, Pawn caller, HashSet<Faction> reached) =>
        CallBook.Unreached(map, reached).Select(faction => new FloatMenuOption("PhobosRadioCall_MenuCannot".Translate(faction.Name.Named("FACTION"),
            CallBook.WhyNot(map, faction, caller).Named("WHY")).Resolve(), null));
}
