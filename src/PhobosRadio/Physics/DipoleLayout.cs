using System;
using System.Collections.Generic;

namespace Phobos.Radio.Physics;

/// <summary>How a dipole is strung (Radio 0.62.0, the owner's card of 28 Nov 2026: all three offered).</summary>
public enum DipoleShape
{
    /// <summary>Flat between two masts at its ends.</summary>
    Flat,
    /// <summary>An inverted V: one mast in the middle, the wires sloping to pegs at the ends.</summary>
    Vee,
    /// <summary>Shortened: two masts at its ends, a loading coil in each leg.</summary>
    Short,
    /// <summary>A long wire (Radio 0.97.0): its automatic tuner on a post at the near end, a mast at the far end, the wire sloping up between.</summary>
    LongWire,
    /// <summary>An inverted L (Radio 0.109.0): a mast at each end, the tuner standing beside the near one, the wire up the near mast from
    /// the tuner's feed-through and then across to the far mast's top.</summary>
    InvertedL,
}

/// <summary>What a wire antenna's upgrades add to its picture (Radio 0.167.0): spokes at a shortened dipole's wire ends, wires laid on the ground beneath it,
/// a feed line run as an upright to a tuner and its radials, more radials under an inverted L, and a long wire's counterpoise.</summary>
public readonly record struct DipoleExtras(bool Hats = false, bool Reflector = false, bool UprightFeed = false, bool Radials = false, bool Counterpoise = false,
    bool Cooler = false);

/// <summary>One piece of a dipole's picture: which part, its centre and size in cells from the building's centre (x east, z north), its
/// turn in degrees anticlockwise, and its order (higher drawn over lower).</summary>
public readonly record struct DipolePiece(string Part, double X, double Z, double Width, double Height, double AngleDegrees, int Order);

/// <summary>
/// Where a dipole's parts go (Radio 0.64.0; docs/development/radio-hf.md, the masts): the masts drawn upright as the game draws trees, the
/// wire from their tops with a little sag, the parts along it. The same layout as the placement ghost's picture
/// (assets/phobos-radio/compose_dipoles.py). Game-free, so it is tested; the game prints the pieces into the map's mesh.
/// </summary>
public static class DipoleLayout
{
    /// <summary>The share of a guyed mast picture's height from its top down to its footing (measured from the pictures); a lattice
    /// tower stands on the foot of its picture.</summary>
    public const double Foot = 0.75;
    public const double TowerFoot = 0.97;
    public const double WireCells = 0.05;
    public const double CoaxCells = 0.04;
    /// <summary>How wide and high the cold coils' cooler is drawn (Radio 0.194.0), in cells.</summary>
    public const double CoolerCells = 0.5;
    /// <summary>How much lower each fan wire's end hangs than the last, as a share of the mast picture's height (authored), and the least
    /// height of a fan wire's end above the ground, in cells.</summary>
    public const double FanDropShare = 0.12, FanLeastHeight = 0.4;
    /// <summary>The long wire's tuner picture (Radio 0.97.0): its footing's share down from its top, and its feed-through's (measured from
    /// the owner's pick, hf-autotuner-2).</summary>
    public const double TunerFoot = 0.86, TunerTop = 0.04;
    /// <summary>How far along from the inverted L's near mast its tuner stands, in cells (Radio 0.109.0; authored, clear of the mast's
    /// guys as drawn). compose_dipoles.py's INVERTED_L_STEP must match.</summary>
    public const double InvertedLTunerStep = 0.9;
    const int SagSteps = 6;
    /// <summary>Wires on the ground (Radio 0.167.0, authored): how thick, how far radials reach, how far apart reflector wires lie and how long a
    /// counterpoise's are, in cells; and how long a hat's spokes are.</summary>
    public const double GroundWireCells = 0.035, RadialCells = 2.2, ReflectorGapCells = 0.32, CounterpoiseCells = 4.5, HatCells = 0.34;
    /// <summary>Wires each side of the one straight beneath it: seven in all, a field of them, as a few are too few (W4RNL).</summary>
    const int ReflectorWiresEachSide = 3;
    /// <summary>How squat a circle on the ground looks, drawn as the antennas are.</summary>
    const double GroundSquash = 0.8;

