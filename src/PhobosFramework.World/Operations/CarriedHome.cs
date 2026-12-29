using System.Collections.Generic;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace Phobos.Framework.Operations;

/// <summary>
/// Raiders who got away carry home what they saw (Framework 0.709.0; FA22's new way "carried home by a raid's survivors", for FA16's prize, in
/// docs/development/faction-attacks.md). A group of another faction's people sent to attack one of the colony's homes ends with some of them never
/// lost in the fighting: they left, and their faction now knows that home, with what lay in store there and what stood built, as the game counted it
/// then. Kept by the knowledge kit, by <see cref="KnowledgeDefOf.PhobosFramework_WayCarriedHome"/>, sixty days; a later raid's word replaces it.
/// <para>A simplification [A]: who got away is the people the group ever had less those it lost to wounds, death or capture, so one who joined the
/// colony is counted as getting away; what they saw is the whole home's riches, not only what lay in their sight.</para>
/// <para>Since Framework 0.716.0 they also carry where the home's stores were: the largest of food and fuel and the richest
/// (<see cref="StorePlaceRule"/>), for a planned raid's aim (FA18, in Signals and Society's one aiming step).</para>
/// <para>It only learns: nothing here aims, sizes, times, adds or cancels a raid (src/AGENTS.md, the storyteller rule).</para>
/// <para>Cost: once per group of people ended on a map, a few comparisons, and the home's riches as the game already keeps them. Nothing per
/// tick.</para>
/// </summary>
public static class CarriedHome
{
    /// <summary>A group ended on a map: one sent to attack a home, with people who got away, carries word of that home to its faction.</summary>
    internal static void LordEnded(Lord lord, Map map)
    {
        if (lord.faction is not { IsPlayer: false } faction || !faction.def.humanlikeFaction || !ColonyHarms.Attacks(lord.LordJob)) return;
        if (Faction.OfPlayerSilentFail is not { } player || !faction.HostileTo(player)) return;
        if (lord.numPawnsEverGained - lord.numPawnsLostViolently <= 0) return;
        Told(faction, map);
    }

    /// <summary>
    /// A faction learns from its people on one of the colony's maps what stands there: from those who got home, or (Framework 0.1004.0; NR10 in docs/development/npc-radios.md) by radio from
    /// those still fighting. The same facts either way, by the same way of learning, so one told by radio is replaced by what survivors carry home later.
    /// </summary>
    public static void Told(Faction faction, Map map)
    {
        if (GameComponent_PhobosKnowledge.Current is not { } kit) return;
        // Framework 0.970.0 (WM2): and of any boat or silo with missiles there, at home or where they met her.
        KnownArms.CarriedHome(faction, map);
        if (!map.IsPlayerHome) return;
        int stored = (int)map.wealthWatcher.WealthItems, built = (int)map.wealthWatcher.WealthBuildings;
        // Framework 0.716.0 (FA18's aim): and where the stores were, and what they held.
        List<StorePlace> places = StorePlaceRule.Remember(Count(map));
        kit.Note(Known.Of(faction), Known.Of(map), KnowledgeDefOf.PhobosFramework_WayCarriedHome, Find.TickManager.TicksGame,
            detail: StorePlaceRule.Detail(stored, built, places));
        if (Seen.Wants("world.raid-carried-home", null))
            Seen.Note("world.raid-carried-home", null, faction.Name + ": " + stored + " stored, " + built + " built", values: new[] { new KeyValuePair<string, double>("stored", stored), new KeyValuePair<string, double>("built", built) });
    }

    /// <summary>The riches word carried home tells of, in silver: what lay in store and what stood built. 0 for a fact with no figures.</summary>
    public static float Riches(KnownFact fact) => StorePlaceRule.Riches(fact.detail);

    /// <summary>The stores word carried home tells of (Framework 0.716.0); none for word carried home before then.</summary>
    public static List<StorePlace> Stores(KnownFact fact) => StorePlaceRule.Places(fact.detail);

    /// <summary>
    /// The home's stores as raiders saw them (Framework 0.716.0): each stockpile and shelf group, whether it held food people eat or fuel (wood,
    /// chemfuel), the value of those, and of all it held. A simplification [A], as for the riches: they saw every store, not only those in their
    /// sight. Its cell is the middle one of its cells.
    /// </summary>
    static List<StoreCount> Count(Map map)
    {
        var counted = new List<StoreCount>();
        foreach (SlotGroup group in map.haulDestinationManager.AllGroupsListForReading)
        {
            List<IntVec3> cells = group.CellsList;
            if (cells.Count == 0) continue;
            bool food = false, fuel = false;
            float foodFuel = 0f, value = 0f;
            foreach (Thing thing in group.HeldThings)
            {
                float worth = thing.MarketValue * thing.stackCount;
                value += worth;
                if (thing.def.IsNutritionGivingIngestible && thing.def.ingestible.HumanEdible)
                {
                    food = true;
                    foodFuel += worth;
                }
                else if (thing.def == ThingDefOf.WoodLog || thing.def == ThingDefOf.Chemfuel)
                {
                    fuel = true;
                    foodFuel += worth;
                }
            }
            counted.Add(new StoreCount(map.cellIndices.CellToIndex(cells[cells.Count / 2]), food, fuel, foodFuel, value));
        }
        return counted;
    }
}
