using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Launch;

/// <summary>
/// What followed a missile's arrival (Framework 0.973.0): the missile, whose place it struck, whom they lay it to, whether it was nuclear and the town it destroyed.
/// <paramref name="TownGone"/> is a destroyed town's world-object ID, or -1. For whoever keeps a side's trust, a town's trade or the news.
/// </summary>
public sealed record StrikeAnswer(WorldObject_PhobosMissile Missile, Faction? Struck, LaidTo Laid, bool Nuclear, int TownGone, string Place);

/// <summary>
/// Whom a strike is laid to (Framework 0.973.0; WM34 to WM36 in docs/development/strategic-submarine-world.md; the owner's card wm-laid-to): by what was seen of its
/// launch, else by what they know its firer holds, else nobody, and then they do not turn on anyone. A third side is never blamed for it. Where it is laid to the colony,
/// it is a wrong in their ledger, which their plans of attack may name; it never adds a raid.
/// </summary>
public static class StrikeBlame
{
    /// <summary>A missile arrived and did what it does, and it is settled whom it is laid to. Not told for a decoy.</summary>
    public static event Action<StrikeAnswer>? Answered;

    /// <summary>Whom those it struck lay it to, by what they know as it lands.</summary>
    public static LaidTo Of(WorldObject_PhobosMissile missile, Faction? struck)
    {
        if (struck == null || missile.Faction is not { } firer || struck == firer) return LaidTo.Nobody;
        return LaunchSightRule.Laid(missile.SeenBy(struck), KnownArms.HeldBy(firer).Any(holder => KnownArms.Knows(struck, holder)));
    }

    /// <summary>The line of the letter that says so: what the colony can tell from what they do and say. Empty for anyone's missile but the colony's.</summary>
    internal static TaggedString Words(WorldObject_PhobosMissile missile, Faction? struck, LaidTo laid) =>
        missile.Faction is not { IsPlayer: true } || struck is not { IsPlayer: false, Hidden: false } ? TaggedString.Empty : "\n\n" + (laid switch
        {
            LaidTo.Seen => "PhobosMissile_LaidSeen",
            LaidTo.Suspicion => "PhobosMissile_LaidSuspicion",
            _ => "PhobosMissile_LaidNobody",
        }).Translate(struck.Name.Named("FACTION"));

    /// <summary>Settles what follows, once the letter's words are made: what they are shown to know, the wrong in their ledger, the town on the wars' ledger; and tells.</summary>
    internal static void Settle(StrikeAnswer answer)
    {
        if (answer.Struck is { IsPlayer: false } struck && answer.Missile.Faction is { IsPlayer: true } firer)
        {
            if (answer.Laid != LaidTo.Nobody && GameComponent_PhobosWars.Current is { } ledger)
            {
                int now = Find.TickManager.TicksGame;
                if (answer.Laid == LaidTo.Seen) LaunchWitnesses.Tell(struck, answer.Missile.Holder, answer.Missile.Launched, told: true);
                ledger.NoteColonyWrong(struck, answer.Nuclear ? PhobosColonyWrongKind.NuclearStrike : PhobosColonyWrongKind.MissileStrike, answer.Missile.To, now, answer.Place);
                if (answer.TownGone >= 0) ledger.NoteLoss(struck, firer, answer.TownGone, now);
            }
            if (Seen.Wants("framework.strike-laid", null, answer.Laid.ToString()))
                Seen.Note("framework.strike-laid", null, struck.Name + ", " + answer.Place + (answer.Nuclear ? ", nuclear" : ""), answer.Laid.ToString());
        }
        try
        {
            Answered?.Invoke(answer);
        }
        catch (Exception error)
        {
            FrameworkMod.Logger.Error("What follows a strike at " + answer.Place + " failed in a listener; the strike carries on. " + error);
        }
    }
}
