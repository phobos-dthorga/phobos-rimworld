using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// How the papers know one of the colony's people again (Radio 0.586.0). <b>Everything in joint research that keeps a person across years goes through here</b>, so that when the colony's records
/// have one answer to "who is this person" (docs/development/altered-carbon-tie-ins.md, slice sv-s2, for whoever changes bodies), this is the one place that takes it up.
/// </summary>
internal static class PeopleById
{
    /// <summary>What is saved of a person.</summary>
    public static string Of(Pawn pawn) => pawn.ThingID;

    /// <summary>Them, while they are alive and the colony's, wherever they are; else null.</summary>
    public static Pawn? Find(string id) =>
        id.Length == 0 ? null : PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists.FirstOrDefault(pawn => pawn.ThingID == id);
}
