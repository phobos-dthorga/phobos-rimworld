using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A coaster in trouble at sea, heard on the marine channel (Radio 0.438.0 with Framework 0.650.0; docs/development/living-region.md, LR46;
/// the owner's cards of 13 Dec 2026). <b>The storyteller picks when</b> (the owner's card): an ordinary incident any storyteller may choose, which can
/// fire only while a coaster near a home really is caught out in a sea above her limit, and somebody at home can hear her call or see her. Which
/// trouble she is in, and how long she lasts, is the Framework's (<see cref="SeaDistressRule"/>), from the sea that is there; never a storm of ours.
/// <para>Cost: when the storyteller asks, a look over the coasters (eight at most) and one sea reading each; nothing between.</para>
/// </summary>
public class IncidentWorker_PhobosCoasterInTrouble : IncidentWorker
{
    /// <summary>The coaster near this home worst caught out that somebody at home can hear or see, and the listener (null where she is seen); null
    /// for none.</summary>
    internal static (WorldObject_PhobosShip ship, Pawn? listener)? Pick(Map map)
    {
        if (GameComponent_PhobosSeaTraffic.Current is not { Ships.Count: > 0 } traffic) return null;
        float region = RadioRulesDef.Current.seaTrafficRegionTiles, seen = RadioRulesDef.Current.seaTrafficSeenTiles;
        (WorldObject_PhobosShip ship, Pawn? listener)? best = null;
        double worst = 0;
        foreach (WorldObject_PhobosShip ship in traffic.Ships)
        {
            if (!ship.CouldBeInTrouble || WorldPlaces.TilesApart(ship.Tile, map.Tile) > region) continue;
            double ratio = SeaDistress.RatioNow(ship);
            if (ratio <= worst) continue;
            Pawn? listener = GroundTraffic.Hears(ship);
            if (listener == null && WorldPlaces.TilesApart(ship.Tile, map.Tile) > seen) continue;
            best = (ship, listener);
            worst = ratio;
        }
        return best;
    }

    protected override bool CanFireNowSub(IncidentParms parms) => parms.target is Map map && map.IsPlayerHome && Pick(map) != null;

    protected override bool TryExecuteWorker(IncidentParms parms)
    {
        if (parms.target is not Map map || Pick(map) is not var (ship, listener)) return false;
        if (!ship.BeginTrouble(SeaMeetings.Crew(ship))) return false;
        if (!ship.Found) SeaTraffic.Found(ship, listener != null ? GameComponent_PhobosGroundTraffic.FoundRadio : GameComponent_PhobosGroundTraffic.FoundSeen, listener);
        bool mayday = ship.Trouble == SeaTrouble.Mayday;
        (double waves, double limit) = ship.SeaNow() ?? (0, ship.WaveLimit);
        NamedArgument name = ship.ShipName.Named("SHIP"), faction = (ship.Faction?.Name ?? "").Named("FACTION"), crew = SeaMeetings.Crew(ship).Named("COUNT"),
            where = WorldPlaces.Describe(ship.Tile).Named("PLACE"), tiles = ((int)WorldPlaces.TilesApart(ship.Tile, map.Tile)).Named("TILES"),
            sea = waves.ToString("0.0").Named("WAVES"), most = limit.ToString("0.#").Named("LIMIT"),
            left = ((int)(ship.HoursAfloat * GenDate.TicksPerHour)).ToStringTicksToPeriod().Named("LEFT");
        string heard = listener != null ? "PhobosRadioSea_TroubleHeard".Translate(listener.LabelShort.Named("LISTENER")).Resolve() : "PhobosRadioSea_TroubleSeen".Translate().Resolve();
        string text = heard + "\n\n" + (mayday
            ? "PhobosRadioSea_MaydayText".Translate(name, faction, crew, where, tiles, sea, most, left)
            : "PhobosRadioSea_PanPanText".Translate(name, faction, crew, where, tiles, sea, most)).Resolve()
            + "\n\n" + "PhobosRadioSea_TroubleHelp".Translate().Resolve();
        SendStandardLetter((mayday ? "PhobosRadioSea_MaydayLabel" : "PhobosRadioSea_PanPanLabel").Translate(name), text,
            mayday ? LetterDefOf.ThreatSmall : LetterDefOf.NeutralEvent, parms, new LookTargets(ship));
        RadioLog.Add(RadioLogKind.World, (mayday ? "PhobosRadioSea_MaydayLog" : "PhobosRadioSea_PanPanLog").Translate(name, faction, where).Resolve());
        return true;
    }
}

/// <summary>What the radio says of a coaster in trouble once its call is out (LR46), and what her loss costs her town.</summary>
public static class SeaDistressWords
{
    /// <summary>A line of the radio log for what happened to her, where somebody would hear of it.</summary>
    internal static void Told(WorldObject_PhobosShip ship, string what)
    {
        if (!ship.Found) return;
        NamedArgument name = ship.ShipName.Named("SHIP"), faction = (ship.Faction?.Name ?? "").Named("FACTION");
        string? line = what switch
        {
            SeaDistress.ToldMayday => "PhobosRadioSea_MaydayLog".Translate(name, faction, WorldPlaces.Describe(ship.Tile).Named("PLACE")).Resolve(),
            SeaDistress.ToldRodeOut => "PhobosRadioSea_RodeOutLog".Translate(name, faction).Resolve(),
            SeaDistress.ToldFoundered => "PhobosRadioSea_FounderedLog".Translate(name, faction).Resolve(),
            SeaDistress.ToldLost => "PhobosRadioSea_LostLog".Translate(name, faction).Resolve(),
            SeaDistress.ToldBroughtIn => "PhobosRadioSea_BroughtInLog".Translate(name, faction).Resolve(),
            _ => null,
        };
        if (line != null) RadioLog.Add(RadioLogKind.World, line);
    }

    /// <summary>She went down: what she carried is lost to her town, as a robbed party's is (the living economy's EC1).</summary>
    internal static void Foundered(WorldObject_PhobosShip ship) => LivingEconomy.Robbed(ship);
}

[DefOf]
public static class SeaDistressDefOf
{
    public static IncidentDef PhobosSea_CoasterInTrouble = null!;

    static SeaDistressDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SeaDistressDefOf));
}
