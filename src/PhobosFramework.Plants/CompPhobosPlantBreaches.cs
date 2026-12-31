using System;
using System.Collections.Generic;
using System.Text;
using Phobos.Framework.Environment;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>Lets a plant's holed stores leak, burn and burst (<see cref="CompPhobosPlantBreaches"/>). The building must have a plant.</summary>
public class CompProperties_PhobosPlantBreaches : CompProperties
{
    public CompProperties_PhobosPlantBreaches() => compClass = typeof(CompPhobosPlantBreaches);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant is not { } plant) yield return parentDef.defName + ": CompProperties_PhobosPlantBreaches is on a building with no plant";
        else if (!plant.plant.vessels.Exists(vessel => vessel.breach != null)) yield return parentDef.defName + ": CompProperties_PhobosPlantBreaches is on a building whose plant has no store with breach figures";
        if (!parentDef.useHitPoints) yield return parentDef.defName + ": CompProperties_PhobosPlantBreaches is on a building with no hit points, which is never holed";
    }
}

/// <summary>
/// A holed store's leak, fire and burst (Framework 0.742.0; docs/development/tank-farm.md, TF4; the owner's card of 17 Dec 2026: tanks always leak and burn,
/// with no setting, an exception noted in AGENTS.md). Below a share of its hit points a store with breach figures (<see cref="BreachSpec"/>) loses what it
/// holds at the rate <see cref="StoreBreachRule"/> works out: a fuel tank spills it as the game's own fuel puddles, which can catch; a cold sphere vents it,
/// and fires near it grow fiercer. Destroyed with something in it, a fuel tank bursts into flame as far as what it held, and a cold sphere lets all it held go
/// at once. Every figure comes from what it holds and how badly it is holed, never from dice. A comp beside the building's plant, looked at as often; it
/// costs one sum a look while the building is whole.
/// </summary>
public sealed class CompPhobosPlantBreaches : ThingComp, ISteadyLook
{
    /// <summary>How long a store left unlooked at leaks for at most, hours, as the plant itself is worked out.</summary>
    const double MostHours = 1;

    /// <summary>The building's plant: a sibling comp, found when it is set down, so not saved.</summary>
    CompPhobosPlant? comp;
    /// <summary>What each vessel leaks now, kilograms an hour: worked out again at each look, so not saved.</summary>
    double[] rates = Array.Empty<double>();
    /// <summary>Whether an absorber took in all of each vessel's leak at the last look: worked out again at each, so not saved.</summary>
    bool[] caught = Array.Empty<bool>();
    /// <summary>Kilograms spilt that have not yet made a whole puddle, and how many puddles it has made, which says where the next goes.</summary>
    double owed;
    int puddles;
    int lookedTick = -1;

    /// <summary>What a vessel leaks now, kilograms an hour, as the last look found.</summary>
    public double Rate(int vessel) => vessel < rates.Length ? rates[vessel] : 0;

    /// <summary>Whether any of its stores leaks now.</summary>
    public bool Leaking
    {
        get
        {
            for (int i = 0; i < rates.Length; i++)
            {
                if (rates[i] > 0) return true;
            }
            return false;
        }
    }

