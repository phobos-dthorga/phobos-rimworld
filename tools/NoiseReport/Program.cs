using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Phobos.Radio.Physics;

namespace Phobos.Tools.NoiseReport;

/// <summary>
/// Runs the radio's real noise sums (<see cref="MachineNoise"/>, <see cref="NoiseFloor"/>, <see cref="LocalNoise"/>, <see cref="TelescopeRule"/>) over a
/// colony's machines and antennas read from a save, for <c>python scripts/machine-noise.py colony</c>. Standard input is <see cref="Input"/> as JSON,
/// standard output <see cref="Output"/>.
/// <para>What stays here is the walk the game's own snapshot does (<c>NoiseService.Snapshot</c> and <c>LocalNoiseAt</c>: level, merge, reach, sum), which
/// holds the game's buildings and so cannot be compiled outside it, and the sorting of what is heard by machine and by category.</para>
/// </summary>
public static class Program
{
    static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    public sealed record Figures(double RestShare, double WornBelowShare, double WornMostDb, double ReachFloorDbm, int RadiusLeastCells, int RadiusMostCells,
        int MergeBlockCells, double FadeStart, double MetresPerCell, double SlopeReferenceMHz, double SlopeLowMHz, double SlopeHighMHz, double HashSlope,
        double ClicksSlope, double WhistlesSlope, double SlopeScale);

    /// <summary>One machine that is making noise now. <paramref name="Sound"/> is its share of its hit points, null where its Def does not settle them.</summary>
    public sealed record Machine(string Name, string Category, int X, int Z, NoiseKind Kind, double Watts, double PerWatt, double Cap, double? Fixed, int Radius,
        bool AtRest, double? Sound);

    /// <summary>One antenna: where it stands, the frequency it is for, and how much more of the home's noise it takes in. <paramref name="Shield"/> is a telescope's.</summary>
    public sealed record Ear(string Name, int X, int Z, double Mhz, double ExtraDb, double? Shield);

    public sealed record Input(Figures Figures, List<Machine> Machines, List<Ear> Ears, int Width, int Height);

    public sealed record Heard(int Machine, double Cells, double Share);

    public sealed record EarOut(double? Dbm, double? ReferenceDbm, double OwnShare, double? WithoutOwnDbm, List<Heard> Loudest, Dictionary<string, double> Categories, double? Kelvin);

    public sealed record MapOut(double[] TenthsDbm, double QuietShare, double QuietDbm);

    public sealed record Output(double?[] Levels, int Sources, List<EarOut> Ears, MapOut? Map);

