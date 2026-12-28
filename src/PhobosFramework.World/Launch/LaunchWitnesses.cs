using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.Sea;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// Who learns where a missile was fired from (Framework 0.973.0; WM33 and WM38 in docs/development/strategic-submarine-world.md): every faction with a radar that sees it
/// well enough (<see cref="LaunchSightRule"/>), and every one with a listener at sea that hears the launch itself. Each learns of the silo or the boat for good, and of
/// where a boat was for a day. It asks the same of any side's missile; the colony's own radars see one as they always have (D'thorga Signals and Society).
/// <para>Two simplifications: who will see any part of its flight knows it from the launch, minutes early; and a town's radar counts wherever the town has one, whether
/// or not its missiles are switched on.</para>
/// <para>Cost: once a launch: for each radar near its path, some sixty steps along it.</para>
/// </summary>
public static class LaunchWitnesses
{
    /// <summary>How long a launch seen tells where she was (WM38; the owner's card "a day").</summary>
    const int KnownTicks = GenDate.TicksPerDay;

    /// <summary>One radar that sees a missile, or one listener that heard it go.</summary>
    public readonly record struct Witness(Faction Faction, string By, bool Heard);

    /// <summary>Everyone who would learn where this load is fired from, each faction once: the radars first.</summary>
    public static List<Witness> Of(ThingDef? load, PlanetTile from, PlanetTile to, Faction? side, Thing? holder)
    {
        var all = new List<Witness>();
        if (WorldPlaces.OnSurface(from) && WorldPlaces.SameLayer(from, to))
            foreach ((Faction faction, PlanetTile tile, double radarTiles, string place) in Radars())
                if (faction != side && !all.Any(each => each.Faction == faction) && Sees(load, from, to, tile, radarTiles)) all.Add(new Witness(faction, place, false));
        if (holder != null)
            foreach (SeaHearing hearing in SeaFinding.WhoHears(holder))
                if (hearing.Listener.Faction is { IsPlayer: false } faction && faction != side && !all.Any(each => each.Faction == faction))
                    all.Add(new Witness(faction, hearing.Listener.Label, true));
        return all;
    }

    /// <summary>A missile has just left: every witness learns of what fired it. In silence: the colony cannot tell who was watching. The factions, for whom it is laid to.</summary>
    internal static List<Faction> Note(WorldObject_PhobosMissile missile, Thing? holder)
    {
        List<Witness> all = Of(missile.Load, missile.From, missile.To, missile.Faction, holder);
        foreach (Witness witness in all) Tell(witness.Faction, holder, missile.Launched, told: false);
        string how = all.Count == 0 ? "nobody" : all.Any(static each => !each.Heard) ? "radar" : "listener";
        FrameworkMod.Logger.Info("Who saw the launch: " + (all.Count == 0 ? "nobody." : string.Join("; ", all.Select(static each => each.Faction.Name + (each.Heard ? " heard it from " : " by the radar of ") + each.By)) + "."));
        if (Seen.Wants("framework.launch-seen", null, how))
            Seen.Note("framework.launch-seen", null, missile.FiredFrom + " to " + missile.ToName + (all.Count > 0 ? ": " + string.Join(", ", all.Select(static each => each.Faction.Name)) : ""), how,
                new[] { new KeyValuePair<string, double>("witnesses", all.Count), new KeyValuePair<string, double>("km", missile.GroundKm) });
        return all.Select(static each => each.Faction).ToList();
    }

    /// <summary>One side learns, or is shown to have learned, what fired a missile: a silo for good, a boat also where she was, until a day after the launch.</summary>
    internal static void Tell(Faction faction, Thing? holder, int launched, bool told)
    {
        if (holder is not { Destroyed: false }) return;
        PhobosWayOfLearningDef way = KnowledgeDefOf.PhobosFramework_WayLaunchSeen;
        if (holder is Building || Find.TickManager.TicksGame >= launched + KnownTicks) KnownArms.Learn(faction, holder, way, told);
        else KnownArms.Locate(faction, holder, way, told, until: launched + KnownTicks);
    }

    /// <summary>Every radar that stands on the world: the towns', and the stations beside them where the player's settings have placed any.</summary>
    static IEnumerable<(Faction Faction, PlanetTile Tile, double Reach, string Place)> Radars()
    {
        if (WorldComponent_PhobosSkies.InUse && WorldComponent_PhobosSkies.Current is { } skies)
        {
            foreach (SkySite site in skies.Sites)
                if (site.Def.radarTiles > 0 && site.Faction is { IsPlayer: false }) yield return (site.Faction, site.Tile, site.Def.radarTiles, site.Place);
            yield break;
        }
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (WorldPlaces.OnSurface(town.Tile) && SkyTowns.Of(town) is { radarTiles: > 0 } def) yield return (town.Faction, town.Tile, def.radarTiles, town.LabelCap);
    }

    /// <summary>Whether a radar sees this load well enough, somewhere on its way, to say where it was fired from.</summary>
    static bool Sees(ThingDef? load, PlanetTile from, PlanetTile to, PlanetTile radar, double radarTiles)
    {
        if (!WorldPlaces.SameLayer(from, radar)) return false;
        double ground = WorldScaleRule.Kilometres(WorldPlaces.TilesApart(from, to));
        PhobosLaunchLoadExtension? figures = PhobosLaunchLoadExtension.Of(load);
        GlobePoint start = SkyWay.PlaceOf(from), end = SkyWay.PlaceOf(to), eye = SkyWay.PlaceOf(radar);
        double tilesToRadian = WorldPlaces.TilesOfAngle(1f);
        // Nothing of a missile is seen further than its largest is, so a radar far from the whole path is done at once.
        if (SkyRule.FromStretch(eye, start, end, out _) * tilesToRadian > SkyRule.SeesTiles(radarTiles, 1e7, LaunchSightRule.BurningSquareMetres)) return false;
        double minutes = (figures?.FlightTicks(ground) ?? BallisticRule.FlightTicks(ground)) * 60.0 / GenDate.TicksPerHour;
        return LaunchSightRule.FirstSeen(radarTiles, ground, minutes, figures is { flight: LaunchFlight.Cruise },
            share => SkyRule.Angle(eye, SkyRule.Along(start, end, share)) * tilesToRadian,
            share => figures?.HeightKm(ground, share) ?? BallisticRule.HeightKm(ground, share)) != null;
    }
}
