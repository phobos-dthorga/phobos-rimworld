namespace Phobos.Framework.Vehicles.Rules;

/// <summary>What a convoy that an operator drives by radio does at a look, with nobody aboard.</summary>
public enum RoadOrderStep
{
    /// <summary>Drives on.</summary>
    Drive,
    /// <summary>Has its operator back after a hold: drives on, and says so.</summary>
    DriveAgain,
    /// <summary>Nobody is at its controls this moment (one operator relieving another): stands still, and nothing is said yet.</summary>
    Stand,
    /// <summary>Still without an operator: stays where it is.</summary>
    StayHeld,
    /// <summary>Too long without one: holds where it is, and says so.</summary>
    Hold,
    /// <summary>Too long without one: drives back to where it set off, and says so.</summary>
    TurnBack,
    /// <summary>Too long without one: goes on by itself, and says so.</summary>
    CarryOn,
}

/// <summary>
/// The player's own order to a convoy with nobody aboard (Framework 0.407.0, 0.408.0; docs/development/autonomous-vehicles.md, step 12). The owner's answer
/// of 3 Dec 2026: with the route kit one call is enough and the kit drives it there; without it, an operator and a radio link are needed the
/// whole way, else it stops and waits, or turns back, by the standing order its player gave it. Game-free.
/// </summary>
public static class RoadOrderRule
{
    /// <summary>How long it stands without an operator before it acts on its standing order, in ticks (authored: a game hour, so one can relieve
    /// another, or come back from a meal next door).</summary>
    public const int ReliefTicks = 2500;

    /// <param name="held">It is holding for an operator now, and the player was told.</param>
    /// <param name="operated">Somebody is on the radio at its controls now.</param>
    /// <param name="lostFor">How long nobody has been, in ticks.</param>
    /// <param name="choice">Its standing order for a lost link.</param>
    public static RoadOrderStep Next(bool held, bool operated, int lostFor, LostLinkChoice choice)
    {
        if (operated) return held ? RoadOrderStep.DriveAgain : RoadOrderStep.Drive;
        if (held) return RoadOrderStep.StayHeld;
        if (lostFor < ReliefTicks) return RoadOrderStep.Stand;
        return choice switch
        {
            LostLinkChoice.ComeBack => RoadOrderStep.TurnBack,
            LostLinkChoice.CarryOn => RoadOrderStep.CarryOn,
            _ => RoadOrderStep.Hold,
        };
    }

    /// <summary>Whether it stands still after this step.</summary>
    public static bool Stands(RoadOrderStep step) => step is RoadOrderStep.Stand or RoadOrderStep.StayHeld or RoadOrderStep.Hold;

    /// <summary>
    /// Whether an order given while it is already under way is heard at once: with an operator at its controls, or, driven by its route kit, in
    /// radio reach. One standing still, or with nobody to hear, needs someone on the radio again.
    /// </summary>
    public static bool HeardOnTheMove(bool sent, bool wasMoving, bool operatorNeeded, bool operated, bool inTouch) =>
        sent && wasMoving && (operatorNeeded ? operated : inTouch);

    /// <summary>
    /// The stop a supply run takes up again after the player sent it somewhere else (the owner's answer of 3 Dec 2026): the one it was making for, or
    /// the next after the one it stood at.
    /// </summary>
    public static int StopAfterDetour(int at, int stops, bool stoodAtIt) => stops <= 0 ? -1 : at < 0 ? 0 : stoodAtIt ? (at + 1) % stops : at % stops;
}
