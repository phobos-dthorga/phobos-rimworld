using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Debug;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.Settling;
using RimWorld;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// What a sealed place's plant and stores come to, by the census (docs/development/strategic-submarine-plant.md, SP1, SP5 to SP12): its power
/// counted across every room as one (SB22), its air in people, its water, its candles and canisters, its food, and the days before the first
/// of them runs out (SB31). One map is one room; a host with several rooms joins theirs (<see cref="SealedAir.Across"/>).
/// </summary>
public sealed record AirBudget(
    int Breathing,
    AirMade Made,
    double CandleKg,
    double CanisterKg,
    double StillLitresPerDay,
    double WaterLitresPerDay,
    PlantNet Plant,
    double? FoodDays,
    double ElectrolyserShare,
    double TankLitres = 0.0)
{
    /// <summary>Days of fresh water from the tanks (SP11): null while the stills keep up, or with no still and no tank (fed from outside).</summary>
    public double? WaterDays => StillLitresPerDay <= 0.0 && TankLitres <= 0.0 ? null
        : AirPlantRule.WaterDays(TankLitres, StillLitresPerDay, WaterLitresPerDay);

    /// <summary>What the plant's sources give now, in watts.</summary>
    public double SupplyWatts => Plant.Sources.Sum(static source => source.Watts + source.SunWatts);

    /// <summary>The days before something runs out, and which.</summary>
    public (double? days, PatrolLimit limit) DaysLeft
    {
        get
        {
            (double? candles, double? canisters) = AirPlantRule.BadDayDays(Breathing, Made, CandleKg, CanisterKg);
            double charge = PlantSumsRule.ChargeHours(Plant.StoredWattDays, Plant.DrawWatts, SupplyWatts);
            double fuel = Plant.Sources.Where(static source => source.Burns).Select(PlantSumsRule.FuelHours).DefaultIfEmpty(double.PositiveInfinity).Min();
            return PlantSumsRule.DaysLeft(new (PatrolLimit, double?)[]
            {
                (PatrolLimit.Food, FoodDays),
                (PatrolLimit.Water, WaterDays),
                (PatrolLimit.Oxygen, candles),
                (PatrolLimit.CarbonDioxide, canisters),
                (PatrolLimit.Charge, double.IsInfinity(charge) ? null : charge / 24.0),
                (PatrolLimit.Fuel, double.IsInfinity(fuel) ? null : fuel / 24.0),
            });
        }
    }
}

/// <summary>
/// A sealed place's air (Framework 0.734.0): the budget read from a map's machines, and breathing it for some hours. <b>Nothing breathes by
/// itself on land</b>: the game has no sealed air there, and the rule in src/AGENTS.md keeps it so. A host that seals its rooms calls
/// <see cref="Breathe"/> (her decks, when they exist); the dev action does it for a map in view. Stale air is the submersibles' own
/// (<c>Phobos_StaleAir</c>), shared out by how short the air is.
/// </summary>
public static class SealedAir
{
    /// <summary>The share of an electrolyser's and a scrubber's people served with no burner running [A: what is left unburnt fouls the air].</summary>
    public const double WithoutBurnerShare = 0.8;

    /// <summary>The submersibles' stale air an hour with no air made at all [A: their own figure, <c>staleAirPerHour</c>].</summary>
    public const double FullStaleAirPerHour = 0.3;

    static readonly TickCache<int, AirBudget> recent = new(GenTicks.TickRareInterval, maxCount: 16);

    /// <summary>A map's budget, counted at most once a look: for the monitor's text, drawn each frame.</summary>
    public static AirBudget Read(Map map) => recent.Get(map.uniqueID, _ => Count(map));

    /// <summary>Several rooms' budgets as one: the census is the cable (SB22).</summary>
    public static AirBudget Across(IEnumerable<Map> rooms)
    {
        List<AirBudget> each = rooms.Select(Read).ToList();
        double oxygen = each.Sum(static b => b.Made.OxygenPeople), co2 = each.Sum(static b => b.Made.CarbonDioxidePeople);
        double? food = each.All(static b => b.FoodDays == null) ? null : each.Sum(static b => b.FoodDays ?? 0.0);
        return new AirBudget(each.Sum(static b => b.Breathing), new AirMade(oxygen, co2), each.Sum(static b => b.CandleKg), each.Sum(static b => b.CanisterKg),
            each.Sum(static b => b.StillLitresPerDay), each.Sum(static b => b.WaterLitresPerDay), PlantSumsRule.Join(each.Select(static b => b.Plant)), food,
            each.Count == 0 ? 1.0 : each.Min(static b => b.ElectrolyserShare), each.Sum(static b => b.TankLitres));
    }

