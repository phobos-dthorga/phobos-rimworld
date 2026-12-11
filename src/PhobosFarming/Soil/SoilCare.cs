using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Soil;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace Phobos.Farming;

/// <summary>How deep the soil rules go. Saved by name: never rename one.</summary>
public enum SoilRules
{
    /// <summary>The game's own fertility and nothing more.</summary>
    Off,
    /// <summary>Care adds to a harvest; neglect takes nothing away.</summary>
    FieldCare,
}

/// <summary>
/// Field care (Farming 0.9.0; docs/development/farming-soil.md, SL3): the one place that knows which fields have a soil, what it gives a crop, what a harvest takes,
/// and what is to be spread or tested next. Buttons, the Soil tab, jobs and patches ask and tell it; none of them reckons anything itself.
/// </summary>
[StaticConstructorOnStartup]
public static class SoilCare
{
    /// <summary>How often a field is looked at for work, ticks.</summary>
    const int LookTicks = 500;
    /// <summary>A field being limed is tested again after this many days. Authored [A].</summary>
    public const int RetestDays = 15;
    /// <summary>Spreading that has got no further for this long is ended as it is: the last of it lies where nobody can get to. Authored [A].</summary>
    const int StuckTicks = 2 * GenDate.TicksPerDay;
    /// <summary>How much of a field must have its crop up before it is fed, so fertiliser is not washed out of bare ground. Authored [A].</summary>
    const float CropUpShare = 0.5f;
    /// <summary>What a crop in no class takes, grams in a kilogram of harvest: a watery vegetable (tomatoes, North Carolina State Extension AG-439-16).</summary>
    const float OtherNitrogen = 3f, OtherPhosphorus = 1f, OtherPotassium = 4f;

    static readonly Dictionary<ThingDef, SoilNeed> needs = new();

    static SoilCare() => SoilGoods.Laid += Laid;

    /// <summary>How many fields on a map have a soil reading taken within <see cref="FieldAdvice.ReadingDays"/>: what letters can carry of the fields (Farming 0.12.0, MA21),
    /// registered by <see cref="FarmingMod"/> at start-up.</summary>
    internal static int RecentReadings(Map map)
    {
        if (!On) return 0;
        int since = Find.TickManager.TicksGame - FieldAdvice.ReadingDays * GenDate.TicksPerDay, count = 0;
        foreach (Zone zone in map.zoneManager.AllZones)
            if (zone is Zone_Growing && Of(zone)?.reading is { } reading && reading.tick >= since) count++;
        return count;
    }

    static SoilFigures Figures => PhobosSoilRulesDef.Current.figures;

    public static bool On => FarmingMod.Settings.soilRules != SoilRules.Off;

    /// <summary>Whether this zone's soil is cared for: every paddock, and any other growing zone where the player has said so.</summary>
    public static bool Covers(Zone_Growing zone) => On && zone.Cells.Count > 0 && (FarmingMod.Settings.soilEverywhere || Paddocks.IsPaddock(zone));

    /// <summary>The soil of a field, made as the land was found the first time it is asked for; null for a zone the rules do not cover.</summary>
    public static FieldSoil? Of(Zone? zone)
    {
        if (zone is not Zone_Growing growing || growing.Map is not { } map || !Covers(growing)) return null;
        return Make(map.GetComponent<MapComponent_PhobosPaddocks>().Ensure(growing), growing, map);
    }

    static FieldSoil Make(PaddockState state, Zone_Growing growing, Map map)
    {
        if (state.soil != null) return state.soil;
        IntVec3 first = growing.Cells[0];
        float differs = Rand.ValueSeeded(Gen.HashCombineInt(Gen.HashCombineInt(map.Tile.GetHashCode(), first.x / 25), first.z / 25)) * 2f - 1f;
        return state.soil = new FieldSoil(Land(map, differs), differs, growing.Cells.Count);
    }

    /// <summary>Whether a field may be mulched (Farming 0.14.0): every field the soil rules cover, and with the rules off every growing zone, as the owner asked
    /// (12 Dec 2026: mulch is for "regular farming without our soil layers" too).</summary>
    public static bool Mulches(Zone_Growing zone) => zone.Cells.Count > 0 && (On ? Covers(zone) : true);

