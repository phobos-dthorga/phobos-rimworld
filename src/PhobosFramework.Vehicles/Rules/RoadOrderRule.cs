namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What a convoy sent on its way by radio does at a look, with nobody aboard.</summary>
public enum RoadOrderStep
{
    /// <summary>Drives on.</summary>
    Drive,
    /// <summary>Back in reach after a hold: drives on, and says so.</summary>
    DriveAgain,
    /// <summary>Still out of reach: stays where it is.</summary>
    StayHeld,
    /// <summary>Out of reach now: holds where it is, and says so.</summary>
    Hold,
    /// <summary>Out of reach now: drives back to where it set off, and says so.</summary>
    TurnBack,
    /// <summary>Out of reach now: goes on by itself, and says so.</summary>
    CarryOn,
}

/// <summary>
/// The player's own order to a convoy with nobody aboard (Framework 0.407.0; docs/development/autonomous-vehicles.md, step 12): once sent, it
/// answers to radio reach as a crewless supply run does, by the same two settings. Game-free.
/// </summary>
public static class RoadOrderRule
{
    /// <param name="held">It is holding for its link now.</param>
    /// <param name="goesAlone">Nothing more is asked of its link this trip: its order came from a radio out of reach of home, or it was already
    /// told to carry on or turn back.</param>
    /// <param name="inTouch">It is in radio reach of home now.</param>
    /// <param name="allTheWay">The setting asks for reach the whole way, rather than only to set off.</param>
    /// <param name="turnBack">The setting for a lost link is to turn back.</param>
    /// <param name="carryOn">The setting for a lost link is to carry on.</param>
    public static RoadOrderStep Next(bool held, bool goesAlone, bool inTouch, bool allTheWay, bool turnBack, bool carryOn)
    {
        bool mayGo = inTouch || goesAlone || !allTheWay;
        if (held) return mayGo ? RoadOrderStep.DriveAgain : RoadOrderStep.StayHeld;
        if (mayGo) return RoadOrderStep.Drive;
        return turnBack ? RoadOrderStep.TurnBack : carryOn ? RoadOrderStep.CarryOn : RoadOrderStep.Hold;
    }

    /// <summary>
    /// Whether an order given while it is already under way by radio is heard at once: somebody's word already drives it, and it is in reach.
    /// One standing still, or out of reach, needs someone on the radio again.
    /// </summary>
    public static bool HeardOnTheMove(bool sent, bool wasMoving, bool inTouch) => sent && wasMoving && inTouch;
}
