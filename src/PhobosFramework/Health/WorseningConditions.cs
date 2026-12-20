using RimWorld;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// A condition that worsens untended (Framework 0.835.0; PE31 of docs/development/strategic-submarine-people.md; the owner's card pe-sick-closed,
/// "It holds her open"). People held in a closed room do not tick, so a bleeding or fevered person held there would be in a free stasis casket.
/// A room waits to close while anyone in it has one: bleeding, a disease or infection they are not yet immune to, or an operation waiting. A
/// birth under way is the room's own wait already. Read by effect, never by name, so another mod's disease counts as the game's do.
/// </summary>
public static class WorseningConditions
{
    /// <summary>The first worsening condition this person has, named for the player, or null for none.</summary>
    public static string? First(Pawn pawn)
    {
        if (pawn.Dead || pawn.health?.hediffSet is not { } set) return null;
        foreach (Hediff hediff in set.hediffs)
        {
            if (hediff.Bleeding) return hediff.LabelCap;
            if (hediff.TryGetComp<HediffComp_Immunizable>() is { FullyImmune: false }) return hediff.LabelCap;
        }
        if (pawn.health.surgeryBills?.Count > 0) return "PhobosRooms_OperationWaiting".Translate().Resolve();
        return null;
    }
}