    /// <summary>
    /// A field's record for anything the player may order on it: the soil itself while the rules are on, and with them off a record that only its mulch is read
    /// from. With the rules off one is made only when asked to (<paramref name="make"/>, an order), so a zone nobody mulched keeps nothing.
    /// </summary>
    public static FieldSoil? Field(Zone? zone, bool make = false)
    {
        if (zone is not Zone_Growing growing || growing.Map is not { } map || !Mulches(growing)) return null;
        if (On) return Of(growing);
        MapComponent_PhobosPaddocks paddocks = map.GetComponent<MapComponent_PhobosPaddocks>();
        if (paddocks.For(growing) is { soil: { } soil }) return soil;
        return make ? Make(paddocks.Ensure(growing), growing, map) : null;
    }

    /// <summary>The record of the field under one square, and its zone.</summary>
    public static FieldSoil? At(Map? map, IntVec3 cell, out Zone_Growing? zone)
    {
        zone = null;
        if (map == null || !cell.InBounds(map)) return null;
        zone = map.zoneManager.ZoneAt(cell) as Zone_Growing;
        return zone == null ? null : Field(zone);
    }

    // ---- The land ----

    static Map? landMap;
    static double landRain, landWarmth;
    static bool landSweet;

    /// <summary>The land a field was made on: the world map's rain and warmth there, and whether limestone lies under it.</summary>
    static SoilSite Land(Map map, float differs)
    {
        if (map != landMap)
        {
            landRain = map.TileInfo.rainfall;
            landWarmth = map.TileInfo.temperature;
            landSweet = map.Tile.Valid && Find.World.NaturalRockTypesIn(map.Tile).Any(rock => PhobosSoilRulesDef.Current.sweetRocks.Contains(rock.defName));
            landMap = map;
        }
        return SoilRule.Site(Figures, landRain, landWarmth, landSweet, differs);
    }

    public static SoilSite SiteOf(Zone_Growing zone, FieldSoil soil) => Land(zone.Map, soil.Differs);

    public static SoilState Now(Zone_Growing zone, FieldSoil soil) => soil.Now(SiteOf(zone, soil), zone.Cells.Count);

    // ---- The crop ----

    /// <summary>What this crop wants under each square, from the weight of its harvest and what its class says is in it.</summary>
    public static SoilNeed NeedOf(ThingDef crop)
    {
        if (needs.TryGetValue(crop, out SoilNeed need)) return need;
        double kilograms = crop.plant?.harvestedThingDef is { } product ? Mathf.Max(0f, crop.plant.harvestYield) * product.BaseMass : 0;
        PhobosCropClassDef? kind = Crops.ClassOf(crop);
        need = kind == null ? SoilRule.Need(Figures, kilograms, OtherNitrogen, OtherPhosphorus, OtherPotassium, legume: false)
            : SoilRule.Need(Figures, kilograms, kind.nitrogen, kind.phosphorus, kind.potassium, kind.legume);
        needs[crop] = need;
        return need;
    }

    public static SoilShares SharesOf(Zone_Growing zone, FieldSoil soil, ThingDef crop) =>
        SoilRule.Shares(Figures, SiteOf(zone, soil), Now(zone, soil), NeedOf(crop));

    /// <summary>What a plant's harvest is multiplied by: 1 where nothing is cared for, never less.</summary>
    public static float FactorFor(Plant plant)
    {
        if (!plant.sown || !plant.Spawned || At(plant.Map, plant.Position, out Zone_Growing? zone) is not { } soil) return 1f;
        // With the rules off only a mulch counts, at its plain share (Farming 0.14.0).
        if (!On) return soil.FactorFor(plant.def, () => (float)SoilRule.PlainFactor(Figures, Now(zone!, soil)));
        // Farming 0.12.0 (MA21): a season's advice by post from a town on rich land.
        return soil.FactorFor(plant.def, () => (float)SharesOf(zone!, soil, plant.def).Factor) * (1f + FieldAdvice.Help(plant.Map));
    }

