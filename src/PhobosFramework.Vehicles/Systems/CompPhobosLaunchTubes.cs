using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A vehicle's launch tubes (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB13).</summary>
public class CompProperties_PhobosLaunchTubes : VehicleCompProperties
{
    /// <summary>How many tubes it has [authored: the strategic submarine's eight, SB47].</summary>
    public int tubes = 8;
    /// <summary>How a launch looks on a map; a cold look plays with no hatch, since a boat's tube cap is not drawn yet.</summary>
    public PhobosLaunchLookDef? look;
    [NoTranslate] public string bodyTexPath = "";

    public CompProperties_PhobosLaunchTubes() => compClass = typeof(CompPhobosLaunchTubes);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (tubes < 1) yield return "a vehicle with launch tubes needs at least one";
        if (look == null) yield return "launch tubes need a look";
    }
}

/// <summary>
/// A vehicle's launch tubes, each a bay holding one load (Framework 0.747.0; TB1 and TB13): for now strike loads only, put in from the vehicle's own
/// hold and fired at a place on the world map through the same orders as a land silo (<see cref="MissileOrders"/>). It launches on a map or from the
/// world map, surfaced or at a depth its ladder marks for launching, never deep or moving between depths (SF1's ladder). With several kinds of
/// warhead aboard (Framework 0.751.0), the player chooses which to fire; her standing order for a silent home is the other file of this class
/// (Framework 0.755.0, TB17). Every launch is a loud
/// moment for finding her (TB14, SF16). An interceptor in a tube waits for its own slice.
/// <para>Saved: what each tube holds, by defName. Cost: nothing between orders; gizmos read a short list.</para>
/// </summary>
public partial class CompPhobosLaunchTubes : VehicleComp
{
    List<string> tubes = new();

    public CompProperties_PhobosLaunchTubes Props => (CompProperties_PhobosLaunchTubes)props;

    /// <summary>What each tube holds: a load, or null for an empty tube.</summary>
    public IReadOnlyList<ThingDef?> Tubes
    {
        get
        {
            Fit();
            return tubes.Select(static name => name.NullOrEmpty() ? null : DefDatabase<ThingDef>.GetNamedSilentFail(name)).ToList();
        }
    }

    int Loaded => Tubes.Count(static def => PhobosLaunchLoadExtension.Of(def) is { kind: LaunchLoadKind.Strike });

    void Fit()
    {
        while (tubes.Count < Props.tubes) tubes.Add("");
        if (tubes.Count > Props.tubes) tubes.RemoveRange(Props.tubes, tubes.Count - Props.tubes);
    }

    /// <summary>The tile she launches from: her map's, or her caravan's on the world map.</summary>
    PlanetTile From => Vehicle.Spawned ? Vehicle.Map.Tile : Vehicle.GetVehicleCaravan()?.Tile ?? PlanetTile.Invalid;

    /// <summary>Strike loads in her hold that a tube could take.</summary>
    IEnumerable<Thing> InHold => Vehicle.inventory.innerContainer.Where(static thing => PhobosLaunchLoadExtension.Of(thing.def) is { kind: LaunchLoadKind.Strike });

    /// <summary>Why she cannot launch now, or null: nothing loaded, or not at a depth to launch from.</summary>
    public string? Refusal()
    {
        if (Loaded == 0) return "PhobosTubes_Empty".Translate().Resolve();
        if (Submersibles.CompOf(Vehicle) is { } diving && !diving.TubesMayLaunch) return "PhobosTubes_NotAtDepth".Translate().Resolve();
        if (!From.Valid) return "PhobosLaunchBay_NotHere".Translate().Resolve();
        // Two keys (TB16): her crew is at the panel already, so two able and willing aboard suffice.
        if (TwoKeys.AboardRefusal(Vehicle.AllPawnsAboard) is { } keys) return keys;
        return null;
    }

    /// <summary>The kinds of strike load in her tubes now, each once (Framework 0.751.0: she may carry several warheads).</summary>
    public IEnumerable<ThingDef> LoadedKinds => Tubes.Where(static def => PhobosLaunchLoadExtension.Of(def) is { kind: LaunchLoadKind.Strike }).Distinct()!;

    /// <summary>Puts strike loads from her hold into empty tubes, one each. How many went in.</summary>
    public int LoadFromHold()
    {
        Fit();
        int put = 0;
        foreach (Thing thing in InHold.ToList())
        {
            int empty = tubes.FindIndex(static name => name.NullOrEmpty());
            if (empty < 0) break;
            Thing one = thing.stackCount > 1 ? thing.SplitOff(1) : thing;
            tubes[empty] = one.def.defName;
            one.Destroy();
            put++;
        }
        return put;
    }

