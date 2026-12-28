using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace Phobos.Framework.Incidents;

/// <summary>
/// A raid's vehicles fall behind its people when their radios are jammed as they arrive (Framework 0.548.0; docs/development/npc-radios.md, NR5, VR6 in
/// docs/development/vehicleraid-tie-in.md; the owner's card of 8 Dec 2026). The D'thorga Radio Framework decides that a raid's net is jammed where it comes
/// in and says so here (<see cref="Hold"/>); VehicleRaid Framework's vehicles for that raid then wait in its own "hold, then assault" way for that long before
/// they go in, as if they had lost touch. It changes when they go in, never whether, how many or which: the storyteller's raid is untouched. Without
/// VehicleRaid nothing happens. Nothing is saved: a hold is asked for and taken within the same moment the raid arrives.
/// <para>Cost: one small list while a raid arrives; one look when one of its vehicle groups is made.</para>
/// </summary>
public static class RaidVehiclesBehind
{
    /// <summary>How long a mark waits for its raid's vehicles to be grouped: they are grouped as the raid arrives.</summary>
    const int MarkLastsTicks = GenDate.TicksPerHour;

    sealed record Mark(Map Map, Faction Faction, int HoldTicks, int Until);
    static readonly List<Mark> marks = new();

    /// <summary>The raid of this faction arriving on this map now has its radios jammed: its vehicles, if it brings any, wait this many ticks.</summary>
    public static void Hold(Map map, Faction faction, int holdTicks)
    {
        if (map == null || faction == null || holdTicks <= 0) return;
        int now = Find.TickManager.TicksGame;
        marks.RemoveAll(mark => mark.Until < now || mark.Map == map && mark.Faction == faction);
        marks.Add(new Mark(map, faction, holdTicks, now + MarkLastsTicks));
    }

    /// <summary>The hold for a vehicle group of this faction on this map, or 0. Kept for every group the raid makes while the mark lasts.</summary>
    internal static int HoldFor(Map? map, Faction? faction)
    {
        if (marks.Count == 0 || map == null || faction == null) return 0;
        int now = Find.TickManager.TicksGame;
        foreach (Mark mark in marks)
            if (mark.Map == map && mark.Faction == faction && mark.Until >= now) return mark.HoldTicks;
        return 0;
    }
}

/// <summary>
/// VehicleRaid's vehicle group for a jammed raid holds before it assaults (Framework 0.548.0, VR6 and NR5). A by-name prefix on its group's graph: where the
/// group would go in at once, it is given its own hold-then-assault behaviour, for the hold the Radio asked for; a group already set to hold keeps its own.
/// The hold has its own ways out (the people it rides with engaged, or leaving), so the vehicles are never left standing. On the patch watch
/// (config/patch-watch.json) until VehicleRaid offers a way to ask for a hold.
/// </summary>
[HarmonyPatch]
internal static class Patch_VehicleRaid_CreateGraph_FallBehind
{
    static FieldInfo? behaviour, hold;
    static object? holdThenAssault, immediate;

    static bool Prepare()
    {
        if (!OptionalMods.IsActive(OptionalMods.VehicleRaid) || TargetMethod() == null) return false;
        behaviour = AccessTools.Field("VehicleRaidFramework.LordJob_VehicleRaid:raidBehavior");
        hold = AccessTools.Field("VehicleRaidFramework.LordJob_VehicleRaid:holdTicks");
        Type? kind = AccessTools.TypeByName("VehicleRaidFramework.VRF_NaturalRaidBehavior");
        if (behaviour == null || hold == null || kind == null || !Enum.IsDefined(kind, "HoldThenAssault") || !Enum.IsDefined(kind, "ImmediateAssault")) return false;
        holdThenAssault = Enum.Parse(kind, "HoldThenAssault");
        immediate = Enum.Parse(kind, "ImmediateAssault");
        return true;
    }

    static MethodBase? TargetMethod() => AccessTools.Method("VehicleRaidFramework.LordJob_VehicleRaid:CreateGraph");

    static void Prefix(LordJob __instance)
    {
        if (__instance.lord is not { } group) return;
        int ticks = RaidVehiclesBehind.HoldFor(group.Map, group.faction);
        if (ticks <= 0) return;
        if (!Equals(behaviour!.GetValue(__instance), immediate)) return;
        behaviour.SetValue(__instance, holdThenAssault);
        hold!.SetValue(__instance, ticks);
        Messages.Message("PhobosRaidNet_VehiclesBehind".Translate(group.faction.Name.Named("FACTION")), MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("framework.vehicleraid.fall-behind")) Seen.Note("framework.vehicleraid.fall-behind", null, group.faction.Name, null,
            new[] { new KeyValuePair<string, double>("hours", ticks / (double)GenDate.TicksPerHour) });
    }
}
