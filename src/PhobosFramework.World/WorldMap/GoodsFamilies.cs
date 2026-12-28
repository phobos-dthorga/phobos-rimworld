using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// The goods families at play (world industry IN10 and IN12; Framework 0.769.0): every tradeable good sorted into a <see cref="PhobosGoodsFamilyDef"/>
/// once, and the input table drawn from the game's recipes. Derived from Defs: nothing is saved, and removing a family's Def only sorts again at
/// the next start.
/// <para><b>When</b> (Framework 0.889.0; the owner's card fwc-first-ask, 24 Dec 2026): at start-up with D'thorga Signals and Society, whose economy reads
/// them (D'thorga Industry needs it too), or where a mod calls <see cref="SortAtStart"/>; otherwise on the first ask, about a third of a second in a long
/// mod list.</para>
/// <para><b>Watch only.</b> Nothing reads it yet to move a price, a verdict, stock or a trip; the living economy takes it up in a later slice.
/// The report over a mod list is <c>python scripts/goods-report.py</c>, which runs the same rules over the patched Defs.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class GoodsFamilies
{
    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Goods families");

    static readonly Dictionary<ThingDef, PhobosGoodsFamilyDef> familyOf = new();
    static readonly Dictionary<ThingDef, GoodsSortReason> reasonOf = new();
    static Dictionary<string, GoodsInputRow> table = new(StringComparer.Ordinal);
    static List<GoodsFamilyFigures> figures = new();
    static Dictionary<string, double> worths = new(StringComparer.Ordinal);
    // Ready: every start-up constructor has run, so the parts bills' costs are in. An ask before then finds nothing yet, as it always has.
    static bool ready, wanted, done;

    /// <summary>Each family's usual worth in silver a kilogram, by its Def's name (Framework 0.772.0): the middle of its goods' (<see cref="GoodsInputRule.FamilyWorths"/>).</summary>
    public static IReadOnlyDictionary<string, double> WorthPerKg { get { Ensure(); return worths; } }

    /// <summary>How many goods were sorted, how many were left over, and how long the work took, in milliseconds; all 0 until it is done.</summary>
    public static int Sorted { get; private set; }
    public static int LeftOver { get; private set; }
    public static long Milliseconds { get; private set; }

    // After every other start-up constructor, so the parts bills (PartsBills) have written their costs first.
    static GoodsFamilies() => LongEventHandler.ExecuteWhenFinished(() =>
    {
        ready = true;
        if (wanted || OptionalMods.IsActive(OptionalMods.RadioFramework)) Ensure();
    });

    /// <summary>For a mod that reads the families in play: they are sorted at start-up, so nothing pauses later. Call it from a start-up constructor.</summary>
    public static void SortAtStart()
    {
        wanted = true;
        Ensure();
    }

    static void Ensure()
    {
        if (done || !ready) return;
        done = true;
        Work();
    }

    /// <summary>The families, in their Defs' order, as the game-free rules know them: the order every by-family array of <see cref="GoodsTownRule"/> uses.</summary>
    public static IReadOnlyList<GoodsFamilyFigures> Figures { get { Ensure(); return figures; } }

    /// <summary>A good's family, or null for a thing the families do not sort.</summary>
    public static PhobosGoodsFamilyDef? FamilyOf(ThingDef def)
    {
        Ensure();
        return familyOf.TryGetValue(def, out var family) ? family : null;
    }

    /// <summary>What placed a good in its family, or <see cref="GoodsSortReason.None"/>.</summary>
    public static GoodsSortReason ReasonOf(ThingDef def)
    {
        Ensure();
        return reasonOf.TryGetValue(def, out var reason) ? reason : GoodsSortReason.None;
    }

    /// <summary>A family's row of the input table, by its Def's name, or null where none of its goods has a recipe.</summary>
    public static GoodsInputRow? InputsOf(string family)
    {
        Ensure();
        return table.TryGetValue(family, out var row) ? row : null;
    }

    static void Work()
    {
        var watch = Stopwatch.StartNew();
        try
        {
            SortAll();
        }
        catch (Exception e)
        {
            familyOf.Clear();
            reasonOf.Clear();
            table = new Dictionary<string, GoodsInputRow>(StringComparer.Ordinal);
            worths = new Dictionary<string, double>(StringComparer.Ordinal);
            Logger.Error("The goods families could not be sorted. Nothing reads them yet, so the game plays on as before.", e);
        }
        Milliseconds = watch.ElapsedMilliseconds;
        if (Logger.DebugEnabled) Logger.Debug($"Goods families: {Sorted} goods sorted, {LeftOver} left over, {table.Count} families with recipes, in {Milliseconds} ms.");
    }

    static void SortAll()
    {
        var defs = DefDatabase<PhobosGoodsFamilyDef>.AllDefsListForReading;
        figures = defs.Select(d => d.ToFigures()).ToList();
        var byKey = defs.ToDictionary(d => d.defName, d => d, StringComparer.Ordinal);
        var parents = DefDatabase<ThingCategoryDef>.AllDefsListForReading.ToDictionary(c => c.defName, c => c.parent?.defName, StringComparer.Ordinal);
        var sort = new GoodsSort(figures, parents);

        List<ThingDef> goods = DefDatabase<ThingDef>.AllDefsListForReading.Where(IsGood).ToList();
        var fuels = new HashSet<ThingDef>();
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading.Where(Burns))
            foreach (CompProperties_Refuelable refuel in def.comps.OfType<CompProperties_Refuelable>())
                if (refuel.fuelFilter != null) fuels.UnionWith(refuel.fuelFilter.AllowedThingDefs);
        HashSet<ThingDef> ammunition = TurretAmmunition();
        var benches = new Dictionary<ThingDef, List<string>>();
        var recipes = DefDatabase<RecipeDef>.AllDefsListForReading.Where(r => r.products is { Count: > 0 }).ToList();
        foreach (RecipeDef recipe in recipes)
        {
            ThingDef? product = recipe.products[0].thingDef;
            if (product == null) continue;
            if (!benches.TryGetValue(product, out var list)) benches[product] = list = new List<string>();
            list.AddRange(recipe.AllRecipeUsers.Select(u => u.defName));
        }

        Dictionary<string, GoodsSorted> sorted = sort.Sort(goods.Select(def => new GoodsFacts
        {
            Name = def.defName,
            Extension = def.GetModExtension<PhobosGoodsFamilyExtension>()?.family,
            Categories = def.thingCategories?.Select(c => c.defName).ToList() ?? new List<string>(),
            StuffCategories = def.stuffProps?.categories?.Select(c => c.defName).ToList() ?? new List<string>(),
            Fuel = fuels.Contains(def),
            Explosive = def.comps.Any(c => c is CompProperties_Explosive) || ammunition.Contains(def),
            Building = def.category == ThingCategory.Building,
            Benches = benches.TryGetValue(def, out var at) ? at : new List<string>(),
        }));

        familyOf.Clear();
        reasonOf.Clear();
        Sorted = LeftOver = 0;
        foreach (ThingDef def in goods)
        {
            GoodsSorted placed = sorted[def.defName];
            reasonOf[def] = placed.Reason;
            if (placed.Family != null && byKey.TryGetValue(placed.Family, out var family))
            {
                familyOf[def] = family;
                Sorted++;
            }
            else LeftOver++;
        }
        table = GoodsInputRule.Build(Recipes(recipes, goods), Look);
        worths = GoodsInputRule.FamilyWorths(familyOf.Select(pair => (pair.Value.defName, (double)Worth(pair.Key), (double)pair.Key.BaseMass)));
    }

    static bool IsGood(ThingDef def) => GoodsSort.IsGood(def.tradeability != Tradeability.None, def.category == ThingCategory.Item, def.Minifiable,
        def.IsCorpse, def.thingClass != null && typeof(MinifiedThing).IsAssignableFrom(def.thingClass));

    /// <summary>
    /// Whether a thing burns what its refuel part takes: a power plant, or something that gives off heat (a generator, a stove, a campfire, a heater).
    /// Many mods use the refuel part as a loading slot (a missile silo, a satellite launcher), so a refuel part alone is not burning.
    /// </summary>
    static bool Burns(ThingDef def) => def.comps.Any(c => c is CompProperties_HeatPusher
        || (c is CompProperties_Power power && power.compClass != null && typeof(CompPowerPlant).IsAssignableFrom(power.compClass)));

    /// <summary>
    /// Every good a vehicle's turret loads (Vehicle Framework's <c>VehicleTurretDef.ammunition</c>, read by name, so nothing is asked of a game
    /// without it): aircraft bombs and missiles carry no explosive part of the game's, and would otherwise read as components.
    /// </summary>
    static HashSet<ThingDef> TurretAmmunition()
    {
        var found = new HashSet<ThingDef>();
        Type? turret = OptionalMods.TypeNamed("Vehicles.VehicleTurretDef");
        System.Reflection.FieldInfo? field = turret?.GetField("ammunition");
        if (turret == null || field == null) return found;
        foreach (Def def in GenDefDatabase.GetAllDefsInDatabaseForDef(turret))
            if (field.GetValue(def) is ThingFilter filter) found.UnionWith(filter.AllowedThingDefs);
        return found;
    }

    static GoodsLook? Look(string name)
    {
        ThingDef? def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
        if (def == null) return null;
        return new GoodsLook(familyOf.TryGetValue(def, out var family) ? family.defName : null, Worth(def), def.BaseMass);
    }

    static float Worth(ThingDef def) => def.MadeFromStuff && StuffFor(def) is { } stuff ? def.GetStatValueAbstract(StatDefOf.MarketValue, stuff) : def.BaseMarketValue;

    /// <summary>The material a stuffed thing is read as made of: its kinds' stand-in where a family names one, else the game's default.</summary>
    static ThingDef? StuffFor(ThingDef def)
    {
        string? standIn = GoodsInputRule.StandInFor((def.stuffCategories ?? new List<StuffCategoryDef>()).Select(k => k.defName), figures);
        return (standIn == null ? null : DefDatabase<ThingDef>.GetNamedSilentFail(standIn)) ?? GenStuff.DefaultStuffFor(def);
    }

    /// <summary>Every recipe as the input table reads it: the game's own recipes (the made-to-order ones among them), and a cost list for a good no recipe makes.</summary>
    static IEnumerable<GoodsRecipe> Recipes(List<RecipeDef> recipes, List<ThingDef> goods)
    {
        var made = new HashSet<ThingDef>();
        foreach (RecipeDef recipe in recipes)
        {
            ThingDefCountClass first = recipe.products[0];
            if (first.thingDef == null) continue;
            made.Add(first.thingDef);
            var inputs = new List<GoodsInput>();
            foreach (IngredientCount ingredient in recipe.ingredients)
            {
                // A product made of its material: that material is the one its worth was reckoned with (StuffFor), so what the work adds is honest.
                ThingDef? good = ingredient.IsFixedIngredient ? ingredient.FixedIngredient
                    : recipe.productHasIngredientStuff && first.thingDef.MadeFromStuff && StuffFor(first.thingDef) is { } stuff
                        && ingredient.filter.Allows(stuff) ? stuff
                    : Choose(ingredient.filter.AllowedThingDefs);
                if (good != null) inputs.Add(new GoodsInput(good.defName, ingredient.CountRequiredOfFor(good, recipe)));
            }
            yield return new GoodsRecipe { Product = first.thingDef.defName, Count = first.count, Inputs = inputs };
        }
        foreach (ThingDef def in goods)
        {
            if (made.Contains(def) || (def.costList == null && def.costStuffCount <= 0)) continue;
            var inputs = (def.costList ?? new List<ThingDefCountClass>()).Where(c => c.thingDef != null)
                .Select(c => new GoodsInput(c.thingDef.defName, c.count)).ToList();
            if (def.costStuffCount > 0 && StuffFor(def) is { } stuff)
                inputs.Add(new GoodsInput(stuff.defName, def.costStuffCount / Math.Max(0.01f, stuff.VolumePerUnit)));
            yield return new GoodsRecipe { Product = def.defName, Count = 1, Inputs = inputs };
        }
    }

    /// <summary>A choice of inputs read as one good: a kind of material's stand-in where every choice is that material, else the one of middle worth.</summary>
    static ThingDef? Choose(IEnumerable<ThingDef> allowed)
    {
        var list = allowed.ToList();
        string? name = GoodsInputRule.Choose(list.Select(d => new GoodsChoice(d.defName, d.BaseMarketValue,
            d.stuffProps?.categories?.Select(k => k.defName).ToList() ?? new List<string>())).ToList(), figures);
        return name == null ? null : list.First(d => d.defName == name);
    }
}
