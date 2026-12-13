using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.Framework.WorldMap;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The coast station's weather radar warns ships at sea (docs/development/living-region.md, LR66; the owner's cards A to E of 14 Dec 2026). Once
/// an hour (<see cref="SeaVoyageRule.RadarLookHours"/>), each home with a working coast station that has the weather radar upgrade looks at every
/// ship at sea and outward within <see cref="SeaVoyageRule.RadarTiles"/> of it. Where the sea on her lane ahead, within that reach, will rise
/// above her limit in the next <see cref="SeaVoyageRule.WarningAheadHours"/> (the radar shows the weather now, the warning carries the
/// station's forecast), and she hears the station on NAVTEX, one way, she is warned: she looks now and makes for the nearer port. Once a voyage.
/// <para><b>What it costs her port</b> (card A, "Cost by hours lost"): turned back by a warning, her hours back, as a wait in port costs
/// (<see cref="SeaTrade.WarnedHome"/>), never the whole trip a turn back of her own costs.</para>
/// <para><b>No dice</b>: the sea is the weather already there (<see cref="TileSea"/>).</para>
/// <para>Cost: with no radar fitted, a look over each home's stations, which the radio net already holds, and nothing else. With one, for each
/// ship at sea (eight at most) one distance, then for one in reach at most <see cref="SeaVoyageRule.MostReadings"/> sea readings, and only
/// where the radar sees rough sea, one link sum to each of the home's coast stations. Nothing per tick; nothing on a map. Ties to the weather
/// station's own radar (RD28) where that is built: it would be a second way for <see cref="HasRadar"/> to answer.</para>
/// </summary>
public static class SeaRadar
{
    /// <summary>The upgrade figure that marks a coast station's weather radar.</summary>
    public const string RadarFigure = "weatherRadar";

    /// <summary>Whether a station has the weather radar fitted.</summary>
    public static bool HasRadar(CompRadio station) =>
        station.parent.TryGetComp<CompPhobosBuildingUpgrades>() is { } upgrades && upgrades.Figure(RadarFigure, 0f) > 0f;

    /// <summary>One look (hourly, by the sea traffic): every home with a coast station's weather radar warns the ships at sea it sees rough sea ahead of.</summary>
    internal static void Look(IReadOnlyList<WorldObject_PhobosShip> ships)
    {
        if (ships.Count == 0 || SeaForecasts.Mode is not { } navtex || SeaForecasts.Receiver is not { } set || SettlementRadios.EndFor(set) is not { } aboard) return;
        RadioRulesDef rules = RadioRulesDef.Current;
        foreach (Map map in Find.Maps)
        {
            if (!map.IsPlayerHome || map.Parent == null) continue;
            List<RelayNode>? stations = null;
            PlanetTile home = map.Tile;
            foreach (WorldObject_PhobosShip ship in ships)
            {
                if (ship.Destroyed || ship.Warned || ship.InPort || ship.Homeward || WorldPlaces.TilesApart(home, ship.Tile) > SeaVoyageRule.RadarTiles) continue;
                // The stations are gathered only once a ship is in reach, and only once a look.
                stations ??= SeaForecasts.Ends(map, HasRadar);
                if (stations.Count == 0) break;
                if (!ship.RadarSees(tile => WorldPlaces.TilesApart(home, tile) <= SeaVoyageRule.RadarTiles)) continue;
                if (SeaForecasts.Heard(stations, new RelayNode(aboard, ship.Tile, ship.ShipName, ship, Moving: true), rules, navtex) is not { } margin) continue;
                (float waves, float limit) = ship.Rough;
                string did = ship.Warn(map.Parent.LabelCap);
                string port = ship.HomePort?.LabelCap ?? "";
                RadioLog.Add(RadioLogKind.World, did == WorldObject_PhobosShip.LogTurnedBack
                    ? "PhobosSeaRadar_WarnedBack".Translate(map.Parent.LabelCap.Named("HOME"), ship.ShipName.Named("SHIP"), waves.ToString("0.0").Named("WAVES"), port.Named("PORT")).Resolve()
                    : "PhobosSeaRadar_WarnedOn".Translate(map.Parent.LabelCap.Named("HOME"), ship.ShipName.Named("SHIP"), waves.ToString("0.0").Named("WAVES")).Resolve());
                string variant = did == WorldObject_PhobosShip.LogTurnedBack ? "turned back" : "ran on";
                if (Seen.Wants("radio.sea-radar-warned", null, variant))
                    Seen.Note("radio.sea-radar-warned", null, map.Parent.LabelCap + " to " + ship.ShipName, variant, new[]
                    {
                        new KeyValuePair<string, double>("marginDb", margin), new KeyValuePair<string, double>("waves", waves),
                        new KeyValuePair<string, double>("limit", limit), new KeyValuePair<string, double>("tiles", WorldPlaces.TilesApart(home, ship.Tile)),
                    });
            }
        }
    }
}
