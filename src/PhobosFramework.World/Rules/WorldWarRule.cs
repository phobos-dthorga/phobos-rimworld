using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// A World War's figures (Radio 0.422.0; docs/development/client-states-wars-diplomacy.md, WW1 to WW12). <b>Every figure here is the agent's [A]</b>, a
/// ballpark for the owner to tune in play. They live on the radio's rules Def, so a pack of Defs can change them.
/// </summary>
public sealed class WorldWarFigures
{
    // Relations (WW8), set once when a World War begins: as RimPacts sets them, so a war carried across from it looks the same.
    /// <summary>Goodwill between members of opposing blocs.</summary>
    public int acrossGoodwill = -100;
    /// <summary>Goodwill between members of one bloc.</summary>
    public int withinGoodwill = 100;

    // Fronts (WW5), weighed once a quadrum.
    /// <summary>
    /// How far apart two opposing towns may be and still be a front, in tiles; a town helps a front less the farther it is, and not at all from here.
    /// About what a force marches in a quadrum's campaigning. Tried on the owner's world (13 Dec 2026): its median town is 83 tiles from the nearest
    /// enemy town, so 8 tiles made 2 fronts; 40 makes about 93 and 10 to 13 falls a quadrum, half the pace RimPacts' war kept there.
    /// </summary>
    public float frontTiles = 40f;
    /// <summary>How many times stronger the side against a town must be for it to fall: half again. Closer than this, the siege holds.</summary>
    public float fallRatio = 1.5f;
    /// <summary>What each of a town's people counts for, by its holder's tech level (the game's TechLevel: 2 neolithic to 7 archotech).</summary>
    public float techNeolithic = 0.5f, techMedieval = 0.75f, techIndustrial = 1f, techSpacer = 1.5f, techUltra = 2f, techArchotech = 2.5f;
    /// <summary>A town in a boom, and one in hard times, by the living economy's last verdict: what its region makes feeds its war.</summary>
    public float boomStrength = 1.15f, hardStrength = 0.8f;
    /// <summary>How much of an attack deep winter takes away: the game's winter figure runs from 0 to 2, and at 2 the attackers count this much less.</summary>
    public float winterAttackLoss = 0.25f;

    // Weariness (WW6), measured once a quadrum.
    /// <summary>A bloc that has lost this share of its starting towns to the enemy asks for peace.</summary>
    public float peaceLostShare = 0.5f;
    /// <summary>More than this share of a bloc's towns in hard times is a quadrum of hardship.</summary>
    public float hardShareMost = 0.5f;
    /// <summary>A bloc with this many quadrums of hardship in a row (two years) asks for peace.</summary>
    public int peaceHardQuadrums = 8;
    /// <summary>The lower line: a bloc past it is weary; when both are, and no front has moved for <see cref="stillQuadrums"/>, a ceasefire on present lines.</summary>
    public float wearyLostShare = 0.25f;
    public int wearyHardQuadrums = 4;
    /// <summary>Quadrums with no town changing hands before two weary blocs stop: a year.</summary>
    public int stillQuadrums = 4;
    /// <summary>Total victory: a bloc holding this share of the other's starting towns, as RimPacts.</summary>
    public float victoryShare = 0.9f;

    // Peace (WW7).
    /// <summary>How long the truces between the blocs' members last, in days: two years.</summary>
    public int truceDays = 120;

    // Growth (WW4), checked once a quadrum.
    /// <summary>Goodwill with a war's side at which a faction is drawn in with it (or the game's ally standing).</summary>
    public int drawnGoodwill = 75;
    /// <summary>The share of the world's towns two sides so drawn must hold for their war to become a World War: more than this.</summary>
    public float worldShare = 0.4f;
    /// <summary>Days between the war being seen to grow and the World War beginning, told by radio and the gazette, for the colony to choose its part.</summary>
    public int preludeDays = 7;
}

