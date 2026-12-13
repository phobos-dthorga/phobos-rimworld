using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What stands on the map of a town that has missiles on the world map (Radio 0.453.0; RD14 on the map in
/// docs/development/radar-and-air-defence.md): for each kind of town site, the batteries of ours that stand for it. The first is the site's
/// own, whose radar knocked out takes the town's missiles off the world map; the others guard it.
/// </summary>
public class PhobosTownBatteryDef : Def
{
    /// <summary>The kind of town site on the world map it stands for.</summary>
    public PhobosSkySiteDef site = null!;
    public List<TownBattery> batteries = new();

    static Dictionary<PhobosSkySiteDef, PhobosTownBatteryDef>? bySite;

    public static PhobosTownBatteryDef? For(PhobosSkySiteDef site)
    {
        if (bySite == null)
        {
            bySite = new Dictionary<PhobosSkySiteDef, PhobosTownBatteryDef>();
            foreach (PhobosTownBatteryDef def in DefDatabase<PhobosTownBatteryDef>.AllDefsListForReading)
                if (def.site != null) bySite[def.site] = def;
        }
        return bySite.TryGetValue(site, out PhobosTownBatteryDef? found) ? found : null;
    }

    /// <summary>The site's own fire-control radar: the first battery's.</summary>
    public ThingDef? MainControl => batteries.Count > 0 ? batteries[0].control : null;

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (site == null) yield return "it stands for no site";
        if (batteries.Count == 0) yield return "it has no batteries";
        foreach (TownBattery battery in batteries)
        {
            if (battery.control?.GetCompProperties<CompProperties_FireControlRadar>() is not { } control) yield return "a battery's control is no fire-control radar";
            else if (battery.launcher?.GetCompProperties<CompProperties_SamLauncher>() is not { } launcher) yield return "a battery's launcher is no missile launcher";
            else if (launcher.system != control.system) yield return $"{battery.launcher.defName} is not of {battery.control.defName}'s system";
        }
    }
}

/// <summary>One battery on a town's map: a fire-control radar and so many launchers of its system.</summary>
public class TownBattery
{
    public ThingDef control = null!;
    public ThingDef launcher = null!;
    public int launchers = 2;
}

/// <summary>
/// Puts a town's batteries on its map as the map is made, before the game's own step that wires a town's power, so they run on the town's
/// own generators and go dark when those are destroyed (Radio 0.453.0). Only with the setting "Enemy air defences fire at your aircraft" on,
/// and only while the town's missiles stand on the world map: the map shows what the world map says the town has.
/// <para>Cost: once, as the map is made.</para>
/// </summary>
public class GenStep_PhobosTownBatteries : GenStep
{
    /// <summary>How far from the town's middle a radar may stand, cells (authored; the game's own table of cells ends at 56).</summary>
    const float ReachCells = 50f;

    public override int SeedPart => 418273650;

    public override void Generate(Map map, GenStepParams parms)
    {
        if (!TownBatteries.Placed || map.Parent is not Settlement { Faction: { IsPlayer: false } faction } town) return;
        if (SkyTowns.Of(town) is not { } site || WorldComponent_PhobosSkies.Current?.TownStands(town) == false || PhobosTownBatteryDef.For(site) is not { } def) return;
        IntVec3 near = MapGenerator.TryGetVar("UsedRects", out List<CellRect> used) && used.Count > 0 ? used[used.Count - 1].CenterCell : map.Center;
        int placed = 0;
        foreach (TownBattery battery in def.batteries)
        {
            if (Place(battery.control, near, ReachCells, map, faction) is not { } control) continue;
            placed++;
            float link = Mathf.Max(4f, battery.control.GetCompProperties<CompProperties_FireControlRadar>().linkCells - Mathf.Max(battery.launcher.size.x, battery.launcher.size.z));
            for (int i = 0; i < battery.launchers; i++)
            {
                if (Place(battery.launcher, control.Position, Mathf.Min(link, GenRadial.MaxRadialPatternRadius - 1f), map, faction) is not { } launcher) continue;
                placed++;
                // Loaded as they stand: the town's own crews filled them before anybody came.
                if (launcher.TryGetComp<CompRefuelable>() is { } missiles) missiles.Refuel(missiles.Props.fuelCapacity);
            }
        }
        if (Seen.Wants("radio.town-batteries", null, site.defName)) Seen.Note("radio.town-batteries", null, town.Label + ", " + placed + " placed", site.defName);
    }