    /// <summary>Takes every load out of her tubes into her hold. How many came out.</summary>
    public int UnloadToHold()
    {
        Fit();
        int took = 0;
        for (int i = 0; i < tubes.Count; i++)
        {
            if (tubes[i].NullOrEmpty() || DefDatabase<ThingDef>.GetNamedSilentFail(tubes[i]) is not { } def) continue;
            if (Vehicle.inventory.innerContainer.TryAdd(ThingMaker.MakeThing(def))) took++;
            tubes[i] = "";
        }
        return took;
    }

    /// <summary>Fires the first tube holding this load at a tile.</summary>
    public void Strike(ThingDef which, PlanetTile tile)
    {
        Fit();
        int at = tubes.IndexOf(which.defName);
        if (at < 0 || Refusal() != null || MissileOrders.Refusal(From, PhobosLaunchLoadExtension.Of(which), tile) != null) return;
        ThingDef load = DefDatabase<ThingDef>.GetNamed(tubes[at]);
        tubes[at] = "";
        if (Vehicle.Spawned)
        {
            Material? body = Props.bodyTexPath.NullOrEmpty() ? null : LaunchKit.BodyMaterial(Props.bodyTexPath);
            LaunchKit.PlayFrom(Vehicle, Props.look!, body);
        }
        Submersibles.CompOf(Vehicle)?.MakeLoud(LoudMoment.Launch);
        WorldObject_PhobosMissile missile = WorldObject_PhobosMissile.Send(load, From, tile, Faction.OfPlayer, Vehicle.LabelCap);
        Messages.Message("PhobosLaunchBay_Launched".Translate(missile.ToName.Named("PLACE"), (missile.Arrives - missile.Launched).ToStringTicksToPeriod().Named("TIME")),
            MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("framework.missile-launch", Vehicle, "tube"))
            Seen.Note("framework.missile-launch", Vehicle, missile.ToName, "tube", new[] { new KeyValuePair<string, double>("km", missile.GroundKm) });
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        foreach (Gizmo gizmo in Buttons()) yield return gizmo;
    }

    public override IEnumerable<Gizmo> CompCaravanGizmos()
    {
        foreach (Gizmo gizmo in base.CompCaravanGizmos()) yield return gizmo;
        foreach (Gizmo gizmo in Buttons()) yield return gizmo;
    }

    IEnumerable<Gizmo> Buttons()
    {
        if (Vehicle.Faction != Faction.OfPlayer) yield break;
        int loaded = Loaded;
        var fire = new Command_Action
        {
            defaultLabel = "PhobosTubes_FireLabel".Translate(loaded.Named("COUNT"), Props.tubes.Named("TUBES")),
            defaultDesc = "PhobosTubes_FireDesc".Translate(),
            icon = LaunchIcons.Fire,
            action = ChooseAndPick,
        };
        if (Refusal() is { } why) fire.Disable(why);
        yield return fire;
        var load = new Command_Action
        {
            defaultLabel = "PhobosTubes_LoadLabel".Translate(),
            defaultDesc = "PhobosTubes_LoadDesc".Translate(),
            icon = LaunchIcons.ChooseLoad,
            action = () => Messages.Message("PhobosTubes_Loaded".Translate(LoadFromHold().Named("COUNT")), MessageTypeDefOf.TaskCompletion, historical: false),
        };
        if (!InHold.Any()) load.Disable("PhobosTubes_NoneInHold".Translate());
        else if (loaded >= Props.tubes) load.Disable("PhobosTubes_Full".Translate());
        yield return load;
        var unload = new Command_Action
        {
            defaultLabel = "PhobosTubes_UnloadLabel".Translate(),
            defaultDesc = "PhobosTubes_UnloadDesc".Translate(),
            icon = LaunchIcons.Unload,
            action = () => Messages.Message("PhobosTubes_Unloaded".Translate(UnloadToHold().Named("COUNT")), MessageTypeDefOf.TaskCompletion, historical: false),
        };
        if (loaded == 0) unload.Disable("PhobosTubes_Empty".Translate());
        yield return unload;
        yield return OrderButton();
    }

    /// <summary>With one kind of load aboard, straight to the targeter; with several, which to fire first.</summary>
    void ChooseAndPick()
    {
        List<ThingDef> kinds = LoadedKinds.ToList();
        if (kinds.Count == 1)
        {
            Pick(kinds[0]);
            return;
        }
        Find.WindowStack.Add(new FloatMenu(kinds.Select(def => LaunchIcons.Option(def, () => Pick(def))).ToList()));
    }

    void Pick(ThingDef which) => MissileOrders.Pick(() => From, () => PhobosLaunchLoadExtension.Of(which), tile => Strike(which, tile));

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Collections.Look(ref tubes, "PhobosTubes", LookMode.Value);
        ExposeOrder();
        if (Scribe.mode == LoadSaveMode.PostLoadInit) tubes ??= new List<string>();
    }
}
