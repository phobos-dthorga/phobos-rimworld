using System.Linq;
using Phobos.Framework.Identity;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// How the papers know one of the colony's people again (Radio 0.586.0). <b>Everything in joint research that keeps a person across years goes through here</b>: by who
/// they are and never by the body they are in (<see cref="Persons"/>, Radio 0.622.1).
/// </summary>
internal static class PeopleById
{
    /// <summary>What is saved of a person.</summary>
    public static string Of(Pawn pawn) => Persons.TextOf(pawn);

    /// <summary>Them, while they are alive and the colony's, wherever they are; else null.</summary>
    public static Pawn? Find(string id) =>
        Persons.AmongTexts(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists, id);
}
