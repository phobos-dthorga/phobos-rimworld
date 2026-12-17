using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>A launch bay's figures (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB1).</summary>
public class CompProperties_PhobosLaunchBay : CompProperties
{
    /// <summary>How its launch looks: a cold look opens the building's hatch first, a hot one sets off its backblast (the launch kit's).</summary>
    public PhobosLaunchLookDef? look;
    /// <summary>The rising missile's picture, pointing up.</summary>
    [NoTranslate] public string bodyTexPath = "";

    public CompProperties_PhobosLaunchBay() => compClass = typeof(CompPhobosLaunchBay);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (look == null) yield return "a launch bay needs a look";
        if (parentDef.comps.FirstOrDefault(static c => c is CompProperties_Refuelable) is not CompProperties_Refuelable fuel)
        {
            yield return "a launch bay is loaded as fuel, so it needs a CompProperties_Refuelable";
            yield break;
        }
        ThingDef? load = fuel.fuelFilter?.AllowedThingDefs.FirstOrDefault();
        if (PhobosLaunchLoadExtension.Of(load) == null) yield return "its fuel filter's first item needs a PhobosLaunchLoadExtension (its load)";
    }
}

/// <summary>
/// One launch bay, holding one load (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB1, TB10, TB20): a silo of ours on land,
/// and in time each of a submarine's tubes. A colonist loads it as the game refuels (so a hauler brings the load), and what the load does is its
/// item's <see cref="PhobosLaunchLoadExtension"/>. A strike load fires on the player's order at a place on the world map, handed to the world as a
/// <see cref="WorldObject_PhobosMissile"/>; an interceptor stands ready and fires by itself through <see cref="MissileDefence"/>. The launch on the
/// map is the launch kit's (<see cref="LaunchKit.PlayFrom"/>), so the hatch and backblast are its.
/// <para>Cost: a strike bay, nothing between orders. An interceptor bay, a rare tick that asks one short list while nothing hostile flies.</para>
/// </summary>
public class CompPhobosLaunchBay : ThingComp
{
    public CompProperties_PhobosLaunchBay Props => (CompProperties_PhobosLaunchBay)props;

    CompRefuelable? Fuel => parent.TryGetComp<CompRefuelable>();

    /// <summary>The load this bay takes: the first item its fuel filter allows.</summary>
    public ThingDef? LoadDef => Fuel?.Props.fuelFilter?.AllowedThingDefs.FirstOrDefault();

    public PhobosLaunchLoadExtension? Figures => PhobosLaunchLoadExtension.Of(LoadDef);

    public bool Loaded => Fuel is { Fuel: >= 1f };

    bool Powered => parent.TryGetComp<CompPowerTrader>() is not { PowerOn: false };

    /// <summary>An interceptor bay, loaded, powered and on its map.</summary>
    public bool ReadyToIntercept => parent.Spawned && Figures is { kind: LaunchLoadKind.Intercept } && Loaded && Powered;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        if (Figures is { kind: LaunchLoadKind.Intercept }) MissileDefence.Add(this, parent.Map);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MissileDefence.Remove(this, map);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (ReadyToIntercept && MissileDefence.AnyInAir) MissileDefence.Look(parent.Map);
    }

    /// <summary>Why the bay cannot fire at all now, or null.</summary>
    public string? Refusal()
    {
        if (!Loaded) return "PhobosLaunchBay_NotLoaded".Translate().Resolve();
        if (!Powered) return "PhobosLaunchBay_NoPower".Translate().Resolve();
        return null;
    }

    /// <summary>Why a strike cannot be sent at this tile, or null: out of reach, nothing there to strike, or not at war with whoever holds it.</summary>
    public string? TargetRefusal(PlanetTile tile) => MissileOrders.Refusal(parent.Map?.Tile ?? PlanetTile.Invalid, Figures, tile);

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || Figures is not { kind: LaunchLoadKind.Strike } figures) yield break;
        var fire = new Command_Action
        {
            defaultLabel = "PhobosLaunchBay_FireLabel".Translate(),
            defaultDesc = "PhobosLaunchBay_FireDesc".Translate(figures.reachKm.ToString("#,0").Named("REACH")),
            icon = TexCommand.Attack,
            action = Pick,
        };
        if (Refusal() is { } why) fire.Disable(why);
        yield return fire;
    }

    void Pick() => MissileOrders.Pick(() => parent.Map?.Tile ?? PlanetTile.Invalid, () => Figures, Strike);

    /// <summary>Fires the strike load at a tile: spends it, plays the launch, and hands the missile to the world.</summary>
    public void Strike(PlanetTile tile)
    {
        if (Refusal() != null || TargetRefusal(tile) != null || LoadDef is not { } load || parent.Map is not { } map) return;
        Fuel!.ConsumeFuel(1f);
        Play();
        WorldObject_PhobosMissile missile = WorldObject_PhobosMissile.Send(load, map.Tile, tile, Faction.OfPlayer, parent.LabelCap);
        Messages.Message("PhobosLaunchBay_Launched".Translate(missile.ToName.Named("PLACE"), (missile.Arrives - missile.Launched).ToStringTicksToPeriod().Named("TIME")),
            parent, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("framework.missile-launch", parent, "strike"))
            Seen.Note("framework.missile-launch", parent, missile.ToName, "strike", new[] { new KeyValuePair<string, double>("km", missile.GroundKm) });
    }

    /// <summary>Spends the interceptor and plays its launch; <see cref="MissileDefence"/> decides when.</summary>
    internal void FireInterceptor()
    {
        Fuel?.ConsumeFuel(1f);
        Play();
        if (Seen.Wants("framework.missile-launch", parent, "intercept")) Seen.Note("framework.missile-launch", parent, parent.LabelShort, "intercept");
    }

    void Play()
    {
        Material? body = Props.bodyTexPath.NullOrEmpty() ? null : LaunchKit.BodyMaterial(Props.bodyTexPath);
        LaunchKit.PlayFrom(parent, Props.look!, body);
    }

    public override string? CompInspectStringExtra()
    {
        if (Figures is not { } figures) return null;
        if (Refusal() is { } why) return why;
        if (figures.kind == LaunchLoadKind.Strike) return "PhobosLaunchBay_ReadyStrike".Translate(figures.reachKm.ToString("#,0").Named("REACH")).Resolve();
        return MissileDefence.Waiting(parent.Map) ?? "PhobosLaunchBay_ReadyIntercept".Translate(figures.reachKm.ToString("#,0").Named("REACH")).Resolve();
    }
}
