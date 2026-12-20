using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a host settles up when its time away ends (SB4 in docs/development/strategic-submarine.md; PS7 to PS9 in
/// docs/development/places-that-sleep.md). A host picks its lines; a line it does not pick waits, and says so (the settled and waiting list).
/// Saved nowhere: a host's choice is code.
/// </summary>
[Flags]
public enum SettleLines
{
    None = 0,
    /// <summary>Food and anything else that rots spoils by the hours away.</summary>
    Spoil = 1,
    /// <summary>The host's people eat from its stores by the hours away; short stores leave them hungry (PS7).</summary>
    PeopleEat = 2,
    /// <summary>The host's animals graze and eat feed from its stores (PS8).</summary>
    AnimalsEat = 4,
    /// <summary>Wounds heal at the game's slow rate while their owners were fed (PS7).</summary>
    Healing = 8,
    /// <summary>People and animals grow older by the hours away (PS7).</summary>
    Ageing = 16,
    /// <summary>Milk, wool and eggs fill by the hours away (PS8).</summary>
    Gatherables = 32,
    /// <summary>Plants grow by the tile's own temperatures and daylight, hour by hour (PS9).</summary>
    PlantsGrow = 64,
    /// <summary>A plant that met a frost it could not bear loses its leaves, as the game's own cold does (PS9).</summary>
    Frost = 128,
    /// <summary>Generators burn their fuel and batteries charge and drain, hour by hour by the plant's sums, and a room whose coolers and heaters
    /// lost their power drifts to the weather (Framework 0.734.0; the owner's answer to card settle-indoor-air).</summary>
    FuelAndCharge = 256,
    /// <summary>People come out as rested as their days of sleep allow: a watch bill's, or a night's sleep each day without one (Framework 0.835.0;
    /// PE22 of docs/development/strategic-submarine-people.md; ends the waiting line for sleep, fault-read B14).</summary>
    Rest = 512,
    /// <summary>People's recreation settles to what the comforts there could give, by how many kinds of recreation they have (PE23).</summary>
    Recreation = 1024,
    /// <summary>The need for the outdoors falls under the roof and rises in a daylight room, hour by hour (PE21). Only where nobody can go outside.</summary>
    Outdoors = 2048,
    /// <summary>What happened while closed that leaves a memory is given at opening with its real date (PE24).</summary>
    Memories = 4096,

    /// <summary>A room that closes: its food spoils, and its held people's rest, recreation, outdoors and memories are settled (Framework 0.835.0,
    /// slice sub-pe-s3); the rest of their lives wait, as they were held still.</summary>
    Room = Spoil | Rest | Recreation | Outdoors | Memories,
    /// <summary>Everything that waits only for its people: off when the player's setting holds people still.</summary>
    Living = PeopleEat | AnimalsEat | Healing | Ageing | Gatherables | Rest | Recreation,
    /// <summary>The lines of people's minds and rest (PE21 to PE24).</summary>
    Minds = Rest | Recreation | Outdoors | Memories,
    /// <summary>A place that rests (PS7 to PS9).</summary>
    Place = Spoil | Living | PlantsGrow | Frost | FuelAndCharge,
}

/// <summary>What waits, whichever lines a host picks: a stated limit of settling up, listed by name so nothing waits in secret.</summary>
public enum WaitingLine
{
    /// <summary>People's work, their bills and research.</summary>
    Work,
    /// <summary>Pregnancies, births, hatching and children's growth moments beyond ageing.</summary>
    Births,
    /// <summary>Wild plants spreading and wild animals arriving.</summary>
    Wildlife,
    /// <summary>The weather's own fires, lightning, roofs falling.</summary>
    Weather,
    /// <summary>Another mod's machine with its own inner state.</summary>
    OtherMachines,
    /// <summary>Moods beyond rest, recreation and the outdoors (lines of their own since Framework 0.835.0), sicknesses and other slow changes of body.</summary>
    MindAndSickness,
    /// <summary>Plants under a roof: they live by lamps, whose power waits.</summary>
    PlantsIndoors,
}

/// <summary>One line of the settled and waiting list.</summary>
public readonly record struct SettleEntry(SettleLines Line, bool Settled);

/// <summary>
/// A store drawn down by hours (the hourly sums' account, SB3): how much was taken, how many hours the draw was met, and how many it fell
/// short.
/// </summary>
public readonly record struct StockDraw(double Drawn, double HoursMet, double HoursShort);

/// <summary>One hour of a spell away, as the tile had it: its temperature, the sun's light, the time of day, and how much of an hour it is.</summary>
/// <param name="Temperature">Outdoor temperature, in °C, from the tile's own season and day [C: <c>GenTemperature</c>].</param>
/// <param name="SunGlow">The sun's light outdoors, 0 to 1 [C: <c>GenCelestial.CelestialSunGlow</c>].</param>
/// <param name="DayPercent">Where in its day the hour falls, 0 to 1, at the place's longitude.</param>
/// <param name="Weight">How much of an hour it is: 1, but for a spell's last part-hour.</param>
public readonly record struct SpellHour(double Temperature, double SunGlow, double DayPercent, double Weight = 1.0);

/// <summary>A plant's growth figures, from its Def [C: <c>PlantProperties</c>].</summary>
public readonly record struct PlantGrowthFigures(
    double GrowDays,
    double MinGrowthTemperature,
    double MinOptimalTemperature,
    double MaxOptimalTemperature,
    double MaxGrowthTemperature,
    double MinGlow,
    double OptimalGlow);

/// <summary>Someone who eats: how full they are, how fast they get hungry, and how malnourished they are now.</summary>
/// <param name="FoodLevel">Their food need now, in nutrition [C: <c>Need_Food.CurLevel</c>].</param>
/// <param name="NutritionPerDay">What they eat in a day while fed: the game's fall rate, a day's worth [C: <c>FoodFallPerTickAssumingCategory(Fed)</c>].</param>
/// <param name="Malnutrition">Their malnutrition's severity now, 0 for none.</param>
/// <param name="MalnutritionPerHour">How fast it rises while starving and falls while not [C: the game's interval figure, an hour's worth].</param>
public readonly record struct Eater(double FoodLevel, double NutritionPerDay, double Malnutrition, double MalnutritionPerHour);

/// <summary>How an eater came out of a spell: their food need, their malnutrition, and the hours they were fed and starving.</summary>
public readonly record struct Ate(double FoodLevel, double Malnutrition, double HoursFed, double HoursStarving)
{
    /// <summary>Whether they went hungry at all while away: what a letter tells.</summary>
    public bool WentHungry => HoursStarving > 0.0;
}

/// <summary>A stack of one food, in the order it is eaten: how many units, and the nutrition of each.</summary>
public readonly record struct FoodStack(int Units, double NutritionPerUnit);

/// <summary>
/// Settling up (SB2 to SB4; PS7 to PS9): game-free sums over a spell away, shared by rooms that close and places that sleep. The host reads
/// the game's figures, hands them over, and applies the answers to the real things. <b>Every rate is the game's own</b>, each marked [C] with
/// where it was read (RimWorld 1.7, <c>scripts/query-code.py</c>); what is the agent's is marked [A]. Nothing here rolls dice: where the
/// game picks at random (which wound heals), the sums share evenly.
/// </summary>
public static class SettleUpRule
{
    public const int TicksPerDay = 60000;

    /// <summary>Plants rest before this share of their day [C: <c>Plant.Resting</c>].</summary>
    public const double PlantsWakeAt = 0.25;

    /// <summary>Plants rest after this share of their day [C: <c>Plant.Resting</c>].</summary>
    public const double PlantsRestAfter = 0.8;

    /// <summary>A wound heals this much a day by itself while its owner is fed and standing, before the body's own factors [C:
    /// <c>Pawn_HealthTracker.HealthTickInterval</c>: 8 every 600 ticks, by a hundredth, so 8 a day].</summary>
    public const double NaturalHealBase = 8.0;

    /// <summary>A tended wound heals this much more a day, by its tending's quality between half and one and a half [C: the same method].</summary>
    public const double TendedHealBase = 8.0;

    /// <summary>Malnutrition rises by this much each 150 ticks of starving [C: <c>Need_Food.MalnutritionSeverityPerInterval</c>, before its
    /// per-person spread of 0.8 to 1.2, which the host reads for each person].</summary>
    public const double MalnutritionPerInterval = 0.0011325;

    /// <summary>The game's interval for hunger, in ticks [C: <c>Need_Food.NeedInterval</c> runs every 150 ticks].</summary>
    public const int HungerIntervalTicks = 150;

    // ---- The settled and waiting list (SB4) ----

    static readonly SettleLines[] AllLines =
    {
        SettleLines.Spoil, SettleLines.PeopleEat, SettleLines.AnimalsEat, SettleLines.Healing, SettleLines.Ageing, SettleLines.Gatherables,
        SettleLines.PlantsGrow, SettleLines.Frost, SettleLines.FuelAndCharge, SettleLines.Rest, SettleLines.Recreation, SettleLines.Outdoors,
        SettleLines.Memories,
    };

    /// <summary>Every line, settled or waiting by the host's choice, in a fixed order: what a window lists.</summary>
    public static List<SettleEntry> List(SettleLines chosen)
    {
        var list = new List<SettleEntry>(AllLines.Length);
        foreach (SettleLines line in AllLines) list.Add(new SettleEntry(line, (chosen & line) == line));
        return list;
    }

    /// <summary>What always waits, whatever the host picks.</summary>
    public static IReadOnlyList<WaitingLine> AlwaysWaiting { get; } = (WaitingLine[])Enum.GetValues(typeof(WaitingLine));

    /// <summary>The lines a place settles: all of them, less the living ones when the player holds people still.</summary>
    public static SettleLines ForPlace(bool peopleLiveBySums) => peopleLiveBySums ? SettleLines.Place : SettleLines.Place & ~SettleLines.Living;

    // ---- The hourly sums' frame (SB3) ----

    /// <summary>The hours between two ticks, as a double: nothing when either is unknown or out of order.</summary>
    public static double Hours(int fromTick, int toTick) =>
        fromTick < 0 || toTick <= fromTick ? 0.0 : (toTick - fromTick) / (double)ElapsedRule.TicksPerHour;

    /// <summary>
    /// The ticks each hour of a spell is read at, its middle, with how much of an hour it is: whole hours, and the last part-hour if any.
    /// The host reads the tile's temperature and light at each.
    /// </summary>
    public static List<(int tick, double weight)> HourTicks(int fromTick, int toTick)
    {
        var hours = new List<(int, double)>();
        if (fromTick < 0 || toTick <= fromTick) return hours;
        int hour = ElapsedRule.TicksPerHour;
        int at = fromTick;
        while (at + hour <= toTick)
        {
            hours.Add((at + hour / 2, 1.0));
            at += hour;
        }
        if (at < toTick) hours.Add((at + (toTick - at) / 2, (toTick - at) / (double)hour));
        return hours;
    }

    /// <summary>A store drawn at a rate for some hours, until it runs out.</summary>
    public static StockDraw DrawDown(double stock, double perHour, double hours)
    {
        stock = Clean(stock);
        perHour = Clean(perHour);
        hours = Clean(hours);
        if (hours <= 0.0) return new StockDraw(0.0, 0.0, 0.0);
        if (perHour <= 0.0) return new StockDraw(0.0, hours, 0.0);
        double met = Math.Min(hours, stock / perHour);
        return new StockDraw(met * perHour, met, hours - met);
    }

    /// <summary>A level filled at a rate for some hours, never past its cap: milk, wool, eggs.</summary>
    public static double Fill(double level, double perHour, double hours, double cap = 1.0)
    {
        double filled = Clean(level) + Clean(perHour) * Clean(hours);
        return filled > cap ? Math.Max(cap, Clean(level)) : filled;
    }

    // ---- Eating (PS7, PS8) ----

    /// <summary>What all the eaters together eat in an hour while fed.</summary>
    public static double NutritionPerHour(IEnumerable<Eater> eaters)
    {
        double total = 0.0;
        foreach (Eater eater in eaters) total += Clean(eater.NutritionPerDay) / 24.0;
        return total;
    }

    /// <summary>
    /// Days a store feeds some eaters, or null when nobody eats (nothing to run out). The figure the rest order and the place's line show.
    /// </summary>
    public static double? DaysOfFood(double nutrition, double nutritionPerDay) =>
        nutritionPerDay <= 0.0 ? null : Clean(nutrition) / nutritionPerDay;

    /// <summary>
    /// How one eater came out of a spell: fed for <paramref name="hoursFed"/> hours (they ate as they needed, so their level is as it was), then
    /// <paramref name="hoursShort"/> hours with nothing, in which their food need falls to empty and then they starve [C: the game's
    /// <c>Need_Food</c>]. Malnutrition eases while they are not starving and grows while they are, by the game's rate, never above
    /// <paramref name="malnutritionCap"/>.
    /// </summary>
    public static Ate Settle(Eater eater, double hoursFed, double hoursShort, double malnutritionCap)
    {
        hoursFed = Clean(hoursFed);
        hoursShort = Clean(hoursShort);
        double level = Clean(eater.FoodLevel);
        double fallPerHour = Clean(eater.NutritionPerDay) / 24.0;
        double untilEmpty = fallPerHour <= 0.0 ? double.PositiveInfinity : level / fallPerHour;
        double starving = Math.Max(0.0, hoursShort - untilEmpty);
        double notStarving = hoursFed + (hoursShort - starving);
        double after = hoursShort <= 0.0 ? level : Math.Max(0.0, level - fallPerHour * hoursShort);
        double rate = Clean(eater.MalnutritionPerHour);
        double malnutrition = Math.Max(0.0, Clean(eater.Malnutrition) - rate * notStarving) + rate * starving;
        if (malnutrition > malnutritionCap)
        {
            malnutrition = Math.Max(malnutritionCap, Math.Min(Clean(eater.Malnutrition), malnutrition));
            // The sums stopped their hunger short of death, so they come out hungry rather than starving: a little food is left in the need,
            // or the game's own starving would carry them on to death before they could reach food [A].
            after = Math.Max(after, fallPerHour * FoodLeftHoursAtCap);
        }
        return new Ate(after, malnutrition, hoursFed, starving);
    }

    /// <summary>The hours of eating left in someone's food need when the sums stop their hunger short of death [A, authored: two hours].</summary>
    public const double FoodLeftHoursAtCap = 2.0;

    /// <summary>
    /// How far the sums let someone's hunger go (fault-read B1, 16 Dec 2026): never past the start of the game's last stage of malnutrition,
    /// where they can no longer walk to food, and never closer to death than a day at their own rate, so they wake with time to eat [A, kept
    /// when the owner answered card settle-hunger-kills "Count foraging too": the answer added foraging and did not choose death].
    /// <paramref name="lethalSeverity"/> and <paramref name="lastStageStart"/> are the hediff's own [C: Malnutrition's <c>lethalSeverity</c>, 1,
    /// and its "extreme" stage's <c>minSeverity</c>, 0.8]; nought for a figure the Def does not have.
    /// </summary>
    public static double MalnutritionCap(double lethalSeverity, double lastStageStart, double perHour)
    {
        double lethal = lethalSeverity > 0.0 ? lethalSeverity : 1.0;
        double stage = lastStageStart > 0.0 && lastStageStart < lethal ? lastStageStart : lethal;
        double dayShort = lethal - Clean(perHour) * 24.0;
        return Math.Max(0.0, Math.Min(stage, dayShort));
    }

    /// <summary>The malnutrition rate an hour for someone whose spread the game gives as <paramref name="spread"/> (0.8 to 1.2) [C].</summary>
    public static double MalnutritionPerHour(double spread) =>
        MalnutritionPerInterval * Clean(spread) * ElapsedRule.TicksPerHour / HungerIntervalTicks;

    /// <summary>
    /// The units taken from each stack to eat <paramref name="nutrition"/>, in the order given (the host orders them: what rots soonest first).
    /// Whole units only: a unit is eaten once at least half of it is wanted [A].
    /// </summary>
    public static int[] Take(IReadOnlyList<FoodStack> stacks, double nutrition)
    {
        var taken = new int[stacks.Count];
        double wanted = Clean(nutrition);
        for (int i = 0; i < stacks.Count && wanted > 0.0; i++)
        {
            FoodStack stack = stacks[i];
            if (stack.Units <= 0 || stack.NutritionPerUnit <= 0.0) continue;
            int units = (int)Math.Floor(wanted / stack.NutritionPerUnit + 0.5);
            if (units > stack.Units) units = stack.Units;
            if (units <= 0) break;
            taken[i] = units;
            wanted -= units * stack.NutritionPerUnit;
        }
        return taken;
    }

    // ---- Foraging (PS7; the owner's answer to card settle-hunger-kills, "Count foraging too") ----

    /// <summary>The share of a day a forager spends gathering, walking included [A: a third, a working shift].</summary>
    public const double ForageWorkShare = 1.0 / 3.0;

    /// <summary>Animals one hunter brings in a day at most [A: one, the walk, the stalk and the butchering].</summary>
    public const double HuntsPerDay = 1.0;

    /// <summary>
    /// What a forager gathers an hour, in nutrition: the game's own work, by their plant work speed [C: <c>StatDefOf.PlantWorkSpeed</c>, work a
    /// tick] over the plants' harvest work, times the nutrition that work yields, for the share of the day spent at it.
    /// </summary>
    public static double ForageNutritionPerHour(double workSpeed, double nutritionPerWork, double workShare = ForageWorkShare) =>
        Clean(workSpeed) * ElapsedRule.TicksPerHour * Clean(workShare) * Clean(nutritionPerWork);

    /// <summary>What hunters bring in an hour, in nutrition: each an animal a day at most, of the place's animals' average meat.</summary>
    public static double HuntNutritionPerHour(int hunters, double averageAnimalNutrition) =>
        Math.Max(0, hunters) * HuntsPerDay * Clean(averageAnimalNutrition) / 24.0;

    /// <summary>
    /// What foraging gives in the hours the stores fell short (they forage only once the stores are gone [O: "before they go hungry"]): the
    /// nutrition taken from the land's pool, at most what the foragers can gather and what the eaters want an hour, and how many hours of
    /// that feeds them in full, which count as fed hours first [A]. The rest are still short.
    /// </summary>
    public static (StockDraw draw, double hoursFed) Forage(double pool, double gatherPerHour, double wantPerHour, double hoursShort)
    {
        double rate = Math.Min(Clean(gatherPerHour), Clean(wantPerHour));
        StockDraw draw = DrawDown(pool, rate, hoursShort);
        double fed = Clean(wantPerHour) <= 0.0 ? 0.0 : Math.Min(Clean(hoursShort), draw.Drawn / wantPerHour);
        return (draw, fed);
    }

    /// <summary>
    /// What a wild plant yields when gathered, as the game works it out but with no dice [C: <c>Plant.YieldNow</c>, which rounds at random;
    /// here the whole figure]: its harvest yield by its growth past the least for harvest, by its health, by the gatherer's harvest yield.
    /// </summary>
    public static double PlantYield(double harvestYield, double harvestMinGrowth, double growth, double healthShare, double gathererYield)
    {
        double grown = InverseLerp(harvestMinGrowth, 1.0, growth);
        return Clean(harvestYield) * (0.5 + 0.5 * grown) * (0.5 + 0.5 * Math.Min(1.0, Clean(healthShare))) * Clean(gathererYield);
    }

    // ---- Healing (PS7) ----

    /// <summary>
    /// What wounds heal in a day by themselves [C: 8, by the stages' natural-healing factors, the body's size and its healing factor]. The
    /// sums take everyone as standing, not lying in bed, so they heal no faster than the game's slowest [A].
    /// </summary>
    public static double NaturalHealPerDay(double stageFactor, double healthScale, double healingFactor) =>
        NaturalHealBase * Clean(stageFactor) * Clean(healthScale) * Clean(healingFactor);

    /// <summary>What tended wounds heal more in a day, by the tending's quality [C: 8, by half to one and a half for a quality of 0 to 1].</summary>
    public static double TendedHealPerDay(double tendQuality, double healthScale, double healingFactor)
    {
        double quality = Math.Min(1.0, Clean(tendQuality));
        return TendedHealBase * (0.5 + quality) * Clean(healthScale) * Clean(healingFactor);
    }

    /// <summary>
    /// A pool of healing shared over wounds evenly, never more than a wound has: what each heals. The game heals one wound picked at random
    /// each time; over many hours that is an even share, with no dice [A].
    /// </summary>
    public static double[] Spread(double pool, IReadOnlyList<double> severities)
    {
        var heal = new double[severities.Count];
        double left = Clean(pool);
        var open = new List<int>();
        for (int i = 0; i < severities.Count; i++)
            if (Clean(severities[i]) > 0.0) open.Add(i);
        while (left > 1e-9 && open.Count > 0)
        {
            double share = left / open.Count;
            var still = new List<int>();
            foreach (int i in open)
            {
                double room = Clean(severities[i]) - heal[i];
                double take = Math.Min(room, share);
                heal[i] += take;
                left -= take;
                if (room - take > 1e-9) still.Add(i);
            }
            if (still.Count == open.Count) break;
            open = still;
        }
        return heal;
    }

    // ---- Gatherables (PS8) ----

    /// <summary>How much a gatherable fills an hour [C: <c>CompHasGatherableBodyResource</c>, one gathering's worth over its interval of days].</summary>
    public static double GatherPerHour(double intervalDays, double growthSpeed) =>
        intervalDays <= 0.0 ? 0.0 : Clean(growthSpeed) / (intervalDays * 24.0);

    /// <summary>Where an egg's progress stops while unfertilised [C: <c>CompEggLayer.ProgressStoppedBecauseUnfertilized</c>].</summary>
    public static double EggCap(double unfertilizedMax, bool fertilized) => fertilized || unfertilizedMax >= 1.0 ? 1.0 : Clean(unfertilizedMax);

    // ---- Plants (PS9) ----

    /// <summary>Whether a plant grows at this point of its day [C: <c>Plant.Resting</c>: it rests before a quarter and after four fifths].</summary>
    public static bool PlantsGrowAt(double dayPercent) => dayPercent >= PlantsWakeAt && dayPercent <= PlantsRestAfter;

    /// <summary>The temperature's share of full growth [C: <c>PlantUtility.GrowthRateFactorFor_Temperature</c>].</summary>
    public static double TemperatureFactor(PlantGrowthFigures plant, double temperature)
    {
        if (temperature < plant.MinOptimalTemperature) return InverseLerp(plant.MinGrowthTemperature, plant.MinOptimalTemperature, temperature);
        if (temperature > plant.MaxOptimalTemperature) return InverseLerp(plant.MaxGrowthTemperature, plant.MaxOptimalTemperature, temperature);
        return 1.0;
    }

    /// <summary>The light's share of full growth [C: <c>PlantUtility.GrowthRateFactorFor_Light</c> and <c>GenMath.InverseLerp</c>].</summary>
    public static double LightFactor(PlantGrowthFigures plant, double glow)
    {
        if (plant.MinGlow == plant.OptimalGlow) return glow < plant.MinGlow ? 0.0 : 1.0;
        return InverseLerp(plant.MinGlow, plant.OptimalGlow, glow);
    }

    /// <summary>
    /// The hours of full growth a spell outdoors was worth to one kind of plant: each hour it was awake, by its temperature's and its light's
    /// shares. The same for every plant of the kind under open sky, so the host sums it once a kind.
    /// </summary>
    public static double GrowingHours(PlantGrowthFigures plant, IReadOnlyList<SpellHour> hours)
    {
        double total = 0.0;
        foreach (SpellHour hour in hours)
        {
            if (!PlantsGrowAt(hour.DayPercent)) continue;
            total += Clean(hour.Weight) * TemperatureFactor(plant, hour.Temperature) * LightFactor(plant, hour.SunGlow);
        }
        return total;
    }

    /// <summary>
    /// A plant's growth after some hours of full growth, by its cell's own factors (fertility and the rest, read once) [C: <c>Plant.GrowthPerTick</c>:
    /// a day's growth is a growing-day's share], never past grown.
    /// </summary>
    public static double Grow(double growth, PlantGrowthFigures plant, double growingHours, double cellFactor)
    {
        if (plant.GrowDays <= 0.0) return Math.Min(1.0, Clean(growth));
        double grown = Clean(growth) + Clean(growingHours) * Clean(cellFactor) / (24.0 * plant.GrowDays);
        return grown > 1.0 ? 1.0 : grown;
    }

    /// <summary>
    /// A wild plant's age after a spell (fault-read B9): it ages by the spell, unless that would carry it past its lifespan; then it stands at
    /// the age it had. Wild plants spreading still waits, so without this a long rest would bring a whole meadow to its end together, with
    /// nothing to replace it; standing still keeps the meadow's spread of ages as it was [A]. A plant with no lifespan simply ages.
    /// </summary>
    public static int WildPlantAge(int age, int ticks, int lifespanTicks, bool limitedLifespan)
    {
        if (ticks <= 0) return age;
        long aged = (long)age + ticks;
        if (!limitedLifespan || lifespanTicks <= 0) return aged > int.MaxValue ? int.MaxValue : (int)aged;
        return aged >= lifespanTicks ? age : (int)aged;
    }

    /// <summary>The coldest hour of a spell, or null for none.</summary>
    public static double? Coldest(IReadOnlyList<SpellHour> hours)
    {
        double? coldest = null;
        foreach (SpellHour hour in hours)
            if (coldest == null || hour.Temperature < coldest) coldest = hour.Temperature;
        return coldest;
    }

    /// <summary>Whether a plant met a frost it could not bear [C: <c>Plant.CheckMakeLeafless</c> against its own threshold].</summary>
    public static bool MetFrost(double? coldest, double threshold) => coldest != null && coldest < threshold;

    // ---- Spoiling, hour by hour ----

    /// <summary>
    /// The hours of full-speed rotting a spell outdoors was worth, hour by hour at the tile's own temperatures (<see cref="RoomSpoilRule.RotRate"/>,
    /// the game's rule). A room indoors keeps its own air; the host uses <see cref="RoomSpoilRule"/> for it.
    /// </summary>
    public static double RotHours(IReadOnlyList<SpellHour> hours)
    {
        double total = 0.0;
        foreach (SpellHour hour in hours) total += Clean(hour.Weight) * RoomSpoilRule.RotRate(hour.Temperature);
        return total;
    }

    static double InverseLerp(double a, double b, double value)
    {
        if (a == b) return value < a ? 0.0 : 1.0;
        double t = (value - a) / (b - a);
        return t < 0.0 ? 0.0 : t > 1.0 ? 1.0 : t;
    }

    static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) || value < 0.0 ? 0.0 : value;
}