    /// <summary>Whether a harvest from this plant is more for its field's mulch, for the note that says it was seen (Farming 0.14.0).</summary>
    static void NoteMulchedHarvest(Plant plant, Zone_Growing zone, FieldSoil soil)
    {
        if (!Seen.Wants("farming.mulch-harvest", null, On ? "field care" : "plain")) return;
        double share = SoilRule.CoverShare(Figures, Now(zone, soil));
        if (share <= 0.01 || !Seen.On) return;
        Seen.Note("farming.mulch-harvest", null, zone.label + ", cover " + share.ToString("P0") + ", " + FactorFor(plant).ToString("0.00") + " times the harvest",
            On ? "field care" : "plain", new[] { new KeyValuePair<string, double>("factor", FactorFor(plant)) });
    }

    /// <summary>A ripe plant is being harvested, by hand or machine: it has used what lay under it.</summary>
    public static void Harvested(Plant plant)
    {
        if (!plant.sown || !plant.Spawned || At(plant.Map, plant.Position, out Zone_Growing? zone) is not { } soil || !plant.CanYieldNow()) return;
        NoteMulchedHarvest(plant, zone!, soil);
        if (!On) return;
        if (Seen.Wants("farming.soil-harvest", null, plant.def.defName) && FactorFor(plant) is > 1.02f and var factor)
            Seen.Note("farming.soil-harvest", null, zone!.label + ", " + factor.ToString("0.00") + " times the harvest", plant.def.defName);
        SoilRule.Cut(Figures, Now(zone!, soil), NeedOf(plant.def), zone!.Cells.Count);
    }

    /// <summary>A machine has worked most of a field with its plough or cultivator.</summary>
    public static void Tilled(Zone_Growing zone, bool deeply)
    {
        if (Of(zone) is not { } soil) return;
        SoilRule.Till(Figures, Now(zone, soil), deeply);
        soil.Changed();
    }

    /// <summary>Another mod's own work laid something on a square.</summary>
    static void Laid(Map map, IntVec3 cell, ThingDef what, double kilograms)
    {
        if (At(map, cell, out Zone_Growing? zone) is not { } soil || SoilGoods.Of(what) is not { } good) return;
        SoilRule.Spread(Figures, Now(zone!, soil), good, kilograms * 1000 / zone!.Cells.Count);
        soil.Changed();
    }

    // ---- Orders (the buttons and the Soil tab call these) ----

    public static void SetFeed(Zone_Growing zone, bool on)
    {
        if (Of(zone) is not { } soil) return;
        soil.feed = on;
        if (!on && soil.work is { } work && SoilGoods.Of(work.what) is { Feeds: true }) soil.work = null;
        soil.Changed();
    }

    public static void SetLime(Zone_Growing zone, bool on)
    {
        if (Of(zone) is not { } soil) return;
        soil.lime = on;
        if (!on && soil.work is { } work && SoilGoods.Of(work.what) is { Sweetens: true }) soil.work = null;
        soil.Changed();
    }

    /// <summary>Keep this field mulched, or stop (Farming 0.14.0). The order makes the field's record where the soil rules are off.</summary>
    public static void SetMulch(Zone_Growing zone, bool on)
    {
        if (Field(zone, make: on) is not { } soil) return;
        soil.mulch = on;
        if (!on && soil.work is { } work && SoilGoods.Of(work.what) is { Covers: true }) soil.work = null;
        soil.Changed();
    }

    /// <summary>How much of a full cover lies on a field, 0 to 1; 0 for a field with no record.</summary>
    public static float CoverOn(Zone_Growing zone) => Field(zone) is { } soil ? (float)SoilRule.CoverShare(Figures, Now(zone, soil)) : 0f;

    /// <summary>What a full cover adds to a harvest on this field, as a share: the plain share with the rules off, its dry-land share with them on.</summary>
    public static float CoverAdds(Zone_Growing zone)
    {
        if (!On) return (float)Figures.coverPlainAdds;
        return Field(zone) is { } soil ? (float)(Figures.coverDryAdds * SoilRule.Dryness(Figures, SiteOf(zone, soil))) : 0f;
    }

    public static void SetTestNow(Zone_Growing zone, bool on)
    {
        if (Of(zone) is { } soil) soil.testNow = on;
    }

