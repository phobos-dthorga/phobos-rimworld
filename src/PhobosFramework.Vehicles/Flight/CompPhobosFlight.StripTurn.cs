using System;
using System.Collections.Generic;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Turns at a busy strip (D'thorga Framework 0.986.0; docs/development/aeroplane-flight.md, PF13; the owner's card pv-strip-queue, 29 Dec 2026). An
/// aircraft that lands along a strip flies its way in as ever and looks, where its straight final begins, whether the strip is its own by then. While
/// another is landing on it, has not left it, or goes before it (<see cref="StripQueueRule"/>), it circles beside its course and spends no go-round.
/// A strip blocked by anything else is still gone round for (PF8). Every aircraft of ours keeps to it, whoever flies it: enemies share only the plain
/// facts, who is on the strip and who is on the straight in, and give each other no place by fuel or by who asked first.
/// <para>Each looks for itself every half second while it means to land, and nothing is looked at otherwise.</para>
/// </summary>
public partial class CompPhobosFlight
{
    const int NotYet = -1;

    // When it asked for the strip it is to land on, and when it was given its turn on the straight in to it.
    int landAsked = NotYet, landGiven = NotYet;
    // Circling until its turn; and low on fuel for this landing, which it stays.
    bool landWaits, landLow;
    // The go-rounds it had spent when it began to wait.
    int landRounds;
    // When it last stopped after a landing, for whoever waits for the strip under it.
    int stoppedAt = NotYet;

    // How many went before it at its last look; saved, so what the pane says is right after a load.
    int landAhead;
    // Derived at each look, never saved: who goes first of them.
    VehiclePawn? landFirst;
    StripStage landFirstStage;

    static readonly List<StripClaim> claimsNow = new();
    static readonly List<VehiclePawn> claimersNow = new();

    void ExposeTurn()
    {
        Scribe_Values.Look(ref landAsked, "PhobosFlight_LandAsked", NotYet);
        Scribe_Values.Look(ref landGiven, "PhobosFlight_LandGiven", NotYet);
        Scribe_Values.Look(ref landWaits, "PhobosFlight_LandWaits");
        Scribe_Values.Look(ref landLow, "PhobosFlight_LandLow");
        Scribe_Values.Look(ref landAhead, "PhobosFlight_LandAhead");
        Scribe_Values.Look(ref landRounds, "PhobosFlight_LandRounds");
        Scribe_Values.Look(ref stoppedAt, "PhobosFlight_StoppedAt", NotYet);
    }

    /// <summary>Whether it circles until it is its turn to land.</summary>
    public bool WaitsForStrip => landWaits && state == FlightState.Orbit;

    /// <summary>Its number to land, as its crew say it: 1 is next. 0 when nobody goes before it, or it is not on its way to a strip.</summary>
    public int NumberToLand => landAhead > 0 && (OnApproach || WaitsForStrip) ? landAhead + 1 : 0;

    /// <summary>Whether it is flying past overhead, so that it stands in nobody's way on the ground beneath it.</summary>
    public bool PassesOver => state is FlightState.Moving or FlightState.Orbit;

    /// <summary>Whether it is landing where it is, or has just landed and may still be moved off: soon out of the way, so another may be told to land there.</summary>
    public bool SoonOffStrip => state is FlightState.RollingLanding or FlightState.Settling || StillClearing;

    bool StillClearing => !Airborne && stoppedAt >= 0
        && StripQueueRule.StillClearing((Find.TickManager.TicksGame - stoppedAt) / (double)TicksPerSecond, taxi == TaxiFor.Stand);

    /// <summary>It is no longer on its way to land anywhere, nor waiting for a turn to.</summary>
    void NoLanding()
    {
        landCell = IntVec3.Invalid;
        landRolling = false;
        ForgetTurn();
    }

    void ForgetTurn()
    {
        landAsked = landGiven = NotYet;
        landWaits = landLow = false;
        landAhead = 0;
        landFirst = null;
    }

    /// <summary>The ground a landing along a strip takes: its body from where its wheels touch to where it stops.</summary>
    static CellRect StripRect(VehiclePawn v, IntVec3 cell, Rot4 rot, int cells) =>
        v.VehicleRect(cell, rot).Encapsulate(v.VehicleRect(cell + rot.FacingCell * cells, rot));

    // ---- What it is to the others ----

