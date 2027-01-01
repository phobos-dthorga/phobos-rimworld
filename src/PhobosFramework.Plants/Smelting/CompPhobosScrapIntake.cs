using System.Collections.Generic;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;
using Verse.AI;

namespace Phobos.Framework.Plants;

/// <summary>On a plant that melts scrap: which store takes it, and as what.</summary>
public class CompProperties_PhobosScrapIntake : CompProperties
{
    [NoTranslate] public string vessel = "";
    [NoTranslate] public string substance = "";

    public CompProperties_PhobosScrapIntake() => compClass = typeof(CompPhobosScrapIntake);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (parentDef.GetCompProperties<CompProperties_PhobosPlant>()?.plant?.plant is not { } plant || plant.Vessel(vessel) is not (>= 0 and var at) || !plant.vessels[at].store || !plant.substances.Contains(substance))
            yield return parentDef.defName + ": CompProperties_PhobosScrapIntake names no store of the building's plant, or a substance it has not";
    }
}

/// <summary>
/// Scrap for a furnace (Framework 0.1045.0; docs/development/machines-and-chemistry/arc-furnace-and-press.md, HM301): haulers bring it any steel thing the player's list
/// allows, and it takes the steel out of each (<see cref="ScrapWorth"/>). No scrap good is made: it takes the things themselves.
/// </summary>
public class CompPhobosScrapIntake : ThingComp, IStoreSettingsParent
{
    StorageSettings? settings;
    [Unsaved]
    CompPhobosPlant? plant;

    static StorageSettings? everything;

    CompProperties_PhobosScrapIntake Props => (CompProperties_PhobosScrapIntake)props;
    CompPhobosPlant? Plant => plant ??= parent.GetComp<CompPhobosPlant>();

    // ---- The player's list ----

    public bool StorageTabVisible => true;

    public StorageSettings GetStoreSettings()
    {
        if (settings != null) return settings;
        settings = new StorageSettings(this);
        settings.filter.CopyAllowancesFrom(ScrapWorth.Usual);
        return settings;
    }

    public StorageSettings GetParentStoreSettings()
    {
        if (everything != null) return everything;
        everything = new StorageSettings();
        everything.filter.CopyAllowancesFrom(ScrapWorth.May);
        return everything;
    }

