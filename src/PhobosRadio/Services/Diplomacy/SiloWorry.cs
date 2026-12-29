using System;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Persistence;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A strike silo that neighbours know of worries them as a missile boat does (Radio 0.593.0; WM13 in docs/development/strategic-submarine-world.md, the owner's card
/// wm-silo-arms of 29 Dec 2026): it fires the same missiles. It holds nobody back from a war, since it stays where it is and can be struck first (WM8). A boat and a silo give
/// the one part between them, never twice: <see cref="Deterrents.Worry"/> takes the greatest.
/// <para>Cost: asked at a quadrum's turn and while the tensions window is open: a walk along the power's silos, and once an hour for each side that knows of one, whether any of
/// its towns is within reach.</para>
/// </summary>
[StaticConstructorOnStartup]
public sealed class SiloWorry : IPhobosDeterrent
{
    static readonly TickCache<(int Silo, int Faction), bool> reaches = new(GenDate.TicksPerHour);

    static SiloWorry() => Deterrents.Add(new SiloWorry());

    public DeterrentReading Of(Faction power, Faction other) => DeterrentReading.Nothing;

    public double Worry(Faction power, Faction other)
    {
        double most = 0.0;
        foreach (Thing silo in KnownArms.HeldBy(power))
            if (silo is Building && KnownArms.Knows(other, silo)) most = Math.Max(most, DeterrenceRule.Worry(known: true, KnownArms.WordOf(other, silo).Armed, Reaches(silo, other)));
        return most;
    }

    /// <summary>Whether any town of a side's is within reach of this silo's longest missile, from where it stands.</summary>
    static bool Reaches(Thing silo, Faction other)
    {
        if (reaches.TryGet((silo.thingIDNumber, other.loadID), out bool known)) return known;
        double tiles = KnownArms.LongestReachKm(silo) / WorldScaleRule.KilometresPerTile;
        bool any = false;
        foreach (Settlement town in Find.WorldObjects.Settlements)
        {
            if (town.Faction != other || WorldPlaces.TilesApart(town.Tile, silo.Tile) > tiles) continue;
            any = true;
            break;
        }
        reaches.Set((silo.thingIDNumber, other.loadID), any);
        return any;
    }
}
