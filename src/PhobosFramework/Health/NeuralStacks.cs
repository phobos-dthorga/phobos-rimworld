using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// A mind kept in a stack in somebody's neck, and getting it out whole before their body is used up (Framework 0.1060.0;
/// docs/development/temporary-patches.md, row 37). Altered Carbon 2 does this for the game's own butchering and cremation, and for nobody else: any
/// other machine that takes a body apart destroys the person with it. So a machine that uses up a body asks here first.
/// <para>Reached by name, with no reference to that mod: without it, or once its names change, nothing is found and nothing is done. Nothing is saved.</para>
/// </summary>
public static class NeuralStacks
{
    const string StackHediff = "AlteredCarbon.Hediff_NeuralStack";
    const string TakeOutMethod = "SpawnStack";

    static bool looked;
    static Type? hediffType;
    static MethodInfo? takeOut;

    /// <summary>Why no stack can be taken out by us; null where one can.</summary>
    public static string? WhyNot
    {
        get
        {
            Look();
            return hediffType == null ? "Altered Carbon's neural stack is not there" : takeOut == null ? "Altered Carbon takes a stack out of a body another way now" : null;
        }
    }

    /// <summary>The stack in this body, or null.</summary>
    public static Hediff? In(Pawn? body)
    {
        Look();
        if (hediffType == null || body?.health?.hediffSet?.hediffs is not { } hediffs) return null;
        for (int i = 0; i < hediffs.Count; i++)
        {
            if (hediffType.IsInstanceOfType(hediffs[i])) return hediffs[i];
        }
        return null;
    }

    /// <summary>Whether the neck that holds this stack is still whole enough to give it up. Altered Carbon counts a stack in a ruined neck as gone.</summary>
    public static bool Sound(Hediff stack) => stack.Part != null && stack.pawn.health.hediffSet.GetPartHealth(stack.Part) > 0f;

    /// <summary>
    /// Takes the stack out of a dead body with the person whole in it, by Altered Carbon's own way, and lays it down beside <paramref name="at"/>. Null where there
    /// was none, or it could not be done. Never for the living: taking a stack out kills.
    /// </summary>
    public static Thing? TakeOut(Pawn dead, Map map, IntVec3 at)
    {
        if (!dead.Dead || In(dead) is not { } stack || takeOut == null) return null;
        // A body that is nowhere has only the place it died, which may be on another map.
        if (dead.MapHeld == null) dead.Position = at;
        if (takeOut.Invoke(stack, new object?[] { false, ThingPlaceMode.Near, null, false, map, false }) is not Thing taken) return null;
        if (taken.Spawned) taken.DeSpawn();
        GenPlace.TryPlaceThing(taken, at, map, ThingPlaceMode.Near);
        return taken;
    }

    /// <summary>As <see cref="TakeOut"/>, for a machine about to use the body up: says that it was done, and notes it for testing under
    /// <paramref name="machine"/>.</summary>
    public static Thing? KeepFrom(Pawn dead, Map map, IntVec3 at, string machine)
    {
        if (TakeOut(dead, map, at) is not { } taken) return null;
        Messages.Message("PhobosFramework_StackKept".Translate(dead.LabelShort.Named("DEAD")), taken, MessageTypeDefOf.NeutralEvent);
        bool held = taken.Spawned && In(dead) == null;
        if (Seen.WantsResult("framework.stack-kept", held, taken))
            Seen.Result("framework.stack-kept", held, taken, machine + ": " + dead.LabelShort + ", " + taken.LabelNoCount);
        return taken;
    }

    static void Look()
    {
        if (looked) return;
        looked = true;
        if (!OptionalMods.IsActive(OptionalMods.AlteredCarbon)) return;
        hediffType = OptionalMods.TypeNamed(StackHediff);
        takeOut = hediffType == null ? null : AccessTools.Method(hediffType, TakeOutMethod,
            new[] { typeof(bool), typeof(ThingPlaceMode), typeof(Caravan), typeof(bool), typeof(Map), typeof(bool) });
        if (WhyNot is { } why) FrameworkMod.Logger.Warn(why + ": a stack still in a body is lost when a bone works or a necro-ripper uses the body up.");
    }
}
