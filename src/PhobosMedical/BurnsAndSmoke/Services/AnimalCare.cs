using Phobos.Framework.Health;
using RimWorld;
using Verse;

namespace Phobos.BurnsAndSmoke.Services;

/// <summary>
/// Tells the player when one of their own animals needs an operation for its burns (Medical 0.44.0). The doctors queue such operations for
/// people by themselves and the game's own alert watches people only, so an animal would otherwise suffocate or lose a leg unseen.
/// </summary>
public static class AnimalCare
{
    /// <summary>One message naming the animal; nothing for a person, a wild animal or somebody else's.</summary>
    public static void Tell(Pawn pawn, string messageKey)
    {
        if (Patients.IsPlayersAnimal(pawn)) Messages.Message(messageKey.Translate(pawn.LabelShortCap.Named("ANIMAL")), pawn, MessageTypeDefOf.NegativeHealthEvent);
    }
}