    /// <summary>The pieces for a dipole <paramref name="length"/> cells long, its mast pictures <paramref name="mastCells"/> tall and
    /// <paramref name="mastWidthCells"/> wide, running along x (north and south facings) or along z (east and west).</summary>
    /// <para>Radio 0.88.0: <paramref name="fans"/> are a fan dipole's extra wires, each its length in cells, hung from the same feed and each a
    /// little lower than the last, ending in an insulator (docs/development/radio-hf-upgrades.md).</para>
    public static List<DipolePiece> Pieces(DipoleShape shape, int length, double mastCells, double mastWidthCells, double mastFoot, bool alongZ,
        (double w, double h) feed, (double w, double h) coil, (double w, double h) insulator, (double w, double h) peg,
        IReadOnlyList<double>? fans = null, (double w, double h)? tuner = null, DipoleExtras extras = default)
    {
        var pieces = new List<DipolePiece>();
        (double x, double z) Ground(double u) => alongZ ? (0, u) : (u, 0);
        (double x, double z) Top(double u)
        {
            var (x, z) = Ground(u);
            return (x, z + mastCells * mastFoot - mastCells * 0.03);
        }
        void Mast(double u, int order)
        {
            var (x, z) = Ground(u);
            pieces.Add(new DipolePiece("mast", x, z + mastCells * (mastFoot - 0.5), mastWidthCells, mastCells, 0, order));
        }
        void Wire(List<(double x, double z)> line, int order)
        {
            for (int i = 1; i < line.Count; i++)
                pieces.Add(Segment("wire", line[i - 1], line[i], WireCells, order));
        }
        void On(string part, (double w, double h) size, List<(double x, double z)> line, double t, int order)
        {
            var (p, angle) = Along(line, t);
            pieces.Add(new DipolePiece(part, p.x, p.z, size.w, size.h, angle, order));
        }

        void Fans((double x, double z) from)
        {
            if (fans == null) return;
            double top = mastCells * mastFoot - mastCells * 0.03;
            for (int i = 0; i < fans.Count; i++)
            {
                double drop = mastCells * FanDropShare * (i + 1);
                foreach (double end in new[] { -fans[i] / 2, fans[i] / 2 })
                {
                    var g = Ground(end);
                    var line = Sagged(from, (g.x, g.z + Math.Max(FanLeastHeight, top - drop)), 0.05);
                    Wire(line, 2);
                    On("insulator", insulator, line, 0.97, 3);
                }
            }
        }

        // Radio 0.167.0: a wire laid on the ground, under everything that stands.
        void Laid((double x, double z) from, (double x, double z) to) => pieces.Add(Segment("ground", from, to, GroundWireCells, -1));
        void Radials((double x, double z) at, int count, double reach)
        {
            for (int i = 0; i < count; i++)
            {
                double turn = 2 * Math.PI * (i + 0.5) / count;
                Laid(at, (at.x + reach * Math.Cos(turn), at.z + reach * GroundSquash * Math.Sin(turn)));
            }
        }
        // The feed line run as an upright: from the wire's middle down to a tuner, with radials in the ground round it.
        void UprightFeed((double x, double z) from, double u)
        {
            var (tw, th) = tuner ?? (0.6, 1.4);
            var foot = Ground(u);
            Radials(foot, 12, RadialCells);
            pieces.Add(new DipolePiece("tuner", foot.x, foot.z + th * (TunerFoot - 0.5), tw, th, 0, 3));
            Wire(new List<(double x, double z)> { from, (foot.x, foot.z + th * (TunerFoot - TunerTop)) }, 2);
        }
        void Reflector()
        {
            double reach = length / 2.0 - 0.4;
            for (int side = -ReflectorWiresEachSide; side <= ReflectorWiresEachSide; side++)
            {
                double off = side * ReflectorGapCells;
                var (near, far) = (Ground(-reach), Ground(reach));
                (double x, double z) shift = alongZ ? (off, 0) : (0, off);
                Laid((near.x + shift.x, near.z + shift.z), (far.x + shift.x, far.z + shift.z));
            }
        }
        if (extras.Reflector) Reflector();

        double half = length / 2.0;
        if (shape == DipoleShape.Vee)
        {
            var apex = Top(0);
            Mast(0, 0);
            var foot = Ground(0);
            if (extras.UprightFeed) UprightFeed(apex, InvertedLTunerStep);
            else pieces.Add(Segment("coax", apex, (foot.x, foot.z + mastCells * 0.05), CoaxCells, 1));
            foreach (double end in new[] { -half + 0.35, half - 0.35 })
            {
                var g = Ground(end);
                var line = Sagged(apex, (g.x, g.z + 0.06), 0.04);
                Wire(line, 2);
                On("insulator", insulator, line, 0.9, 3);
                pieces.Add(new DipolePiece("peg", g.x, g.z + peg.h * 0.25, peg.w, peg.h, 0, 3));
            }
            Fans(apex);
            pieces.Add(new DipolePiece("feed", apex.x, apex.z - feed.h * 0.4, feed.w, feed.h, 0, 4));
            return pieces;
        }
        double a = -half + 0.5, b = half - 0.5;
        if (shape == DipoleShape.LongWire)
        {
            // Radio 0.97.0: the tuner standing at the near end as the masts do, its footing on the ground; the wire from its feed-through
            // insulator up to the far mast's top.
            var (tw, th) = tuner ?? (0.6, 1.4);
            var near = Ground(a);
            pieces.Add(new DipolePiece("tuner", near.x, near.z + th * (TunerFoot - 0.5), tw, th, 0, 3));
            (double x, double z) feedThrough = (near.x, near.z + th * (TunerFoot - TunerTop));
            if (extras.Counterpoise)
            {
                // Three wires from the tuner's foot out along the strip, a little apart.
                for (int side = -1; side <= 1; side++)
                {
                    var end = Ground(a + CounterpoiseCells);
                    Laid(near, alongZ ? (end.x + side * ReflectorGapCells, end.z) : (end.x, end.z + side * ReflectorGapCells));
                }
            }
            Mast(b, alongZ ? 3 : 0);
            var lead = Sagged(feedThrough, Top(b), 0.15);
            Wire(lead, 2);
            On("insulator", insulator, lead, 0.96, 4);
            return pieces;
        }
        if (shape == DipoleShape.InvertedL)
        {
            // Radio 0.109.0: the tuner a step along from the near mast's foot, the wire from its feed-through to the near mast's top (the
            // upright part, drawn as it climbs beside the mast), then across with a little sag to the far mast's top.
            var (tw, th) = tuner ?? (0.6, 1.4);
            var beside = Ground(a + InvertedLTunerStep);
            pieces.Add(new DipolePiece("tuner", beside.x, beside.z + th * (TunerFoot - 0.5), tw, th, 0, 3));
            (double x, double z) feedThrough = (beside.x, beside.z + th * (TunerFoot - TunerTop));
            if (extras.Radials) Radials(beside, 24, RadialCells * 1.3);
            int order = alongZ ? 3 : 0;
            Mast(a, order);
            Mast(b, order);
            Wire(new List<(double x, double z)> { feedThrough, Top(a) }, 2);
            var across = Sagged(Top(a), Top(b), 0.12);
            Wire(across, 2);
            On("insulator", insulator, across, 0.04, 4);
            On("insulator", insulator, across, 0.96, 4);
            return pieces;
        }
        var wire = Sagged(Top(a), Top(b), shape == DipoleShape.Flat ? 0.12 : 0.08);
        var mid = Along(wire, 0.5).p;
        var centre = Ground(0);
        // Along z (east and west) the wire runs over the far mast, so the masts are drawn over it there.
        int mastOrder = alongZ ? 3 : 0;
        Mast(a, mastOrder);
        Mast(b, mastOrder);
        if (extras.UprightFeed) UprightFeed(mid, 0);
        else pieces.Add(Segment("coax", mid, centre, CoaxCells, 1));
        Wire(wire, 2);
        On("insulator", insulator, wire, 0.04, 4);
        On("insulator", insulator, wire, 0.96, 4);
        if (shape == DipoleShape.Short)
        {
            On("coil", coil, wire, 0.3, 4);
            On("coil", coil, wire, 0.7, 4);
            // Radio 0.194.0: the coils' cooler stands where the coax comes down, and a thin line of its own goes up beside it.
            if (extras.Cooler)
            {
                pieces.Add(Segment("coax", (mid.x + 0.08, mid.z), (centre.x + 0.12, centre.z), CoaxCells, 1));
                pieces.Add(new DipolePiece("cooler", centre.x + 0.22, centre.z + 0.05, CoolerCells, CoolerCells, 0, 5));
            }
            // Radio 0.167.0: four spokes round each end of the wire, just in from its insulator.
            if (extras.Hats)
            {
                foreach (double t in new[] { 0.1, 0.9 })
                {
                    var p = Along(wire, t).p;
                    foreach (double turn in new[] { 35.0, 90.0, 145.0 })
                    {
                        double c = Math.Cos(turn * Math.PI / 180) * HatCells, s = Math.Sin(turn * Math.PI / 180) * HatCells;
                        pieces.Add(Segment("wire", (p.x - c, p.z - s), (p.x + c, p.z + s), WireCells, 4));
                    }
                }
            }
        }
        Fans(mid);
        pieces.Add(new DipolePiece("feed", mid.x, mid.z - feed.h * 0.2, feed.w, feed.h, 0, 5));
        return pieces;
    }

