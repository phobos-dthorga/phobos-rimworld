using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What one kind of deterrent makes of a side now: the state, the thing it rests on, and whether its owner can tell that they know of it.</summary>
public readonly record struct DeterrentReading(DeterrentState State, Thing? What, bool Told)
{
    public static readonly DeterrentReading Nothing = new(DeterrentState.None, null, false);
}

/// <summary>
/// Something a power holds that makes others think twice before a war with it (Radio 0.584.0): a mod whose boats or weapons do this adds one with
/// <see cref="Deterrents.Add"/>. Asked where hope is weighed, at each quadrum's turn and while the tensions window is open, so it must be cheap and must
/// answer from facts, never by chance.
/// </summary>
public interface IPhobosDeterrent
{
    /// <summary>What this power's deterrent makes of this other side now.</summary>
    DeterrentReading Of(Faction power, Faction other);
    /// <summary>How much this other side worries over it, from 0 to 1: a part of its tension with the power, wherever the deterrent is.</summary>
    double Worry(Faction power, Faction other);
}

/// <summary>
/// Deterrence in wars of ours (Radio 0.584.0; WM8 to WM14 in docs/development/strategic-submarine-world.md, the owner's cards wm-deter-where, wm-deter-shown and
/// wm-arms-tension of 18 Dec 2026). A side the colony deters needs <see cref="WarFigures.deterredHopeMargin"/> times the strength of the colony, or of its client,
/// before it begins a war on it; its tension is untouched but for the worry a known boat or silo adds. It bears on wars of ours alone: <b>no raid is stopped, delayed
/// or made smaller by it</b>, and none is added.
/// <para>Cost: nothing between askings. The quadrum's turn and the open tensions window ask it, for the pairs past the line and the colony's own.</para>
/// </summary>
public static class Deterrents
{
    static readonly List<IPhobosDeterrent> all = new();

    /// <summary>Adds a deterrent. Call once, at start-up.</summary>
    public static void Add(IPhobosDeterrent deterrent) => all.Add(deterrent);

    /// <summary>Whether a side may be deterred at all (WM10): people the colony could treat with, and not its ally. Whoever never makes peace begins no war of ours.</summary>
    static bool May(Faction other) => all.Count > 0 && Treaties.MayTreatWith(other) && other.PlayerRelationKind != FactionRelationKind.Ally;

    /// <summary>The power whose deterrent stands before a faction: the colony, for itself and its client states (DS4). No other faction's boats sail yet.</summary>
    static Faction? PowerOver(Faction target) => target.IsPlayer ? target : ClientStates.Of(target) != null ? Faction.OfPlayerSilentFail : null;

    /// <summary>What stands between a side and a war on this target: the strongest of the deterrents, and nothing where none applies.</summary>
    public static DeterrentReading Of(Faction starter, Faction target)
    {
        if (starter.IsPlayer || PowerOver(target) is not { } power || !May(starter)) return DeterrentReading.Nothing;
        DeterrentReading best = DeterrentReading.Nothing;
        foreach (IPhobosDeterrent one in all)
        {
            DeterrentReading reading = one.Of(power, starter);
            if (DeterrenceRule.Together(best.State, reading.State) != best.State) best = reading;
        }
        return best;
    }

    /// <summary>Whether a side is held back from a war on this target.</summary>
    public static bool Holds(Faction starter, Faction target) => Of(starter, target).State == DeterrentState.Holds;

    /// <summary>How much a neighbour of the colony worries over what the colony holds (WM13), from 0 to 1; never an ally, and not at all while a treaty limits the colony's
    /// launchers (WM20). A client is no pair with its patron.</summary>
    public static double Worry(Faction power, Faction other)
    {
        if (!power.IsPlayer || !May(other) || Treaties.Binds(other, Phobos.Framework.WorldMap.TreatyBinds.Launchers)) return 0.0;
        double most = 0.0;
        foreach (IPhobosDeterrent one in all) most = System.Math.Max(most, one.Worry(power, other));
        return most;
    }
}
