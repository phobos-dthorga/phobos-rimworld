using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Space;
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
    /// <summary>Which kind of load it takes (Framework 0.751.0): any load of this kind fits, and the player chooses which is brought.</summary>
    public LaunchLoadKind loads = LaunchLoadKind.Strike;
    /// <summary>The load chosen when the bay is built, and the one an older save's loaded bay is found holding.</summary>
    public ThingDef? defaultLoad;

    public CompProperties_PhobosLaunchBay() => compClass = typeof(CompPhobosLaunchBay);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (look == null) yield return "a launch bay needs a look";
        if (PhobosLaunchLoadExtension.Of(defaultLoad) is not { } figures) yield return "a launch bay needs a defaultLoad with a PhobosLaunchLoadExtension";
        else if (figures.kind != loads) yield return "its defaultLoad is not a load of the kind it takes";
        if (parentDef.comps.Any(static c => c is CompProperties_Refuelable))
            yield return "a launch bay holds its load itself since Framework 0.751.0: remove its CompProperties_Refuelable";
    }
}

/// <summary>
/// One launch bay, holding one load (Framework 0.747.0; docs/development/strategic-submarine-tubes.md, TB1, TB10, TB20): a silo of ours on land,
/// and in time each of a submarine's tubes. Since Framework 0.751.0 it holds the load itself, the item as it was made, so one silo can take any
/// load of its kind (a plain warhead, a penetrator, submunitions, a high burst) and knows which it holds. The player chooses which is kept loaded,
/// and haulers bring it through the Framework's topping up (<see cref="Phobos.Framework.TopUp.TopUps"/>, Def PhobosFramework_LaunchBay), so
/// several hands may carry for several silos. A strike load fires on the player's order at a place on the world map, handed to the world as a
/// <see cref="WorldObject_PhobosMissile"/>; an interceptor stands ready and fires by itself through <see cref="MissileDefence"/>. The launch on the
/// map is the launch kit's (<see cref="LaunchKit.PlayFrom"/>), so the hatch and backblast are its.
/// <para>It is a launch point (<see cref="IPhobosLaunchPoint"/>, Framework 0.846.0, LC7a in docs/development/launch-control.md), numbered with the
/// others of its home. Since Framework 0.850.0 a strike may be planned for a time
/// (<see cref="PhobosStrikeMission"/>, LC23): the bay calls for its keys then, and launches as the last is turned.</para>
/// <para>Since Framework 0.981.0 an empty strike bay may be sealed, and opened again (<see cref="BaySealWork"/>; WM19 in docs/development/strategic-submarine-world.md): sealed,
/// it takes no load and does not count under a treaty that limits launchers.</para>
/// <para>Saved: its number, the load it holds, the load chosen, whether it is kept loaded, and whether it is sealed. An older save's bay, loaded as fuel, is found holding its
/// default load (an idempotent conversion: it reads the old "fuel" key only while loading).</para>
/// <para>Cost: a strike bay, nothing between orders. An interceptor bay, a rare tick that asks one short list while nothing hostile flies.</para>
/// </summary>
public class CompPhobosLaunchBay : ThingComp, IThingHolder, ITwoKeyPanel, IPhobosStrikePoint, INumberedPad, ISealedBays
{
    ThingOwner<Thing> held;
    /// <summary>A strike ordered and waiting for its two keys (TB16), and who has turned one.</summary>
    PlanetTile awaiting = PlanetTile.Invalid;
    List<Pawn> keys = new();
    /// <summary>The same by number (Framework 0.1065.0): somebody awake in a far body who turns a key and comes back has turned it still.</summary>
    List<int> keyPeople = new();
    ThingDef? chosen;
    bool keepLoaded = true;
    float oldFuel;
    int number;
    BaySealWork? seal;

    public CompPhobosLaunchBay() => held = new ThingOwner<Thing>(this, oneStackOnly: true);

    public CompProperties_PhobosLaunchBay Props => (CompProperties_PhobosLaunchBay)props;

    /// <summary>The load it holds now, or null.</summary>
    public Thing? Held => held.Count > 0 ? held[0] : null;

    /// <summary>The load chosen to be kept in it.</summary>
    public ThingDef? Chosen => chosen ?? Props.defaultLoad;

    /// <summary>The load it holds, or, empty, the one it waits for.</summary>
    public ThingDef? LoadDef => Held?.def ?? Chosen;

    public PhobosLaunchLoadExtension? Figures => PhobosLaunchLoadExtension.Of(LoadDef);

    public bool Loaded => Held != null;