    /// <summary>A wire from a to b hanging by <paramref name="sag"/> cells at its middle (a parabola, near enough at this size).</summary>
    public static List<(double x, double z)> Sagged((double x, double z) a, (double x, double z) b, double sag)
    {
        var points = new List<(double, double)>(SagSteps + 1);
        for (int i = 0; i <= SagSteps; i++)
        {
            double t = i / (double)SagSteps;
            points.Add((a.x + (b.x - a.x) * t, a.z + (b.z - a.z) * t - sag * 4 * t * (1 - t)));
        }
        return points;
    }

    /// <summary>The point a share t of the way along a line, and its angle there in degrees anticlockwise from east.</summary>
    public static ((double x, double z) p, double angle) Along(List<(double x, double z)> line, double t)
    {
        double total = 0;
        for (int i = 1; i < line.Count; i++) total += Dist(line[i - 1], line[i]);
        double goal = t * total, run = 0;
        for (int i = 1; i < line.Count; i++)
        {
            double d = Dist(line[i - 1], line[i]);
            if (run + d >= goal || i == line.Count - 1)
            {
                double s = d > 0 ? (goal - run) / d : 0;
                var (x0, z0) = line[i - 1];
                var (x1, z1) = line[i];
                return ((x0 + (x1 - x0) * s, z0 + (z1 - z0) * s), Math.Atan2(z1 - z0, x1 - x0) * 180 / Math.PI);
            }
            run += d;
        }
        return (line[0], 0);
    }

    static DipolePiece Segment(string part, (double x, double z) a, (double x, double z) b, double thickness, int order) =>
        new(part, (a.x + b.x) / 2, (a.z + b.z) / 2, Math.Max(Dist(a, b), 0.001), thickness, Math.Atan2(b.z - a.z, b.x - a.x) * 180 / Math.PI, order);

    static double Dist((double x, double z) a, (double x, double z) b) => Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));
}
