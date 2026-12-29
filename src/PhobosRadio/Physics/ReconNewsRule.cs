using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Radio.Physics;

/// <summary>What is known of a town's siege or hard times from recon pictures: most are too coarse to say. Saved by name.</summary>
public enum ReconState
{
    Unknown,
    No,
    Yes,
}

/// <summary>
/// One thing known to be at a place from recon pictures (Radio 0.591.0; docs/development/signals-intelligence.md, SI56 and SI57): what it is, its name and whose, and a town's siege
/// and hard times where a picture was sharp enough to show them.
/// </summary>
/// <param name="Mover">A thing on the move's own number, by which it is told from another of the same name; 0 for anything else.</param>
public readonly record struct ReconThing(ReconSeenKind Kind, string Name, string Faction = "", int Mover = 0, bool Metal = false,
    ReconState Siege = ReconState.Unknown, ReconState HardTimes = ReconState.Unknown)
{
    /// <summary>Whether two are one and the same thing, whatever is known of its state: by its number for a thing on the move, else by what it is, its name and whose.</summary>
    public bool Same(ReconThing other) =>
        Mover > 0 && other.Mover > 0 ? Mover == other.Mover : Kind == other.Kind && Name == other.Name && Faction == other.Faction;
}

/// <summary>What one sense has found at a place and nothing since has shown gone. <paramref name="Newer"/>: its last picture is newer than the one being read.</summary>
public readonly record struct ReconKnowing(ReconSense Sense, List<ReconThing> Things, bool Newer = false);

/// <summary>What is new at a place, what is gone from it, and whose siege or hard times came or went.</summary>
public sealed record ReconChange(List<ReconThing> Added, List<ReconThing> Gone, List<(ReconThing Before, ReconThing Now)> States)
{
    public bool Any => Added.Count > 0 || Gone.Count > 0 || States.Count > 0;
}

/// <summary>
/// What counts as news from a recon picture, and when it is told (Radio 0.591.0; docs/development/signals-intelligence.md, SI56 to SI58; the owner, 29 Dec 2026: "We need some way of
/// handling that far better than what is the situation right now"). Game-free, so its tests run without the game.
/// <para><b>Things are compared, not lines of text, and across every sense at a place.</b> A blurry picture that does not show a camp says nothing about the camp: a thing is gone only
/// when the picture would have shown it. Before this, a quick look called half a place gone and the sharp picture after it called the same half new.</para>
/// </summary>
public static class ReconNewsRule
{
    /// <summary>The longest news waits for a home's computers to finish, in hours [authored].</summary>
    public const double HeldHours = 6;

    /// <summary>Whether waiting news is told now: once nothing more is being read at that home, or after <see cref="HeldHours"/> whatever is.</summary>
    public static bool Due(double hoursWaited, bool reading) => !reading || hoursWaited >= HeldHours;

    /// <summary>How plainly pictures read together would show a thing, were it there: its plainness to each, times its sharpness, added.</summary>
    public static double Shown(ReconThing thing, IEnumerable<(ReconSense Sense, double Sharpness)> pictures) =>
        ReconRule.Fused(pictures.Select(picture => (ReconRule.Plainness(thing.Kind, picture.Sense, thing.Metal), picture.Sharpness)));

    /// <summary>Whether that is enough for a reader who needs <paramref name="needs"/>.</summary>
    public static bool WouldShow(ReconThing thing, IEnumerable<(ReconSense Sense, double Sharpness)> pictures, double needs) => Shown(thing, pictures) >= needs;

    /// <summary>
    /// A picture has been read: brings what every sense knows of its place up to date. What was found joins its own sense's list, and what it shows of a town's state is known to every
    /// sense that knows the town. What is known and not in the pictures is taken off every list, where they would have shown it and no newer picture knows it. A signals log shows
    /// nothing but who sends: a station it no longer hears is gone only where no picture ever showed it, and otherwise has only fallen silent.
    /// </summary>
    /// <param name="known">What each sense knows of the place, the reading's own among them. Changed in place.</param>
    /// <param name="found">What the reader found.</param>
    /// <param name="held">All the pictures read together hold, found or not: what is in one is not gone, however faint.</param>
    /// <param name="pictures">The picture, and any read together with it: its sense and how sharp the reader had it.</param>
    public static void Read(IReadOnlyList<ReconKnowing> known, ReconSense sense, IReadOnlyList<ReconThing> found, IReadOnlyList<ReconThing> held,
        IReadOnlyList<(ReconSense Sense, double Sharpness)> pictures, double needs)
    {
        foreach (ReconThing thing in Union(known.Select(static one => one.Things)))
        {
            if (held.Any(thing.Same)) continue;
            List<ReconKnowing> by = known.Where(one => one.Things.Any(thing.Same)).ToList();
            bool gone = sense == ReconSense.Signals ? by.All(static one => one.Sense == ReconSense.Signals) : !by.Any(static one => one.Newer) && WouldShow(thing, pictures, needs);
            foreach (ReconKnowing one in by)
                if (gone || sense == ReconSense.Signals && one.Sense == ReconSense.Signals) one.Things.RemoveAll(thing.Same);
        }
        foreach (ReconThing thing in found)
            foreach (ReconKnowing one in known)
            {
                int at = one.Things.FindIndex(thing.Same);
                if (at >= 0) one.Things[at] = Fill(thing, one.Things[at]);
                else if (one.Sense == sense) one.Things.Add(Fill(thing, Union(known.Select(static each => each.Things)).FirstOrDefault(thing.Same)));
            }
    }

    /// <summary>Everything in some lists, each thing once; what one list does not know of a town's state, another may.</summary>
    public static List<ReconThing> Union(IEnumerable<IEnumerable<ReconThing>> lists)
    {
        var all = new List<ReconThing>();
        foreach (IEnumerable<ReconThing> list in lists)
            foreach (ReconThing thing in list)
            {
                int at = all.FindIndex(thing.Same);
                if (at < 0) all.Add(thing);
                else all[at] = Fill(all[at], thing);
            }
        return all;
    }

    static ReconThing Fill(ReconThing thing, ReconThing from) => thing with
    {
        Siege = thing.Siege != ReconState.Unknown ? thing.Siege : from.Siege,
        HardTimes = thing.HardTimes != ReconState.Unknown ? thing.HardTimes : from.HardTimes,
    };

    /// <summary>What changed between what was known of a place and what is now. A town first shown to be at peace, or in ordinary times, is no news.</summary>
    public static ReconChange Between(IReadOnlyList<ReconThing> before, IReadOnlyList<ReconThing> now)
    {
        var states = new List<(ReconThing, ReconThing)>();
        foreach (ReconThing thing in now)
            foreach (ReconThing was in before)
                if (thing.Same(was) && (Turned(was.Siege, thing.Siege) || Turned(was.HardTimes, thing.HardTimes))) states.Add((was, thing));
        return new ReconChange(now.Where(thing => !before.Any(thing.Same)).ToList(), before.Where(thing => !now.Any(thing.Same)).ToList(), states);
    }

    /// <summary>Whether a town's state turned, as a player would say it did: it came where it was not known to be, or it is over.</summary>
    public static bool Turned(ReconState before, ReconState now) => now == ReconState.Yes ? before != ReconState.Yes : now == ReconState.No && before == ReconState.Yes;
}
