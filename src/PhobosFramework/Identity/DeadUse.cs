using System;
using RimWorld;

namespace Phobos.Framework.Identity;

/// <summary>A side learnt that the colony used the bodies of the dead: who told it, whose dead they were, and whether they were its own.</summary>
public sealed record DeadUseWord(Faction Learner, Faction? Dead, string Witness, bool OwnDead);

/// <summary>
/// Where one part of our mods tells another that word of it got out (Framework 0.1047.0; docs/development/machines-and-chemistry/works-grim-side.md, HM483): D'thorga Chemistry's
/// bone works tells it, and D'thorga Signals and Society books it in the trust ledger and prints it. Nothing runs here between tellings.
/// </summary>
public static class DeadUse
{
    public static event Action<DeadUseWord>? Learned;

    public static void Tell(DeadUseWord word) => Learned?.Invoke(word);
}
