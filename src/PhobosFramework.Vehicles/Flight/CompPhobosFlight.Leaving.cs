using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>One way off the ground as it stands now: the rule's answer, and what the strip ahead says.</summary>
/// <param name="Answer">Whether its weight and engines allow it, and the strip it asks.</param>
/// <param name="Cells">The strip it would use, cells; 0 straight up.</param>
/// <param name="Afterburner">Whether it opens the afterburner for it, the strip ahead being too short without.</param>
/// <param name="StripWhy">Why the strip ahead will not do, or null.</param>
public readonly record struct TakeoffPlan(TakeoffAnswer Answer, int Cells, bool Afterburner, string? StripWhy)
{
    public TakeoffWay Way => Answer.Way;
    public bool Ready => Answer.Can && StripWhy == null;
}

/// <summary>
/// Leaving the ground, and the afterburner (Framework 0.918.0; docs/development/vehicle-f35b.md, JT1, JT2, JT5, JT6, JT8 and JT10): the ways an
/// aircraft may go, each with its answer; the one it takes when the player does not say; the pilot's afterburner switch; and a dash between tiles.
/// What each way asks is worked out by TakeoffWayRule; this reads the aircraft and the ground for it.
/// </summary>
public partial class CompPhobosFlight
{
    // The afterburner is never to be used (the pilot's switch); a dash between tiles asked for; what the roll under way is.
    bool afterburnerNever, dashAsked, rollAfterburner;
    TakeoffWay rollWay = TakeoffWay.StraightUp;
    // Told to stop where it is: one that flies on its wings otherwise circles rather than hover (JT3).
    bool stopThere;

    void ExposeLeaving()
    {
        Scribe_Values.Look(ref afterburnerNever, "PhobosFlight_AfterburnerNever", false);
        Scribe_Values.Look(ref dashAsked, "PhobosFlight_Dash", false);
        Scribe_Values.Look(ref rollAfterburner, "PhobosFlight_RollAfterburner", false);
        Scribe_Values.Look(ref rollWay, "PhobosFlight_RollWay", TakeoffWay.StraightUp);
        Scribe_Values.Look(ref stopThere, "PhobosFlight_StopThere", false);
    }

    Powertrain? Train => CompPhobosVehicleSystems.Of(Vehicle)?.Powertrain;

    /// <summary>Whether it flies on its wings between hovers (JT3), so its hover margin never brings it down in forward flight.</summary>
    public bool WingBorne => Props.canHover && Props.wingBorne;

    // ---- The ways off the ground ----

    // A cache, not saved: worked out once a tick however often the buttons ask (every frame), and again at once when its weight changes.
    [Unsaved] int waysTick = -1;
    [Unsaved] TakeoffPlan upNow, rollNow, runwayNow;
    [Unsaved] TakeoffAnswer likedNow;
    [Unsaved] float waysMargin = float.NaN;

    void WorkOutWays()
    {
        int now = Find.TickManager.TicksGame;
        if (waysTick == now) return;
        waysTick = now;
        Powertrain? train = Train;
        waysMargin = FlightRules.Margin(Vehicle);
        TakeoffCraft craft = CraftFor(train);
        var at = new TakeoffNow(waysMargin, MassKgNow(), FlightRules.EnginesOut(Vehicle), LiftSystemOut(train), PastLimitAllowed, !afterburnerNever);
        upNow = PlanFor(TakeoffWayRule.StraightUp(craft, at));
        rollNow = PlanFor(TakeoffWayRule.ShortRoll(craft, at));
        runwayNow = PlanFor(TakeoffWayRule.RunwayRoll(craft, at));
        likedNow = TakeoffWayRule.Liked(Props.prefersRoll, upNow.Answer, rollNow.Answer, runwayNow.Answer);
    }

    /// <summary>What the take-off sums need to know of the aircraft itself.</summary>
    TakeoffCraft CraftFor(Powertrain? train) => new(Props.canHover, train is { LiftsByThrust: true }, RollingShare, Props.maxTakeoffKilograms, Props.shortestRollCells, Props.fullRollCells,
        Props.canHover ? Props.runwayRollCells : Props.fullRollCells, train?.AfterburnerRollShare ?? double.NaN);

