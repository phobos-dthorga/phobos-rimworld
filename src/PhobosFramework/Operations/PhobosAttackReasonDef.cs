using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Operations;

/// <summary>
/// A reason a faction may hold against the colony (Framework 0.701.0; FA10 to FA20 and FA106 in docs/development/faction-attacks.md): a town taken,
/// a wrong done, the colony's things on their land; Signals and Society adds a war, a client and hunger as Defs of its own. Its worker reads facts we
/// already keep; the Def says how strongly the reason is felt and how long it lasts. A modder adds a reason as one more of these, in XML, with a
/// worker. It only names a cause: nothing reads it to aim, size, time, add or cancel a raid.
/// </summary>
public class PhobosAttackReasonDef : Def
{
    /// <summary>The worker that finds the matters a faction holds by this reason.</summary>
    public Type? workerClass;

    /// <summary>How strongly the reason is felt when fresh [A, authored: no measurement exists yet, for the replay to set].</summary>
    public float strength = 1f;

    /// <summary>How long one matter of it lasts, in days, fading to half by its end; less than 0: while its fact stands.</summary>
    public float lastsDays = -1f;

    /// <summary>Whether only factions that live by raiding (the game's permanent enemies) hold it (Framework 0.709.0, FA16): a prize. Every other
    /// reason is a deed of the colony's, held only by factions with goodwill (the owner's card 3).</summary>
    public bool byRaiders;

    [Unsaved] AttackReasonWorker? worker;

    public AttackReasonWorker Worker
    {
        get
        {
            if (worker == null)
            {
                worker = DefWorkers.Make<AttackReasonWorker>(workerClass);
                worker.def = this;
            }
            return worker;
        }
    }

    /// <summary>The ticks one matter lasts, or <see cref="AttackReasonRule.ForGood"/>.</summary>
    public int LastsTicks => lastsDays < 0f ? AttackReasonRule.ForGood : (int)(lastsDays * GenDate.TicksPerDay);

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (DefWorkers.Problem<AttackReasonWorker>(workerClass) is { } problem) yield return problem;
        if (strength <= 0f) yield return "strength must be above 0";
    }
}

/// <summary>
/// One matter a faction holds against the colony by a reason: when it began, where it lies (<see cref="PlanetTile.Invalid"/> for nowhere in
/// particular), how it is said after "for" in a raid's letter ("Crockett", "the ship you boarded"), a share of the reason's strength (1 for
/// all of it), and whether it stands while its fact does (a town still held), whatever the reason's shelf life.
/// </summary>
public readonly record struct AttackMatter(int Since, PlanetTile Where, string Words, float Share = 1f, bool Standing = false);

/// <summary>A reason's worker: what this faction holds against the colony by it, now. It only reads; it never changes the game.</summary>
public abstract class AttackReasonWorker
{
    public PhobosAttackReasonDef def = null!;

    /// <summary>Adds each matter this faction holds against the colony by this reason now, for a raid from <paramref name="from"/> (null: none).</summary>
    public abstract void Held(Faction faction, Settlement? from, List<AttackMatter> into);
}

/// <summary>The cause a raid is named for: its reason, the matter's words, when it began and where it lies.</summary>
public sealed record AttackCause(PhobosAttackReasonDef Reason, string Words, int Since, PlanetTile Where);
