using System.Collections.Generic;
using Phobos.Framework.Rules;
using Phobos.Framework.Soil;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Farming;

/// <summary>What a soil test found, and when. In grams a square, but for the pH and the carbon (per cent).</summary>
public class SoilReading : IExposable
{
    public int tick;
    public float ph, carbon, nitrogen, phosphorus, potassium;

    public float Of(SoilNutrient nutrient) => nutrient switch
    {
        SoilNutrient.Nitrogen => nitrogen,
        SoilNutrient.Phosphorus => phosphorus,
        _ => potassium,
    };

    public void ExposeData()
    {
        Scribe_Values.Look(ref tick, "tick");
        Scribe_Values.Look(ref ph, "ph");
        Scribe_Values.Look(ref carbon, "carbon");
        Scribe_Values.Look(ref nitrogen, "nitrogen");
        Scribe_Values.Look(ref phosphorus, "phosphorus");
        Scribe_Values.Look(ref potassium, "potassium");
    }
}

/// <summary>One thing being spread over a field by hand, block by block, so it can be left and taken up again by anybody.</summary>
public class SpreadWork : IExposable
{
    public ThingDef? what;
    /// <summary>Grams on each square.</summary>
    public float grams;
    /// <summary>The blocks done (<see cref="FieldBlocks.Key"/>).</summary>
    public HashSet<int> done = new();
    /// <summary>When it was begun or last got further, in ticks.</summary>
    public int lastTick;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref what, "what");
        Scribe_Values.Look(ref grams, "grams");
        Scribe_Collections.Look(ref done, "done", LookMode.Value);
        Scribe_Values.Look(ref lastTick, "lastTick");
        if (Scribe.mode == LoadSaveMode.PostLoadInit) done ??= new HashSet<int>();
    }
}

/// <summary>A field in blocks of three squares by three, each spread from one spot. Derived from the zone's squares, never saved.</summary>
public sealed class FieldBlocks
{
    /// <summary>As far as a person throws lime from where they stand: one square all round them. Authored [A].</summary>
    const int Side = 3;

    public sealed class Block
    {
        public int Key;
        public IntVec3 Spot = IntVec3.Invalid;
        public int Squares;
    }

    public readonly List<Block> All = new();
    readonly Dictionary<int, Block> byKey = new();
    public readonly int Squares;

    public FieldBlocks(Zone zone, Map map)
    {
        List<IntVec3> cells = zone.Cells;
        Squares = cells.Count;
        foreach (IntVec3 cell in cells)
        {
            int key = Key(cell);
            if (!byKey.TryGetValue(key, out Block? block))
            {
                byKey[key] = block = new Block { Key = key };
                All.Add(block);
            }
            block.Squares++;
            if (!block.Spot.IsValid && cell.Standable(map)) block.Spot = cell;
        }
    }

    public static int Key(IntVec3 cell) => cell.z / Side * 1000 + cell.x / Side;

    public Block? At(IntVec3 cell) => byKey.TryGetValue(Key(cell), out Block? block) ? block : null;
}

/// <summary>
/// A field's soil and the player's orders for it (Farming 0.9.0; docs/development/farming-soil.md, "Field care"). Kept by the zone's mark in the map's paddocks.
/// The sums are D'thorga Framework's <see cref="SoilRule"/>; this holds them in the save and brings them up to now when somebody asks.
/// </summary>
public class FieldSoil : IExposable
{
    SoilState state = new();
    /// <summary>Where this field lies between its neighbours, -1 to 1: no two fields on a map are quite alike.</summary>
    float differs;
    int upTo;
    int squares;

    // ---- The player's orders ----
    public bool feed;
    public bool lime;
    public bool testNow;
    /// <summary>Keep the field mulched (Farming 0.14.0).</summary>
    public bool mulch;
    /// <summary>Goods not to be spread here.</summary>
    public List<ThingDef> barred = new();

    // ---- What has been done ----
    public SoilReading? reading;
    /// <summary>When lime was last spread over the whole field, in ticks; -1 for never.</summary>
    public int limedTick = -1;
    public SpreadWork? work;
    /// <summary>What is left in an opened sack of each goods, kilograms, so a small field does not waste a whole one.</summary>
    Dictionary<ThingDef, float> opened = new();

    // ---- Derived, never saved ----
    /// <summary>When the field is next looked at for work.</summary>
    public int nextLook;
    /// <summary>Somebody is out on the field with the goods in their hands until this tick, so the store being empty ends nothing.</summary>
    public int heldUntil;
    /// <summary>Goods the field wants and the colony has none of.</summary>
    public ThingDef? lacks;
    FieldBlocks? blocks;
    ThingDef? factorFor;
    int factorTick = -1;
    float factor = 1f;