    static bool LiftSystemOut(Powertrain? train) => train is { LiftsByThrust: true, LiftSystemShare: <= 0.05 };

    /// <summary>Whether the player's setting lets an aircraft hover past what its engines hold.</summary>
    static bool PastLimitAllowed => VehicleSystemsMod.Settings is { } settings && (settings.showOnly || settings.hoverLimit != VehicleSystemsSettings.HoverLimit.RefusePadUseRunway);

    /// <summary>What the strip ahead says of a way: clear for it, clear with the afterburner, or why not.</summary>
    TakeoffPlan PlanFor(TakeoffAnswer answer)
    {
        if (!answer.Can || answer.Cells <= 0 || !Vehicle.Spawned || Airborne) return new TakeoffPlan(answer, answer.Cells, false, null);
        if (StripAheadRefusal(answer.Cells) is not { } why) return new TakeoffPlan(answer, answer.Cells, false, null);
        if (answer.AfterburnerCells <= 0) return new TakeoffPlan(answer, answer.Cells, false, why);
        string? burning = StripAheadRefusal(answer.AfterburnerCells);
        return new TakeoffPlan(answer, answer.AfterburnerCells, true, burning);
    }

    /// <summary>One way off the ground as it stands now.</summary>
    public TakeoffPlan PlanOf(TakeoffWay way)
    {
        WorkOutWays();
        return way switch { TakeoffWay.StraightUp => upNow, TakeoffWay.ShortRoll => rollNow, _ => runwayNow };
    }

    /// <summary>The way it takes when the player does not say which.</summary>
    public TakeoffPlan UsualPlan
    {
        get
        {
            WorkOutWays();
            return PlanOf(TakeoffWayRule.Usual(Props.prefersRoll, upNow.Answer, rollNow.Answer, runwayNow.Answer, rollNow.Ready).Way);
        }
    }

    /// <summary>The way it would like best, the strip ahead aside: what a taxi to a strip, and the strip drawn ahead of it, go by.</summary>
    public TakeoffPlan LikedPlan
    {
        get
        {
            WorkOutWays();
            return PlanOf(likedNow.Way);
        }
    }

    /// <summary>Whether it could go straight up from where it stands, though it would rather roll.</summary>
    bool MayGoStraightUp => PlanOf(TakeoffWay.StraightUp).Ready;

    /// <summary>
    /// How it would leave the ground now (Framework 0.151.0), by the way it would like best: straight up, a roll along a strip of so many cells,
    /// or not at all. The margin judged.
    /// </summary>
    public (RollVerdict Verdict, int Cells, float Margin) RollNeed()
    {
        TakeoffPlan plan = LikedPlan;
        return (!plan.Answer.Can ? RollVerdict.Refused : plan.Way == TakeoffWay.StraightUp ? RollVerdict.Straight : RollVerdict.Rolls, plan.Answer.Cells, waysMargin);
    }

    /// <summary>Why it may not leave the ground from where it stands now, or null: the way it takes by itself.</summary>
    public string? TakeOffRefusal() => GroundRefusal() ?? Refusal(UsualPlan);

    /// <summary>Why it may not leave the ground this way, or null.</summary>
    public string? TakeOffRefusal(TakeoffWay way) => GroundRefusal() ?? Refusal(PlanOf(way));

    /// <summary>A plan's refusal as a sentence, or null.</summary>
    string? Refusal(in TakeoffPlan plan)
    {
        NamedArgument who = Vehicle.LabelShort.Named("VEHICLE");
        if (!plan.Answer.Can) return Refusal(plan.Answer);
        if (plan.StripWhy == null) return null;
        // Framework 0.918.0: only one too heavy for a hover is told so; an aeroplane, or a jet that rolls by habit, is told the strip it needs.
        string key = plan.Way == TakeoffWay.ShortRoll && !upNow.Answer.Can ? "PhobosFlight_RefuseStrip" : "PhobosFlight_RefuseStripNeeded";
        return key.Translate(who, plan.Cells.Named("CELLS"), plan.StripWhy.Named("WHY")).Resolve();
    }