    public static void SetBarred(Zone_Growing zone, ThingDef what, bool barred)
    {
        if (Of(zone) is not { } soil) return;
        soil.barred.Remove(what);
        if (barred) soil.barred.Add(what);
        if (barred && soil.work?.what == what) soil.work = null;
        soil.Changed();
    }

    // ---- The work ----

    /// <summary>What is being spread on this field, or is to be: looked at afresh now and then, and left alone while it is under way.</summary>
    public static SpreadWork? WorkOn(Zone_Growing zone, FieldSoil soil)
    {
        int now = Find.TickManager.TicksGame;
        if (now < soil.nextLook) return soil.work;
        soil.nextLook = now + LookTicks;
        soil.lacks = null;
        if (soil.work is { what: { } under } doing)
        {
            // Lime or food begun before the soil rules were switched off is left as it is (Farming 0.14.0).
            if (!On && SoilGoods.Of(under) is not { Covers: true }) return soil.work = null;
            if (now < soil.heldUntil) return doing;
            if (now - doing.lastTick > StuckTicks)
            {
                Finish(soil, doing);
                return null;
            }
            return Has(zone.Map, soil, under) ? doing : soil.work = null;
        }
        bool lime = On && soil.lime, feed = On && soil.feed;
        if (!feed && !lime && !soil.mulch) return null;
        SoilState state = Now(zone, soil);
        // Lime by the test alone: the last one found the field sour, and it has had none since.
        if (lime && soil.reading is { } reading && reading.tick > soil.limedTick && reading.ph < Figures.goodFromPh
            && Choose(zone, soil, good => SoilRule.LimeWanted(Figures, state, good)) is { } sweeten) return soil.work = sweeten;
        if (feed && zone.GetPlantDefToGrow() is { } crop && CropUp(zone, crop))
        {
            SoilNeed need = NeedOf(crop);
            if (Choose(zone, soil, good => SoilRule.FeedWanted(Figures, state, need, good)) is { } food) return soil.work = food;
        }
        // Mulch last (Farming 0.14.0): it keeps, and lime and food act on this crop.
        if (soil.mulch && Choose(zone, soil, good => SoilRule.CoverWanted(Figures, state, good)) is { } cover) return soil.work = cover;
        return null;
    }

    static SpreadWork? Choose(Zone_Growing zone, FieldSoil soil, System.Func<SoilGood, double> grams)
    {
        foreach (ThingDef what in SoilGoods.ByHand)
        {
            if (soil.barred.Contains(what) || grams(SoilGoods.Of(what)!) is not (> 0 and var wanted)) continue;
            if (Has(zone.Map, soil, what)) return new SpreadWork { what = what, grams = (float)wanted, lastTick = Find.TickManager.TicksGame };
            soil.lacks ??= what;
        }
        return null;
    }

    static bool Has(Map map, FieldSoil soil, ThingDef what) => soil.Opened(what) > 0f || map.listerThings.ThingsOfDef(what).Count > 0;

    static bool CropUp(Zone_Growing zone, ThingDef crop)
    {
        int up = 0, wanted = Mathf.CeilToInt(zone.Cells.Count * CropUpShare);
        foreach (IntVec3 cell in zone.Cells)
        {
            if (cell.GetPlant(zone.Map)?.def == crop && ++up >= wanted) return true;
        }
        return false;
    }

    /// <summary>The blocks still to be spread that somebody can stand in.</summary>
    public static IEnumerable<FieldBlocks.Block> Left(Zone_Growing zone, FieldSoil soil, SpreadWork work) =>
        soil.BlocksOf(zone, zone.Map).All.Where(block => block.Spot.IsValid && !work.done.Contains(block.Key));

    public static float KilogramsFor(FieldBlocks.Block block, SpreadWork work) => block.Squares * work.grams / 1000f;

    /// <summary>Whole units to open for this weight, beside what is open already. A hair less than a unit is not worth opening another for.</summary>
    public static int UnitsFor(float kilograms, float opened, ThingDef what) =>
        Mathf.Max(0, Mathf.CeilToInt((kilograms - opened) / Mathf.Max(what.BaseMass, 0.001f) - 0.001f));

