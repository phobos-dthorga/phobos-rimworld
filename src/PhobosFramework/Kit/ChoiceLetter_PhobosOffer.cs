using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// A letter that asks the player something and waits for an answer (Framework 0.475.0; the owner's card of 6 Dec 2026, "the game's
/// countdown"; docs/development/ui-kit-2026-12-06.md). It is built the same way every time:
/// <list type="bullet">
/// <item>A question that ends at a set time uses the game's own countdown (<see cref="LetterWithTimeout.StartTimeout"/>). The label shows the
/// hours left, the letter opens by itself on its last tick, and it leaves the stack once the time is up.</item>
/// <item>A question that ends when something happens (the thing asked about is gone or already settled) says so in <see cref="StillOpen"/>.</item>
/// <item>A question whose end can move after the letter came (a stop's wait was changed) gives the end as it stands in <see cref="MovingEnd"/>,
/// and the countdown follows it.</item>
/// <item>The answers are <see cref="Answers"/>, made with <see cref="Answer"/>: each does its work, then takes the letter away. A refused
/// answer stays on the list, greyed out, with the reason as its words. "Later" (the game's postpone) always comes last.</item>
/// <item>Once the question is closed, timed out or the letter is only being read in the archive, the one choice left is "Close".</item>
/// </list>
/// Part of the D'thorga UI kit: it uses only the game's own types.
/// </summary>
public abstract class ChoiceLetter_PhobosOffer : ChoiceLetter
{
    /// <summary>Whether the question still stands, apart from its countdown. The default is always.</summary>
    protected virtual bool StillOpen => true;

    /// <summary>
    /// The end as it stands now, for a question whose end can move after the letter came, or -1 to keep the countdown as it was started.
    /// It is read each time the letter stack looks at the letter, so it must be cheap.
    /// </summary>
    protected virtual int MovingEnd => -1;

    /// <summary>The player's answers, without "Later" or "Close": the base adds those.</summary>
    protected abstract IEnumerable<DiaOption> Answers { get; }

    /// <summary>Whether the player can still answer: not in the archive, not past its time, and still open.</summary>
    public bool Answerable
    {
        get
        {
            FollowEnd();
            return !ArchivedOnly && !TimeoutPassed && StillOpen;
        }
    }

    public override bool CanShowInLetterStack
    {
        get
        {
            FollowEnd();
            return base.CanShowInLetterStack && StillOpen;
        }
    }

    void FollowEnd()
    {
        if (MovingEnd is >= 0 and var end) disappearAtTick = end;
    }

    public sealed override IEnumerable<DiaOption> Choices
    {
        get
        {
            if (!Answerable)
            {
                yield return Option_Close;
                yield break;
            }
            foreach (DiaOption answer in Answers) yield return answer;
            yield return Option_Postpone;
        }
    }

    /// <summary>Starts the game's countdown so the question ends at <paramref name="tick"/>; never sooner than the next tick, so it can be read.</summary>
    public void EndsAt(int tick) => disappearAtTick = Math.Max(tick, Find.TickManager.TicksGame + 1);

    /// <summary>
    /// An answer: <paramref name="act"/> runs, then the letter is taken away, unless <paramref name="keepsLetter"/> (an answer that opens a
    /// window and leaves the question standing). With <paramref name="refused"/>, the answer is greyed out and says why.
    /// </summary>
    protected DiaOption Answer(string label, Action? act = null, string? refused = null, bool keepsLetter = false)
    {
        var option = new DiaOption(label)
        {
            action = () =>
            {
                act?.Invoke();
                if (!keepsLetter) Find.LetterStack.RemoveLetter(this);
            },
            resolveTree = true,
        };
        if (refused != null) option.Disable(refused);
        return option;
    }

    /// <summary>
    /// For a letter saved before it used the game's countdown: reads its old end tick under <paramref name="oldKey"/> while loading and,
    /// where the save has no countdown yet, starts the countdown from it. Call it from <see cref="ExposeData"/>, after the base's.
    /// </summary>
    protected void LoadOldEnd(string oldKey)
    {
        if (Scribe.mode != LoadSaveMode.LoadingVars) return;
        int old = 0;
        Scribe_Values.Look(ref old, oldKey);
        if (!TimeoutActive && old > 0) disappearAtTick = old;
    }
}