/// <summary>How a World War stands after a quadrum's measure (WW6).</summary>
public enum WorldWarEnd
{
    /// <summary>It goes on.</summary>
    None,
    /// <summary>The first bloc has won: the second asked for peace, or lost all but a tenth of its towns.</summary>
    FirstWins,
    SecondWins,
    /// <summary>Both are weary and the fronts are still: each keeps what it holds.</summary>
    Ceasefire,
}

/// <summary>What wears a bloc down (WW6), measured, never rolled.</summary>
/// <param name="Lost">The share of its starting towns the enemy holds now.</param>
/// <param name="HardRun">Quadrums in a row with most of its towns in hard times.</param>
/// <param name="Taken">The share of the other bloc's starting towns it holds now.</param>
public readonly record struct BlocWeariness(double Lost, int HardRun, double Taken);

/// <summary>A town as a front sees it (WW5).</summary>
/// <param name="Side">Its holder's side: 1, 2, or 0 for neither bloc.</param>
/// <param name="Holder">Its holder, as a number the caller chooses (a faction's load ID).</param>
/// <param name="Strength">Its own strength (<see cref="WorldWarRule.TownStrength"/>).</param>
/// <param name="Fixed">It cannot fall this quadrum (its map is open), though it still helps its side.</param>
public readonly record struct FrontTown(int Side, int Holder, double Strength, bool Fixed);

/// <summary>A town that falls (WW5): its place in the list given, who takes it, and the strengths that decided it.</summary>
public readonly record struct FrontFall(int Town, int Taker, double Attack, double Defence);

/// <summary>
/// The game-free rules of a World War (WW1, WW3, WW5 to WW8). A faction's side is a number: 0 in neither bloc, 1 the first, 2 the second.
/// </summary>
public static class WorldWarRule
{
    /// <summary>The most and least goodwill the game holds between two factions.</summary>
    public const int GoodwillMost = 100, GoodwillLeast = -100;

    /// <summary>Whether two factions stand in opposing blocs.</summary>
    public static bool Opposed(int sideA, int sideB) => sideA != 0 && sideB != 0 && sideA != sideB;

    /// <summary>
    /// The goodwill a World War sets between two factions when it begins (WW8), or null where it sets none: a faction in neither bloc keeps its
    /// relations.
    /// </summary>
    public static int? Goal(int sideA, int sideB, WorldWarFigures figures)
    {
        if (sideA == 0 || sideB == 0) return null;
        return Math.Clamp(sideA == sideB ? figures.withinGoodwill : figures.acrossGoodwill, GoodwillLeast, GoodwillMost);
    }

    /// <summary>One key for a pair of factions by their load IDs, the same whichever comes first.</summary>
    public static long PairKey(int a, int b)
    {
        int low = Math.Min(a, b), high = Math.Max(a, b);
        return ((long)low << 32) | (uint)high;
    }

    /// <summary>What each of a town's people counts for at a front, by its holder's tech level (the game's TechLevel as a number).</summary>
    public static float TechWeight(int techLevel, WorldWarFigures f) => techLevel switch
    {
        <= 2 => f.techNeolithic,
        3 => f.techMedieval,
        4 => f.techIndustrial,
        5 => f.techSpacer,
        6 => f.techUltra,
        _ => f.techArchotech,
    };

    /// <summary>A town's own strength: its people, what each counts for by tech, and its economy (verdict 1 a boom, -1 hard times, 0 neither).</summary>
    public static double TownStrength(int people, int techLevel, int verdict, WorldWarFigures f) =>
        System.Math.Max(0, people) * TechWeight(techLevel, f) * (verdict > 0 ? f.boomStrength : verdict < 0 ? f.hardStrength : 1f);

    /// <summary>How much of a town's strength reaches a front so many tiles away: all of it at the front, none from <see cref="WorldWarFigures.frontTiles"/>.</summary>
    public static double Reach(float tiles, WorldWarFigures f) => f.frontTiles <= 0f ? 0.0 : System.Math.Max(0.0, 1.0 - tiles / f.frontTiles);