    /// <summary>What it has to do with this strip, as another aircraft that wants it sees it; null when it is nothing to it.</summary>
    StripClaim? ClaimOn(CellRect strip, VehiclePawn asker)
    {
        VehiclePawn v = Vehicle;
        switch (state)
        {
            case FlightState.RollingLanding:
                return strip.Overlaps(StripRect(v, landCell, landRot, Props.LandingRollCells)) ? Claim(StripStage.OnIt, 0) : null;
            case FlightState.Settling:
                return landCell.IsValid && strip.Overlaps(v.VehicleRect(landCell, landRot)) ? Claim(StripStage.OnIt, 0) : null;
            case FlightState.ComingDown:
                return ComesDownOn(strip) ? Claim(StripStage.ComingDown, 0) : null;
            case FlightState.Moving or FlightState.Orbit when LandsRolling && KeepsFlying && landAsked >= 0:
                bool given = landGiven >= 0;
                if (!given && v.HostileTo(asker)) return null;
                return strip.Overlaps(StripRect(v, landCell, landRot, Props.LandingRollCells))
                    ? Claim(StripQueueRule.Landing(given, landLow), given ? landGiven : landAsked) : null;
            default:
                return null;
        }
    }

    StripClaim Claim(StripStage stage, int since) => new(stage, since, Vehicle.thingIDNumber);

    /// <summary>Whether the way down it is steered along, its slide with it, crosses this strip; for one that only falls, whether it is over it.</summary>
    bool ComesDownOn(CellRect strip)
    {
        VehiclePawn v = Vehicle;
        if (DownLayoutNow() is not { } way) return strip.Overlaps(v.OccupiedRect());
        IntVec2 size = v.VehicleDef.Size;
        CellRect near = strip.ExpandedBy(Mathf.Max(size.x, size.z) / 2);
        for (double along = 0; ; along += 2)
        {
            bool end = along >= way.Slide.Cells;
            FlightPose at = way.Touch.Ahead(end ? way.Slide.Cells : along);
            if (near.Contains(new IntVec3(Mathf.FloorToInt((float)at.X), 0, Mathf.FloorToInt((float)at.Z)))) return true;
            if (end) return false;
        }
    }

    /// <summary>How many aircraft of ours go before a claim on this strip, and which of them goes first.</summary>
    (int Ahead, VehiclePawn? First, StripStage Stage) AheadOn(IntVec3 cell, Rot4 rot, StripClaim mine)
    {
        VehiclePawn v = Vehicle;
        CellRect strip = StripRect(v, cell, rot, Props.LandingRollCells);
        claimsNow.Clear();
        claimersNow.Clear();
        foreach (CompPhobosFlight other in FlightRegistry.Over(v.Map))
        {
            if (other == this || other.ClaimOn(strip, v) is not { } claim) continue;
            claimsNow.Add(claim);
            claimersNow.Add(other.Vehicle);
        }
        // Down already, and still on it.
        foreach (VehiclePawn parked in v.Map.GetDetachedMapComponent<VehiclePositionManager>().AllClaimants)
        {
            if (parked == v || parked.GetComp<CompPhobosFlight>() is not { StillClearing: true } down || !strip.Overlaps(parked.OccupiedRect())) continue;
            claimsNow.Add(down.Claim(StripStage.OnIt, 0));
            claimersNow.Add(parked);
        }
        (int ahead, int first) = StripQueueRule.Place(mine, claimsNow);
        return first < 0 ? (0, null, StripStage.Asked) : (ahead, claimersNow[first], claimsNow[first].Stage);
    }

    /// <summary>How many would go before it on this strip if it were told to land there now, for the picture drawn before the order.</summary>
    public int AheadIfAsked(IntVec3 cell, Rot4 rot) => AheadOn(cell, rot, Claim(StripStage.Asked, Find.TickManager.TicksGame)).Ahead;

    // ---- Its own turn ----

    /// <summary>
    /// Whether anyone goes before it on the strip it is to land on, looked at now, with so many cells of its way in left. Its fuel is read first: once
    /// low, it is low for this landing, and says so where that takes it past somebody.
    /// </summary>
    bool OthersGoFirst(double wayInCells)
    {
        VehiclePawn v = Vehicle;
        if (landAsked < 0) landAsked = Find.TickManager.TicksGame;
        StripClaim mine = Claim(StripQueueRule.Landing(landGiven >= 0, landLow), landGiven >= 0 ? landGiven : landAsked);
        (landAhead, landFirst, landFirstStage) = AheadOn(landCell, landRot, mine);
        if (landLow || v.CompFueledTravel is not { } fuel || !StripQueueRule.LowOnFuel(MissionFuel, fuel.Fuel, wayInCells)) return landAhead > 0;
        landLow = true;
        if (landAhead == 0 || landGiven >= 0) return landAhead > 0;
        int before = landAhead;
        (landAhead, landFirst, landFirstStage) = AheadOn(landCell, landRot, Claim(StripStage.LowOnFuel, landAsked));
        if (landAhead == before) return true;
        if (Seen.Wants("aircraft.strip-turn", v, "low-on-fuel-first"))
        {
            Seen.Note("aircraft.strip-turn", v, variant: "low-on-fuel-first", values: new List<KeyValuePair<string, double>>
            {
                new("passed", before - landAhead), new("ahead", landAhead), new("fuel", fuel.Fuel), new("reserve", MissionFuel.OverMap(wayInCells)),
            });
        }
        if (v.Faction == Faction.OfPlayer)
            Messages.Message("PhobosFlight_MsgLowGoesFirst".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.CautionInput);
        return landAhead > 0;
    }

