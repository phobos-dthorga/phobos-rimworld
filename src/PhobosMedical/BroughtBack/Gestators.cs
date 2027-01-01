using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework;
using Phobos.Framework.Health;
using RimWorld;
using Verse;

namespace Phobos.Medical.BroughtBack;

/// <summary>What a gestator is doing, read once.</summary>
public readonly record struct GestatorLook(bool Ours, bool Spoiled, bool Ready, bool Started, Pawn? Body, float Progress, int TicksLeft, float Cost);

/// <summary>
/// Altered Carbon's sleeve gestator, its stacks and its operation, reached by name with no reference to that mod (read in its 1.7 code, 1 Jan 2027). We only give the orders
/// its own buttons give, in its own way, and its own people's work does the rest. Where a name has gone, <see cref="Work"/> is false and nobody is brought back by us.
/// </summary>
public static class Gestators
{
    const string Names = "AlteredCarbon.";

    static bool looked;
    static string? missing;
    static Type gestator = null!, stack = null!;
    static FieldInfo state = null!, toMend = null!, toGrow = null!, spoiled = null!, recipes = null!, recipeIn = null!, windowBody = null!, windowTicks = null!, windowCost = null!;
    static PropertyInfo inner = null!, stored = null!, progress = null!, allTicks = null!, cost = null!;
    static MethodInfo reset = null!, mayMend = null!, grow = null!, cancel = null!, order = null!, begin = null!;
    static ConstructorInfo window = null!;
    static object idle = null!, ordered = null!;

    /// <summary>Whether Altered Carbon is here with everything this needs.</summary>
    public static bool Work
    {
        get
        {
            if (!looked) Find();
            return missing == null;
        }
    }

    static void Find()
    {
        looked = true;
        missing = "";
        if (!OptionalMods.IsActive(OptionalMods.AlteredCarbon)) return;
        missing = null;
        gestator = TypeOf("Building_SleeveGestator");
        stack = TypeOf("NeuralStack");
        Type bench = TypeOf("Building_Incubator"), states = TypeOf("IncubatorState"), utils = TypeOf("AC_Utils"), chooser = TypeOf("Window_SleeveCustomization"), install = TypeOf("StackInstallInfo"),
            operation = TypeOf("Recipe_InstallNeuralStack");
        if (missing == null)
        {
            state = Field(bench, "incubatorState");
            toMend = Field(gestator, "corpseToRepurpose");
            toGrow = Field(gestator, "sleeveForGrowing");
            spoiled = Field(gestator, "innerPawnIsDead");
            recipes = Field(utils, "stackRecipesByDef");
            recipeIn = Field(install, "recipe");
            windowBody = Field(chooser, "curSleeve");
            windowTicks = Field(chooser, "ticksToGrow");
            windowCost = Field(chooser, "growCost");
            inner = Property(gestator, "InnerPawn");
            stored = Property(gestator, "StoredPawnOrCorpse");
            progress = Property(bench, "GrowthProgress");
            allTicks = Property(gestator, "TotalTicksToGrow");
            cost = Property(gestator, "TotalGrowthCost");
            reset = Method(gestator, "Reset");
            mayMend = Method(gestator, "BodyCanBeReused", typeof(Pawn));
            grow = Method(gestator, "StartGrowth", typeof(Pawn), typeof(Xenogerm), typeof(int), typeof(int), typeof(int));
            cancel = Method(gestator, "OrderToCancel");
            order = Method(stack, "InstallStackRecipe", typeof(Pawn), typeof(RecipeDef));
            begin = Method(chooser, "Init", typeof(PawnKindDef), typeof(Gender?));
            Operation = Method(operation, "ApplyOnPawn", typeof(Pawn), typeof(BodyPartRecord), typeof(Pawn), typeof(List<Thing>), typeof(Bill));
            window = AccessTools.Constructor(chooser, new[] { gestator }) ?? Gone<ConstructorInfo>("Window_SleeveCustomization")!;
            if (missing == null && !(Enum.TryParse(states, "Inactive", out idle!) && Enum.TryParse(states, "ToBeActivated", out ordered!))) Gone<object>("IncubatorState");
        }
        if (missing != null) Log.Warning(MedicalMod.LogPrefix + " Nobody is brought back by standing order: Altered Carbon has changed (" + missing + ").");
    }

    /// <summary>The method that puts a stack in somebody, for the check before it: null where it was not found.</summary>
    public static MethodInfo? Operation { get; private set; }

    static Type TypeOf(string name) => OptionalMods.TypeNamed(Names + name) ?? Gone<Type>(name) ?? typeof(object);
    static FieldInfo Field(Type type, string name) => AccessTools.Field(type, name) ?? Gone<FieldInfo>(type.Name + "." + name)!;
    static PropertyInfo Property(Type type, string name) => AccessTools.Property(type, name) ?? Gone<PropertyInfo>(type.Name + "." + name)!;
    static MethodInfo Method(Type type, string name, params Type[] takes) => AccessTools.Method(type, name, takes) ?? Gone<MethodInfo>(type.Name + "." + name)!;

    static T? Gone<T>(string name) where T : class
    {
        missing ??= name;
        return null;
    }

    // ---- Gestators ----

