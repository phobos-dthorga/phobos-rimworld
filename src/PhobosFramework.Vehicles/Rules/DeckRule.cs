using System;
using Phobos.Framework.Rules;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>Why a vehicle may not go up a deck's ramps, or come down them, now. In the order they are asked: the first that holds is told.</summary>
public enum DeckBlock
{
    None,
    /// <summary>The trailer is on the move.</summary>
    Moving,
    /// <summary>A heavy load on the ramps would lift its drawbar: no truck holds it, and it has no rear legs.</summary>
    WouldTip,
    /// <summary>Its ramps are up.</summary>
    RampsUp,
    /// <summary>Something is on the ramps already.</summary>
    Climbing,
}

/// <summary>
/// The deck of a low loader (Framework 0.905.0; docs/development/vehicle-low-loader.md, LL7, LL8, LL11, LL20, LL21, LL25), game-free: what the ramps and the
/// chains take to work, what stops a vehicle going up or down, and where it is on the way. A vehicle is never on the deck unchained while
/// the trailer may move: the ramps go up only with the chains on, and the trailer is held while they are down.
/// </summary>
public static class DeckRule
{
    /// <summary>The work to chain a vehicle down at its four corners, and to take the chains off [authored]: on a trailer's deck and on a ship's alike.</summary>
    public const float ChainWork = 1600f, UnchainWork = 800f;

    /// <summary>
    /// The work to let the ramps down (<paramref name="opening"/>) or to put them up again, and with a load aboard to take its chains off or
    /// put them on. Ramps moved by hydraulics take no hand work; <paramref name="chainFactor"/> is what the load binders leave of the chaining.
    /// </summary>
    public static double Work(bool opening, bool loaded, double rampWork, double chainWork, double unchainWork, bool hydraulic, double chainFactor)
    {
        double ramps = hydraulic ? 0 : Math.Max(0, rampWork);
        double chains = !loaded ? 0 : Math.Max(0, opening ? unchainWork : chainWork) * Math.Max(0, chainFactor);
        return ramps + chains;
    }

    /// <summary>What stops a vehicle on the ramps now.</summary>
    /// <param name="heldUp">A truck is hitched, or its rear legs stand under the tail.</param>
    public static DeckBlock Block(bool moving, bool heldUp, bool rampsDown, bool climbing) =>
        moving ? DeckBlock.Moving
        : !heldUp ? DeckBlock.WouldTip
        : !rampsDown ? DeckBlock.RampsUp
        : climbing ? DeckBlock.Climbing
        : DeckBlock.None;

    /// <summary>How far up the ramps it is, 0 at their foot and 1 in its place on the deck.</summary>
    public static double Share(int ticksLeft, int climbTicks, bool goingUp)
    {
        double done = climbTicks <= 0 ? 1 : 1 - Math.Max(0, Math.Min(climbTicks, ticksLeft)) / (double)climbTicks;
        return goingUp ? done : 1 - done;
    }

    /// <summary>Where its middle stands along the trailer, in cells ahead of the trailer's own middle: between the foot of the ramps and
    /// its place on the deck. It moves off and stops gently.</summary>
    public static double Along(double share, double foot, double place) => foot + (place - foot) * HingeRule.Eased((float)Math.Max(0, Math.Min(1, share)));

    /// <summary>The foot of the climb for a vehicle this long: its nose at the ramps' end.</summary>
    public static double Foot(double rampEnd, double length) => rampEnd - Math.Max(0, length) / 2;

    /// <summary>How many of its people ride in the truck, and how many walk, when they get down after driving aboard (LL9).</summary>
    public static (int Riding, int Walking) GetDown(int aboard, int freeSeats)
    {
        int riding = Math.Max(0, Math.Min(aboard, freeSeats));
        return (riding, Math.Max(0, aboard) - riding);
    }
}
