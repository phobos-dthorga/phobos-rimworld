using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Gases;

/// <summary>
/// A flare-up (a backdraught) when the door of a starved, hot room is opened (Framework 0.405.0; the owner's answer of 3 Dec 2026, "a
/// flare-up, with a warning first"; <see cref="FlareUpRule"/>). Every <see cref="PassTicks"/> it lists the shut doors that would set one off:
/// smoke puffs round them, their inspect text says so and an alert names them. Only a door that has shown its warning for a while can burst.
/// It looks only at rooms that hold carbon monoxide, so a map with none costs one count, and it hears a door open from the game's own event.
/// Derived state: nothing is saved, and after a load the warning runs again first.
/// </summary>
public sealed class MapComponent_PhobosFlareUps : MapComponent
{
    const int PassTicks = 120;
    const int PuffTicks = 40;
    const float PuffSize = 0.7f;
    const float PuffSpread = 0.4f;

    /// <summary>A shut door with a room behind it ready to flare up: a cell of that room beside the door, and since when it has warned.</summary>
    readonly record struct Warning(IntVec3 Inside, int SinceTick);

    static readonly List<(Room room, float share)> rooms = new();

    Dictionary<Building_Door, Warning> warnings = new();
    Dictionary<Building_Door, Warning> next = new();

    public MapComponent_PhobosFlareUps(Map map) : base(map) { }

    public static MapComponent_PhobosFlareUps? For(Map? map) => Persistence.RememberedPart.Of<MapComponent_PhobosFlareUps>(map);

    /// <summary>A flare-up needs fires that run out of air, so it goes with that setting.</summary>
    public static bool On => FrameworkMod.Settings.flareUps && FrameworkMod.Settings.firesNeedAir;

    /// <summary>The doors giving their warning now.</summary>
    public IReadOnlyCollection<Building_Door> Doors => warnings.Keys;

    /// <summary>Whether this door gives its warning now.</summary>
    public bool Warns(Building_Door door) => warnings.Count > 0 && warnings.ContainsKey(door);

    public override void FinalizeInit()
    {
        base.FinalizeInit();
        map.events.DoorOpened -= Opened;
        map.events.DoorOpened += Opened;
    }

    public override void MapRemoved()
    {
        map.events.DoorOpened -= Opened;
        warnings.Clear();
    }

    public override void MapComponentTick()
    {
        int tick = Find.TickManager.TicksGame + map.uniqueID;
        if (tick % PassTicks == 0) Look();
        if (warnings.Count == 0 || tick % PuffTicks != 0) return;
        foreach (Building_Door door in warnings.Keys)
        {
            if (!door.Spawned) continue;
            var aside = new Vector3(Rand.Range(-PuffSpread, PuffSpread), 0f, Rand.Range(-PuffSpread, PuffSpread));
            FleckMaker.ThrowSmoke(door.DrawPos + aside, map, PuffSize);
        }
    }

    void Look()
    {
        next.Clear();
        rooms.Clear();
        PhobosGasRulesDef rules = PhobosGasRulesDef.Current;
        MapComponent_PhobosRoomGases? gases = MapComponent_PhobosRoomGases.For(map);
        if (gases is { RoomsWithGas: > 0 } && On && Gas(rules) is { } gas)
        {
            FlareUpFigures figures = rules.FlareUp;
            gases.RoomsHolding(gas, figures.From, rooms);
            foreach ((Room room, float share) in rooms)
            {
                if (FlareUpRule.Ready(share, room.Temperature, figures)) AddDoors(room, gases, gas, figures);
            }
            rooms.Clear();
        }
        (warnings, next) = (next, warnings);
    }

    /// <summary>The carbon monoxide that stands for a room's used-up air, or null where the Framework carries none of its own.</summary>
    static PhobosGasDef? Gas(PhobosGasRulesDef rules) =>
        rules.fireCarbonMonoxideGas is { } gas && PhobosGases.Source(gas) == GasSource.Own ? gas : null;

    void AddDoors(Room room, MapComponent_PhobosRoomGases gases, PhobosGasDef gas, in FlareUpFigures figures)
    {
        int now = Find.TickManager.TicksGame;
        List<Region> regions = room.Regions;
        for (int r = 0; r < regions.Count; r++)
        {
            foreach (Region portal in regions[r].Neighbors)
            {
                if (portal.type != RegionType.Portal || portal.door is not { Spawned: true, Open: false } door || next.ContainsKey(door)) continue;
                if (!HasAirBeyond(portal, room, gases, gas, figures) || InsideCell(door, room) is not { } inside) continue;
                bool already = warnings.TryGetValue(door, out Warning was);
                next[door] = new Warning(inside, already ? was.SinceTick : now);
                if (!already) Seen.Note("framework.flare-up-warned", door);
            }
        }
    }

    static bool HasAirBeyond(Region portal, Room room, MapComponent_PhobosRoomGases gases, PhobosGasDef gas, in FlareUpFigures figures)
    {
        foreach (Region beyond in portal.Neighbors)
        {
            if (beyond.type != RegionType.Normal || beyond.Room is not { } other || other == room) continue;
            if (FlareUpRule.Feeds(gases.Concentration(beyond.AnyCell, gas), other.Vacuum, figures)) return true;
        }
        return false;
    }

    static IntVec3? InsideCell(Building_Door door, Room room)
    {
        foreach (IntVec3 cell in GenAdj.CellsAdjacentCardinal(door))
        {
            if (cell.InBounds(door.Map) && cell.GetRoom(door.Map) == room) return cell;
        }
        return null;
    }

    /// <summary>The game's event for a door that has just been opened, by whoever it was.</summary>
    void Opened(Building_Door door)
    {
        if (warnings.Count == 0 || !warnings.Remove(door, out Warning warning) || !On) return;
        PhobosGasRulesDef rules = PhobosGasRulesDef.Current;
        if (Find.TickManager.TicksGame - warning.SinceTick < rules.flareUpWarningTicks) return;
        if (Gas(rules) is not { } gas || MapComponent_PhobosRoomGases.For(map) is not { } gases || warning.Inside.GetRoom(map) is not { } room) return;
        FlareUpFigures figures = rules.FlareUp;
        float spent = gases.Concentration(warning.Inside, gas);
        if (!FlareUpRule.Ready(spent, room.Temperature, figures) || !Rand.Chance(FlareUpRule.Chance(spent, figures))) return;

        float radius = FlareUpRule.Radius(room.CellCount, figures);
        int damage = FlareUpRule.Damage(spent, figures);
        // The burst burns the gas that fed it, so the same room cannot do it again at once.
        gases.Scale(room, gas, rules.flareUpLeaves);
        GenExplosion.DoExplosion(door.Position, map, radius, DamageDefOf.Flame, null, damage);
        if (!door.Position.Fogged(map))
            Messages.Message("PhobosFramework_FlareUp".Translate(), new TargetInfo(door.Position, map), MessageTypeDefOf.NegativeEvent);
        if (Seen.Wants("framework.flare-up", door))
            Seen.Note("framework.flare-up", door, "reach " + radius.ToString("0.0") + ", damage " + damage + ", " + (spent * 100f).ToString("0") + "% of the air used");
    }
}
