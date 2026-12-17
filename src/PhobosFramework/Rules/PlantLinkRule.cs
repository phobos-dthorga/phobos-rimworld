using System;

namespace Phobos.Framework.Rules;

/// <summary>How a store joined both ways shares with another mod's tanks (Framework 0.745.0, TF6), as the player chose in its window. Saved by name.</summary>
public enum LinkShare
{
    /// <summary>Both sides held at one share of full, so either serves the other.</summary>
    Even,
    /// <summary>It takes only what the network's tanks have no room for, and gives back only when they run nearly dry.</summary>
    Overflow,
    /// <summary>It never takes, and gives while the network's tanks have room.</summary>
    OnlyGive,
}

/// <summary>
/// How much moves through a plant's link to another mod's network in one look (Framework 0.670.0; fractional-distillation.md, FD4): no more than the link's
/// rate allows for the hours gone, the far side has, and the near side has room for. Pure, so it is tested without the game.
/// </summary>
public static class PlantLinkRule
{
    /// <summary>Less than this many units is not worth a move: it waits for the next look.</summary>
    public const double Least = 0.01;

    /// <summary>The units to move: the rate's share of the hours, capped by what the giving side has and the taking side has room for.</summary>
    public static double Units(double unitsPerHour, double hours, double has, double room)
    {
        if (unitsPerHour <= 0 || hours <= 0 || double.IsNaN(has) || double.IsNaN(room)) return 0;
        double units = Math.Min(unitsPerHour * hours, Math.Min(Math.Max(0, has), Math.Max(0, room)));
        return units < Least ? 0 : units;
    }

    /// <summary>
    /// Shares of full within this of each other are even, and nothing moves (Framework 0.745.0, TF6; authored [A]): a pipeline whose tanks are drawn on and
    /// filled all the time would otherwise send a little back and forth at every look.
    /// </summary>
    public const double EvenBand = 0.02;

    /// <summary>
    /// A store joined both ways to another mod's tanks (Framework 0.745.0; docs/development/tank-farm.md, TF6): it evens out with them, taking while they are
    /// fuller than it is and giving while they are emptier, so either side's tanks serve the other's. The store's own levels bound it: it never takes above its
    /// fill-to share, nor gives below its keep-at-least share. All amounts are in the network's units.
    /// </summary>
    /// <param name="held">What the store holds.</param>
    /// <param name="room">What more it has room for.</param>
    /// <param name="netHas">What the network's tanks hold.</param>
    /// <param name="netRoom">What more they have room for.</param>
    /// <returns>The units to move: more than none into the store, less than none out of it.</returns>
    public static double Even(double held, double room, double netHas, double netRoom, double fillTo, double keepAtLeast, double unitsPerHour, double hours) =>
        Share(LinkShare.Even, held, room, netHas, netRoom, fillTo, keepAtLeast, unitsPerHour, hours);

    /// <summary>
    /// An overflow store takes only what leaves the network's tanks fuller than this share (Framework 0.745.0, TF6; authored [A]): they are close to full, and
    /// their own users and filler go on with the room they have.
    /// </summary>
    public const double OverflowAbove = 0.95;
    /// <summary>An overflow store gives back only to keep the network's tanks at this share (authored [A]): nearly dry, but never run out.</summary>
    public const double NearlyDry = 0.10;

    /// <summary>
    /// A store joined both ways to another mod's tanks, by the way the player chose for it (Framework 0.745.0, TF6; the owner's card tf-pipeline-flow of
    /// 17 Dec 2026, "A switch per tank"): evening out with them, keeping their overflow, or only giving to them. Its own levels bound every way.
    /// </summary>
    /// <returns>The units to move: more than none into the store, less than none out of it.</returns>
    public static double Share(LinkShare way, double held, double room, double netHas, double netRoom, double fillTo, double keepAtLeast, double unitsPerHour, double hours)
    {
        if (unitsPerHour <= 0 || hours <= 0 || double.IsNaN(held + room + netHas + netRoom)) return 0;
        held = Math.Max(0, held);
        room = Math.Max(0, room);
        netHas = Math.Max(0, netHas);
        netRoom = Math.Max(0, netRoom);
        double full = held + room, netFull = netHas + netRoom;
        if (full <= 0 || netFull <= 0) return 0;
        double move;
        switch (way)
        {
            case LinkShare.Overflow:
                // What is above nearly full comes in; what keeps them from running dry goes out; between the two, nothing moves.
                move = netHas > netFull * OverflowAbove ? netHas - netFull * OverflowAbove : netHas < netFull * NearlyDry ? netHas - netFull * NearlyDry : 0;
                break;
            case LinkShare.OnlyGive:
                move = -netRoom;
                break;
            default:
                if (Math.Abs(held / full - netHas / netFull) <= EvenBand) return 0;
                // Both sides at one share of full, whatever is in them between them.
                move = (held + netHas) * full / (full + netFull) - held;
                break;
        }
        double most = unitsPerHour * hours;
        // A store already past a level moves nothing that way: the caps never go below none.
        if (move > 0) move = Math.Min(move, Math.Min(most, Math.Min(netHas, Math.Min(room, Math.Max(0, full * Math.Clamp(fillTo, 0, 1) - held)))));
        else move = -Math.Min(-move, Math.Min(most, Math.Min(netRoom, Math.Max(0, held - full * Math.Clamp(keepAtLeast, 0, 1)))));
        return Math.Abs(move) < Least ? 0 : move;
    }
}
