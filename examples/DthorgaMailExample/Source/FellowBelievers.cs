using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace DthorgaMailExample;

/// <summary>Friends by letter among people of one belief: whom one of the colony's could write to, and nothing else is different.</summary>
public class FellowBelievers : PenPalWorker
{
    // Asked seldom, for one colonist, so a search is fine. Whoever does not fit (a child, an enemy nobody passes letters on to) is left out afterwards.
    protected override IEnumerable<PenPalPerson> Partners(Pawn ours, Map home)
    {
        if (ours.Ideo is not { } belief) yield break;   // without the Ideology expansion nobody has one
        foreach (Pawn other in Find.WorldPawns.AllPawnsAlive.Where(pawn => pawn.RaceProps.Humanlike && pawn.Ideo == belief).Take(5))
            yield return new PenPalPerson(other, "stranger", 1f);   // who, how they know each other, how likely
    }
}
