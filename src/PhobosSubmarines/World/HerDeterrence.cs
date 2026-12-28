using System.Collections.Generic;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Launch;
using Phobos.Framework.Rules;
using Phobos.Framework.Sea;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Submarines;

/// <summary>
/// What a missile boat at sea makes of those who know of her (Submarines 0.38.0; WM8 to WM14 in docs/development/strategic-submarine-world.md). She deters a side
/// only while she is at sea, it knows she exists, and it has not found her; from her berth she deters nobody. They take her to be armed until they learn otherwise.
/// It answers for any power's boats, by the same calls; only the colony's sail yet.
/// <para>Cost: asked at a quadrum's turn and while the tensions window is open: a walk along the power's boats, and for each side once in a while whether any of
/// its towns is within her reach.</para>
/// </summary>
[StaticConstructorOnStartup]
public sealed class HerDeterrence : IPhobosDeterrent
{
    static HerDeterrence() => Deterrents.Add(new HerDeterrence());

    public DeterrentReading Of(Faction power, Faction other)
    {
        DeterrentReading best = DeterrentReading.Nothing;
        foreach (Pawn boat in BoatsOf(power))
        {
            DeterrentState state = DeterrenceRule.One(KnownArms.AtSea(boat), KnownArms.Knows(other, boat), KnownArms.Found(other, boat), KnownArms.WordOf(other, boat).Loads,
                SeaReach.Reaches(boat, other));
            if (state != DeterrentState.None && DeterrenceRule.Together(best.State, state) != best.State)
                best = new DeterrentReading(state, boat, best.Told || ToldOf(boat, other));
            else if (state != DeterrentState.None && !best.Told && ToldOf(boat, other)) best = best with { Told = true };
        }
        return best;
    }

    public double Worry(Faction power, Faction other)
    {
        double most = 0.0;
        foreach (Pawn boat in BoatsOf(power))
            most = System.Math.Max(most, DeterrenceRule.Worry(KnownArms.Knows(other, boat), KnownArms.WordOf(other, boat).Loads, SeaReach.Reaches(boat, other)));
        return most;
    }

    static bool ToldOf(Pawn boat, Faction other)
    {
        foreach (ToldOfArms told in KnownArms.Told(boat))
            if (told.Faction == other) return true;
        return false;
    }

    /// <summary>A power's boats with tubes that can take a strike missile, on a map or in a caravan.</summary>
    static IEnumerable<Pawn> BoatsOf(Faction power)
    {
        foreach (Map map in Find.Maps)
            foreach (Pawn pawn in map.mapPawns.SpawnedPawnsInFaction(power))
                if (LaunchPoints.HullOf(pawn) != null && KnownArms.Launchers(pawn) > 0) yield return pawn;
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (caravan.Faction != power) continue;
            foreach (Pawn pawn in caravan.PawnsListForReading)
                if (LaunchPoints.HullOf(pawn) != null && KnownArms.Launchers(pawn) > 0) yield return pawn;
        }
    }
}