    public static int Main()
    {
        Input? input = JsonSerializer.Deserialize<Input>(Console.In.ReadToEnd(), Options);
        if (input is not { Figures: { } f, Machines: { } machines, Ears: { } ears })
        {
            Console.Error.WriteLine("No input: give the figures, machines and antennas as JSON on standard input.");
            return 2;
        }
        var slopes = new NoiseSlopes(f.SlopeReferenceMHz, f.SlopeLowMHz, f.SlopeHighMHz, f.HashSlope, f.ClicksSlope, f.WhistlesSlope, f.SlopeScale);
        double[] levels = machines.Select(m => MachineNoise.LevelNow(m.Fixed ?? double.NaN, m.PerWatt, m.Cap, m.Watts, m.AtRest, f.RestShare,
            m.Sound is { } sound ? MachineNoise.WornDb(sound, f.WornBelowShare, f.WornMostDb) : 0.0)).ToArray();

        var points = new List<NoisePoint>();
        for (int i = 0; i < machines.Count; i++)
            if (!double.IsNegativeInfinity(levels[i]))
                points.Add(new NoisePoint(machines[i].X, machines[i].Z, Decibels.ToMilliwatts(levels[i]), machines[i].Radius, machines[i].Kind, i));
        var merged = new List<NoisePoint>();
        MachineNoise.Merge(points, f.MergeBlockCells, merged, new Dictionary<(int, int, NoiseKind), NoiseMerge>());
        // Who is in each merged source: a centre lies in its members' own block, so the block names it.
        (int, int, NoiseKind) Block(in NoisePoint p) => f.MergeBlockCells < 2 ? (p.Machine, 0, p.Kind) : (p.X / f.MergeBlockCells, p.Z / f.MergeBlockCells, p.Kind);
        ILookup<(int, int, NoiseKind), NoisePoint> members = points.ToLookup(p => Block(p));
        int[] reach = merged.Select(s => s.RadiusCells > 0 ? s.RadiusCells : MachineNoise.RadiusCells(Decibels.MilliwattsToDbm(s.Milliwatts), f.ReachFloorDbm,
            f.MetresPerCell, f.RadiusLeastCells, f.RadiusMostCells)).ToArray();

        double At(int source, int x, int z)
        {
            double dx = merged[source].X - x, dz = merged[source].Z - z;
            return NoiseFloor.ReachingMilliwatts(merged[source].Milliwatts, dx * dx + dz * dz, f.MetresPerCell, reach[source], f.FadeStart);
        }

        EarOut Listen(Ear ear)
        {
            LocalNoise local = LocalNoise.None;
            double total = 0, own = 0;
            var heard = new List<(int Source, double Milliwatts)>();
            var categories = new Dictionary<string, double>();
            for (int s = 0; s < merged.Count; s++)
            {
                double milliwatts = At(s, ear.X, ear.Z);
                if (!(milliwatts > 0)) continue;
                local = local.Plus(merged[s].Kind, milliwatts);
                double weighed = milliwatts * slopes.Weight(merged[s].Kind, ear.Mhz, default);
                total += weighed;
                heard.Add((s, weighed));
                foreach (NoisePoint part in members[Block(merged[s])])
                {
                    double share = part.Milliwatts / merged[s].Milliwatts;
                    Machine machine = machines[part.Machine];
                    categories[machine.Category] = categories.GetValueOrDefault(machine.Category) + weighed * share;
                    if (machine.X != ear.X || machine.Z != ear.Z || machine.Name != ear.Name) continue;
                    own += weighed * share;
                }
            }
            double at = local.HeardDbm(slopes, ear.Mhz, ear.ExtraDb);
            return new EarOut(Finite(at), Finite(local.TotalDbm), total > 0 ? own / total : 0, Finite(Decibels.MilliwattsToDbm(total - own) + ear.ExtraDb),
                heard.OrderByDescending(h => h.Milliwatts).Take(3).Select(h => new Heard(merged[h.Source].Machine,
                    Math.Round(Math.Sqrt(Square(machines[merged[h.Source].Machine].X - ear.X) + Square(machines[merged[h.Source].Machine].Z - ear.Z)), 1), h.Milliwatts / total)).ToList(),
                categories.ToDictionary(c => c.Key, c => c.Value / total), ear.Shield is { } shield ? TelescopeRule.SystemK(local.TotalDbm, SkySurveyRule.LineMHz, shield) : null);
        }

        MapOut? map = null;
        if (input.Width > 0 && input.Height > 0)
        {
            // A usual station's own noise in a voice channel, with the game's own "usual" figure of 6 dB (NoiseText).
            double quiet = NoiseFloor.ThermalDbm(NoiseFloor.ReferenceBandwidthHz, 6.0);
            var cells = new double[input.Width * input.Height];
            for (int z = 0; z < input.Height; z++)
                for (int x = 0; x < input.Width; x++)
                {
                    double sum = 0;
                    for (int s = 0; s < merged.Count; s++) sum += At(s, x, z);
                    cells[z * input.Width + x] = sum;
                }
            Array.Sort(cells);
            map = new MapOut(Enumerable.Range(1, 9).Select(t => Math.Round(Math.Max(Decibels.MilliwattsToDbm(cells[cells.Length * t / 10]), -200), 1)).ToArray(),
                cells.Count(c => Decibels.MilliwattsToDbm(c) < quiet) / (double)cells.Length, quiet);
        }
        Console.Out.Write(JsonSerializer.Serialize(new Output(levels.Select(Finite).ToArray(), merged.Count, ears.Select(Listen).ToList(), map), Options));
        return 0;
    }

    static double Square(double value) => value * value;

    /// <summary>A figure JSON can hold: nothing for −∞.</summary>
    static double? Finite(double value) => double.IsFinite(value) ? value : null;
}