    /// <summary>How full the fullest of its stores that can be holed is, 0 to 1 (Framework 0.994.0, SA13).</summary>
    public double Fullest
    {
        get
        {
            double most = 0;
            if (comp?.Run is not { } plant) return most;
            foreach (VesselSpec vessel in plant.Spec.vessels)
            {
                if (vessel.breach != null) most = Math.Max(most, PlantReading.Full(plant.VesselOf(vessel.key)));
            }
            return most;
        }
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        comp = parent.GetComp<CompPhobosPlant>();
        if (lookedTick < 0 || !respawningAfterLoad) lookedTick = Find.TickManager.TicksGame;
        MapRegistry<ISteadyLook>.Add(parent.Map, this);
        MapRegistry<CompPhobosPlantBreaches>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<ISteadyLook>.Remove(map, this);
        MapRegistry<CompPhobosPlantBreaches>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    public void SteadyLook()
    {
        int now = Find.TickManager.TicksGame;
        double hours = ElapsedRule.Hours(now, lookedTick, MostHours);
        lookedTick = now;
        if (parent.Spawned && comp?.Run is { } plant) Look(plant, hours);
    }

    /// <summary>Destroyed, not taken down: it bursts or splits (<see cref="Destroyed"/>), as the game's own explosives go off in theirs.</summary>
    public override void PostDestroy(DestroyMode mode, Map previousMap)
    {
        base.PostDestroy(mode, previousMap);
        if (mode == DestroyMode.KillFinalize) Destroyed(previousMap);
    }

    public override string CompInspectStringExtra()
    {
        var text = new StringBuilder();
        foreach (string line in Lines()) text.AppendLine(line);
        // Framework 0.848.0 (slice fossor-s4): a bund closed round a fuel tank says so, as the place to look before a fire.
        if (SpillsLiquid && Bunded()) text.AppendLine("PhobosPlant_Bunded".Translate());
        return text.ToString().TrimEndNewlines();
    }

    ThingWithComps Parent => parent;

    /// <summary>The share of its hit points the building has; a building that has none is never holed.</summary>
    double HitPointShare => Parent.def.useHitPoints && Parent.MaxHitPoints > 0 ? Parent.HitPoints / (double)Parent.MaxHitPoints : 1;

    /// <summary>At each look: each holed store loses what these hours let out, and spills or vents it.</summary>
    public void Look(PlantRun plant, double hours)
    {
        List<VesselSpec> vessels = plant.Spec.vessels;
        if (rates.Length != vessels.Count) (rates, caught) = (new double[vessels.Count], new bool[vessels.Count]);
        double share = HitPointShare;
        for (int v = 0; v < vessels.Count; v++)
        {
            // What has gone too cold to run (asphalt) stays in, holed or not.
            rates[v] = vessels[v].breach == null || comp!.NotFlowing(vessels[v].key) != null ? 0 : plant.LeakRate(v, share);
            if (rates[v] <= 0 || hours <= 0) continue;
            BreachSpec breach = vessels[v].breach!;
            // Only what feeds fires does (Framework 0.858.0): oxygen, not ammonia.
            double feeding = plant.FeedsFires(v) * rates[v];
            double toxic = ToxicRelease.CellsOf(plant, v, rates[v] * hours);
            // What an absorber on the same pipe takes in never reaches the air (Framework 0.1055.0, HM161).
            double caught = toxic > 0 ? LeakCatchers(plant, v, rates[v] * hours) : 0;
            toxic *= 1 - caught;
            double lost = plant.Drain(v, rates[v] * hours);
            this.caught[v] = caught > 0.99;
            // Ammonia poisons the air round it (Framework 0.859.0).
            ToxicRelease.Let(Parent, Parent.Map, toxic, atOnce: false);
            if (breach.kind == BreachKind.Spills) Spill(breach, lost);
            else if (feeding > 0) Feed(StoreBreachRule.FireRadius(feeding, breach), StoreBreachRule.FireGrowth(feeding, hours, breach));
            string kind = breach.kind == BreachKind.Spills ? "spills" : plant.LeaksBySeals(v, share) ? "seals" : "vents";
            // Seen in play (row 2642): a holed store leaking, with its rate.
            if (Seen.Wants("framework.tank-leak", Parent, kind))
                Seen.Note("framework.tank-leak", Parent, Parent.def.defName, kind, new[] { new KeyValuePair<string, double>("kgPerHour", rates[v]) });
        }
    }

    /// <summary>The share of a leak the catchers on its pipe take in, by weight.</summary>
    double LeakCatchers(PlantRun plant, int vessel, double kilograms)
    {
        double held = plant.Held(vessel);
        if (held <= 0 || kilograms <= 0) return 0;
        double took = 0;
        ProcessVessel store = plant.Plant.Vessels[vessel];
        for (int i = 0; i < store.Moles.Length; i++)
        {
            if (store.Moles[i] > 0) took += CompPhobosLeakCatcher.Catch(comp!, plant.Spec.vessels[vessel].key, plant.Spec.substances[i], store.Substances[i].Kilograms(store.Moles[i]) / held * kilograms);
        }
        return Math.Clamp(took / kilograms, 0, 1);
    }

    /// <summary>Puddles round the building's foot, one cell after the next, so a long leak spreads along its side.</summary>
    void Spill(BreachSpec breach, double kilograms)
    {
        owed += kilograms;
        int count = StoreBreachRule.Puddles(owed, breach.kilogramsPerPuddle, out owed);
        if (count <= 0 || !Parent.Spawned || DefDatabase<ThingDef>.GetNamedSilentFail(breach.spill) is not { } filth) return;
        var cells = new List<IntVec3>(GenAdj.CellsAdjacent8Way(Parent));
        if (cells.Count == 0) return;
        Map map = Parent.Map;
        for (int made = 0; made < count; made++)
        {
            // A cell that takes no filth (a wall, water) is passed over for the next.
            for (int tried = 0; tried < cells.Count; tried++)
            {
                IntVec3 cell = cells[puddles % cells.Count];
                puddles = (puddles + 1) % PuddleRound;
                if (cell.InBounds(map) && FilthMaker.TryMakeFilth(cell, map, filth)) break;
            }
        }
    }

    /// <summary>Every fire within this many cells of the building grows by this much, up to the biggest a fire is.</summary>
    int Feed(double radius, double growth)
    {
        if (!Parent.Spawned || radius <= 0 || growth <= 0) return 0;
        return Feed(Parent.Map, Parent.OccupiedRect().CenterCell, radius, growth);
    }

    static int Feed(Map map, IntVec3 centre, double radius, double growth)
    {
        int grown = 0;
        float reach = (float)(radius * radius);
        List<Thing> fires = map.listerThings.ThingsOfDef(ThingDefOf.Fire);
        for (int i = 0; i < fires.Count; i++)
        {
            if (fires[i] is not Fire fire || fire.Position.DistanceToSquared(centre) > reach || fire.fireSize >= Fire.MaxFireSize) continue;
            fire.fireSize = Math.Min(Fire.MaxFireSize, fire.fireSize + (float)growth);
            grown++;
        }
        return grown;
    }

    /// <summary>
    /// The building was destroyed (not taken down): a fuel tank holding fuel bursts into flame, its spill laid on every cell the flame reaches, and a cold
    /// sphere lets all it held go at once, as fiercely as an hour's venting of it all.
    /// </summary>
    public void Destroyed(Map map)
    {
        if (comp?.Run is not { } plant || map == null) return;
        IntVec3 centre = Parent.OccupiedRect().CenterCell;
        List<VesselSpec> vessels = plant.Spec.vessels;
        for (int v = 0; v < vessels.Count; v++)
        {
            if (vessels[v].breach is not { } breach) continue;
            double held = plant.Held(v);
            if (held <= PipeNetRule.Dregs) continue;
            string what = Holding(plant, v);
            double feeding = plant.FeedsFires(v) * held, toxic = ToxicRelease.CellsOf(plant, v, held);
            plant.Drain(v, held);
            if (breach.kind == BreachKind.Spills)
            {
                double radius = StoreBreachRule.BurstRadius(held, breach);
                if (radius <= TankBurstLeast) continue;
                ThingDef? filth = DefDatabase<ThingDef>.GetNamedSilentFail(breach.spill);
                // Framework 0.848.0 (slice fossor-s4): a bund closed round it holds the burning pool, as a real bund is built to: the flame and its
                // spill reach only the ground inside it, as far as they would have reached anyway. A dry store's dust is not a pool, and is not held.
                List<IntVec3>? pool = breach.dry ? null : HeldCells(map, centre, radius);
                GenExplosion.DoExplosion(centre, map, (float)radius, DamageDefOf.Flame, null, preExplosionSpawnThingDef: filth, preExplosionSpawnChance: filth == null ? 0f : 1f,
                    overrideCells: pool);
                Tell((pool != null ? "PhobosPlant_TankBurstHeld" : "PhobosPlant_TankBurst").Translate(Parent.LabelShort.Named("BUILDING"), what.Named("GOOD")), centre, map);
                // Seen in play (row 2947): a bund held a burst tank's pool, with how many cells it kept to.
                if (pool != null && Seen.Wants("framework.bund-held", Parent))
                    Seen.Note("framework.bund-held", Parent, Parent.def.defName, null, new[] { new KeyValuePair<string, double>("cells", pool.Count), new KeyValuePair<string, double>("radius", radius) });
                // Seen in play (row 2643, part "burst"): a fuel tank destroyed with fuel in it, with how much and how far.
                if (Seen.Wants("framework.tank-burst", Parent))
                    Seen.Note("framework.tank-burst", Parent, Parent.def.defName, null, new[] { new KeyValuePair<string, double>("kg", held), new KeyValuePair<string, double>("radius", radius) });
            }
            else
            {
                int grown = feeding > 0 ? Feed(map, centre, StoreBreachRule.FireRadius(feeding, breach), StoreBreachRule.FireGrowth(feeding, 1, breach)) : 0;
                ToxicRelease.Let(Parent, map, toxic, atOnce: true);
                Tell((toxic > 0 ? "PhobosPlant_SphereSplitToxic" : feeding > 0 ? "PhobosPlant_SphereSplit" : "PhobosPlant_SphereSplitPlain").Translate(Parent.LabelShort.Named("BUILDING"), what.Named("GOOD")), centre, map);
                // Seen in play (row 2643, part "split"): a cold sphere destroyed with oxygen in it, and how many fires it fed.
                if (Seen.Wants("framework.tank-split", Parent))
                    Seen.Note("framework.tank-split", Parent, Parent.def.defName, null, new[] { new KeyValuePair<string, double>("kg", held), new KeyValuePair<string, double>("fires", grown) });
            }
        }
    }

    /// <summary>The cells a burst reaches inside a bund closed round the building, or null when none holds it: those within its radius of the middle.</summary>
    List<IntVec3>? HeldCells(Map map, IntVec3 centre, double radius)
    {
        if (!Earthworks.Held(Parent.OccupiedRect(), map, out List<IntVec3> inside)) return null;
        float reach = (float)(radius * radius);
        var cells = new List<IntVec3>(inside.Count);
        foreach (IntVec3 cell in inside)
        {
            if (cell.DistanceToSquared(centre) <= reach) cells.Add(cell);
        }
        return cells.Count > 0 ? cells : null;
    }

    /// <summary>How long a look at its bund stands, in ticks: banks are dug and knocked down over hours, not ticks.</summary>
    const int BundLookTicks = 2500;
    // Whether a bund closes round it, as the last look found, and when that was: worked out again after BundLookTicks, so not saved.
    bool bunded;
    int bundLookedTick = -BundLookTicks;

    /// <summary>Whether a bund closes round it now: the inspect line's, looked at no more than once an in-game hour.</summary>
    bool Bunded()
    {
        int now = Find.TickManager.TicksGame;
        if (now - bundLookedTick < BundLookTicks) return bunded;
        bundLookedTick = now;
        return bunded = Parent.Spawned && Earthworks.Held(Parent.OccupiedRect(), Parent.Map, out _);
    }

    /// <summary>Whether any store of it spills a liquid a bund would hold (not dust).</summary>
    bool SpillsLiquid => comp?.Run is { } plant && plant.Spec.vessels.Exists(v => v.breach is { kind: BreachKind.Spills, dry: false });

    /// <summary>A burst smaller than this, cells, is no burst: a few kilograms left in the bottom.</summary>
    const double TankBurstLeast = 0.5;
    /// <summary>Where the puddle count starts again: any number every footprint's ring divides, so the next puddle goes where it would have.</summary>
    const int PuddleRound = 720720;

    void Tell(string text, IntVec3 centre, Map map)
    {
        if (Parent.Faction == Faction.OfPlayer) Messages.Message(text, new TargetInfo(centre, map), MessageTypeDefOf.NegativeEvent);
    }

    /// <summary>What a store holds, in words: the good its hatch is for (rocket kerosene, chemfuel), else what most of it is.</summary>
    string Holding(PlantRun plant, int vessel)
    {
        string key = plant.Spec.vessels[vessel].key;
        foreach (PlantHatch hatch in comp!.Hatches)
        {
            if (hatch.vessel != key) continue;
            int heldFor = comp.HeldFor(hatch);
            if (heldFor >= 0) return hatch.goods[heldFor].thing!.label;
        }
        ProcessVessel store = plant.Plant.Vessels[vessel];
        int most = 0;
        for (int i = 1; i < store.Moles.Length; i++)
        {
            if (store.Moles[i] > store.Moles[most]) most = i;
        }
        return DefDatabase<PhobosSubstanceDef>.GetNamedSilentFail(plant.Spec.substances[most])?.label ?? plant.Spec.vessels[vessel].label;
    }

    /// <summary>Each leaking store's line for the building's inspect text and the alert: how fast, and what it means.</summary>
    public IEnumerable<string> Lines()
    {
        if (comp?.Run is not { } plant) yield break;
        for (int v = 0; v < rates.Length && v < plant.Spec.vessels.Count; v++)
        {
            if (rates[v] <= 0 || plant.Spec.vessels[v].breach is not { } breach) continue;
            string rate = rates[v].ToString(rates[v] < 10 ? "0.0" : "N0");
            if (plant.LeaksBySeals(v, HitPointShare))
            {
                yield return (caught[v] ? "PhobosChlorine_SealsCaught" : "PhobosChlorine_SealsLeak").Translate(rate.Named("KG"), Holding(plant, v).Named("GOOD"),
                    plant.Spec.parts[plant.Spec.Part(breach.seals)].label.Named("PART")).Resolve();
                continue;
            }
            yield return LineKey(breach, plant.Spec.vessels[v], plant.FeedsFires(v) > 0, ToxicRelease.CellsOf(plant, v, rates[v]) > 0).Translate(rate.Named("KG"), Holding(plant, v).Named("GOOD")).Resolve();
        }
    }

    /// <summary>
    /// What a leak's line says it does (Framework 0.744.0): a vent feeds fires; a spill of something that catches can catch fire; a dry store spills dust; a hot
    /// store's spill sets hard as it cools; any other just runs out.
    /// </summary>
    static string LineKey(BreachSpec breach, VesselSpec vessel, bool feedsFires, bool toxic)
    {
        if (breach.kind == BreachKind.Vents) return toxic ? "PhobosPlant_VentingToxic" : feedsFires ? "PhobosPlant_Venting" : "PhobosPlant_VentingPlain";
        if (breach.dry) return "PhobosPlant_LeakingDust";
        if (vessel.heating != null) return "PhobosPlant_LeakingSets";
        return DefDatabase<ThingDef>.GetNamedSilentFail(breach.spill)?.thingClass is { } kind && typeof(LiquidFuel).IsAssignableFrom(kind) ? "PhobosPlant_Leaking" : "PhobosPlant_LeakingPlain";
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref lookedTick, "PhobosPlant_breachLooked", -1);
        Scribe_Values.Look(ref owed, "PhobosPlant_spillOwed");
        Scribe_Values.Look(ref puddles, "PhobosPlant_puddles");
    }
}
