using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Insides;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace Phobos.Framework.Rooms;

/// <summary>
/// Fills an open room for the round-trip run (Framework 0.878.0; rooms that close RL8 and SB6, "a full room"): some of the colony's own people
/// and an animal from its maps, one of them drafted, and a few goods, each there for what it could lose. An empty cabin holds only its own
/// walls and seats, so its round trips say nothing of the people and goods a player would lose. <b>Only ever called on the tools' copy of a
/// save</b> (<see cref="Runs.RunTrips"/>), which is never saved again.
/// </summary>
public static class RoomFill
{
    /// <summary>The people wanted aboard, those already there included [A]: enough for one drafted among several, in the smallest cabin.</summary>
    public const int People = 4;

    /// <summary>The largest animal brought in, by body size [A]: one that fits a cabin's aisle.</summary>
    const float LargestAnimal = 1f;

    /// <summary>Puts people and goods into the room, and says how many of each it now holds. No people: the run has nothing to prove.</summary>
    public static (int people, int goods) Fill(Map room)
    {
        List<IntVec3> free = room.AllCells.Where(cell => cell.Standable(room) && cell.GetEdifice(room) == null).ToList();
        int goods = PutGoods(room, free);
        // People from the other end, so they stand clear of the goods while there is floor for both.
        free.Reverse();
        int next = 0;
        foreach (Pawn pawn in Wanted(room))
        {
            if (free.Count == 0) break;
            if (pawn.carryTracker?.CarriedThing != null) pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out Thing _);
            InsidePassage.Move(pawn, room, free[next++ % free.Count], pawn);
        }
        // One of them drafted: closing takes everyone off the map, which undrafts them, and opening must draft them again.
        if (room.mapPawns.FreeColonistsSpawned.FirstOrDefault(static pawn => pawn.drafter != null && !pawn.Downed) is { } soldier) soldier.drafter.Drafted = true;
        return (room.mapPawns.FreeColonistsSpawnedCount, goods);
    }

    /// <summary>Who comes aboard: free colonists of the other maps, and one small animal of the colony's, none of whom would hold the room open (RL5).</summary>
    static List<Pawn> Wanted(Map room)
    {
        int more = People - room.mapPawns.FreeColonistsSpawnedCount;
        var wanted = new List<Pawn>();
        Pawn? animal = null;
        foreach (Map map in Find.Maps.Where(map => map != room))
        {
            foreach (Pawn pawn in map.mapPawns.FreeColonistsSpawned)
                if (wanted.Count < more && MayCome(pawn)) wanted.Add(pawn);
            animal ??= map.mapPawns.SpawnedColonyAnimals.FirstOrDefault(static pawn => pawn.BodySize <= LargestAnimal && MayCome(pawn));
        }
        if (animal != null) wanted.Add(animal);
        return wanted;
    }

    static bool MayCome(Pawn pawn) =>
        !pawn.Downed && !pawn.InMentalState && pawn.GetLord() == null && !RoomLedgers.GivingBirth(pawn) && Health.WorseningConditions.First(pawn) == null;

    /// <summary>
    /// The goods, one to a cell: a full stack, food that rots, a worn weapon of good quality, a forbidden stack, all on a stockpile; and beside
    /// it a packed stool (a thing holding a thing) marked to be hauled. The number put down.
    /// </summary>
    static int PutGoods(Map room, List<IntVec3> free)
    {
        var stock = new List<Thing>();
        Add(ThingDefOf.Steel, ThingDefOf.Steel.stackLimit);
        Add(ThingDefOf.MealSimple, 7);
        if (Add(DefDatabase<ThingDef>.GetNamedSilentFail("Gun_Revolver"), 1) is { } gun)
        {
            gun.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Excellent, ArtGenerationContext.Colony);
            gun.HitPoints = gun.MaxHitPoints / 2;
        }
        Thing? medicine = Add(ThingDefOf.MedicineIndustrial, 3);

        int put = 0;
        var cells = new List<IntVec3>();
        foreach (Thing thing in stock)
        {
            if (put >= free.Count) return put;
            if (!GenPlace.TryPlaceThing(thing, free[put], room, ThingPlaceMode.Direct)) continue;
            cells.Add(free[put++]);
        }
        medicine?.SetForbidden(true, warnOnFail: false);
        if (cells.Count > 0)
        {
            var zone = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, room.zoneManager);
            zone.settings.Priority = StoragePriority.Critical;
            room.zoneManager.RegisterZone(zone);
            foreach (IntVec3 cell in cells) zone.AddCell(cell);
        }
        if (put < free.Count && DefDatabase<ThingDef>.GetNamedSilentFail("Stool") is { Minifiable: true } stool)
        {
            MinifiedThing packed = ThingMaker.MakeThing(stool, stool.MadeFromStuff ? GenStuff.DefaultStuffFor(stool) : null).MakeMinified();
            if (GenPlace.TryPlaceThing(packed, free[put], room, ThingPlaceMode.Direct))
            {
                put++;
                room.designationManager.AddDesignation(new Designation(packed, DesignationDefOf.Haul));
            }
        }
        return put;

        Thing? Add(ThingDef? def, int count)
        {
            if (def == null) return null;
            Thing thing = ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
            thing.stackCount = count;
            stock.Add(thing);
            return thing;
        }
    }
}