    public FieldSoil()
    {
    }

    public FieldSoil(SoilSite found, float differs, int squares)
    {
        state = SoilState.Found(found);
        this.differs = differs;
        this.squares = squares;
        upTo = Find.TickManager.TicksGame;
    }

    public float Differs => differs;

    /// <summary>The soil as it is now. The zone may have grown since it was last asked; new ground comes as it was found.</summary>
    public SoilState Now(SoilSite site, int squaresNow)
    {
        int now = Find.TickManager.TicksGame;
        double days = (now - upTo) / (double)GenDate.TicksPerDay;
        // Steps of a day at most, as the rates follow the soil; a field left for years needs no more than a year of them.
        if (days > 0)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt((float)days), 1, GenDate.DaysPerYear);
            for (int i = 0; i < steps; i++) SoilRule.Pass(PhobosSoilRulesDef.Current.figures, site, state, days / steps);
            upTo = now;
        }
        if (squaresNow != squares)
        {
            SoilRule.Grow(site, state, squares, squaresNow);
            squares = squaresNow;
        }
        return state;
    }

    /// <summary>The soil changed at somebody's hand: what was worked out from it is asked afresh.</summary>
    public void Changed()
    {
        factorTick = -1;
        nextLook = 0;
    }

    /// <summary>What this crop's harvest is multiplied by, worked out at most once every few hours or when the soil is changed.</summary>
    public float FactorFor(ThingDef crop, System.Func<float> workOut)
    {
        int now = Find.TickManager.TicksGame;
        if (crop == factorFor && factorTick >= 0 && now - factorTick < GenDate.TicksPerHour) return factor;
        factor = workOut();
        factorFor = crop;
        factorTick = now;
        return factor;
    }

    public FieldBlocks BlocksOf(Zone zone, Map map)
    {
        if (blocks == null || blocks.Squares != zone.Cells.Count) blocks = new FieldBlocks(zone, map);
        return blocks;
    }

    public float Opened(ThingDef what) => opened.TryGetValue(what, out float kilograms) ? kilograms : 0f;

    public void SetOpened(ThingDef what, float kilograms)
    {
        if (kilograms <= 0.0001f) opened.Remove(what);
        else opened[what] = kilograms;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref state.ph, "ph");
        Scribe_Values.Look(ref state.carbon, "carbon");
        Scribe_Values.Look(ref state.pending, "pending");
        Scribe_Values.Look(ref state.slow, "slow");
        Scribe_Values.Look(ref state.nitrogen, "nitrogen");
        Scribe_Values.Look(ref state.phosphorus, "phosphorus");
        Scribe_Values.Look(ref state.potassium, "potassium");
        Scribe_Values.Look(ref state.nitrogenLeft, "nitrogenLeft");
        Scribe_Values.Look(ref state.phosphorusLeft, "phosphorusLeft");
        Scribe_Values.Look(ref state.potassiumLeft, "potassiumLeft");
        Scribe_Values.Look(ref state.cut, "cut");
        Scribe_Values.Look(ref state.tilled, "tilled");
        // Farming 0.14.0: the mulch on the ground, the carbon still in it and the nitrogen it holds.
        Scribe_Values.Look(ref state.cover, "cover");
        Scribe_Values.Look(ref state.coverCarbon, "coverCarbon");
        Scribe_Values.Look(ref state.held, "held");
        Scribe_Values.Look(ref differs, "differs");
        Scribe_Values.Look(ref upTo, "upTo");
        Scribe_Values.Look(ref squares, "squares");
        Scribe_Values.Look(ref feed, "feed");
        Scribe_Values.Look(ref lime, "lime");
        Scribe_Values.Look(ref testNow, "testNow");
        Scribe_Values.Look(ref mulch, "mulch");
        Scribe_Values.Look(ref limedTick, "limedTick", -1);
        Scribe_Collections.Look(ref barred, "barred", LookMode.Def);
        Scribe_Collections.Look(ref opened, "opened", LookMode.Def, LookMode.Value);
        Scribe_Deep.Look(ref reading, "reading");
        Scribe_Deep.Look(ref work, "work");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        barred ??= new List<ThingDef>();
        barred.RemoveAll(def => def == null);
        opened ??= new Dictionary<ThingDef, float>();
        if (work?.what == null) work = null;
    }
}