    /// <summary>The thing placed in the first open room near <paramref name="near"/> within <paramref name="reach"/> cells, or null with no room.</summary>
    static Thing? Place(ThingDef def, IntVec3 near, float reach, Map map, Faction faction)
    {
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(near, reach, useCenter: true))
        {
            CellRect rect = GenAdj.OccupiedRect(cell, Rot4.South, def.size);
            if (!rect.InBounds(map) || !rect.ExpandedBy(1).ClipInsideMap(map).All(c => Open(c, map))) continue;
            Thing thing = ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
            thing.SetFaction(faction);
            return GenSpawn.Spawn(thing, cell, map, Rot4.South, WipeMode.FullRefund);
        }
        return null;
    }

    static bool Open(IntVec3 cell, Map map) =>
        cell.GetEdifice(map) == null && !cell.Roofed(map) && cell.Standable(map) && cell.SupportsStructureType(map, TerrainAffordanceDefOf.Medium) && cell.GetFirstPawn(map) == null
        && cell.GetFirstItem(map) == null;
}

/// <summary>
/// The other factions' batteries on their towns' maps (Radio 0.453.0; RD14 on the map): what knocks a town's missiles out, and what a working
/// warning receiver aboard one of the player's aircraft tells of them.
/// </summary>
public static class TownBatteries
{
    /// <summary>Whether towns' batteries are put on their maps: with the setting on, and Vehicle Framework there to fly anything over them.</summary>
    public static bool Placed => FrameworkMod.Settings.aircraftShotAt && OptionalMods.IsActive(OptionalMods.VehicleFramework);

    /// <summary>A fire-control radar of another faction was destroyed: if it was its town's site's own, the town's missiles are down on the world map.</summary>
    public static void Destroyed(Thing radar, Map? map)
    {
        if (map?.Parent is not Settlement { Faction: { IsPlayer: false } } town || radar.Faction != town.Faction) return;
        if (SkyTowns.Of(town) is not { } site || PhobosTownBatteryDef.For(site)?.MainControl != radar.def) return;
        WorldComponent_PhobosSkies.Current?.DownTown(town, site);
    }

    /// <summary>The compass point from the aircraft to the battery, as the warning receiver gives it.</summary>
    static string From(Thing aircraft, Thing battery) => WorldPlaces.Compass((battery.DrawPos - aircraft.DrawPos).AngleFlat());

    /// <summary>A battery's radar tracks an aircraft: a working warning receiver says so, once for each radar while it keeps tracking.</summary>
    public static void Tracked(Thing aircraft, Thing radar)
    {
        if (AirTargets.Warns?.Invoke(aircraft) != true) return;
        Messages.Message("PhobosRadio_EnemyRadarTracks".Translate(aircraft.LabelShort.Named("AIRCRAFT"), radar.def.label.Named("RADAR"), From(aircraft, radar).Named("DIRECTION")).Resolve(),
            new LookTargets(aircraft), MessageTypeDefOf.CautionInput, historical: false);
        if (Seen.Wants("radio.enemy-radar-warned", aircraft)) Seen.Note("radio.enemy-radar-warned", aircraft, radar.def.defName + ", " + From(aircraft, radar));
    }

    /// <summary>A missile left a battery's launcher for an aircraft: a working warning receiver says so.</summary>
    public static void Launched(Thing aircraft, Thing launcher, string missile)
    {
        if (AirTargets.Warns?.Invoke(aircraft) != true) return;
        Messages.Message("PhobosRadio_EnemyLaunch".Translate(aircraft.LabelShort.Named("AIRCRAFT"), missile.Named("MISSILE"), From(aircraft, launcher).Named("DIRECTION")).Resolve(),
            new LookTargets(aircraft), MessageTypeDefOf.ThreatSmall, historical: false);
    }
}