    static AirBudget Count(Map map)
    {
        // Timed for slice ms-s6 (Framework 0.841.0): the air plants' one piece of work, a recount when the cached budget is stale.
        using (PhobosTiming.Measure(MachineTiming.AirPlant)) return CountNow(map);
    }

    static AirBudget CountNow(Map map)
    {
        var machines = map.listerBuildings.allBuildingsColonist.Select(static b => b.TryGetComp<CompPhobosAirPlant>()).Where(static c => c != null).ToList();
        int breathing = map.mapPawns.AllPawnsSpawned.Count(static pawn => Census.Lives(pawn) && pawn.RaceProps.IsFlesh);
        double oxygen = 0, co2 = 0, candles = 0, canisters = 0, still = 0, split = 0;
        bool burner = false;
        foreach (CompPhobosAirPlant? machine in machines)
        {
            CompProperties_PhobosAirPlant props = machine!.Props;
            switch (props.kind)
            {
                case AirPlantKind.CandleFurnace: candles += machine.StoreKg; continue;
                case AirPlantKind.CanisterBed: canisters += machine.StoreKg; continue;
            }
            if (!machine.Running) continue;
            switch (props.kind)
            {
                case AirPlantKind.Electrolyser:
                    oxygen += props.people;
                    split += AirPlantRule.ElectrolyserLitresPerDay(props.people);
                    break;
                case AirPlantKind.Scrubber: co2 += props.people; break;
                case AirPlantKind.Burner: burner = true; break;
                case AirPlantKind.Still: still += props.litresPerDay; break;
            }
        }
        // Water goes to people first; the electrolysers make oxygen for the share of their water left (SP10), and draw on the tanks while
        // they hold any (SP11, the owner's "Read the tanks now"). With no still and no tank, the place is taken as fed water from outside,
        // as a land building is [A].
        double tanks = StoredWater.On(map);
        double share = still <= 0.0 && tanks <= 0.0 ? 1.0 : AirPlantRule.ElectrolyserWaterShare(still, breathing, split, tanks);
        oxygen *= share;
        if (!burner && (oxygen > 0 || co2 > 0))
        {
            oxygen *= WithoutBurnerShare;
            co2 *= WithoutBurnerShare;
        }
        return new AirBudget(breathing, new AirMade(oxygen, co2), candles, canisters, still, breathing * AirPlantRule.WaterLitresPerPersonDay + split,
            PlantOf(map), Census.Recent(map).DaysOfFood, share, tanks);
    }

    /// <summary>The map's power, every net joined: the census is the cable (SB22). Read from the power-net ledger, never a pass of its own.</summary>
    static PlantNet PlantOf(Map map)
    {
        var nets = new List<PlantNet>();
        foreach (PowerNet net in map.powerNetManager.AllNetsListForReading)
        {
            if (PowerNetLedger.Read(net) is not { } sums) continue;
            var sources = new List<PlantSource>();
            foreach (CompPowerTrader comp in net.powerComps)
            {
                if (!comp.PowerOn || comp.PowerOutput <= 0f) continue;
                CompRefuelable? fuel = comp.parent.TryGetComp<CompRefuelable>();
                double perHour = 0.0;
                if (fuel != null && comp.parent.TryGetComp<CompPhobosMachine>() is { IsGenerator: true } machine) perHour = machine.FuelPerDay / 24.0;
                else if (fuel is { Props.consumeFuelOnlyWhenUsed: false }) perHour = fuel.Props.fuelConsumptionRate / 24.0;
                sources.Add(new PlantSource(comp.PowerOutput, fuel?.Fuel ?? 0f, perHour));
            }
            nets.Add(new PlantNet(sources, sums.Draw, sums.Stored, sums.StoredMax));
        }
        return PlantSumsRule.Join(nets);
    }