    /// <summary>The colony's gestators on this map.</summary>
    public static List<Building> On(Map map)
    {
        var found = new List<Building>();
        List<Building> all = map.listerBuildings.allBuildingsColonist;
        for (int i = 0; i < all.Count; i++)
        {
            if (gestator.IsInstanceOfType(all[i])) found.Add(all[i]);
        }
        return found;
    }

    /// <summary>Whether nobody is in it and nothing is ordered in it.</summary>
    public static bool Free(Building at) =>
        inner.GetValue(at) == null && toMend.GetValue(at) == null && toGrow.GetValue(at) == null && Equals(state.GetValue(at), idle) && !at.IsForbidden(Faction.OfPlayer);

    public static bool Powered(Building at) => at.GetComp<CompPowerTrader>() is not { PowerOn: false } && at.GetComp<CompBreakdownable>() is not { BrokenDown: true };

    /// <summary>What it runs on, and how much of it is in it.</summary>
    public static (ThingDef? Fuel, float Held) FuelOf(Building at) =>
        at.GetComp<CompRefuelable>() is { } tank ? (tank.Props.fuelFilter.AnyAllowedDef, tank.Fuel) : (null, 0f);

    /// <summary>Whether it is at work on this body, or on the one of this number, and how far it is.</summary>
    public static GestatorLook Look(Building at, Corpse? body, int number)
    {
        var inside = inner.GetValue(at) as Pawn;
        bool ours = body != null && (toMend.GetValue(at) == body || stored.GetValue(at) == body)
            || number >= 0 && (inside?.thingIDNumber == number || toGrow.GetValue(at) is Pawn { } next && next.thingIDNumber == number);
        float done = inside == null ? 0f : (float)progress.GetValue(at)!;
        int whole = (int)allTicks.GetValue(at)!;
        bool resting = Equals(state.GetValue(at), idle);
        return new GestatorLook(ours, spoiled.GetValue(at) is true, inside is { Dead: false } && resting && done >= 1f, inside != null, inside, done,
            (int)(whole * (1f - done)), (float)cost.GetValue(at)!);
    }

    /// <summary>Whether a body could be mended once its stack is out: whole enough, with its head, and of a kind that machine takes.</summary>
    public static bool CouldMend(Corpse body, Building? by)
    {
        if (body.Destroyed || body.InnerPawn is not { } dead || !dead.health.hediffSet.HasHead || body.GetRotStage() == RotStage.Dessicated) return false;
        return by == null ? dead.RaceProps.Humanlike && dead.DevelopmentalStage.Adult() : mayMend.Invoke(by, new object[] { dead }) is true;
    }

    /// <summary>Orders a body mended, as the mod's own button does; its people carry the body over.</summary>
    public static void Mend(Building at, Corpse body)
    {
        reset.Invoke(at, null);
        toMend.SetValue(at, body);
        state.SetValue(at, ordered);
        body.SetForbidden(false, warnOnFail: false);
    }

    /// <summary>
    /// Orders a new body grown: of their kind and sex and near their age, at the quality and the price the mod's own window opens with. The window is made and never shown.
    /// Gives the number of the body, or -1 where it could not be done.
    /// </summary>
    public static int Grow(Building at, PawnKindDef kind, Gender sex, int age)
    {
        object made = window.Invoke(new object[] { at });
        begin.Invoke(made, new object?[] { kind, sex });
        if (windowBody.GetValue(made) is not Pawn body) return -1;
        grow.Invoke(at, new object?[] { body, null, windowTicks.GetValue(made), windowCost.GetValue(made), age });
        return body.thingIDNumber;
    }

    /// <summary>The body inside is lost, or nobody wants it any more: the mod's own people clear it out.</summary>
    public static void Clear(Building at)
    {
        cancel.Invoke(at, null);
        toMend.SetValue(at, null);
    }

    // ---- The operation ----

    /// <summary>The operation that fits this stack, or null.</summary>
    public static RecipeDef? OperationFor(Thing theirs) =>
        recipes.GetValue(null) is IDictionary all && all.Contains(theirs.def) && all[theirs.def] is { } info ? recipeIn.GetValue(info) as RecipeDef : null;

    /// <summary>Whether this empty body can be given that stack: the mod's own rule, which refuses a body with a receiver and the races that take none.</summary>
    public static bool Takes(Pawn empty, RecipeDef recipe)
    {
        foreach (BodyPartRecord part in recipe.Worker.GetPartsToApplyOn(empty, recipe))
        {
            if (recipe.Worker.AvailableOnNow(empty, part)) return true;
        }
        return false;
    }

    /// <summary>Orders this stack fitted in this empty body, as the mod's own button does. Gives the bill, or null where it was refused.</summary>
    public static Bill_Medical? Order(Thing theirs, Pawn empty, RecipeDef recipe)
    {
        if (!stack.IsInstanceOfType(theirs)) return null;
        order.Invoke(theirs, new object[] { empty, recipe });
        List<Bill> bills = empty.BillStack.Bills;
        for (int i = bills.Count - 1; i >= 0; i--)
        {
            if (bills[i] is Bill_Medical bill && bill.recipe == recipe) return bill;
        }
        return null;
    }
}