    /// <summary>A way its weight or engines bar, as a sentence.</summary>
    string Refusal(in TakeoffAnswer answer)
    {
        NamedArgument who = Vehicle.LabelShort.Named("VEHICLE");
        switch (answer.Bar)
        {
            case TakeoffBar.Engines:
                return "PhobosFlight_RefuseEnginesOut".Translate(who).Resolve();
            case TakeoffBar.LiftSystem:
                return "PhobosFlight_RefuseLiftSystem".Translate(who).Resolve();
            case TakeoffBar.NoSuchWay:
                return "PhobosFlight_RefuseTooHeavy".Translate(who).Resolve();
            case TakeoffBar.OverMost:
                // Cooler air or sounder engines would not help: this is the most its airframe may leave the ground at.
                return "PhobosFlight_RefuseOverMost".Translate(who, Kilograms(answer.ShedKg)).Resolve();
            default:
                if (double.IsNaN(answer.ShedKg) || Train == null) return "PhobosFlight_RefuseTooHeavy".Translate(who).Resolve();
                // One that has a roll left is only too heavy for this way.
                string key = answer.Way == TakeoffWay.StraightUp && CanRoll ? "PhobosFlight_RefuseTooHeavyUp" : "PhobosFlight_RefuseTooHeavyShed";
                return key.Translate(who, Kilograms(answer.ShedKg)).Resolve();
        }
    }

    /// <summary>The same in few words, for a list of the ways: "about 1,200 kg too heavy for it".</summary>
    public string? Bar(in TakeoffPlan plan)
    {
        if (plan.StripWhy is { } strip) return strip;
        return plan.Answer.Bar switch
        {
            TakeoffBar.None => null,
            TakeoffBar.Engines => "PhobosFlight_WhyEngines".Translate().Resolve(),
            TakeoffBar.LiftSystem => "PhobosFlight_WayNoLift".Translate().Resolve(),
            TakeoffBar.OverMost => "PhobosFlight_WayOverMost".Translate(Kilograms(plan.Answer.ShedKg)).Resolve(),
            _ when double.IsNaN(plan.Answer.ShedKg) => "PhobosFlight_WayTooHeavyPlain".Translate().Resolve(),
            _ => "PhobosFlight_WayTooHeavy".Translate(Kilograms(plan.Answer.ShedKg)).Resolve(),
        };
    }

    static NamedArgument Kilograms(double kg) => Mathf.Max(1f, (float)kg).ToString("N0").Named("KILOGRAMS");

    /// <summary>The ways this aircraft has at all, for the button that lists them.</summary>
    public IEnumerable<TakeoffPlan> WaysItHas()
    {
        for (TakeoffWay way = TakeoffWay.StraightUp; way <= TakeoffWay.RunwayRoll; way++)
        {
            TakeoffPlan plan = PlanOf(way);
            if (plan.Answer.Bar != TakeoffBar.NoSuchWay) yield return plan;
        }
    }

    /// <summary>
    /// About how much fuel it burns until it is at its flight height this way (JT6): the climb in a hover, or the roll and then the climb on its
    /// way. The engine model's own figures at its weight now; an estimate, since its engines' demand moves as it goes.
    /// </summary>
    public float FuelToLeave(in TakeoffPlan plan)
    {
        if (Vehicle.CompFueledTravel == null || Train is not { } train) return 0f;
        if (plan.Way == TakeoffWay.StraightUp) return (float)(train.MapFuelPerSecond(Vehicle, PhaseReader_OwnFlight.Hover) * Props.climbSeconds);
        string rolling = plan.Afterburner && Profile?.Phase(PhaseReader_OwnFlight.Afterburner) != null ? PhaseReader_OwnFlight.Afterburner : PhaseReader_OwnFlight.TakeoffRoll;
        float seconds = 2f * plan.Cells / LiftOffSpeed;
        return (float)(train.MapFuelPerSecond(Vehicle, rolling) * seconds + train.MapFuelPerSecond(Vehicle, PhaseReader_OwnFlight.Forward) * Props.climbSeconds);
    }