    /// <summary>
    /// Breathes a sealed room for some hours: candles and canisters make up what the machines do not, burnt from their furnaces and beds, and
    /// what nothing covers grows stale air on everyone who breathes. What it did.
    /// </summary>
    public static AirSpell Breathe(Map map, double hours)
    {
        AirBudget budget = Count(map);
        AirSpell spell = AirPlantRule.Spell(budget.Breathing, budget.Made, hours, budget.CandleKg, budget.CanisterKg);
        var machines = map.listerBuildings.allBuildingsColonist.Select(static b => b.TryGetComp<CompPhobosAirPlant>()).Where(static c => c != null).ToList();
        double candles = spell.CandleKgBurnt, canisters = spell.CanisterKgUsed;
        foreach (CompPhobosAirPlant? machine in machines)
        {
            if (machine!.Props.kind == AirPlantKind.CandleFurnace) candles -= machine.Use(candles);
            else if (machine.Props.kind == AirPlantKind.CanisterBed) canisters -= machine.Use(canisters);
        }
        if (spell.ShortPersonHours > 0.0 && hours > 0.0 && DefDatabase<HediffDef>.GetNamedSilentFail("Phobos_StaleAir") is { } stale)
        {
            float amount = (float)(AirPlantRule.StaleAirPerHour(budget.Breathing, spell.ShortPersonHours / hours, FullStaleAirPerHour) * hours);
            foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.ToList())
                if (Census.Lives(pawn) && pawn.RaceProps.IsFlesh) HealthUtility.AdjustSeverity(pawn, stale, amount);
        }
        recent.Forget(map.uniqueID);
        if (Seen.Wants("plant.breathed", null, spell.ShortPersonHours > 0 ? "short" : "met"))
            Seen.Note("plant.breathed", null, map.ToString(), spell.ShortPersonHours > 0 ? "short" : "met", new[]
            {
                new KeyValuePair<string, double>("breathing", budget.Breathing), new KeyValuePair<string, double>("served", budget.Made.Served),
                new KeyValuePair<string, double>("candleKg", spell.CandleKgBurnt), new KeyValuePair<string, double>("canisterKg", spell.CanisterKgUsed),
            });
        return spell;
    }

    /// <summary>The monitor's lines: air served against who breathes, water, the bad day's stores, power across the rooms, and the days left.</summary>
    public static void Lines(AirBudget budget, StringBuilder text)
    {
        text.AppendLine("PhobosAirPlant_MonitorAir".Translate(budget.Made.Served.ToString("0.#").Named("SERVED"), budget.Breathing.Named("BREATHING")).Resolve());
        if (budget.StillLitresPerDay > 0.0 || budget.TankLitres > 0.0)
            text.AppendLine("PhobosAirPlant_MonitorWater".Translate(budget.StillLitresPerDay.ToString("0").Named("MADE"), budget.WaterLitresPerDay.ToString("0").Named("USED")).Resolve());
        if (budget.TankLitres > 0.0)
            text.AppendLine("PhobosAirPlant_MonitorTanks".Translate(budget.TankLitres.ToString("0").Named("LITRES")).Resolve());
        if (budget.CandleKg > 0.0 || budget.CanisterKg > 0.0)
            text.AppendLine("PhobosAirPlant_MonitorBadDay".Translate((budget.CandleKg * AirPlantRule.CandlePersonHoursPerKg).ToString("0").Named("OXYGEN"),
                (budget.CanisterKg * AirPlantRule.CanisterPersonHoursPerKg).ToString("0").Named("CO2")).Resolve());
        text.AppendLine("PhobosAirPlant_MonitorPower".Translate(budget.SupplyWatts.ToString("0").Named("SUPPLY"), budget.Plant.DrawWatts.ToString("0").Named("DRAW"),
            budget.Plant.StoredWattDays.ToString("0").Named("STORED")).Resolve());
        (double? days, PatrolLimit limit) = budget.DaysLeft;
        text.Append(days is { } d ? DaysLine(d, limit) : "PhobosAirPlant_MonitorNoLimit".Translate().Resolve());
    }

    /// <summary>"12.5 days left, until the food runs out", one literal key a limit.</summary>
    static string DaysLine(double days, PatrolLimit limit)
    {
        NamedArgument d = days.ToString("0.#").Named("DAYS");
        return limit switch
        {
            PatrolLimit.Food => "PhobosAirPlant_DaysFood".Translate(d).Resolve(),
            PatrolLimit.Oxygen => "PhobosAirPlant_DaysOxygen".Translate(d).Resolve(),
            PatrolLimit.CarbonDioxide => "PhobosAirPlant_DaysCarbonDioxide".Translate(d).Resolve(),
            PatrolLimit.Fuel => "PhobosAirPlant_DaysFuel".Translate(d).Resolve(),
            PatrolLimit.Charge => "PhobosAirPlant_DaysCharge".Translate(d).Resolve(),
            _ => "PhobosAirPlant_DaysWater".Translate(d).Resolve(),
        };
    }
}
