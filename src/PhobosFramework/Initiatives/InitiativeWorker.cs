namespace Phobos.Framework.Initiatives;

/// <summary>
/// The one small class a modder writes for a choice (Framework 0.820.0; IN52 in docs/development/world-industry.md, slice 3 piece 2): it scores
/// the choice for an actor from facts already kept, says why in words, says what is missing when it cannot, and does the work at its start, at
/// each stage and at its end. The kit does the rest: when to look, which choice wins, paying, the stages' dates and the ledger. A score is read
/// against the Def's <see cref="PhobosInitiativeDef.line"/>; NaN or an infinity never starts it. Nothing here may call on the storyteller (IN6).
/// </summary>
public abstract class InitiativeWorker
{
    /// <summary>The choice this worker does.</summary>
    public PhobosInitiativeDef def = null!;

    /// <summary>How much the actor wants this choice now, from facts already kept. Below the Def's line it waits.</summary>
    public abstract double Score(InitiativeActor actor);

    /// <summary>The level of work it would start at (a hall's size), 0 for the first. Each stage takes its <see cref="PhobosInitiativeStage.daysPerLevel"/> more for each.</summary>
    public virtual int Level(InitiativeActor actor) => 0;

    /// <summary>The reason it starts, in the game's words for a player, kept with the work and told.</summary>
    public virtual string Why(InitiativeActor actor) => "";

    /// <summary>What it lacks to start, in the game's words for a player ("no hides to spare"); empty when nothing but the score is missing.</summary>
    public virtual string WhyNot(InitiativeActor actor) => "";

    /// <summary>Whether work afoot may go on, asked at each day's look (its cause still there). Work that may not ends unfinished.</summary>
    public virtual bool StillHolds(InitiativeActor actor, PhobosInitiativeWork work) => true;

    /// <summary>Called once its work starts, after it is paid for.</summary>
    public virtual void Begin(InitiativeActor actor, PhobosInitiativeWork work) { }

    /// <summary>Called as its work reaches a stage after the first.</summary>
    public virtual void OnStage(InitiativeActor actor, PhobosInitiativeWork work, PhobosInitiativeStage stage) { }

    /// <summary>Called as its work ends: <paramref name="finished"/> past its last stage, otherwise stopped. <paramref name="actor"/> is null when the actor is gone.</summary>
    public virtual void End(InitiativeActor? actor, PhobosInitiativeWork work, bool finished) { }
}
