using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The radar's own sums for other factions' radars (Radio 0.212.0; docs/development/faction-dispatches.md, FD24; the owner, 5 Dec 2026: "have the full sim code for an NPC RADAR come in effect as you approach
/// them"): high ground between hides an aircraft from them as from the player's radars, and low over the ground its echo is among the ground's. D'thorga Framework asks, and only near one of the player's
/// aircraft.
/// </summary>
public static class EnemyRadars
{
    public static void Register()
    {
        SkySight.Register(Sees);
        SkySight.RegisterHearing(Hears);
        SkySight.RegisterShadow(Shadowed);
    }

    /// <summary>The radar's own high ground between two places (slice 23 of the 6 Dec 2026 round, FDP3): a warning receiver aloft does not hear a radar behind a ridge.</summary>
    static bool Shadowed(PlanetTile from, double fromMetres, PlanetTile to, double toMetres, double tiles)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        return MapComponent_PhobosRadar.Shadowed(from, to, fromMetres, toMetres, tiles * rules.radarMetresPerWorldTile, rules);
    }

    static bool Sees(PlanetTile site, double radarTiles, PlanetTile at, double tiles, SkyTraveller traveller)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        double perTile = rules.radarMetresPerWorldTile, metres = tiles * perTile;
        double sum = radarTiles * perTile * System.Math.Pow(System.Math.Max(0.001, traveller.SeenSquareMetres) / SkyRule.WrittenFor, 0.25);
        // Radio 0.245.0 (slice 34 of the 6 Dec 2026 round, FDP14): a transponder's reply stands clear of the ground's clutter [authored, as an
        // interrogator's reply does]; only an echo is lost in it.
        if (traveller.Metres < rules.radarClutterMetres && !traveller.AnswersEveryone) sum = RadarRule.RangeAfterLossMetres(sum, rules.radarClutterDb);
        if (metres > RadarRule.SeenRangeMetres(sum, SkyRule.AntennaMetres, traveller.Metres)) return false;
        // Radio 0.325.0 (JAM7): near a home of ours with a radar jammer sending, only inside its burn-through range.
        if (traveller.Of.IsPlayer && tiles > Jammers.RadarSeesThroughTiles(site, at))
        {
            if (Seen.Wants("radio.radar-jammer-hides")) Seen.Note("radio.radar-jammer-hides", null, tiles.ToString("0.0") + " tiles off, hidden by our radar jammer");
            return false;
        }
        if (!MapComponent_PhobosRadar.Shadowed(site, at, SkyRule.AntennaMetres, traveller.Metres, metres, rules)) return true;
        if (Seen.Wants("radio.enemy-radar-shadowed")) Seen.Note("radio.enemy-radar-shadowed", null, tiles.ToString("0.0") + " tiles off, at " + traveller.Metres.ToString("0") + " m");
        return false;
    }

    /// <summary>A radar is heard much further than it sees, since its pulse goes only one way: here as far as it looks out, where no high ground stands between. It takes a working radar at home.</summary>
    static bool Hears(PlanetTile site, double radarTiles)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map) || !WorldPlaces.SameLayer(map.Tile, site) || WorldPlaces.TilesApart(map.Tile, site) is var tiles && tiles > radarTiles) continue;
            double highest = MapComponent_PhobosRadar.For(map).HighestWorkingMetres;
            if (highest <= 0.0 || MapComponent_PhobosRadar.Shadowed(map.Tile, site, highest, SkyRule.AntennaMetres, tiles * rules.radarMetresPerWorldTile, rules)) continue;
            if (Seen.Wants("radio.enemy-radar-heard")) Seen.Note("radio.enemy-radar-heard", null, tiles.ToString("0.0") + " tiles off");
            return true;
        }
        return false;
    }
}

/// <summary>
/// The player's own missile batteries, as a danger to friends who fly in (Radio 0.212.0, FD22; the owner: "a small chance for friendly fire too", and "both ways"). With the setting on, a battery that is free
/// to fire may take a friend for an enemy. Less where a search radar works and the friend's transponder answers it, less again with somebody at the console, and never on <b>Hold fire</b>.
/// <para>Cost: one look at the batteries of the map a flight goes to, when a way is looked at.</para>
/// </summary>
public sealed class SkyDanger_OwnBatteries : SkyDanger
{
    public override IEnumerable<SkyThreat> Along(SkyWay way)
    {
        if (!FrameworkMod.Settings.friendlyFire || way.Traveller.Of.IsPlayer || way.Traveller.Of.HostileTo(Faction.OfPlayer)) yield break;
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map) || way.TilesFrom(map.Tile, out double share) > def.reachTiles || map.GetComponent<MapComponent_PhobosAirDefence>() is not { } defence || defence.ReadyFor(way.Traveller.Metres) == null) continue;
            // Radio 0.478.0 (RD35): a station that works a guard band, with somebody or its subpersona on radio watch, calls the friend on guard and names it, so the
            // batteries hold. Without one, the old chance stands: the game holds no state for another faction's flight (its radios, its crew), so nothing there can
            // be judged from data, which is the strong reason for keeping it.
            if (GuardWatch.Keeps(map))
            {
                if (Seen.Wants("radio.own-guard-call")) Seen.Note("radio.own-guard-call", null, map.Parent.LabelCap + " named a friend on guard");
                continue;
            }
            // Radio 0.483.0 (AZ4): a home with an air defence zone takes flight plans, so its batteries know a friend coming with nobody on watch.
            if (AirZones.TakesPlans(map, way.Traveller.Of)) continue;
            var picture = MapComponent_PhobosRadar.For(map);
            double chance = def.chance * (picture.HighestWorkingMetres > 0.0 ? Answered : 1.0) * (picture.WatchSkill() != null ? Watched : 1.0) * way.Traveller.ChanceFactor;
            yield return new SkyThreat(def, "PhobosSkyDanger_Own".Translate(map.Parent.LabelCap.Named("PLACE")).Resolve(), Faction.OfPlayer, chance, share, Mistake: true)
            {
                Fires = () => defence.FireByMistake(way.Traveller.Metres),
            };
        }
    }

    /// <summary>What an answering transponder, and somebody at the radar console, leave of the chance (authored).</summary>
    const double Answered = 0.25, Watched = 0.5;
}
