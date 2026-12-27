using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.PowerLines;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// An ELF line's aerial as it stands now (Radio 0.508.0; docs/development/submarine-signals.md, VL14 and VL15): the tiles of standing power line it runs over from
/// its hut's home, both ends counted, the share its rock gives, and how deep that rings the bell. Worked out, never saved.
/// </summary>
public sealed class ElfAntenna
{
    public static readonly ElfAntenna None = new(new List<PlanetTile>(), 0.0);

    public IReadOnlyList<PlanetTile> Tiles { get; }
    /// <summary>What its rock gives, 0 to 1 (VL15).</summary>
    public double Share { get; }
    /// <summary>What it has to spare below the surface, dB.</summary>
    public double BudgetDb { get; }
    /// <summary>How deep it rings the bell at full power, metres; nought for a line too short to send. A hut that is too hot sends with less: <see cref="CompElfTransmitter.ReachMetres"/>.</summary>
    public double ReachMetres { get; }

    public bool LongEnough => Tiles.Count >= RadioRulesDef.Current.elf.leastTiles;

    public ElfAntenna(List<PlanetTile> tiles, double share)
    {
        Tiles = tiles;
        Share = share;
        double loss = ElfLines.LossDbPerMetre;
        BudgetDb = ElfRule.BudgetDb(share, RadioRulesDef.Current.elf.fullDepthMetres, loss);
        ReachMetres = LongEnough ? ElfRule.ReachMetres(BudgetDb, loss) : 0.0;
    }
}

/// <summary>
/// The colony's ELF transmitters, and the aerial each has (Radio 0.508.0; VL14, VL15). <b>The line is any line of the colony's</b> [O, by card <c>elf-own-line</c>, 17 Dec 2026:
/// "Either: a power line, or a line of its own"; Radio 0.511.0]: a power line, or the ELF aerial wire, which carries power too (Radio 0.546.1); the longest unbroken run of standing wire out from the hut's home, as D'thorga Framework's power lines lay it, earthed at its
/// far end. So it is laid, mended, cut by enemies and objected to by the towns whose land it crosses as every power line is, and a fallen stretch shortens it.
/// <para>Cost: the walk follows at most <see cref="ElfFigures.mostTiles"/> stretches out from one tile, and reads two or three rocks a tile; it is kept for each home
/// until the power lines change (their version) or the rules do. Nothing runs by the tick.</para>
/// </summary>
[StaticConstructorOnStartup]
static class ElfLinesStartup
{
    // Radio 0.511.0 (card elf-own-line): with an ELF transmitter built, the world map offers Plan for its aerial even before any power place stands.
    static ElfLinesStartup() => Phobos.Framework.PowerLines.WorldComponent_PhobosPowerLines.RegisterLineUser(static () => ElfLines.All.Count > 0);
}

public static class ElfLines
{
    static readonly List<CompElfTransmitter> all = new();
    static readonly Dictionary<PlanetTile, ElfAntenna> kept = new();
    static Game? game;
    static int keptVersion = -1;

    static void Reset()
    {
        if (game == Current.Game) return;
        all.Clear();
        kept.Clear();
        keptVersion = -1;
        game = Current.Game;
    }

    internal static void Add(CompElfTransmitter transmitter)
    {
        Reset();
        if (!all.Contains(transmitter)) all.Add(transmitter);
    }

    internal static void Remove(CompElfTransmitter transmitter)
    {
        Reset();
        all.Remove(transmitter);
    }

    /// <summary>Every transmitter of the colony's, on the air or not.</summary>
    public static IReadOnlyList<CompElfTransmitter> All
    {
        get
        {
            Reset();
            all.RemoveAll(static transmitter => transmitter.parent is not { Spawned: true });
            return all;
        }
    }

    /// <summary>The transmitter on the air whose bell reaches deepest, or null with none on the air.</summary>
    public static CompElfTransmitter? Best => All.Where(static t => t.OnAir).OrderByDescending(static t => t.ReachMetres).FirstOrDefault();

    /// <summary>Sea water's loss a metre at the line's frequency (VL5's rule).</summary>
    public static double LossDbPerMetre => VlfRule.LossDbPerMetre(RadioRulesDef.Current.elf.frequencyHz, RadioRulesDef.Current.vlf.seaSiemensPerMetre);

    /// <summary>The aerial a hut at this home tile has now: kept until the power lines change.</summary>
    public static ElfAntenna AntennaFrom(PlanetTile home)
    {
        Reset();
        var lines = WorldComponent_PhobosPowerLines.Current;
        int version = lines?.Version ?? -1;
        if (version != keptVersion)
        {
            kept.Clear();
            keptVersion = version;
        }
        if (kept.TryGetValue(home, out ElfAntenna? antenna)) return antenna;
        if (lines == null) return kept[home] = ElfAntenna.None;
        List<PlanetTile> tiles = LongestRun(lines, home, RadioRulesDef.Current.elf.mostTiles);
        return kept[home] = new ElfAntenna(tiles, ElfRule.LineShare(tiles.Select(TileShare).ToList()));
    }

    /// <summary>The most stretches the walk looks at for one home.</summary>
    const int WalkSteps = 512;

    /// <summary>The longest run of standing wire out from a tile that crosses no tile twice, the tile itself first; only the tile where none stands.</summary>
    static List<PlanetTile> LongestRun(WorldComponent_PhobosPowerLines lines, PlanetTile from, int most)
    {
        var best = new List<PlanetTile> { from };
        var path = new List<PlanetTile> { from };
        // A bound on the steps, so a web of lines (every tile wired to its neighbours) costs no more than a few hundred looks [A].
        int steps = WalkSteps;
        void Walk(PlanetTile at)
        {
            if (path.Count > best.Count) best = new List<PlanetTile>(path);
            if (path.Count > most || --steps <= 0) return;
            foreach (PowerSpan span in lines.Works.TouchingAll(at))
            {
                if (!span.Live) continue;
                PlanetTile next = span.Other(at);
                if (path.Contains(next)) continue;
                path.Add(next);
                Walk(next);
                path.RemoveAt(path.Count - 1);
            }
        }
        Walk(from);
        return best.Count > 1 ? best : new List<PlanetTile> { from };
    }

    /// <summary>A tile's score by its rocks (VL15): the mean of their weights, a rock no line names counting as the rules' middle.</summary>
    public static double TileShare(PlanetTile tile)
    {
        ElfFigures f = RadioRulesDef.Current.elf;
        IEnumerable<ThingDef> rocks = Find.World.NaturalRockTypesIn(tile);
        return ElfRule.TileShare(rocks.Select(rock => (double)(f.rocks.FirstOrDefault(r => r.rock == rock)?.weight ?? f.otherRockWeight)));
    }

    /// <summary>A tile's rocks, as players read them.</summary>
    public static string RocksText(PlanetTile tile) =>
        Find.World.NaturalRockTypesIn(tile).Select(static rock => rock.label).ToCommaList(useAnd: true);
}