    /// <summary>It is not its turn: it leaves its way in where it is and circles beside its course, its landing kept and no go-round counted. It says
    /// who goes first, why, and its own number.</summary>
    void WaitForStrip()
    {
        VehiclePawn v = Vehicle;
        landWaits = true;
        landGiven = NotYet;
        landRounds = goRounds;
        wingWay = null;
        wingFinalFrom = float.NaN;
        ClearTarget();
        (double cx, double cz) = OrbitRule.CentreFrom(x, z, heading, OrbitRadiusNow(), OrbitClockwise);
        BeginOrbit((float)cx, (float)cz);
        string variant = landFirstStage switch
        {
            StripStage.ComingDown => "waits-for-no-engine",
            StripStage.LowOnFuel => "waits-for-low-on-fuel",
            StripStage.Asked => "waits-for-earlier",
            _ => "waits",
        };
        if (Seen.Wants("aircraft.strip-turn", v, variant))
        {
            Seen.Note("aircraft.strip-turn", v, landFirst?.def.defName, variant, new List<KeyValuePair<string, double>>
            {
                new("number", landAhead + 1), new("rounds", goRounds), new("climb", climb),
            });
        }
        if (v.Faction != Faction.OfPlayer || landFirst == null) return;
        NamedArgument who = v.LabelShort.Named("VEHICLE"), other = landFirst.LabelShort.Named("OTHER"), number = (landAhead + 1).Named("NUMBER");
        string text = landFirstStage switch
        {
            StripStage.ComingDown => "PhobosFlight_MsgWaitsNoEngine".Translate(who, other, number).Resolve(),
            StripStage.LowOnFuel => "PhobosFlight_MsgWaitsLowOnFuel".Translate(who, other, number).Resolve(),
            StripStage.Asked => "PhobosFlight_MsgWaitsAsked".Translate(who, other, number).Resolve(),
            _ => "PhobosFlight_MsgWaitsLanding".Translate(who, other, number).Resolve(),
        };
        Messages.Message(text, v, MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Every half second while it waits: its turn come, or able to hover by now, it goes in.</summary>
    void WaitLook(int now)
    {
        VehiclePawn v = Vehicle;
        if (!v.Spawned || state != FlightState.Orbit || (now + v.thingIDNumber) % StripLookTicks != 0) return;
        if (!landCell.IsValid)
        {
            ForgetTurn();
            return;
        }
        if (KeepsFlying && LandsRolling && OthersGoFirst(ApproachTo(landCell, landRot, out _, out double final).Length + final)) return;
        if (Seen.Wants("aircraft.strip-turn", v, "goes-in"))
        {
            Seen.Note("aircraft.strip-turn", v, variant: "goes-in", values: new List<KeyValuePair<string, double>>
            {
                new("seconds", (now - landAsked) / (double)TicksPerSecond), new("spent", goRounds - landRounds),
            });
        }
        landWaits = false;
        wingWay = null;
        wingFinalFrom = float.NaN;
        Vector3 c = Ext_Vehicles.TrueCenter(landCell, new Rot8(landRot), v.VehicleDef.Size, 0f);
        (targetX, targetZ) = (c.x, c.z);
        LeaveOrbit();
        if (v.Faction == Faction.OfPlayer)
            Messages.Message("PhobosFlight_MsgTurnToLand".Translate(v.LabelShort.Named("VEHICLE")).Resolve(), v, MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>As its wheels touch on a strip: read back, whether any other aircraft of ours is landing on that strip too.</summary>
    void NoteAloneOnStrip()
    {
        VehiclePawn v = Vehicle;
        // Everyone who is on it, is coming down on it, or was given its turn on it as well.
        int others = AheadOn(landCell, landRot, Claim(StripStage.Final, int.MaxValue)).Ahead;
        if (Seen.WantsResult("aircraft.strip-turn-alone", others == 0, v))
            Seen.Result("aircraft.strip-turn-alone", others == 0, v, values: new List<KeyValuePair<string, double>> { new("others", others) });
    }
}
