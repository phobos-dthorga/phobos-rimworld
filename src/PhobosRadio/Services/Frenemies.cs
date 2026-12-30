using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Radio.Physics;
using Phobos.Framework.Identity;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Two who think much and little of each other at once (Radio 0.226.0; docs/development/radio-care-mail.md, CL40): who they are, for whatever asks whether somebody would help somebody.
/// <para>Cost: a walk over the few pairs there are.</para>
/// </summary>
public static class Frenemies
{
    static readonly List<ISocialThought> groups = new();

    /// <summary>The frenemies somebody has among the colony's people.</summary>
    internal static IEnumerable<Pawn> Of(Pawn pawn)
    {
        foreach ((PhobosCorrespondence pair, PenPalWorker worker) in PenPals.All)
            if (!worker.AreFriends && pair.BothOurs && (pair.IsOurs(pawn) ? pair.other : pair.IsOther(pawn) ? pair.ours : null) is { } other) yield return other;
    }

    internal static bool Are(Pawn pawn, Pawn other) => PenPals.All.Any(each => !each.Worker.AreFriends && each.Pair.BothOurs && each.Pair.AreBoth(pawn, other));

    /// <summary>Whether somebody goes out of their way for another: a partner, one of the family, a friend, or the one they cannot stand.</summary>
    internal static bool CaresFor(Pawn pawn, Pawn other) => RoadLetters.Kin(pawn, other) != LetterKin.None || Are(pawn, other);

    /// <summary>What one thinks of another, the good and the bad apart: the game's own opinion, thought by thought.</summary>
    internal static Regard RegardOf(Pawn pawn, Pawn other)
    {
        int well = 0, ill = 0;
        if (pawn.needs?.mood?.thoughts is { } thoughts)
        {
            groups.Clear();
            thoughts.GetDistinctSocialThoughtGroups(other, groups);
            foreach (ISocialThought group in groups) Count(thoughts.OpinionOffsetOfGroup(group, other));
            groups.Clear();
        }
        foreach (PawnRelationDef relation in pawn.GetRelations(other)) Count(relation.opinionOffset);
        return new Regard(well, ill);

        void Count(int offset)
        {
            if (offset > 0) well += offset;
            else ill -= offset;
        }
    }
}