    /// <summary>What deep winter leaves of an attack, from the game's winter figure (0 warm to 2 deep winter).</summary>
    public static double WinterAttack(float winter, WorldWarFigures f) => 1.0 - f.winterAttackLoss * System.Math.Clamp(winter, 0f, 2f) / 2.0;

    /// <summary>Whether a town falls: the side against it is at least <see cref="WorldWarFigures.fallRatio"/> times as strong as the side holding it.</summary>
    public static bool Falls(double attack, double defence, WorldWarFigures f) => attack > 0 && attack >= defence * f.fallRatio;

    /// <summary>
    /// One quadrum's fronts (WW5), weighed on the towns as they stand, so no fall leads to another in the same quadrum. A town is on a front when a
    /// town of the other bloc is within <see cref="WorldWarFigures.frontTiles"/>; its defence is its own strength and its side's help within reach, the
    /// attack the other side's within reach, less for winter at the town. It falls to the attacking holder that brought most. No roll.
    /// </summary>
    /// <param name="tilesApart">Tiles between two towns of the list, by place.</param>
    /// <param name="winter">The game's winter figure at a town of the list, by place.</param>
    /// <param name="fronts">The number of towns found on a front.</param>
    /// <param name="held">
    /// Where given, filled with every town on a front that held this quadrum, with the attack and defence that decided it and no taker (-1): what a
    /// siege is measured from (WA4, Framework 0.668.0).
    /// </param>
    /// <param name="faces">
    /// Where given (TE17, Framework 0.698.0), whether two towns of the list face each other by their land: a town is on a front only where it faces a
    /// town of the other bloc, at any distance, and strength still reaches it by distance as before. Null keeps the front by distance alone.
    /// </param>
    public static List<FrontFall> Fronts(IReadOnlyList<FrontTown> towns, Func<int, int, float> tilesApart, Func<int, float> winter, WorldWarFigures f, out int fronts,
        List<FrontFall>? held = null, Func<int, int, bool>? faces = null)
    {
        var falls = new List<FrontFall>();
        var brought = new Dictionary<int, double>();
        fronts = 0;
        for (int t = 0; t < towns.Count; t++)
        {
            FrontTown town = towns[t];
            if (town.Side == 0) continue;
            double defence = town.Strength, attack = 0;
            bool front = false;
            brought.Clear();
            for (int u = 0; u < towns.Count; u++)
            {
                if (u == t || towns[u].Side == 0) continue;
                bool enemy = towns[u].Side != town.Side;
                bool facing = enemy && faces != null && faces(t, u);
                float apart = tilesApart(t, u);
                if (apart >= f.frontTiles && !facing) continue;
                double help = towns[u].Strength * Reach(apart, f);
                if (!enemy) defence += help;
                else
                {
                    if (faces == null || facing) front = true;
                    attack += help;
                    brought[towns[u].Holder] = (brought.TryGetValue(towns[u].Holder, out double had) ? had : 0) + help;
                }
            }
            if (!front) continue;
            fronts++;
            attack *= WinterAttack(winter(t), f);
            if (town.Fixed || !Falls(attack, defence, f))
            {
                held?.Add(new FrontFall(t, -1, attack, defence));
                continue;
            }
            int taker = -1;
            double most = -1;
            foreach (KeyValuePair<int, double> each in brought)
                if (each.Value > most || each.Value == most && each.Key < taker) (taker, most) = (each.Key, each.Value);
            falls.Add(new FrontFall(t, taker, attack, defence));
        }
        return falls;
    }

    /// <summary>A bloc's quadrums of hardship in a row, after one more quadrum with the given share of its towns in hard times.</summary>
    public static int HardRunAfter(int run, double hardShare, WorldWarFigures f) => hardShare > f.hardShareMost ? run + 1 : 0;

