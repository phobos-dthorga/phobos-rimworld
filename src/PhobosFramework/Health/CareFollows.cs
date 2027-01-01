using Phobos.Framework.Identity;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// Care choices follow the mind (Framework 0.1065.0; docs/development/other-mods/altered-carbon-plans.md, step 11): "no surgery" is what a person wants, and
/// it is written on their body. Read off a body as its person leaves it, and written on the one they wake in; until then it is kept by their number.
/// <para>Cost: nothing until somebody moves, or dies with their mind kept.</para>
/// </summary>
static class CareFollows
{
    /// <summary>Somebody is about to leave this body: what was chosen for them goes with them.</summary>
    internal static void Remember(GameComponent_PhobosIdentity kept, Pawn body)
    {
        if (Persons.LeftBehind(body)) return;
        string choices = body.GetComp<CompPhobosPatient>()?.Choices ?? "";
        if (choices.Length > 0) kept.care[Persons.SettledOf(body)] = choices;
        else kept.care.Remove(Persons.SettledOf(body));
    }

    /// <summary>They live in this body now: it carries their choices, and the one they left carries none.</summary>
    internal static void Follow(PersonMove move)
    {
        if (IdentityCards.Kept is not { } kept) return;
        kept.care.Remove(move.Person, out string? choices);
        if (move.To.GetComp<CompPhobosPatient>() is { } now) now.Choices = choices ?? "";
        if (move.From is { } left && left != move.To && Persons.LeftBehind(left) && left.GetComp<CompPhobosPatient>() is { } before) before.Choices = "";
    }
}
