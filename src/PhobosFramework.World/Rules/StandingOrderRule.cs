namespace Phobos.Framework.Rules;

/// <summary>The order a boat carries for a silent home (TB17), written before she sails; the four choices of the real letters of last resort.</summary>
public enum StandingOrderKind
{
    /// <summary>No order: a silent home changes nothing.</summary>
    None,
    /// <summary>Strike the place named when the order was written.</summary>
    Retaliate,
    /// <summary>Hold fire and wait at sea.</summary>
    HoldFire,
    /// <summary>The captain decides, by who the captain is.</summary>
    Judgement,
    /// <summary>Sail to an allied town and wait there.</summary>
    Ally,
}

/// <summary>What a boat does once her order is opened.</summary>
public enum StandingAct
{
    Strike,
    Hold,
    Ally,
}

/// <summary>Who her captain is, as far as the order cares.</summary>
public enum CaptainLeaning
{
    /// <summary>Neither gentle nor bloodthirsty.</summary>
    Steady,
    /// <summary>Kind, or in a mood low enough to break.</summary>
    Gentle,
    /// <summary>Bloodlust or psychopath.</summary>
    Bloodthirsty,
}

/// <summary>
/// The standing order for a silent home (Framework 0.755.0; docs/development/strategic-submarine-tubes.md, TB17), game-free. The owner's cards of
/// 17 Dec 2026: home is silent after no word by radio for 3 days (<c>tb-silent-home</c>); "retaliate" strikes a place named before she sails
/// (<c>tb-standing-retaliate</c>); the captain's judgement goes by the captain's traits and mood (<c>tb-standing-judgement</c>); and under an
/// ally she sails to an allied town and waits, still the player's (<c>tb-standing-ally</c>). No dice anywhere.
/// </summary>
public static class StandingOrderRule
{
    /// <summary>Hours of silence that open the order: the owner's "no word by radio for 3 days".</summary>
    public const double SilentHours = 72;

    /// <summary>
    /// What she does, from her order, whether a place was named, who her captain is and whether an ally can be reached. A gentle captain holds
    /// fire even with a bloodthirsty streak [agent's choice: holding fire is the one choice that can still be taken back]; a strike with no
    /// named place, and an ally order with no ally in reach, hold fire instead.
    /// </summary>
    public static StandingAct Decide(StandingOrderKind order, bool placeNamed, CaptainLeaning captain, bool allyInReach)
    {
        switch (order)
        {
            case StandingOrderKind.Retaliate:
                return placeNamed ? StandingAct.Strike : StandingAct.Hold;
            case StandingOrderKind.Ally:
                return allyInReach ? StandingAct.Ally : StandingAct.Hold;
            case StandingOrderKind.Judgement:
                if (captain == CaptainLeaning.Gentle) return StandingAct.Hold;
                if (captain == CaptainLeaning.Bloodthirsty && placeNamed) return StandingAct.Strike;
                return allyInReach ? StandingAct.Ally : StandingAct.Hold;
            default:
                return StandingAct.Hold;
        }
    }

    /// <summary>The captain's leaning from what is known of the captain: gentle wins over bloodthirsty, as <see cref="Decide"/> says why.</summary>
    public static CaptainLeaning Leaning(bool kind, bool moodLow, bool bloodthirsty) =>
        kind || moodLow ? CaptainLeaning.Gentle : bloodthirsty ? CaptainLeaning.Bloodthirsty : CaptainLeaning.Steady;
}
