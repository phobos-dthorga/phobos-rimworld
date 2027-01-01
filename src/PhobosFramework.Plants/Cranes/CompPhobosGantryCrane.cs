using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Buildings;
using Phobos.Framework.Effects;
using Phobos.Framework.Environment;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Plants;

/// <summary>
/// Makes a building the control post of a gantry crane (Framework 0.1054.0): which rail it runs on, its four pictures, how fast and in what wind it works. The building needs
/// tickerType Normal, a CompPowerTrader, and an interaction cell for its operator.
/// </summary>
public class CompProperties_PhobosGantryCrane : CompProperties
{
    public ThingDef? rail;
    /// <summary>The ticks it takes over a cell, and over lowering or raising its hook, with nobody at the post.</summary>
    public float ticksPerCell = 45f, hoistTicks = 300f;
    /// <summary>What it draws while nothing of it moves, in watts; moving, it draws its power comp's figure.</summary>
    public float idlePower = 100f;
    /// <summary>The most wind it lifts in, and the most it stands unpinned in, in knots.</summary>
    public float worksKnots = 21f, standsKnots = 27f;
    /// <summary>Its pictures: the bridge drawn lying across, the winch on it, one carriage drawn upright (both ends show it) and the hook.</summary>
    public GraphicData? bridge, trolley, carriage, hook;
    /// <summary>Heard while it moves, and as it sets a load down; left out, silent.</summary>
    public SoundDef? travelSound, setSound;

    public CompProperties_PhobosGantryCrane() => compClass = typeof(CompPhobosGantryCrane);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        foreach (string error in OfItsOwn(parentDef)) yield return error;
        if (bridge == null || trolley == null || carriage == null || hook == null) yield return "is a gantry crane that lacks a picture: bridge, trolley, carriage and hook";
        if (ticksPerCell <= 0f || hoistTicks <= 0f) yield return "is a gantry crane that takes no time to move";
        if (parentDef.tickerType != TickerType.Normal) yield return "is a gantry crane, which needs tickerType Normal";
        if (parentDef.GetCompProperties<CompProperties_Power>() == null) yield return "is a gantry crane with no power comp";
        if (travelSound is { sustain: false }) yield return "names a travelSound that is heard once: it needs sustain";
    }

    /// <summary>What only a crane on rails in the open must have; a hoist under a roof needs none of it.</summary>
    protected virtual IEnumerable<string> OfItsOwn(ThingDef parentDef)
    {
        if (rail == null) yield return "is a gantry crane with no rail to run on";
        if (worksKnots <= 0f || standsKnots < worksKnots) yield return "is a gantry crane that must be pinned in less wind than it works in";
        if (!parentDef.hasInteractionCell) yield return "is a gantry crane with no interaction cell for its operator";
    }
}

/// <summary>Whether a crane works, and if not, the one reason.</summary>
public enum CraneState
{
    Working,
    NoTrack,
    NoPower,
    /// <summary>Its hydraulics cannot lift: hot, dry or worn.</summary>
    Resting,
    /// <summary>The player keeps it at its pins.</summary>
    Pinned,
    /// <summary>Too much wind to lift in: it stays where it is.</summary>
    Wind,
    /// <summary>More than it may stand in: it goes to its pins.</summary>
    Storm,
}

/// <summary>
/// A gantry crane, at its control post (Framework 0.1054.0; docs/development/machines-and-chemistry/heavy-lifts.md, HM230 to HM238). What stands on the map is the post and the player's
/// rails; the bridge is only drawn, so nobody's way changes as it passes (HM231). By itself it takes heavy parts where they are bound, on or off a vehicle, or into a build that
/// waits for one, and a build all of whose ground it spans needs no jacks. Somebody at the post makes it quicker. Wind stops it, a storm sends it to its pins, and without power
/// it holds what hangs from it. It never falls and never drops anything.
/// <para>Cost: one comparison a tick. Its places are worked out from two saved ticks each (<see cref="CarriageMove"/>), and it looks for work once a second. Its rails are looked at
/// every 250 ticks. It is drawn only while on screen, in about ten meshes.</para>
/// </summary>
public partial class CompPhobosGantryCrane : ThingComp, IPhobosHeavyCrane, IThingHolder, IFxSource, IFxDrawn, IFxCovers
{
    private protected enum Step { Idle, ToPart, Lower, Raise, ToGoal, SetDown, RaiseEmpty }

    private protected const int LookTicks = 60, TrackTicks = 250;
    /// <summary>The least its hydraulics must give for it to work.</summary>
    const float LeastPowerToWork = 0.05f;
    /// <summary>How long after its last bit of work a build is still being worked at: an hour.</summary>
    const int StandByTicks = GenDate.TicksPerHour;