    /// <summary>Its sealing, and the builders' work on it.</summary>
    public BaySealWork Seal => seal ??= new BaySealWork(parent, 1, _ => !Loaded);

    /// <summary>For topping up: how many loads it wants brought now (one, while empty, open and kept loaded).</summary>
    public int WantedLoads => parent.Spawned && keepLoaded && !Loaded && Chosen != null && Seal.IsOpen(0) ? 1 : 0;

    /// <summary>For topping up: the load it wants.</summary>
    public ThingDef? WantedLoad => Chosen;

    bool Powered => parent.TryGetComp<CompPowerTrader>() is not { PowerOn: false };

    /// <summary>An interceptor bay, loaded, powered and on its map.</summary>
    public bool ReadyToIntercept => parent.Spawned && Loaded && Figures is { kind: LaunchLoadKind.Intercept } && Powered;

    public ThingOwner GetDirectlyHeldThings() => held;

    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, held);

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        LaunchPoints.Add(this, parent.Map, respawningAfterLoad);
        if (Props.loads == LaunchLoadKind.Intercept) MissileDefence.Add(this, parent.Map);
        Seal.Join();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        MissileDefence.Remove(this, map);
        LaunchPoints.Remove(this, map);
        Seal.Leave(map);
    }

    public override void PostDestroy(DestroyMode mode, Map? previousMap)
    {
        base.PostDestroy(mode, previousMap);
        // A silo taken down or wrecked leaves its missile beside it, as a destroyed container does.
        if (previousMap != null && mode != DestroyMode.Vanish)
        {
            held.TryDropAll(parent.Position, previousMap, ThingPlaceMode.Near);
            Seal.Gone(previousMap);
        }
        Knowledge.KnownArms.Gone(parent);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (ReadyToIntercept && MissileDefence.AnyInAir) MissileDefence.Look(parent.Map);
    }

    /// <summary>Why the bay cannot fire at all now, or null.</summary>
    public string? Refusal() => LaunchPoints.Why(this);

    // ===== A launch point (LC7a) =====

    int INumberedPad.GivenNumber { get => number; set => number = value; }

    /// <summary>Its number among the launch points of its map, from 1; 0 while it stands on none and never had one.</summary>
    public int PadNumber
    {
        get
        {
            if (number <= 0 && parent.Map is { } map) LaunchPoints.GiveNumbers(map);
            return number;
        }
    }

    public string PadName => "PhobosLaunchBay_PadName".Translate(parent.LabelNoCount.Named("BAY"), PadNumber.Named("NUMBER")).Resolve();

    Thing IPhobosLaunchPoint.Owner => parent;
    int IPhobosLaunchPoint.Slot => 0;
    PlanetTile IPhobosLaunchPoint.Tile => parent.Map?.Tile ?? PlanetTile.Invalid;
    ThingDef? IPhobosLaunchPoint.Held => Held?.def;
    IReadOnlyCollection<string>? IPhobosLaunchPoint.HeldParts => null;
    // What haulers are to bring it: nothing while it is sealed, or not kept loaded.
    ThingDef? IPhobosLaunchPoint.ChosenLoad => keepLoaded && Seal.IsOpen(0) ? Chosen : null;
    // One whose load the player chose is never changed (LC11a): only an empty one still on its Def's load, and kept loaded.
    bool IPhobosLaunchPoint.FreeToAsk => chosen == null && keepLoaded && !Loaded && Seal.IsOpen(0) && parent.Faction == Faction.OfPlayer;
    void IPhobosLaunchPoint.AskFor(ThingDef item) => Choose(item);
    BayState IPhobosLaunchPoint.Bay => Seal[0];
    public bool MadeFor(ThingDef item) => PhobosLaunchLoadExtension.Of(item) is { } figures && figures.kind == Props.loads;
    public bool CanTake(ThingDef item) => Seal.IsOpen(0) && MadeFor(item);
    // A strike goes as its keys are turned (TurnKey), never because a plan's time came.
    bool IPhobosLaunchPoint.LaunchFor(PhobosMission mission) => false;

    /// <summary>The id of the check its launch keys are; a planned strike does not count its own keys against it.</summary>
    public const string KeysCheck = "Keys";

    /// <summary>The planned strike whose keys are to be turned here now, or null.</summary>
    public PhobosStrikeMission? WaitingFor => Props.loads == LaunchLoadKind.Strike ? PhobosStrikeMission.WaitingAt(parent) : null;

    public string CallKeys(PhobosStrikeMission mission)
    {
        mission.keysAt = parent;
        return TwoKeys.CallPlanned(parent, mission);
    }

    string KeysWaiting(PhobosStrikeMission? planned) => "PhobosTwoKeys_Waiting".Translate((planned?.Turned.Count ?? keys.Count).Named("TURNED"),
        (planned != null ? TwoKeys.NeededPlanned : TwoKeys.Needed).Named("NEEDED")).Resolve();

    public IEnumerable<LaunchCheck> Checks()
    {
        // Only named while it is so: a lamp for it would say nothing on every other day.
        if (BaySealing.StateText(Seal, 0) is { } state) yield return new LaunchCheck("Sealed", state, "PhobosBaySeal_Check".Translate().Resolve());
        yield return new LaunchCheck("NotLoaded", Loaded ? null : "PhobosLaunchBay_NotLoaded".Translate().Resolve(), "PhobosSpace_Check_NotLoaded".Translate().Resolve());
        yield return new LaunchCheck("NoPower", Powered ? null : "PhobosLaunchBay_NoPower".Translate().Resolve(), "PhobosSpace_Check_NoPower".Translate().Resolve());
        // Its keys (LC20), or the radar an interceptor waits on (LC23d).
        if (Props.loads == LaunchLoadKind.Strike)
            yield return new LaunchCheck(KeysCheck, AwaitingKeys ? KeysWaiting(WaitingFor) : TwoKeys.HereRefusal(parent.Map), "PhobosLaunchBay_Check_Keys".Translate().Resolve());
        else if (Props.loads == LaunchLoadKind.Intercept)
            yield return new LaunchCheck("Radar", MissileDefence.Waiting(parent.Map), "PhobosLaunchBay_Check_Radar".Translate().Resolve());
    }

    /// <summary>Why a strike cannot be sent at this tile, or null: out of reach, nothing there to strike, or nobody there but us.</summary>
    public string? TargetRefusal(PlanetTile tile) => MissileOrders.Refusal(parent.Map?.Tile ?? PlanetTile.Invalid, Figures, tile);

    /// <summary>Chooses which load is kept in it. One already held stays until it is fired or taken out.</summary>
    public void Choose(ThingDef load)
    {
        if (PhobosLaunchLoadExtension.Of(load) is not { } figures || figures.kind != Props.loads) return;
        chosen = load;
    }

    /// <summary>Takes the load out and sets it down beside the bay; whether one came out.</summary>
    public bool Unload()
    {
        if (!Loaded || parent.Map is not { } map) return false;
        keepLoaded = false;
        return held.TryDropAll(parent.Position, map, ThingPlaceMode.Near);
    }

    bool IPhobosLaunchPoint.CanTakeOut => true;
    string? IPhobosLaunchPoint.TakeOut() => Unload() ? "PhobosLaunchBay_Unloaded".Translate().Resolve() : null;

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        if (AwaitingKeys)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosTwoKeys_CancelLabel".Translate(),
                defaultDesc = "PhobosTwoKeys_CancelDesc".Translate(),
                icon = TexCommand.ClearPrioritizedWork,
                action = CancelKeys,
            };
        }
        else if (Props.loads == LaunchLoadKind.Strike && Figures is { } figures)
        {
            var fire = new Command_Action
            {
                defaultLabel = "PhobosLaunchBay_FireLabel".Translate(),
                defaultDesc = "PhobosLaunchBay_FireDesc".Translate(figures.reachKm.ToString("#,0").Named("REACH")),
                icon = StrikeIcons.Fire,
                action = Pick,
            };
            if (Refusal() is { } why) fire.Disable(why);
            yield return fire;
        }
        yield return new Command_Action
        {
            defaultLabel = "PhobosLaunchBay_ChooseLabel".Translate((Chosen?.LabelCap ?? "").Named("LOAD")),
            defaultDesc = "PhobosLaunchBay_ChooseDesc".Translate(),
            icon = LaunchIcons.ChooseLoad,
            action = OfferChoices,
        };
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosLaunchBay_KeepLoadedLabel".Translate(),
            defaultDesc = "PhobosLaunchBay_KeepLoadedDesc".Translate(),
            icon = LaunchIcons.KeepLoaded,
            isActive = () => keepLoaded,
            toggleAction = () => keepLoaded = !keepLoaded,
        };
        var unload = new Command_Action
        {
            defaultLabel = "PhobosLaunchBay_UnloadLabel".Translate(),
            defaultDesc = "PhobosLaunchBay_UnloadDesc".Translate(),
            icon = LaunchIcons.Unload,
            action = () => LaunchPoints.TakeOut(this),
        };
        if (LaunchPoints.TakeOutRefusal(this) is { } empty) unload.Disable(empty);
        yield return unload;
        if (Props.loads == LaunchLoadKind.Strike) yield return BaySealing.Button(Seal);
    }

    void OfferChoices()
    {
        var options = new List<FloatMenuOption>();
        foreach (ThingDef load in PhobosLaunchLoadExtension.AllOfKind(Props.loads))
        {
            ThingDef one = load;
            options.Add(StrikeIcons.Option(one, () => Choose(one)));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    void Pick() => MissileOrders.Pick(() => parent.Map?.Tile ?? PlanetTile.Invalid, () => Figures, Order);

    /// <summary>Whether a strike waits for its keys now.</summary>
    public bool AwaitingKeys => awaiting.Valid || WaitingFor != null;

    /// <summary>The player's order: at once, or, with two keys on, once two have turned theirs (TB16).</summary>
    public void Order(PlanetTile tile)
    {
        if (!TwoKeys.On)
        {
            Strike(tile);
            return;
        }
        (List<Pawn> two, string? refused) = TwoKeys.Choose(parent);
        if (refused != null)
        {
            Messages.Message(refused, parent, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        awaiting = tile;
        keys.Clear();
        keyPeople.Clear();
        TwoKeys.Call(parent, two);
    }

    public void TurnKey(Pawn pawn)
    {
        if (!awaiting.Valid && WaitingFor is { } planned)
        {
            TurnPlanned(planned, pawn);
            return;
        }
        if (!AwaitingKeys || keyPeople.Contains(Identity.Persons.Of(pawn))) return;
        keys.Add(pawn);
        keyPeople.Add(Identity.Persons.Of(pawn));
        for (int i = keys.Count - 1; i >= 0; i--)
            if (keys[i] == null || !TwoKeys.Able(keys[i]))
            {
                keys.RemoveAt(i);
                keyPeople.RemoveAt(i);
            }
        if (keys.Count < TwoKeys.Needed)
        {
            Messages.Message("PhobosTwoKeys_OneTurned".Translate(pawn.LabelShort.Named("PAWN")), parent, MessageTypeDefOf.SilentInput, historical: false);
            return;
        }
        PlanetTile tile = awaiting;
        awaiting = PlanetTile.Invalid;
        if (Seen.Wants("framework.two-keys", parent)) Seen.Note("framework.two-keys", parent, keys[0].LabelShort + ", " + keys[1].LabelShort);
        keys.Clear();
        keyPeople.Clear();
        if ((Refusal() ?? TargetRefusal(tile)) is { } why)
        {
            Messages.Message(why, parent, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Strike(tile);
    }

    /// <summary>A key turned for a planned strike (LC23b): the last one needed launches it. Something wrong by then turns the keys back, and the plan goes on
    /// waiting, within its limit.</summary>
    void TurnPlanned(PhobosStrikeMission planned, Pawn pawn)
    {
        planned.Turn(pawn);
        if (planned.Turned.Count < TwoKeys.NeededPlanned)
        {
            Messages.Message("PhobosTwoKeys_OneTurned".Translate(pawn.LabelShort.Named("PAWN")), parent, MessageTypeDefOf.SilentInput, historical: false);
            return;
        }
        MissionWorker worker = planned.kind!.Worker;
        string? why = worker.Fit(planned, this) != PackageFit.Fits ? "PhobosLaunchBay_NotLoaded".Translate().Resolve() : worker.Why(planned, this);
        if (why == null && Fire(planned.target))
        {
            planned.Struck(this);
            return;
        }
        planned.TurnBack();
        Messages.Message(why ?? "PhobosLaunchBay_NotLoaded".Translate().Resolve(), parent, MessageTypeDefOf.RejectInput, historical: false);
    }

    void CancelKeys()
    {
        if (!awaiting.Valid && WaitingFor is { } planned)
        {
            // The plan stays, for the player to remove or set going again in launch control.
            planned.TurnBack();
            planned.order = false;
            Messages.Message("PhobosTwoKeys_PlanStoodDown".Translate(planned.TargetName.Named("TARGET")), parent, MessageTypeDefOf.TaskCompletion, historical: false);
            return;
        }
        awaiting = PlanetTile.Invalid;
        keys.Clear();
        keyPeople.Clear();
        Messages.Message("PhobosTwoKeys_Cancelled".Translate(), parent, MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>Fires the strike load at a tile: spends it, plays the launch, and hands the missile to the world.</summary>
    public void Strike(PlanetTile tile)
    {
        if (Refusal() == null) Fire(tile);
    }

    /// <summary>Fires what it holds at a tile; false, and nothing spent, when that cannot be struck or nothing is held. Its caller has asked its checks.</summary>
    bool Fire(PlanetTile tile)
    {
        if (TargetRefusal(tile) != null || Held is not { } load || parent.Map is not { } map) return false;
        ThingDef def = load.def;
        held.ClearAndDestroyContents();
        Play();
        WorldObject_PhobosMissile missile = WorldObject_PhobosMissile.Send(def, map.Tile, tile, Faction.OfPlayer, parent.LabelCap, parent);
        Messages.Message("PhobosLaunchBay_Launched".Translate(missile.ToName.Named("PLACE"), (missile.Arrives - missile.Launched).ToStringTicksToPeriod().Named("TIME")),
            parent, MessageTypeDefOf.NeutralEvent, historical: false);
        if (def != Props.defaultLoad && Seen.Wants("framework.launch-bay-other-load", parent, def.defName))
            Seen.Note("framework.launch-bay-other-load", parent, parent.LabelShort, def.defName);
        if (Seen.Wants("framework.missile-launch", parent, "strike"))
            Seen.Note("framework.missile-launch", parent, missile.ToName, "strike", new[] { new KeyValuePair<string, double>("km", missile.GroundKm) });
        return true;
    }

    /// <summary>Spends the interceptor and plays its launch; <see cref="MissileDefence"/> decides when.</summary>
    internal void FireInterceptor()
    {
        held.ClearAndDestroyContents();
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
        if (AwaitingKeys) return KeysWaiting(WaitingFor);
        if (BaySealing.StateText(Seal, 0) is { } state) return state;
        if (!Loaded)
            return keepLoaded ? "PhobosLaunchBay_WaitingFor".Translate((Chosen?.label ?? "").Named("LOAD")).Resolve() : "PhobosLaunchBay_NotLoaded".Translate().Resolve();
        if (Refusal() is { } why) return why;
        if (figures.kind == LaunchLoadKind.Strike)
            return "PhobosLaunchBay_ReadyStrike".Translate(Held!.LabelNoCount.Named("LOAD"), figures.reachKm.ToString("#,0").Named("REACH")).Resolve();
        return "PhobosLaunchBay_ReadyIntercept".Translate(figures.reachKm.ToString("#,0").Named("REACH")).Resolve();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Deep.Look(ref held, "PhobosLaunchBayHeld", this);
        Scribe_Defs.Look(ref chosen, "PhobosLaunchBayChosen");
        Scribe_Values.Look(ref keepLoaded, "PhobosLaunchBayKeepLoaded", true);
        Scribe_Values.Look(ref number, "PhobosLaunchBayNumber");
        Scribe_Values.Look(ref awaiting, "PhobosLaunchBayAwaiting", PlanetTile.Invalid);
        Scribe_Collections.Look(ref keys, "PhobosLaunchBayKeys", LookMode.Reference);
        if (Scribe.mode != LoadSaveMode.Saving || keyPeople.Count > 0) Scribe_Collections.Look(ref keyPeople, "PhobosLaunchBayKeyPeople", LookMode.Value);
        Seal.Expose("PhobosLaunchBaySeal");
        // Before Framework 0.751.0 the bay was loaded as fuel, saved by the game's refuelling under "fuel" on the same building.
        if (Scribe.mode == LoadSaveMode.LoadingVars) Scribe_Values.Look(ref oldFuel, "fuel", 0f);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        held ??= new ThingOwner<Thing>(this, oneStackOnly: true);
        keys ??= new List<Pawn>();
        keyPeople ??= new List<int>();
        // A save from before had no numbers; and a key whose turner is no more is nobody's.
        if (keyPeople.Count != keys.Count || keys.Contains(null!))
        {
            keys.RemoveAll(static one => one == null);
            keyPeople = keys.ConvertAll(static one => one.thingIDNumber);
        }
        if (oldFuel >= 1f && held.Count == 0 && Props.defaultLoad != null)
        {
            held.TryAdd(ThingMaker.MakeThing(Props.defaultLoad));
            FrameworkMod.Logger.Info($"A {parent.LabelShort} loaded before Framework 0.751.0 now holds its {Props.defaultLoad.label}.");
            if (Seen.Wants("framework.launch-bay-converted", parent)) Seen.Note("framework.launch-bay-converted", parent, parent.LabelShort);
        }
        oldFuel = 0f;
    }
}
