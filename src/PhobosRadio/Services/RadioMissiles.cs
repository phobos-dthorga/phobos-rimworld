using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Our missiles with our radars (Radio 0.505.0; docs/development/strategic-submarine-tubes.md, TB8, TB12 and TB21). Every missile of ours in flight
/// is a radar target of kind Missile, flying as high as its sums say, so it is seen far and comes over the horizon as it climbs; the player's own
/// answers as a friend, and another faction's flying at the colony is inbound, so the first radar to see it sends the warning letter. The
/// Framework's missile defence asks this mod whether a map's radar holds a missile (<see cref="MissileDefence.Holds"/>): without a radar that
/// does, no interceptor fires. A town struck with no map open remembers it, in its past.
/// <para>Cost: one radar target a missile in flight, at the radar's own look; one look at a map's contacts for each warhead a ready battery weighs,
/// every 250 ticks while a hostile one flies; nothing with none in the air.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class RadioMissiles
{
    /// <summary>A warhead's radar size, in m² [authored]: a re-entry body is small, smaller than a fighter (the same figure as InterRim Ballistic
    /// Missile's missiles are given).</summary>
    public const double MissileSquareMetres = LaunchSightRule.WarheadSquareMetres;

    static RadioMissiles()
    {
        RadarTargets.Register(new Targets());
        MissileDefence.Holds = Holds;
        MissileDefence.RadarOn = RadarOn;
        // A boat's tube puts a small satellite up as our silo does (Signals and Society 0.516.0; TB19).
        OrbitLoads.PutUp = Satellites.LaunchFromTube;
        OrbitLoads.PutUpAimed = Satellites.LaunchFromTubeAimed;
        // A boat's standing order opens on what her crew heard (Radio 0.509.0; TB17): home's ELF heartbeat and VLF traffic, by hull.
        StandingOrders.HomeSilent = static (hull, hours) => GameComponent_PhobosHomeHeard.Current?.Silent(hull, hours) == true;
        // The town remembers it as the living sky's crossfire does (LR11): struck from the air, with a radio of its knocked out.
        MissileStrikes.StruckTown += static (town, _, _) => TownHappenings.Happen(town, SkyTrafficDefOf.PhobosRadio_PastPlayStruck);
    }

    /// <summary>Whether this map's radar picture holds the missile now: by its own radars, another colony's over the data link, or a report.</summary>
    static bool Holds(Map map, object key)
    {
        if (map.GetComponent<MapComponent_PhobosRadar>() is not { AnyEyes: true } picture) return false;
        foreach (RadarContact contact in picture.Contacts())
            if (contact.Key == key && !contact.Ais) return true;
        return false;
    }

    /// <summary>A radar that gives this map its picture now, by name, for an interceptor silo's lamp and tile (Radio 0.539.0; LC23d in
    /// docs/development/launch-control.md); null while nothing watches its sky.</summary>
    static string? RadarOn(Map map)
    {
        if (map.GetComponent<MapComponent_PhobosRadar>() is not { AnyEyes: true } picture) return null;
        return picture.Watching().FirstOrDefault()?.parent.LabelShort ?? "PhobosLaunchCtl_RadarElsewhere".Translate().Resolve();
    }

    /// <summary>
    /// How many ticks before it lands the target's own radar would see a missile of ours (Radio 0.539.0; LC23c): null for a place with no radar, which is
    /// any but an industrial or more advanced town with a radio, as the towns that report flights to us are judged. 0: it has one, and never sees it. The
    /// town's radar is taken to reach <see cref="TownRadarReports.TownRadarTiles"/> tiles against an aircraft [A], as other factions' sites are written.
    /// </summary>
    public static int? WarningAt(PlanetTile target, PhobosLaunchLoadExtension figures, double groundKm) =>
        Find.WorldObjects.SettlementAt(target) is { } town && TownRadarReports.HasRadar(town)
            ? MissileWarningRule.Ticks(groundKm, figures.FlightTicks(groundKm), share => figures.HeightKm(groundKm, share), TownRadarReports.TownRadarTiles, MissileSquareMetres)
            : null;

    sealed class Targets : IRadarTargetSource
    {
        public void Collect(List<RadarTarget> into)
        {
            foreach (WorldObject_PhobosMissile missile in WorldObject_PhobosMissile.InAir)
            {
                if (missile.Stopped) continue;
                PlanetTile tile = RadarTargets.TileUnder(missile, missile.DrawPos, missile.From);
                if (!tile.Valid) continue;
                bool ours = missile.Faction == Faction.OfPlayer;
                bool inbound = missile.HostileToPlayer && Find.WorldObjects.MapParentAt(missile.To) is { Faction: { IsPlayer: true } };
                string label = missile.Load?.LabelCap ?? missile.def.LabelCap;
                into.Add(new RadarTarget(missile, tile, missile.HeightMetres, MissileSquareMetres, missile.Faction, label, RadarContactKind.Missile, ours, inbound));
            }
        }
    }
}