    private protected CarriageMove along, across, hook; // cells along its rails and from the lower one; the hook 0 up, 1 down
    double alongTo, acrossTo, hookTo; // where each is bound, kept while it is stopped on its way
    private protected Step step;
    PhobosHeavyPart? part; // chosen, and not lifted yet
    Thing? from; // the vehicle it is lifted off, if it is
    Thing? into; // where its load goes: a build or a vehicle, or else a cell
    IntVec3 to = IntVec3.Invalid;
    Thing? unloading;
    private protected bool pin;
    CraneWind wind;
    private protected CraneTrack track; // saved, so its place on the map is known again though its rails grew
    private protected ThingOwner<Thing> load; // a heavy part, or what a hoist carries between machines
    bool setAside; // its load goes to the ground near by, since it cannot go where it was bound
    LocalTargetInfo aimedFor = LocalTargetInfo.Invalid; // and that is where it was bound

    [Unsaved] CraneTrackFault fault = CraneTrackFault.NoRail;
    [Unsaved] CraneState state = CraneState.NoTrack;
    [Unsaved] bool looked, hasWork;
    [Unsaved] private protected int lookAt;
    [Unsaved] int trackAt, workedTo, mannedAt = -1000, skill;
    [Unsaved] private protected double pace = 1;
    [Unsaved] CompPowerTrader? power;
    [Unsaved] CompPhobosMachine? machine;
    [Unsaved] Building_PhobosStagedBuild? standsBy;
    [Unsaved] int ringNumber;
    [Unsaved] Sustainer? travel;
    [Unsaved] readonly Dictionary<Thing, (int at, bool open)> skies = new();
    [Unsaved] readonly List<IntVec3> reach = new();

    public CompPhobosGantryCrane() => load = new ThingOwner<Thing>(this, oneStackOnly: false);

    public CompProperties_PhobosGantryCrane Props => (CompProperties_PhobosGantryCrane)props;
    private protected static int Now => Find.TickManager.TicksGame;
    private protected bool HasTrack => fault == CraneTrackFault.None;
    private protected bool Moving(int now) => along.Moving(now) || across.Moving(now) || hook.Moving(now);
    private protected PhobosHeavyPart? Load => load.Count > 0 ? load[0] as PhobosHeavyPart : null;
    bool Manned(int now) => now - mannedAt <= LookTicks;

    // ---- What a hoist under a roof does in its own way (CompPhobosTravellingHoist, HM250) ----

    /// <summary>How far south of the winch its hook reaches the ground: a load hangs where it can be seen, not under the bridge. And how near a rail its winch comes, in cells.</summary>
    private protected virtual float Hang => 2.4f;
    private protected virtual double NearestRail => 1.5;
    private protected virtual CraneTrackFault FindTrack(out CraneTrack found)
    {
        found = default;
        return Props.rail == null ? CraneTrackFault.NoRail : CraneRails.Find(parent, Props.rail, out found);
    }

    /// <summary>Whether another works over what these rails span: one bridge to a pair.</summary>
    private protected virtual bool Shares(CompPhobosGantryCrane other, CraneTrack rails) => other.track.X == rails.X && other.track.Z == rails.Z && other.track.AlongX == rails.AlongX;

    /// <summary>Whether its hook can come down on this ground: a crane in the open works under the sky.</summary>
    private protected virtual bool Clear(IntVec3 cell) => !cell.Roofed(parent.Map);
    private protected virtual double WindKnots => PhobosWind.Knots(parent.Map);

    /// <summary>Put before each case it notes as seen in play, so that a hoist's work is never taken for a gantry's.</summary>
    private protected virtual string SeenAs => "";

    /// <summary>Work of its own between two heavy parts. True while it is at it, or has just begun.</summary>
    private protected virtual bool Errand(int now, bool toPins) => false;
    private protected virtual bool OnErrand => false;
    /// <summary>Its rails changed while it was at that work: it works out its way again from where it is.</summary>
    private protected virtual void ErrandAgain(int now) { }

    /// <summary>What it does now, looked at once if nobody has since the game was loaded.</summary>
    public CraneState State
    {
        get
        {
            if (!looked && parent.Spawned) LookAtRails(Now);
            return state;
        }
    }

    public ThingOwner GetDirectlyHeldThings() => load;
    public void GetChildHolders(List<IThingHolder> outChildren) => ThingOwnerUtility.AppendThingHoldersFromThings(outChildren, load);