    /// <summary>Somebody has spread one block. What they carry is used up by whole units, the rest of the last one staying opened at the field. False when there was not
    /// enough, and nothing was spread.</summary>
    public static bool SpreadBlock(Pawn pawn, Zone_Growing zone, FieldSoil soil, SpreadWork work, FieldBlocks.Block block)
    {
        ThingDef what = work.what!;
        if (SoilGoods.Of(what) is not { } good || work.done.Contains(block.Key)) return false;
        float wanted = KilogramsFor(block, work), there = soil.Opened(what);
        int units = UnitsFor(wanted, there, what);
        Thing? carried = pawn.carryTracker.CarriedThing;
        if (units > 0)
        {
            if (carried?.def != what || carried.stackCount < units) return false;
            carried.SplitOff(units).Destroy();
        }
        soil.SetOpened(what, there + units * what.BaseMass - wanted);
        SoilRule.Spread(Figures, Now(zone, soil), good, (double)work.grams * block.Squares / zone.Cells.Count);
        work.done.Add(block.Key);
        work.lastTick = Find.TickManager.TicksGame;
        if (!Left(zone, soil, work).Any())
        {
            if (Seen.Wants("farming.soil-spread", pawn, what.defName)) Seen.Note("farming.soil-spread", pawn, zone.label + ", " + work.done.Count + " blocks", what.defName);
            Finish(soil, work);
        }
        return true;
    }

    static void Finish(FieldSoil soil, SpreadWork work)
    {
        soil.work = null;
        if (SoilGoods.Of(work.what) is { Sweetens: true }) soil.limedTick = Find.TickManager.TicksGame;
        soil.Changed();
    }

    /// <summary>How much of the work under way is done, 0 to 1.</summary>
    public static float DoneShare(Zone_Growing zone, FieldSoil soil, SpreadWork work)
    {
        int all = soil.BlocksOf(zone, zone.Map).All.Count;
        return all == 0 ? 1f : Mathf.Clamp01((float)work.done.Count / all);
    }

    // ---- The test ----

    public static bool WantsTest(FieldSoil soil) => On && (soil.testNow
        || (soil.lime && (soil.reading == null || Find.TickManager.TicksGame - soil.reading.tick > RetestDays * GenDate.TicksPerDay)));

    /// <summary>Somebody has tested the field: what they found is written down and said.</summary>
    public static void Tested(Pawn pawn, Zone_Growing zone, FieldSoil soil)
    {
        SoilState state = Now(zone, soil);
        soil.reading = new SoilReading
        {
            tick = Find.TickManager.TicksGame,
            ph = (float)state.ph,
            carbon = (float)state.carbon,
            nitrogen = (float)state.All(SoilNutrient.Nitrogen),
            phosphorus = (float)state.All(SoilNutrient.Phosphorus),
            potassium = (float)state.All(SoilNutrient.Potassium),
        };
        soil.testNow = false;
        soil.nextLook = 0;
        if (Seen.Wants("farming.soil-tested", pawn)) Seen.Note("farming.soil-tested", pawn, zone.label + ", pH " + soil.reading.ph.ToString("0.0"));
        Messages.Message("PhobosFarming_SoilTested".Translate(pawn.LabelShort.Named("PAWN"), zone.label.Named("ZONE"), SoilWords.Acidity(soil.reading.ph).Named("ACIDITY"),
            soil.reading.ph.ToString("0.0").Named("PH")).Resolve(), new TargetInfo(zone.Cells[0], zone.Map), MessageTypeDefOf.TaskCompletion, historical: false);
        // Farming 0.10.0: and in the next report from a home that writes them.
        if (Framework.Mail.PhobosReports.Wants(zone.Map.Parent))
            Framework.Mail.PhobosReports.Post(zone.Map.Parent, "soil:" + zone.ID, "PhobosFarming_NewsTested".Translate(pawn.LabelShort.Named("PAWN"), zone.label.Named("ZONE"),
                SoilWords.Acidity(soil.reading.ph).Named("ACIDITY"), soil.reading.ph.ToString("0.0").Named("PH")).Resolve());
    }
}
