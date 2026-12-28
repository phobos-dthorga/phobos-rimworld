using System;

namespace Phobos.Framework.Rules;

/// <summary>The ways an aircraft may leave the ground.</summary>
public enum TakeoffWay
{
    /// <summary>Straight up, held by its rotors or its lift system.</summary>
    StraightUp,
    /// <summary>A short roll, its rotors or lift system carrying part of the weight and its wings the rest.</summary>
    ShortRoll,
    /// <summary>A runway roll on its wings alone, as an aeroplane.</summary>
    RunwayRoll,
}

/// <summary>What stands in the way of one of them.</summary>
public enum TakeoffBar
{
    None,
    /// <summary>The aircraft has no such way.</summary>
    NoSuchWay,
    /// <summary>Every engine is out.</summary>
    Engines,
    /// <summary>Its lift system gives nothing.</summary>
    LiftSystem,
    /// <summary>It is over its most weight at take-off, whichever way it goes.</summary>
    OverMost,
    /// <summary>It is too heavy for this way in today's air.</summary>
    TooHeavy,
}

/// <summary>What the aircraft is: the figures its Def gives.</summary>
/// <param name="Hovers">Whether it can ever hover.</param>
/// <param name="ByThrust">Whether thrust holds it up in a hover rather than a rotor: weight then follows the margin in a straight line.</param>
/// <param name="RollingShare">The least hover margin it can roll off at; NaN for one with no short roll.</param>
/// <param name="MostKg">Its most weight at take-off; 0 for none stated.</param>
/// <param name="ShortestCells">Its shortest roll of any kind.</param>
/// <param name="ShortRollCells">Its short roll at the rolling share.</param>
/// <param name="RunwayCells">Its runway roll at its most weight; 0 for one with none.</param>
/// <param name="AfterburnerRollShare">What an afterburner leaves of a runway roll; NaN with none.</param>
public readonly record struct TakeoffCraft(bool Hovers, bool ByThrust, double RollingShare, double MostKg, int ShortestCells, int ShortRollCells, int RunwayCells,
    double AfterburnerRollShare);

/// <summary>How it stands now.</summary>
/// <param name="Margin">Its hover margin (1 is just enough); NaN where its engines are not judged.</param>
/// <param name="MassKg">Its weight.</param>
/// <param name="EnginesOut">Whether every engine is out.</param>
/// <param name="LiftOut">Whether its lift system gives nothing.</param>
/// <param name="PastLimitAllowed">Whether the player's hover-limit setting lets it lift past what its engines can hold.</param>
/// <param name="AfterburnerAllowed">Whether the pilot may use the afterburner.</param>
public readonly record struct TakeoffNow(double Margin, double MassKg, bool EnginesOut, bool LiftOut, bool PastLimitAllowed, bool AfterburnerAllowed);

/// <summary>One way's answer: whether it can, the strip it asks, and how much must come off where it is too heavy.</summary>
/// <param name="Cells">The strip it asks, cells; 0 straight up.</param>
/// <param name="AfterburnerCells">The strip with the afterburner; 0 where that is no help.</param>
/// <param name="ShedKg">What must come off for this way to do, kilograms; NaN where no figure can be given.</param>
public readonly record struct TakeoffAnswer(TakeoffWay Way, TakeoffBar Bar, int Cells, int AfterburnerCells, double ShedKg)
{
    public bool Can => Bar == TakeoffBar.None;
}

/// <summary>
/// The ways an aircraft may leave the ground, each with its answer (D'thorga Framework 0.918.0; docs/development/vehicle-f35b.md, JT1, JT2 and
/// JT6): straight up, a short roll with its lift helping, or a runway roll on its wings. Until then our flight chose one and never said the
/// others. It adds no figure of its own: the strips are RollRule's and TakeoffRule's. Game-free.
/// </summary>
public static class TakeoffWayRule
{
    public static TakeoffAnswer Of(TakeoffWay way, in TakeoffCraft craft, in TakeoffNow now) => way switch
    {
        TakeoffWay.StraightUp => StraightUp(craft, now),
        TakeoffWay.ShortRoll => ShortRoll(craft, now),
        _ => RunwayRoll(craft, now),
    };

    public static TakeoffAnswer StraightUp(in TakeoffCraft craft, in TakeoffNow now)
    {
        const TakeoffWay way = TakeoffWay.StraightUp;
        if (Barred(way, craft.Hovers, liftNeeded: true, craft, now) is { } barred) return barred;
        if (double.IsNaN(now.Margin) || now.Margin >= 1 || now.PastLimitAllowed) return new TakeoffAnswer(way, TakeoffBar.None, 0, 0, 0);
        return new TakeoffAnswer(way, TakeoffBar.TooHeavy, 0, 0, now.MassKg * (1 - RollRule.WeightShareToRoll(now.Margin, 1, !craft.ByThrust)));
    }