    // ---- On the map ----

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        power = parent.GetComp<CompPowerTrader>();
        machine = parent.GetComp<CompPhobosMachine>();
        MapRegistry<IPhobosHeavyCrane>.Add(parent.Map, this);
        MapComponent_PhobosFx.For(parent.Map)?.AddSource(parent, this);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        // Its winches let the load down as the post goes: near where it hung, and whole.
        if (load.Count > 0) load.TryDropAll(NearestOnMap(HookAt(Now), map), map, ThingPlaceMode.Near);
        MapRegistry<IPhobosHeavyCrane>.Remove(map, this);
        MapComponent_PhobosFx.For(map)?.RemoveSource(parent);
        travel?.End();
        travel = null;
        Forget();
        step = Step.Idle;
        looked = false;
        base.PostDeSpawn(map, mode);
    }

    private protected static IntVec3 NearestOnMap(Vector3 at, Map map) => at.ToIntVec3().ClampInsideMap(map);

    public override void PostExposeData()
    {
        base.PostExposeData();
        CraneMoves.Expose(ref along, "PhobosCrane_Along");
        CraneMoves.Expose(ref across, "PhobosCrane_Across");
        CraneMoves.Expose(ref hook, "PhobosCrane_Hook");
        Scribe_Values.Look(ref alongTo, "PhobosCrane_AlongTo", along.To);
        Scribe_Values.Look(ref acrossTo, "PhobosCrane_AcrossTo", across.To);
        Scribe_Values.Look(ref hookTo, "PhobosCrane_HookTo", hook.To);
        Scribe_Values.Look(ref step, "PhobosCrane_Step");
        Scribe_Values.Look(ref setAside, "PhobosCrane_SetAside");
        Scribe_TargetInfo.Look(ref aimedFor, "PhobosCrane_AimedFor", LocalTargetInfo.Invalid);
        Scribe_References.Look(ref part, "PhobosCrane_Part");
        Scribe_References.Look(ref from, "PhobosCrane_From");
        Scribe_References.Look(ref into, "PhobosCrane_Into");
        Scribe_Values.Look(ref to, "PhobosCrane_To", IntVec3.Invalid);
        Scribe_References.Look(ref unloading, "PhobosCrane_Unloading");
        Scribe_Values.Look(ref pin, "PhobosCrane_Pin");
        Scribe_Values.Look(ref wind, "PhobosCrane_Wind");
        Scribe_Values.Look(ref aim, "PhobosCrane_Aim");
        int x = track.X, z = track.Z, length = track.Length;
        bool alongX = track.AlongX;
        Scribe_Values.Look(ref x, "PhobosCrane_TrackX");
        Scribe_Values.Look(ref z, "PhobosCrane_TrackZ");
        Scribe_Values.Look(ref length, "PhobosCrane_TrackLength");
        Scribe_Values.Look(ref alongX, "PhobosCrane_TrackAlongX");
        int gauge = track.Gauge;
        Scribe_Values.Look(ref gauge, "PhobosCrane_TrackGauge", CraneTrack.Yard);
        track = new CraneTrack(x, z, alongX, length, gauge);
        Scribe_Deep.Look(ref load, "PhobosCrane_Load", this);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) load ??= new ThingOwner<Thing>(this, oneStackOnly: false);
    }

    // ---- What it can reach ----

    /// <summary>The middle of a place on its rails, on the map.</summary>
    private protected Vector3 At(double alongIt, double acrossIt) =>
        track.AlongX ? new Vector3(track.X + 0.5f + (float)alongIt, 0f, track.Z + 0.5f + (float)acrossIt) : new Vector3(track.X + 0.5f + (float)acrossIt, 0f, track.Z + 0.5f + (float)alongIt);

    private protected bool Over(IntVec3 cell) => HasTrack && track.Holds(cell.x, cell.z) && Clear(cell);

    /// <summary>Whether all of a building's ground lies between its rails, and its hook can come down on it.</summary>
    bool Spans(Thing site)
    {
        if (!HasTrack || !site.Spawned || site.Map != parent.Map) return false;
        CellRect rect = site.OccupiedRect();
        if (!track.HoldsAll(rect.minX, rect.minZ, rect.maxX, rect.maxZ)) return false;
        int now = Now;
        if (skies.TryGetValue(site, out (int at, bool open) sky) && now - sky.at < TrackTicks && now >= sky.at) return sky.open;
        if (skies.Count > 20) skies.Clear();
        bool open = rect.Cells.All(Clear);
        skies[site] = (now, open);
        return open;
    }

    public bool Reaches(Thing site) => State == CraneState.Working && Spans(site);

    static bool IsCarrier(Thing thing) => HeavyLifters.Carriers?.IsCarrier(thing) == true;

    bool Reach(LocalTargetInfo goal) => goal.IsValid && (goal.Thing is not { } thing ? Over(goal.Cell) : IsCarrier(thing) ? Over(MiddleOf(thing).ToIntVec3()) : Spans(thing));

    static Vector3 MiddleOf(Thing thing) => thing.OccupiedRect().CenterVector3;

    public bool Spans(PhobosHeavyPart one, LocalTargetInfo goal)
    {
        if (!looked && parent.Spawned) LookAtRails(Now);
        return one.Spawned && Over(one.Position) && Reach(goal);
    }

    public bool Takes(PhobosHeavyPart one) => State == CraneState.Working && one.Ordered && Spans(one, one.Goal);

    public int Bringing(ThingDef what, Thing site) => into == site && Load?.def == what ? 1 : 0;

    // ---- Its rails ----

    void LookAtRails(int now)
    {
        looked = true;
        trackAt = now + TrackTicks;
        CraneTrack was = track;
        CraneTrackFault found = FindTrack(out track);
        if (found == CraneTrackFault.None && AnotherRunsOn(track)) found = CraneTrackFault.Taken;
        if (found != CraneTrackFault.None)
        {
            // It stands where it stood until its rails are whole again.
            track = was;
            Halt(now);
        }
        else if (was != track)
        {
            if (was.Length == 0)
            {
                (int at, _) = track.Place(parent.Position.x, parent.Position.z);
                PinAt(at < track.Length / 2 ? 0 : track.Length - 1);
            }
            else Shift(was, now);
        }
        if (found == CraneTrackFault.None && (was != track || reach.Count == 0))
        {
            reach.Clear();
            for (int i = 0; i < track.Length; i++)
                for (int j = 1; j < track.Gauge; j++)
                {
                    (int x, int z) = track.Cell(i, j);
                    reach.Add(new IntVec3(x, 0, z));
                }
        }
        fault = found;
        state = StateNow();
    }

    /// <summary>Whether an older post has these rails: one bridge to a pair.</summary>
    bool AnotherRunsOn(CraneTrack rails)
    {
        foreach (IPhobosHeavyCrane other in MapRegistry<IPhobosHeavyCrane>.On(parent.Map))
            if (other is CompPhobosGantryCrane theirs && theirs != this && theirs.parent.thingIDNumber < parent.thingIDNumber && theirs.track.Length > 0 && Shares(theirs, rails)) return true;
        return false;
    }

    /// <summary>A crane newly built stands at the end of its rails nearer its post.</summary>
    void PinAt(int end)
    {
        along = CarriageMove.Resting(end);
        across = CarriageMove.Resting(track.Gauge / 2.0);
        hook = CarriageMove.Resting(0);
        BoundHere(Now);
    }

    /// <summary>Nowhere further to go: it is bound for where it is.</summary>
    private protected void BoundHere(int now)
    {
        alongTo = along.At(now);
        acrossTo = across.At(now);
        hookTo = hook.At(now);
    }

    /// <summary>On to where it was bound, if it was stopped on the way there. False where it is there.</summary>
    private protected bool GoOn(int now)
    {
        if (Bound(now)) return false;
        along = along.Go(alongTo, now, Props.ticksPerCell / pace);
        across = across.Go(acrossTo, now, Props.ticksPerCell / pace);
        hook = hook.Go(hookTo, now, Props.hoistTicks / pace);
        return true;
    }

    bool Bound(int now) => Math.Abs(along.At(now) - alongTo) < 0.001 && Math.Abs(across.At(now) - acrossTo) < 0.001 && Math.Abs(hook.At(now) - hookTo) < 0.001;

    /// <summary>What it was about no longer holds: the hook comes up where it is, and it works out its way again from there.</summary>
    void BeginAgain(int now)
    {
        if (OnErrand)
        {
            BoundHere(now);
            ErrandAgain(now);
            return;
        }
        if (step == Step.Idle && load.Count == 0 && hook.At(now) <= 0)
        {
            standsBy = null;
            BoundHere(now);
            return;
        }
        step = load.Count > 0 ? Step.Raise : Step.RaiseEmpty;
        BoundHere(now);
        Hook(down: false, now);
    }

    /// <summary>Its rails grew or were cut: it stands where it stood on the map, or at the nearest place it still has.</summary>
    void Shift(CraneTrack was, int now)
    {
        double a = along.At(now), c = across.At(now);
        if (was.AlongX != track.AlongX)
        {
            PinAt(PinEnd);
            BeginAgain(now);
            return;
        }
        int alongBy = was.AlongX ? was.X - track.X : was.Z - track.Z, acrossBy = was.AlongX ? was.Z - track.Z : was.X - track.X;
        if (alongBy == 0 && acrossBy == 0 && was.Gauge == track.Gauge && along.To <= track.Length - 1) return;
        along = CarriageMove.Resting(Math.Clamp(a + alongBy, 0, track.Length - 1));
        across = CarriageMove.Resting(acrossBy == 0 && was.Gauge == track.Gauge ? c : track.Gauge / 2.0);
        hook = hook.Stop(now);
        BeginAgain(now);
    }

    /// <summary>The end its pins are at: the one nearer the post.</summary>
    int PinEnd
    {
        get
        {
            (int at, _) = track.Place(parent.Position.x, parent.Position.z);
            return at < track.Length / 2 ? 0 : track.Length - 1;
        }
    }

    public bool AtPins(int now) => HasTrack && !along.Moving(now) && Math.Abs(along.At(now) - PinEnd) < 0.01;

    CraneState StateNow()
    {
        if (!HasTrack) return CraneState.NoTrack;
        if (power is { PowerOn: false } || machine is { Stopped: true }) return CraneState.NoPower;
        if (MachineWorkPower.Of(machine) < LeastPowerToWork) return CraneState.Resting;
        if (wind == CraneWind.Storm) return CraneState.Storm;
        if (pin) return CraneState.Pinned;
        return wind == CraneWind.Stopped ? CraneState.Wind : CraneState.Working;
    }

    // ---- Its work ----

    public override void CompTick()
    {
        base.CompTick();
        int now = Now;
        if (now < lookAt || !parent.Spawned) return;
        Look(now);
    }

    void Look(int now)
    {
        if (!looked || now >= trackAt) LookAtRails(now);
        CraneWind windWas = wind;
        wind = CraneRule.Wind(wind, WindKnots, Props.worksKnots, Props.standsKnots);
        CraneState was = state;
        state = StateNow();
        if (Moving(now)) machine?.Worked(Mathf.Clamp(now - workedTo, 1, LookTicks));
        workedTo = now;

        bool toPins = state is CraneState.Storm or CraneState.Pinned;
        if (state != CraneState.Working && !toPins)
        {
            if (Moving(now)) Halt(now);
        }
        else
        {
            double paceNow = CraneRule.Pace(Manned(now), skill, MachineWorkPower.Of(machine));
            if (toPins && state != was && (step == Step.ToPart || (step == Step.ToGoal && !setAside)))
            {
                Halt(now);
                BoundHere(now);
            }
            else if (Moving(now) && Math.Abs(paceNow - pace) > 0.01) Retime(paceNow, now);
            pace = paceNow;
            // A few steps may follow at once: a load let go, and the hook on its way up again.
            for (int i = 0; i < 6 && !Moving(now) && Next(now, toPins); i++) { }
        }
        if (wind != windWas) TellWind(windWas);
        hasWork = state == CraneState.Working && (step != Step.Idle || unloading != null || OnErrand);
        bool moving = Moving(now);
        if (power is { PowerOn: true }) power.PowerOutput = -(moving ? power.Props.PowerConsumption : Props.idlePower);
        Sound(moving, now);
        lookAt = now + LookTicks;
        if (along.Moving(now)) lookAt = Math.Min(lookAt, along.Arrives);
        if (across.Moving(now)) lookAt = Math.Min(lookAt, across.Arrives);
        if (hook.Moving(now)) lookAt = Math.Min(lookAt, hook.Arrives);
    }

    /// <summary>Its brakes go on. Where it was bound is kept, and it goes on there afterwards.</summary>
    void Halt(int now)
    {
        if (Moving(now) && Hanging is { } hanging && Seen.Wants("framework.crane-holds", parent, SeenAs + state))
            Seen.Note("framework.crane-holds", parent, hanging.LabelShort, SeenAs + state);
        along = along.Stop(now);
        across = across.Stop(now);
        hook = hook.Stop(now);
    }

    void Retime(double paceNow, int now)
    {
        pace = paceNow;
        along = along.Go(along.To, now, Props.ticksPerCell / pace);
        across = across.Go(across.To, now, Props.ticksPerCell / pace);
        hook = hook.Go(hook.To, now, Props.hoistTicks / pace);
    }

    /// <summary>Off over a place on the map, as near as its rails let the winch come, with the bridge standing <paramref name="aside"/> cells further along.</summary>
    private protected void GoOver(Vector3 place, int now, float aside = 0f)
    {
        aim = place;
        float x = place.x - track.X - 0.5f, z = place.z + Hang - track.Z - 0.5f;
        double alongIt = (track.AlongX ? x : z) + aside, acrossIt = track.AlongX ? z : x;
        if (alongIt > track.Length - 1 && aside > 0f) alongIt -= 2f * aside;
        alongTo = Math.Clamp(alongIt, 0, track.Length - 1);
        acrossTo = Math.Clamp(acrossIt, NearestRail, track.Gauge - NearestRail);
        GoOn(now);
    }

    private protected void Hook(bool down, int now)
    {
        hookTo = down ? 1 : 0;
        hook = hook.Go(hookTo, now, Props.hoistTicks / pace);
    }

    void Forget()
    {
        part = null;
        from = into = null;
        to = IntVec3.Invalid;
        standsBy = null;
    }

    /// <summary>What it does once nothing of it moves. False when there is nothing more to begin now.</summary>
    bool Next(int now, bool toPins)
    {
        if (OnErrand) return GoOn(now) || Errand(now, toPins);
        // A crane that let go too soon, or a save whose part is gone: it comes back to a state it knows.
        if (step is Step.Idle or Step.ToPart or Step.Lower or Step.RaiseEmpty ? load.Count > 0 : load.Count == 0)
        {
            BeginAgain(now);
            if (Moving(now)) return true;
        }
        // Stopped on its way by the wind or a power cut, it goes the rest of the way first.
        if (step != Step.Idle && GoOn(now)) return true;
        switch (step)
        {
            case Step.ToPart:
                if (toPins || !StillThere())
                {
                    Forget();
                    step = Step.Idle;
                    return true;
                }
                step = Step.Lower;
                Hook(down: true, now);
                return true;
            case Step.Lower:
                step = !toPins && Lift() ? Step.Raise : Step.RaiseEmpty;
                Hook(down: false, now);
                return true;
            case Step.Raise:
                if (toPins || !Reach(Goal) || !StillWanted()) SetAside(now);
                else GoOver(into != null ? MiddleOf(into) : to.ToVector3Shifted(), now);
                step = Step.ToGoal;
                return true;
            case Step.ToGoal:
                if (toPins && !setAside) SetAside(now);
                else if (!setAside && (!Reach(Goal) || !StillWanted() || (into != null && (MiddleOf(into) - aim).sqrMagnitude > 0.01f))) step = Step.Raise;
                else
                {
                    step = Step.SetDown;
                    Hook(down: true, now);
                }
                return true;
            case Step.SetDown:
                PutDown();
                step = Step.RaiseEmpty;
                Hook(down: false, now);
                return true;
            case Step.RaiseEmpty:
                Forget();
                step = Step.Idle;
                if (hook.At(now) > 0) Hook(down: false, now);
                return true;
            default:
                if (toPins)
                {
                    if (AtPins(now)) return false;
                    standsBy = null;
                    BoundHere(now);
                    alongTo = PinEnd;
                    GoOn(now);
                    if (Seen.Wants("framework.crane-pins", parent, SeenAs + state)) Seen.Note("framework.crane-pins", parent, null, SeenAs + state);
                    return true;
                }
                return Choose(now) || Errand(now, toPins: false) || StandBy(now);
        }
    }

    LocalTargetInfo Goal => into != null ? into : to;

    bool StillWanted() => Load is { } held && (into == null ? held.FreeCell(to, parent.Map)
        : into.Spawned && (held.Wants(into, parent.Map) || (IsCarrier(into) && HeavyLifters.Carriers!.Takes(into, held).Accepted)));

    /// <summary>The nearest clear ground it can set a part down on; invalid where there is none.</summary>
    IntVec3 ClearNear(PhobosHeavyPart held, Vector3 place, Thing? but = null)
    {
        IntVec3 middle = place.ToIntVec3();
        CellRect kept = but?.OccupiedRect().ExpandedBy(1) ?? CellRect.Empty;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(middle, 20f, useCenter: true))
            if (Over(cell) && !kept.Contains(cell) && held.FreeCell(cell, parent.Map)) return cell;
        return IntVec3.Invalid;
    }

    void SetAside(int now)
    {
        if (!setAside) aimedFor = Goal;
        setAside = true;
        Vector3 below = At(along.At(now), across.At(now)) - new Vector3(0f, 0f, Hang);
        IntVec3 clear = ClearNear(Load!, below);
        into = null;
        to = clear;
        if (clear.IsValid) GoOver(clear.ToVector3Shifted(), now);
        else aim = below;
    }

    /// <summary>Whether a load put aside can still be bound where it was: a build or a vehicle that has gone is no place to send a gang.</summary>
    bool StillStands(LocalTargetInfo goal) => goal.IsValid && (goal.Thing is not { } thing || (thing.Spawned && thing.Map == parent.Map));

    bool StillThere()
    {
        if (part is not { Destroyed: false } wanted) return false;
        if (from != null) return Reach(from) && HeavyLifters.Carriers!.Aboard(from).Contains(wanted) && (MiddleOf(from) - aim).sqrMagnitude < 0.01f;
        return Takes(wanted) && !wanted.IsForbidden(Faction.OfPlayer) && wanted.Here == 0 && wanted.Position == aim.ToIntVec3();
    }

    /// <summary>A part it can take where it is bound, the nearest first; what the player wants off a vehicle before any other.</summary>
    bool Choose(int now)
    {
        if (unloading != null)
        {
            PhobosHeavyPart? aboard = unloading.Spawned && unloading.Map == parent.Map && Reach(unloading) ? HeavyLifters.Carriers?.Aboard(unloading).FirstOrDefault() : null;
            if (aboard != null)
            {
                part = aboard;
                from = unloading;
                standsBy = null;
                step = Step.ToPart;
                GoOver(MiddleOf(unloading), now);
                return true;
            }
            unloading = null;
        }
        Vector3 here = At(along.At(now), across.At(now));
        PhobosHeavyPart? nearest = null;
        float least = float.MaxValue;
        IReadOnlyList<PhobosHeavyPart> parts = MapRegistry<PhobosHeavyPart>.On(parent.Map);
        for (int i = 0; i < parts.Count; i++)
        {
            PhobosHeavyPart one = parts[i];
            if (!Over(one.Position) || one.IsForbidden(Faction.OfPlayer) || !one.Wanted() || one.Here > 0 || !Takes(one) || AnotherHas(one)) continue;
            float far = (one.DrawPos - here).sqrMagnitude;
            if (far >= least) continue;
            least = far;
            nearest = one;
        }
        if (nearest == null) return false;
        part = nearest;
        from = null;
        standsBy = null;
        step = Step.ToPart;
        GoOver(nearest.Position.ToVector3Shifted(), now);
        return true;
    }

    bool AnotherHas(PhobosHeavyPart one)
    {
        foreach (IPhobosHeavyCrane other in MapRegistry<IPhobosHeavyCrane>.On(parent.Map))
            if (other != this && other is CompPhobosGantryCrane { part: { } theirs, State: CraneState.Working } && theirs == one) return true;
        return false;
    }

    /// <summary>The part comes off the ground, or out of the vehicle, onto the hook.</summary>
    bool Lift()
    {
        if (!StillThere()) return false;
        PhobosHeavyPart lifted = part!;
        setAside = false;
        if (from is { } vehicle)
        {
            Thing? site = null;
            foreach (IBuildingWork work in MapRegistry<IBuildingWork>.On(parent.Map))
                if (work.WantsMaterials && Spans(work.Building) && lifted.Wants(work.Building, parent.Map)) site = work.Building;
            into = site;
            to = site == null ? ClearNear(lifted, MiddleOf(vehicle), but: vehicle) : IntVec3.Invalid;
            if (site == null && !to.IsValid)
            {
                unloading = null;
                Messages.Message(NoGround(lifted.LabelShort.Named("PART")), parent, MessageTypeDefOf.RejectInput, historical: false);
                return false;
            }
            if (!load.TryAddOrTransfer(lifted, canMergeWithExistingStacks: false)) return false;
            HeavyLifters.Carriers?.Unloaded(vehicle);
        }
        else
        {
            LocalTargetInfo goal = lifted.Goal;
            into = goal.Thing;
            to = goal.HasThing ? IntVec3.Invalid : goal.Cell;
            IntVec3 lay = lifted.Position;
            lifted.DeSpawn();
            if (!load.TryAdd(lifted, canMergeWithExistingStacks: false))
            {
                GenPlace.TryPlaceThing(lifted, lay, parent.Map, ThingPlaceMode.Near);
                return false;
            }
        }
        part = null;
        string off = SeenAs + (from != null ? "vehicle" : "ground");
        if (Seen.Wants("framework.crane-lift", parent, off))
            Seen.Note("framework.crane-lift", parent, lifted.LabelShort, off, new[] { new KeyValuePair<string, double>("kilograms", HeavyParts.Kilograms(lifted.def)) });
        return true;
    }

    /// <summary>The load is let go: into its build, aboard its vehicle, or on the ground.</summary>
    void PutDown()
    {
        PhobosHeavyPart held = Load!;
        string name = held.LabelShort;
        string how = into == null ? "ground" : IsCarrier(into) ? "vehicle" : "build";
        Props.setSound?.PlayOneShot(new TargetInfo(NearestOnMap(aim, parent.Map), parent.Map));
        if (into != null && held.HandOver(into, parent.Map)) { }
        else
        {
            how = "ground";
            IntVec3 at = to.IsValid ? to : NearestOnMap(aim, parent.Map);
            if (!load.TryDrop(held, at, parent.Map, ThingPlaceMode.Near, out Thing _)) return;
            // Put aside before its time, it is still bound where it was, by this crane later or by a gang now.
            if (setAside && StillStands(aimedFor) && held.Order(aimedFor).Accepted) how = "aside";
            else if (setAside) held.Stop();
            else held.HandOver(null, parent.Map);
        }
        how = SeenAs + how;
        if (Seen.Wants("framework.crane-set", parent, how)) Seen.Note("framework.crane-set", parent, name, how);
        setAside = false;
    }

    /// <summary>With nothing to lift it stands by a build whose picture grows in rings, while anybody works at it, with the next ring on its hook (slice dl-s5).</summary>
    bool StandBy(int now)
    {
        if (standsBy is { Spawned: true } last && Spans(last) && last.NextRing(StandByTicks, out ComingRing ring))
        {
            if (ring.Number == ringNumber) return GoOn(now);
        }
        else
        {
            standsBy = null;
            ring = default;
            foreach (IBuildingWork work in MapRegistry<IBuildingWork>.On(parent.Map))
            {
                if (work.Building is not Building_PhobosStagedBuild build || !Spans(build) || !build.NextRing(StandByTicks, out ring)) continue;
                standsBy = build;
                break;
            }
            if (standsBy == null) return false;
        }
        ringNumber = ring.Number;
        GoOver(ring.At, now, RingAside);
        if (Seen.Wants("framework.crane-ring", parent, standsBy.def.defName)) Seen.Note("framework.crane-ring", parent, standsBy.LabelShort, standsBy.def.defName);
        return true;
    }

    // ---- Its operator ----

    /// <summary>Whether somebody at the post would make a difference now.</summary>
    public virtual bool WantsOperator => hasWork && parent.Faction == Faction.OfPlayer;

    public void Operate(Pawn pawn)
    {
        bool begins = !Manned(Now);
        mannedAt = Now;
        skill = pawn.skills?.GetSkill(SkillDefOf.Construction).Level ?? 5;
        if (!begins) return;
        lookAt = Now;
        if (Seen.Wants("framework.crane-operator", parent)) Seen.Note("framework.crane-operator", parent, pawn.LabelShort, null, new[] { new KeyValuePair<string, double>("skill", skill) });
    }

    // ---- What is said and heard ----

    void TellWind(CraneWind was)
    {
        if (parent.Faction != Faction.OfPlayer || !HasTrack) return;
        if (Seen.Wants("framework.crane-wind", parent, wind.ToString()))
            Seen.Note("framework.crane-wind", parent, was.ToString(), wind.ToString(), new[] { new KeyValuePair<string, double>("knots", WindKnots) });
        if (wind == CraneWind.Storm) Messages.Message("PhobosCrane_StormMessage".Translate(parent.LabelShort.Named("CRANE")), parent, MessageTypeDefOf.NeutralEvent, historical: false);
        else if (wind == CraneWind.Stopped && was == CraneWind.Fine && hasWork) Messages.Message("PhobosCrane_WindMessage".Translate(parent.LabelShort.Named("CRANE")), parent, MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>One quiet loop while anything of it moves, half way along the way it has to go; its amber lamps flash for as long.</summary>
    void Sound(bool moving, int now)
    {
        if (!moving || Props.travelSound == null)
        {
            travel?.End();
            travel = null;
            return;
        }
        if (travel is { Ended: false }) return;
        Vector3 half = At((along.At(now) + along.To) / 2, (across.At(now) + across.To) / 2);
        travel = Props.travelSound.TrySpawnSustainer(SoundInfo.InMap(new TargetInfo(NearestOnMap(half, parent.Map), parent.Map), MaintenanceType.None));
        if (travel != null && Seen.Wants("framework.crane-sound", parent, SeenAs + "moves")) Seen.Note("framework.crane-sound", parent, Props.travelSound.defName, SeenAs + "moves");
    }
}

/// <summary>Saves a <see cref="CarriageMove"/>, which the rules keep free of the game.</summary>
static class CraneMoves
{
    public static void Expose(ref CarriageMove move, string saveAs)
    {
        double from = move.From, to = move.To;
        int setOff = move.SetOff, arrives = move.Arrives;
        Scribe_Values.Look(ref from, saveAs + "From");
        Scribe_Values.Look(ref to, saveAs + "To");
        Scribe_Values.Look(ref setOff, saveAs + "SetOff");
        Scribe_Values.Look(ref arrives, saveAs + "Arrives");
        move = new CarriageMove(from, to, setOff, arrives);
    }
}