    public void Notify_SettingsChanged() { }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        MapRegistry<CompPhobosScrapIntake>.Add(parent.Map, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MapRegistry<CompPhobosScrapIntake>.Remove(map, this);
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Deep.Look(ref settings, "PhobosScrap_settings", this);
    }

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        if (parent.Faction != Faction.OfPlayer) yield break;
        foreach (Gizmo gizmo in StorageSettingsClipboard.CopyPasteGizmosFor(GetStoreSettings())) yield return gizmo;
    }

    // ---- What it takes ----

    /// <summary>Kilograms of steel there is room for.</summary>
    double Room => Plant?.Run is { } run ? run.Stock(run.Spec.Vessel(Props.vessel), run.SubstanceOf(Props.substance)).room : 0;

    /// <summary>How many of a thing would go in now: 0 where it is not wanted.</summary>
    public int Takes(Thing thing)
    {
        if (!GetStoreSettings().filter.Allows(thing) || (thing is Corpse { InnerPawn: { } dead } && dead.Faction == Faction.OfPlayer)) return 0;
        double each = ScrapWorth.Kilograms(thing);
        if (each <= 0) return 0;
        double room = Room;
        // One thing larger than all it can hold still goes in when it is empty enough to melt a heat of it.
        return System.Math.Min(thing.stackCount, (int)(room / each));
    }

    public Job? JobFor(Pawn pawn, bool forced)
    {
        if (!HasRoom) return null;
        Thing? found = GenClosest.ClosestThingReachable(parent.Position, parent.Map, ThingRequest.ForGroup(ThingRequestGroup.HaulableEver), PathEndMode.ClosestTouch,
            TraverseParms.For(pawn), 9999f, thing => !thing.IsForbidden(pawn) && Takes(thing) > 0 && pawn.CanReserve(thing, 1, -1, null, forced), null, 0, -1, false, RegionType.Set_Passable, false);
        if (found == null)
        {
            JobFailReason.Is("PhobosScrap_None".Translate());
            return null;
        }
        Job job = JobMaker.MakeJob(SmeltingDefOf.PhobosFramework_FeedScrap, found, parent);
        job.count = System.Math.Min(Takes(found), pawn.carryTracker.MaxStackSpaceEver(found.def));
        job.haulMode = HaulMode.ToContainer;
        return job.count > 0 ? job : null;
    }

    /// <summary>Less room than this, kilograms of steel, and nobody is sent: a slag chunk is 7.5.</summary>
    const double LeastRoom = 8;

    /// <summary>Whether it is worth bringing anything now.</summary>
    public bool HasRoom => Plant?.Run != null && Room >= LeastRoom;

    /// <summary>Puts what somebody carries into the basket, as much as there is room for, and drops the rest.</summary>
    public void PutIn(Pawn pawn)
    {
        if (pawn.carryTracker.CarriedThing is { } carried) PutIn(carried, StreamRoute.Hands);
        if (pawn.carryTracker.CarriedThing != null) pawn.carryTracker.TryDropCarriedThing(pawn.Position, ThingPlaceMode.Near, out _);
    }

    /// <summary>Takes as much of it as there is room for, brought by hand or by a hoist, and says how many that was. The rest is left as it is.</summary>
    public int PutIn(Thing carried, StreamRoute route)
    {
        if (Plant?.Run is not { } run || Takes(carried) is not (> 0 and var count)) return 0;
        double kilograms = ScrapWorth.Kilograms(carried) * count;
        string label = carried.LabelNoCount;
        ThingDef def = carried.def;
        // What a dead one wore or carried is not melted with it.
        (carried as Corpse)?.Strip();
        Thing used = carried.SplitOff(count);
        if (!used.Destroyed) used.Destroy();
        run.Put(run.Spec.Vessel(Props.vessel), run.SubstanceOf(Props.substance), kilograms, new Passage(route, ThingDefOf.Steel.defName));
        PlantSounds.Play(def.soundDrop ?? SoundDefOf.Standard_Drop, parent);
        string variant = def.IsCorpse ? "mech" : def == ThingDefOf.Steel ? "steel" : def.IsWeapon || def.IsApparel ? "arms" : "slag";
        if (route == StreamRoute.Hands && Seen.Wants("chemistry.scrap", parent, variant))
            Seen.Note("chemistry.scrap", parent, count + " " + label, variant, new[] { new KeyValuePair<string, double>("kilograms", kilograms), new KeyValuePair<string, double>("count", count) });
        return count;
    }
}

/// <summary>The game's own storage list, for what a furnace may be brought; it stores nothing, so it has no priority.</summary>
public class ITab_PhobosScrap : ITab_Storage
{
    public ITab_PhobosScrap() => labelKey = "PhobosScrap_Tab";

    protected override IStoreSettingsParent? SelStoreSettingsParent => (SelObject as ThingWithComps)?.GetComp<CompPhobosScrapIntake>();

    protected override bool IsPrioritySettingVisible => false;
}

[DefOf]
public static class SmeltingDefOf
{
    public static JobDef PhobosFramework_FeedScrap = null!;

    static SmeltingDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(SmeltingDefOf));
}

/// <summary>Hauling work: brings steel things to a furnace. Skipped at once on a map with none.</summary>
public class WorkGiver_PhobosFeedScrap : WorkGiver_Scanner
{
    public override PathEndMode PathEndMode => PathEndMode.Touch;
    public override ThingRequest PotentialWorkThingRequest => ThingRequest.ForGroup(ThingRequestGroup.Undefined);
    public override bool ShouldSkip(Pawn pawn, bool forced = false) => MapRegistry<CompPhobosScrapIntake>.On(pawn.Map).Count == 0;

    public override IEnumerable<Thing> PotentialWorkThingsGlobal(Pawn pawn)
    {
        foreach (CompPhobosScrapIntake intake in MapRegistry<CompPhobosScrapIntake>.On(pawn.Map))
        {
            if (intake.parent.Faction == pawn.Faction) yield return intake.parent;
        }
    }

    public override Job? JobOnThing(Pawn pawn, Thing thing, bool forced = false) =>
        thing.TryGetComp<CompPhobosScrapIntake>() is not { } intake || thing.IsForbidden(pawn) || thing.IsBurning() || !pawn.CanReach(thing, PathEndMode.Touch, Danger.Some) ? null : intake.JobFor(pawn, forced);
}

public class JobDriver_PhobosFeedScrap : JobDriver_PhobosFeedPlant
{
    protected override void Put(ThingWithComps building) => building.GetComp<CompPhobosScrapIntake>()?.PutIn(pawn);
}
