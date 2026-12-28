using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>How large a town is, smallest first.</summary>
public enum TownSize
{
    Village,
    Town,
    LargeTown,
    City,
}

/// <summary>
/// A kind of town (Framework 0.446.0; docs/development/living-region.md, LR28): its size and how many live there. Data, so a mod with kinds of its own adds a Def for each, or
/// its plans' names to one of ours.
/// </summary>
public class PhobosTownKindDef : Def
{
    public TownSize size = TownSize.Village;
    /// <summary>How many people live in one, about: each town differs from it by up to a quarter.</summary>
    public int people = 100;
    /// <summary>The faction's tech levels it is found at.</summary>
    public TechLevel minTechLevel = TechLevel.Undefined;
    public TechLevel maxTechLevel = TechLevel.Archotech;
    /// <summary>How often a town is of this kind, beside the others of its level; 0 for one that is only ever read from a plan.</summary>
    public float commonality;
    /// <summary>The Defs of other mods that mean this kind, by name (<see cref="PhobosTownPlanSourceDef"/>). One whose mod is absent does nothing.</summary>
    public List<string> plans = new();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (people <= 0) yield return "people must be above 0";
        if (minTechLevel > maxTechLevel) yield return "minTechLevel is above maxTechLevel";
        if (commonality <= 0f && plans.Count == 0) yield return "no town is ever of this kind: it has no commonality and no plans";
    }
}

/// <summary>
/// A mod that gives each town a plan of its own (Framework 0.446.0): the part it puts on a place on the world map, and its own public method, taking nothing, that says which
/// Def the place's plan is. The method must only answer, never choose one for good.
/// </summary>
public class PhobosTownPlanSourceDef : Def
{
    /// <summary>The world object comp, by full name.</summary>
    public string compClass = "";
    /// <summary>Its public method that returns the plan's Def, or null.</summary>
    public string planMethod = "";
}

/// <summary>What a town is: its kind, and how many live there.</summary>
public sealed record TownKind(PhobosTownKindDef Def, int People)
{
    public TownSize Size => Def.size;
}

/// <summary>
/// The kind and size of every town on the world map (Framework 0.446.0; docs/development/living-region.md, LR28; the owner, 4 Dec 2026, of the "metropolis" and "vicus" in their
/// game: "We should absolutely take advantage of this, even as a soft-dependency"). Read from a mod that gives towns plans (<see cref="PhobosTownPlanSourceDef"/>), where it has one for
/// the town; else drawn from the town's own number among the kinds of its faction's level, leaning bigger on good land and smaller on poor where the land
/// shapes towns (<see cref="LandQuality"/>, Framework 0.499.0, LM7). Nothing is saved, and nothing is chosen for the other mod.
/// <para>Cost: one look for each town, the first time it is asked for, and again when its owner or its level changes; a dictionary look-up after that.</para>
/// </summary>
public static class TownKinds
{
    static readonly Dictionary<int, (FactionDef Faction, TechLevel Tech, bool Land, TownKind? Kind)> known = new();
    static readonly HashSet<string> failed = new();
    static World? world;
    static List<PhobosTownKindDef>? kinds;
    static List<TownKindChoice>? choices;

    /// <summary>The number a town's own draws start from: its own and the world's.</summary>
    public static int SeedOf(Settlement town) => Gen.HashCombineInt(town.ID, Find.World.info.Seed);

    /// <summary>
    /// Towns whose people another part counts itself (Framework 0.623.0; docs/development/client-states-wars-diplomacy.md, CS2): a client state's towns,
    /// founded by a few and grown since. Given a town, the people it holds, or null to draw them as for any town. Its kind stays the one drawn.
    /// </summary>
    public static Func<Settlement, int?>? PeopleCounted;

    /// <summary>What a town is, or null for one of the player's own, one with no owner, and the places of machines and insects.</summary>
    public static TownKind? Of(Settlement town)
    {
        if (town.Faction is not { IsPlayer: false, def.humanlikeFaction: true } faction) return null;
        if (world != Find.World)
        {
            world = Find.World;
            known.Clear();
        }
        bool land = LandQuality.ShapesTowns;
        TownKind? kind;
        if (known.TryGetValue(town.ID, out var held) && held.Faction == faction.def && held.Tech == faction.def.techLevel && held.Land == land) kind = held.Kind;
        else
        {
            kind = WorkOut(town, faction, land);
            known[town.ID] = (faction.def, faction.def.techLevel, land, kind);
        }
        return kind != null && PeopleCounted?.Invoke(town) is int people ? kind with { People = people } : kind;
    }

    static TownKind? WorkOut(Settlement town, Faction faction, bool land)
    {
        kinds ??= DefDatabase<PhobosTownKindDef>.AllDefsListForReading.ToList();
        choices ??= kinds.Select(kind => new TownKindChoice((int)kind.minTechLevel, (int)kind.maxTechLevel, kind.commonality, kind.plans, (int)kind.size)).ToList();
        int seed = SeedOf(town);
        string? plan = PlanOf(town);
        double? score = land ? LandQuality.Of(town.Tile) : null;
        int at = TownKindRule.Pick(seed, (int)faction.def.techLevel, plan, choices, score);
        if (at < 0) return null;
        bool byPlan = plan != null && kinds[at].plans.Contains(plan);
        // A town another mod gives a plan keeps its plan's size, and its people.
        if (byPlan) score = null;
        if (score is double landScore && Seen.Wants("world.town-kind-land", null, LandQuality.MadeWithIt ? "new world" : "running world"))
            Seen.Note("world.town-kind-land", null, town.LabelCap + ": " + kinds[at].label, LandQuality.MadeWithIt ? "new world" : "running world",
                new[] { new KeyValuePair<string, double>("land", landScore) });
        if (Seen.Wants("world.town-kind", null, byPlan ? "by its plan" : "drawn"))
            Seen.Note("world.town-kind", null, town.LabelCap + ": " + kinds[at].label + (plan == null ? "" : " (" + plan + ")"), byPlan ? "by its plan" : "drawn");
        return new TownKind(kinds[at], TownKindRule.People(seed, kinds[at].people, score));
    }

    /// <summary>The name of the Def another mod builds this town by, or null.</summary>
    static string? PlanOf(Settlement town)
    {
        foreach (PhobosTownPlanSourceDef source in DefDatabase<PhobosTownPlanSourceDef>.AllDefsListForReading)
        {
            if (failed.Contains(source.defName) || OptionalMods.TypeNamed(source.compClass) is not { } type) continue;
            WorldObjectComp? comp = town.AllComps.FirstOrDefault(type.IsInstanceOfType);
            if (comp == null) continue;
            MethodInfo? method = type.GetMethod(source.planMethod, BindingFlags.Public | BindingFlags.Instance, null, Type.EmptyTypes, null);
            try
            {
                if (method == null) throw new MissingMethodException(source.compClass, source.planMethod);
                if (method.Invoke(comp, null) is Def plan) return plan.defName;
            }
            catch (Exception error)
            {
                // Asked no more: towns are of our own kinds from here on, and the rest works as it would without that mod.
                failed.Add(source.defName);
                FrameworkMod.Logger.Warn(source.compClass + "." + source.planMethod + " could not say what a town is (" + source.defName + "): " + (error.InnerException ?? error).Message
                    + ". Towns not yet looked at are of D'thorga Framework's own kinds.");
            }
        }
        return null;
    }
}