    /// <summary>Its speed leaving the ground at the end of a roll, cells a second.</summary>
    float LiftOffSpeed => Mathf.Max(0.5f, Props.speedCellsPerSecond * Props.liftOffSpeedShare);

    /// <summary>Leaves the ground the way it takes by itself, or says why not.</summary>
    public void TakeOff() => TakeOff(null);

    /// <summary>Leaves the ground this way (the button's list), or the way it takes by itself; or says why not.</summary>
    public void TakeOff(TakeoffWay? way)
    {
        if ((way is { } asked ? TakeOffRefusal(asked) : TakeOffRefusal()) is { } refused)
        {
            Messages.Message(refused, Vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Leave(way is { } chosen ? PlanOf(chosen) : UsualPlan, launchEventFollows: false, chosen: way != null);
    }

    /// <summary>
    /// Off the ground by a plan already found ready. The strain or warning of lifting past the limit is ours to give, unless Vehicle Framework's
    /// launch event follows (its listeners include it).
    /// </summary>
    void Leave(TakeoffPlan plan, bool launchEventFollows, bool chosen = false)
    {
        string variant = chosen ? plan.Way + "Chosen" : plan.Way.ToString();
        if (Seen.Wants("aircraft.takeoff-way", Vehicle, variant))
        {
            Seen.Note("aircraft.takeoff-way", Vehicle, chosen ? "chosen from the list" : "its usual way", variant, new List<KeyValuePair<string, double>>
            {
                new("cells", plan.Cells), new("kg", MassKgNow()), new("margin", float.IsNaN(waysMargin) ? 0 : waysMargin), new("afterburner", plan.Afterburner ? 1 : 0),
            });
        }
        if (plan.Way == TakeoffWay.StraightUp)
        {
            BeginTakeOff();
            if (!launchEventFollows) HoverLimits.OnLaunch(Vehicle);
            return;
        }
        BeginRoll(plan);
    }

    // ---- Its weight ----

    /// <summary>
    /// Something has just left it, or come aboard, in the air or on the ground (JT8): its weight is worked out again when next asked, and what its
    /// engines leave it able to do at its next tick, rather than up to four seconds and a second later.
    /// </summary>
    public void WeightChanged()
    {
        Train?.MarkMassDirty();
        waysTick = -1;
        judged = false;
    }

    // ---- The afterburner ----

    /// <summary>Whether it has an afterburner the pilot can switch (JT10).</summary>
    public bool HasAfterburner => Train is { HasAfterburner: true };

    /// <summary>The pilot's switch: never, or as needed.</summary>
    public bool AfterburnerNever => afterburnerNever;

    /// <summary>The pilot's switch, thrown: never, or as needed again. A dash ends with it.</summary>
    public void SwitchAfterburner()
    {
        afterburnerNever = !afterburnerNever;
        waysTick = -1;
        NamedArgument who = Vehicle.LabelShort.Named("VEHICLE");
        if (afterburnerNever && dashAsked) SetDash(false);
        Messages.Message((afterburnerNever ? "PhobosFlight_MsgAfterburnerNever" : "PhobosFlight_MsgAfterburnerNeeded").Translate(who).Resolve(), MessageTypeDefOf.SilentInput,
            historical: false);
    }

    /// <summary>Set by an attack run that wants all the thrust there is on its way out (JT10); the switch still decides. Not saved: a run asks again.</summary>
    public bool RunWantsAfterburner { get; internal set; }

    /// <summary>Whether its afterburner is open now over a map: on a runway roll that asked for it, or climbing out of an attack run.</summary>
    public bool Afterburning => !afterburnerNever && HasAfterburner
        && ((state == FlightState.TakeoffRoll && rollAfterburner) || (state == FlightState.Moving && run != null && RunWantsAfterburner));

    /// <summary>The fuel phase its flight names for itself, or null for its state's own (<see cref="FlightStates.FuelPhase"/>): the
    /// afterburner's where it is open, an attack run's on one. Only a phase its profile lists.</summary>
    public string? OwnFuelPhase => Afterburning && Profile?.Phase(PhaseReader_OwnFlight.Afterburner) != null ? PhaseReader_OwnFlight.Afterburner
        : state == FlightState.Moving ? RunFuelPhase : null;

    /// <summary>One tick's climb, a share of its flight height: quicker by as much as the afterburner adds to its thrust. On its wings it
    /// leaves the ground gently, at its whole rate from a ninth of its height (Framework 0.967.0, PF6).</summary>
    float ClimbStep(float dt)
    {
        double share = Afterburning ? Train!.AfterburnerRollShare : 1;
        float quicker = share is > 0 and < 1 ? (float)(1 / share) : 1f;
        if (OnWingsNow) return (float)WingFlightRule.ClimbShare(climb, Props.climbSeconds, dt) * quicker;
        return dt / Props.climbSeconds * quicker;
    }

    // ---- A dash between tiles ----

    /// <summary>Whether it can dash between tiles at all: an afterburner, and a dash its Def and its flight profile give (JT10).</summary>
    public bool CanDash => Props.dashSpeedFactor > 1f && HasAfterburner && Profile?.Phase(PhaseReader_OwnFlight.Dash) != null;

    /// <summary>Whether it dashes between tiles now, or will when it leaves.</summary>
    public bool Dashing => dashAsked && !afterburnerNever && CanDash;

    /// <summary>Why it may not be told to dash, or null.</summary>
    public string? DashRefusal() => !afterburnerNever ? null : "PhobosFlight_RefuseDashNever".Translate(Vehicle.LabelShort.Named("VEHICLE")).Resolve();

    /// <summary>How many times its cruising speed a dash flies at, and how many times the fuel it burns over the same distance.</summary>
    public (float Speed, float FuelForDistance) DashFigures()
    {
        if (Train is not { } train || !CanDash) return (1f, 1f);
        return (Props.dashSpeedFactor, (float)train.DashFuelFactor() / Props.dashSpeedFactor);
    }

    /// <summary>
    /// Asks for a dash between tiles, or ends it: it flies faster and burns the afterburner's fuel, on the leg under way at once, and in every
    /// figure the destination picker shows. It lasts until it lands on a map, or is ended.
    /// </summary>
    public void SetDash(bool on)
    {
        if (on && DashRefusal() is { } refused)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (dashAsked == on) return;
        dashAsked = on;
        // The fuel factor is kept between the systems' looks; the figure must be right before the next journey is priced.
        Vehicle.GetComp<CompPhobosVehicleSystems>()?.Factors.RecacheStatFactors();
        if (Vehicle.ParentHolder is AerialVehicleInFlight { Flying: true } aerial) CruiseHeight.SpeedAgain(aerial);
        NamedArgument who = Vehicle.LabelShort.Named("VEHICLE");
        if (!on)
        {
            Messages.Message("PhobosFlight_MsgDashEnded".Translate(who).Resolve(), MessageTypeDefOf.SilentInput, historical: false);
            return;
        }
        (float speedTimes, float fuelTimes) = DashFigures();
        Messages.Message("PhobosFlight_MsgDash".Translate(who, speedTimes.ToString("0.0#").Named("SPEED"), fuelTimes.ToString("0.0#").Named("FUEL")).Resolve(),
            MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("aircraft.dash", Vehicle))
            Seen.Note("aircraft.dash", Vehicle, values: new List<KeyValuePair<string, double>> { new("speedTimes", speedTimes), new("fuelForDistance", fuelTimes) });
    }

    /// <summary>What a dash makes of an aircraft's speed between tiles; 1 for any other.</summary>
    public static float DashSpeedOf(Vehicles.VehiclePawn? vehicle) => vehicle?.GetComp<CompPhobosFlight>() is { Dashing: true } flight ? flight.Props.dashSpeedFactor : 1f;
}