    public static TakeoffAnswer ShortRoll(in TakeoffCraft craft, in TakeoffNow now)
    {
        const TakeoffWay way = TakeoffWay.ShortRoll;
        bool has = craft.Hovers && craft.RollingShare is > 0 and < 1;
        if (Barred(way, has, liftNeeded: true, craft, now) is { } barred) return barred;
        switch (RollRule.Judge(now.Margin, craft.RollingShare))
        {
            case RollVerdict.Straight:
                // Light enough to go straight up, it may still roll: its shortest.
                return new TakeoffAnswer(way, TakeoffBar.None, Math.Max(1, craft.ShortestCells), 0, 0);
            case RollVerdict.Rolls:
                return new TakeoffAnswer(way, TakeoffBar.None, RollRule.StripCells(now.Margin, craft.RollingShare, craft.ShortestCells, craft.ShortRollCells), 0, 0);
            default:
                if (now.PastLimitAllowed) return new TakeoffAnswer(way, TakeoffBar.None, craft.ShortRollCells, 0, 0);
                return new TakeoffAnswer(way, TakeoffBar.TooHeavy, 0, 0, now.MassKg * (1 - RollRule.WeightShareToRoll(now.Margin, craft.RollingShare, !craft.ByThrust)));
        }
    }

    public static TakeoffAnswer RunwayRoll(in TakeoffCraft craft, in TakeoffNow now)
    {
        const TakeoffWay way = TakeoffWay.RunwayRoll;
        if (Barred(way, craft.RunwayCells > 0, liftNeeded: false, craft, now) is { } barred) return barred;
        int cells = TakeoffRule.RollCells(now.MassKg, craft.MostKg, craft.ShortestCells, craft.RunwayCells);
        int burning = now.AfterburnerAllowed && craft.AfterburnerRollShare is > 0 and < 1
            ? Math.Max(Math.Max(1, craft.ShortestCells), (int)Math.Ceiling(cells * craft.AfterburnerRollShare)) : 0;
        return new TakeoffAnswer(way, TakeoffBar.None, cells, burning < cells ? burning : 0, 0);
    }

    /// <summary>What bars a way whatever the air is like: it has none, its engines are out, its lift system is, or it is over its most weight.</summary>
    static TakeoffAnswer? Barred(TakeoffWay way, bool has, bool liftNeeded, in TakeoffCraft craft, in TakeoffNow now)
    {
        TakeoffBar bar = !has ? TakeoffBar.NoSuchWay
            : now.EnginesOut ? TakeoffBar.Engines
            : liftNeeded && now.LiftOut ? TakeoffBar.LiftSystem
            : !TakeoffRule.MayTakeOff(now.MassKg, craft.MostKg) ? TakeoffBar.OverMost : TakeoffBar.None;
        if (bar == TakeoffBar.None) return null;
        return new TakeoffAnswer(way, bar, 0, 0, bar == TakeoffBar.OverMost ? TakeoffRule.ShedKg(now.MassKg, craft.MostKg) : double.NaN);
    }

    /// <summary>
    /// The way it goes when nobody has said which (JT12). A helicopter or a tiltrotor goes straight up when it can, else rolls. One that
    /// <paramref name="prefersRoll"/>, as a jet with a lift fan does, rolls when the strip ahead is clear, else goes straight up if it is light
    /// enough, else asks for the strip. Either falls back to a runway roll where only that will do. Where nothing will, the way whose reason
    /// tells the player most.
    /// </summary>
    public static TakeoffAnswer Usual(bool prefersRoll, in TakeoffAnswer up, in TakeoffAnswer roll, in TakeoffAnswer runway, bool rollStripClear)
    {
        if (up.Can && !(prefersRoll && roll.Can && rollStripClear)) return up;
        if (roll.Can) return roll;
        if (runway.Can) return runway;
        return roll.Bar != TakeoffBar.NoSuchWay ? roll : up.Bar != TakeoffBar.NoSuchWay ? up : runway;
    }

    /// <summary>The roll it would like (JT12): what a taxi to a strip, and the strip drawn ahead of it, go by. Straight up for one that asks no
    /// strip; for one that <paramref name="prefersRoll"/>, its short roll even while it could go straight up.</summary>
    public static TakeoffAnswer Liked(bool prefersRoll, in TakeoffAnswer up, in TakeoffAnswer roll, in TakeoffAnswer runway) =>
        Usual(prefersRoll, up, roll, runway, rollStripClear: true);
}