    /// <summary>A share of a count, 0 where there is nothing to share.</summary>
    public static double Share(int part, int whole) => whole <= 0 ? 0.0 : (double)part / whole;

    /// <summary>Whether a bloc asks for peace: it has lost half its starting towns, or two years of hardship.</summary>
    public static bool AsksForPeace(BlocWeariness bloc, WorldWarFigures f) => bloc.Lost >= f.peaceLostShare || bloc.HardRun >= f.peaceHardQuadrums;

    /// <summary>Whether a bloc is past the lower line.</summary>
    public static bool Weary(BlocWeariness bloc, WorldWarFigures f) => bloc.Lost >= f.wearyLostShare || bloc.HardRun >= f.wearyHardQuadrums;

    /// <summary>
    /// How the war stands (WW6): total victory first, then a bloc asking for peace (the one that has lost more asks first when both would), then a
    /// ceasefire when both are weary and no town has changed hands for <see cref="WorldWarFigures.stillQuadrums"/>.
    /// </summary>
    public static WorldWarEnd End(BlocWeariness first, BlocWeariness second, int stillFor, WorldWarFigures f)
    {
        bool firstTakes = first.Taken >= f.victoryShare, secondTakes = second.Taken >= f.victoryShare;
        if (firstTakes != secondTakes) return firstTakes ? WorldWarEnd.FirstWins : WorldWarEnd.SecondWins;
        bool firstAsks = AsksForPeace(first, f), secondAsks = AsksForPeace(second, f);
        if (firstAsks && secondAsks)
        {
            if (first.Lost != second.Lost) return first.Lost > second.Lost ? WorldWarEnd.SecondWins : WorldWarEnd.FirstWins;
            return WorldWarEnd.Ceasefire;
        }
        if (firstAsks) return WorldWarEnd.SecondWins;
        if (secondAsks) return WorldWarEnd.FirstWins;
        return Weary(first, f) && Weary(second, f) && stillFor >= f.stillQuadrums ? WorldWarEnd.Ceasefire : WorldWarEnd.None;
    }

    /// <summary>
    /// What becomes of an occupied town at peace (WW7): true where it goes to its occupier for good, false where it goes back to its owner. In a ceasefire
    /// each keeps what it holds; after a victory, the winners keep theirs and the losers give theirs back.
    /// </summary>
    public static bool KeptByOccupier(int occupierSide, WorldWarEnd end) => end switch
    {
        WorldWarEnd.Ceasefire => true,
        WorldWarEnd.FirstWins => occupierSide == 1,
        WorldWarEnd.SecondWins => occupierSide == 2,
        _ => false,
    };

    /// <summary>Whether a faction is drawn into a war on a side (WW4): its goodwill with that side's leader is high enough, or it is the game's ally.</summary>
    public static bool Drawn(int goodwill, bool ally, WorldWarFigures f) => ally || goodwill >= f.drawnGoodwill;

    /// <summary>
    /// Which side a faction is drawn to between two leaders (WW4): 1 or 2, or 0 where it is drawn to both or neither, as one torn between friends
    /// stays out.
    /// </summary>
    public static int DrawnTo(bool toFirst, bool toSecond) => toFirst == toSecond ? 0 : toFirst ? 1 : 2;

    /// <summary>Whether a war whose two sides hold so many of the world's towns becomes a World War (WW4): more than <see cref="WorldWarFigures.worldShare"/>.</summary>
    public static bool Grows(int townsDrawn, int townsAll, WorldWarFigures f) => townsAll > 0 && (double)townsDrawn / townsAll > f.worldShare;

    /// <summary>Whether a truce that ends at <paramref name="truceEnds"/> still holds at <paramref name="now"/>; a truce of -1 was never made.</summary>
    public static bool TruceHolds(int now, int truceEnds) => truceEnds >= 0 && now < truceEnds;
}
