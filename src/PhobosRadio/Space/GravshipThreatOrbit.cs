using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The threats that come after a gravship in Vanilla Gravship Expanded's second chapter: warplatforms, enemy gravships, clusters and the salvagers' station
/// (Radio 0.606.0; docs/development/things-in-orbit.md, TO15 and TO16; the owner's card to-gravship-warning, 29 Dec 2026: "Yes"). Read by name and never
/// changed: when one comes, where, and when it is beaten stay that mod's own. A missile bursts on its open map, and what then still stands fights on.
/// <para>That mod tells of a threat before it comes, so ours says nothing more; the launcher may be given its order in advance.</para>
/// </summary>
internal sealed class GravshipThreatOrbit : OrbitSource
{
    /// <summary>What is found by name, looked up only once that mod is known to be there.</summary>
    static class Names
    {
        public static readonly Type? Threat = AccessTools.TypeByName("VanillaGravshipExpanded2.MapParent_WarPlatform");
        public static readonly FieldInfo? Beaten = AccessTools.Field("VanillaGravshipExpanded2.MapParent_WarPlatform:defeated");
        public static readonly FieldInfo? Instance = AccessTools.Field("VanillaGravshipExpanded2.WorldComponent_GravshipCombat:Instance");
        public static readonly FieldInfo? Incoming = AccessTools.Field("VanillaGravshipExpanded2.WorldComponent_GravshipCombat:incomingWarplatform");
        public static readonly FieldInfo? Arrives = AccessTools.Field("VanillaGravshipExpanded2.WorldComponent_GravshipCombat:warplatformTick");
        public static readonly FieldInfo? Which = AccessTools.Field("VanillaGravshipExpanded2.WorldComponent_GravshipCombat:activeThreatDef");
    }

    /// <summary>The salvagers' station counts down to a demand, and comes only if it is not paid: nothing is promised, so no order can wait for it.</summary>
    const string Demand = "VGE_SalvagerStation";

    static readonly OptionalTie Tie = new("vanillaexpanded.gravship2", "missiles at a gravship's hunters in orbit",
        static () => new object?[] { Names.Threat, Names.Beaten, Names.Instance, Names.Incoming, Names.Arrives, Names.Which });

    /// <summary>The source, or null without that mod.</summary>
    public static GravshipThreatOrbit? Make() => Tie.Works ? new GravshipThreatOrbit() : null;

    public override bool Speaks(WorldObject thing) => Names.Threat!.IsInstanceOfType(thing);

    // Its own letter and alert told of it.
    public override bool Told(WorldObject thing) => true;

    public override float SquareMetres(WorldObject thing, RadioRulesDef rules) => rules.orbitStationSquareMetres;

    /// <summary>An enemy whatever its faction thinks of the colony elsewhere: it is firing on the player's ship.</summary>
    public override OrbitStand Stand(WorldObject thing, out Faction? faction)
    {
        faction = thing.Faction;
        return OrbitStand.Hostile;
    }

    public override bool MayBeStruck(WorldObject thing) => true;

    static bool Beaten(WorldObject thing) => Names.Beaten!.GetValue(thing) is true;

    // Beaten, it falls apart by itself, and that mod lets the player fetch what is left. It has a map from the moment it comes; without one it is over too.
    public override string? NeverStruck(WorldObject thing) => Beaten(thing) || OpenMap(thing) == null ? "PhobosOrbitStrike_NeverBeaten".Translate().Resolve() : null;

    public override Map? OpenMap(WorldObject thing) => thing is MapParent { HasMap: true } threat ? threat.Map : null;

    /// <summary>One missile seldom ends it, and never by our word (TO16).</summary>
    public override string? Struck(WorldObject thing, OrbitStand stand, bool brokeUp) => "PhobosOrbitStrike_ThreatFightsOn".Translate().Resolve();

    static WorldObject? Newest(bool withMap) =>
        Find.WorldObjects.AllWorldObjects.Where(thing => Names.Threat!.IsInstanceOfType(thing) && !Beaten(thing) && thing is MapParent parent && parent.HasMap == withMap)
            .OrderByDescending(static thing => thing.ID).FirstOrDefault();

    public override ComingToOrbit? Coming()
    {
        if (Names.Instance!.GetValue(null) is not { } hunt) return null;
        if (Names.Incoming!.GetValue(hunt) is true && Names.Which!.GetValue(hunt) is Def which && which.defName != Demand && Names.Arrives!.GetValue(hunt) is int arrives)
            return new ComingToOrbit(which.label.NullOrEmpty() ? which.defName : which.LabelCap.Resolve(), Mathf.Max(0, arrives - Find.TickManager.TicksGame));
        // It is here, and its map is being made.
        return Newest(withMap: false) is { } landing ? new ComingToOrbit(landing.LabelCap, 0) : null;
    }

    public override WorldObject? Came() => Newest(withMap: true);
}
