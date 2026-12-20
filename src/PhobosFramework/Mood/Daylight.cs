using System;
using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Mood;

/// <summary>
/// A daylight panel (Framework 0.822.0; PE19 of docs/development/strategic-submarine-people.md, the owner's card pe-daylight, "As
/// outdoors under a thin roof"): a ceiling light bright and cool enough to stand in for the sky. The cells it lights, within its radius and in
/// its own room, are a daylight room, where the need for the outdoors rises as it does outdoors under a thin roof. Any building may carry
/// one; its power, if it has any, is the price, and it lights nothing while unpowered.
/// </summary>
public class CompProperties_PhobosDaylight : CompProperties
{
    /// <summary>How far it lights, cells, in its own room [A: about a sun lamp's grow radius].</summary>
    public float radius = 5.8f;

    public CompProperties_PhobosDaylight() => compClass = typeof(CompPhobosDaylight);
}

/// <summary>A daylight panel standing on a map, listed by its map, so a person's need looks at a handful of panels, never every building.</summary>
public class CompPhobosDaylight : ThingComp
{
    CompPowerTrader? power; // a cache, worked out again at every spawn

    public CompProperties_PhobosDaylight Props => (CompProperties_PhobosDaylight)props;

    /// <summary>The daylight panels standing on a map.</summary>
    public static IReadOnlyList<CompPhobosDaylight> On(Map map) => MapRegistry<CompPhobosDaylight>.On(map);

    /// <summary>Whether it lights now: powered, or needing no power.</summary>
    public bool Lit => parent.Spawned && (power == null || power.PowerOn);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        MapRegistry<CompPhobosDaylight>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<CompPhobosDaylight>.Remove(map, this);
    }

    /// <summary>Whether it lights this person: on, within its radius, and in its own room.</summary>
    public bool Lights(Pawn pawn) =>
        Lit && pawn.Map == parent.Map && pawn.Position.InHorDistOf(parent.Position, Props.radius) && pawn.GetRoom() == parent.GetRoom();

    public override string CompInspectStringExtra() =>
        (Lit ? "PhobosDaylight_Lit" : "PhobosDaylight_Dark").Translate().Resolve();
}

/// <summary>
/// The need for the outdoors where the game's own sum does not see the place (PE18, PE19): a daylight room, and people who are not on a map
/// but are somewhere with a roof, such as riders in a boat below the surface. Each answers a rate a day, as the game's need counts it, or
/// nothing, and then the game's own sum stands. Cheap: a map with no daylight panel costs one count a person, and an unregistered case
/// nothing.
/// </summary>
public static class OutdoorsRates
{
    static readonly List<Func<Pawn, double?>> unspawned = new();

    /// <summary>
    /// A rate a day for a person who is not on a map (the game counts them as under open sky, +8 a day [C]), or null to leave them to the
    /// game: registered by the mod that knows where they are (D'thorga Submarines, for her riders).
    /// </summary>
    public static void RegisterUnspawned(Func<Pawn, double?> rate) => unspawned.Add(rate);

    /// <summary>The rate a day our places give this person, or null to leave them to the game's own sum.</summary>
    public static double? For(Pawn pawn)
    {
        if (!pawn.Spawned)
        {
            for (int i = 0; i < unspawned.Count; i++)
                if (unspawned[i](pawn) is double rate) return rate;
            return null;
        }
        IReadOnlyList<CompPhobosDaylight> panels = CompPhobosDaylight.On(pawn.Map);
        if (panels.Count == 0) return null;
        Map map = pawn.Map;
        IntVec3 at = pawn.Position;
        // Outdoors, or indoors with no roof at all, the game already gives more than a daylight room.
        if (at.UsesOutdoorTemperature(map) || at.GetRoof(map) == null) return null;
        for (int i = 0; i < panels.Count; i++)
        {
            if (!panels[i].Lights(pawn)) continue;
            if (Seen.Wants("outdoors.daylight", panels[i].parent)) Seen.Note("outdoors.daylight", panels[i].parent, pawn.LabelShort);
            return SettlingLineRule.OutdoorsDaylightPerDay;
        }
        return null;
    }
}

/// <summary>
/// The need for the outdoors, for our places (PE18, PE19). A prefix that runs the game's own step on our rate and skips the original only when
/// one of <see cref="OutdoorsRates"/> answers: the original works its rate from the roof over the cell alone, and has no hook for a rate given
/// from elsewhere. Every other person, and every case where the need is off or frozen, runs the game's own.
/// </summary>
[HarmonyPatch(typeof(Need_Outdoors), nameof(Need_Outdoors.NeedInterval))]
static class OutdoorsRatePatch
{
    static readonly AccessTools.FieldRef<Need_Outdoors, float> LastDelta = AccessTools.FieldRefAccess<Need_Outdoors, float>("lastEffectiveDelta");
    static readonly AccessTools.FieldRef<Need, Pawn> PawnOf = AccessTools.FieldRefAccess<Need, Pawn>("pawn");
    static readonly Func<Need, bool> IsFrozen = AccessTools.MethodDelegate<Func<Need, bool>>(AccessTools.PropertyGetter(typeof(Need), "IsFrozen"));

    static bool Prefix(Need_Outdoors __instance)
    {
        Pawn pawn = PawnOf(__instance);
        if (pawn == null || pawn.Dead || pawn.needs == null || pawn.needs.PrefersIndoors || IsFrozen(__instance)) return true;
        if (OutdoorsRates.For(pawn) is not double perDay) return true;
        float before = __instance.CurLevel;
        __instance.CurLevel = (float)SettlingLineRule.OutdoorsStep(before, perDay, pawn.InBed(), SettlingLineRule.OutdoorsThinRoofFloor);
        LastDelta(__instance) = __instance.CurLevel - before;
        return false;
    }
}
