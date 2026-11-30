using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>Where a dipole's parts go (Radio 0.64.0): masts, wire and parts by shape, and turned with the building.</summary>
public class DipoleLayoutTests
{
    static readonly (double, double) Small = (0.3, 0.3);

    static System.Collections.Generic.List<DipolePiece> Lay(DipoleShape shape, bool alongZ = false, int length = 11, double mast = 4.5) =>
        DipoleLayout.Pieces(shape, length, mast, 1.5, DipoleLayout.Foot, alongZ, Small, Small, Small, Small);

    [Fact]
    public void AFanDipoleHangsAWireEachWayForEachExtraBandFromItsFeed()
    {
        // Radio 0.88.0: a 40 m dipole 21 cells long with 20 m, 15 m and 10 m fans (about 10.5, 7 and 5.2 cells).
        var plain = DipoleLayout.Pieces(DipoleShape.Flat, 21, 4.5, 1.5, DipoleLayout.Foot, false, Small, Small, Small, Small);
        var fanned = DipoleLayout.Pieces(DipoleShape.Flat, 21, 4.5, 1.5, DipoleLayout.Foot, false, Small, Small, Small, Small,
            new[] { 10.5, 7.0, 5.2 });
        Assert.Equal(plain.Count(p => p.Part == "insulator") + 6, fanned.Count(p => p.Part == "insulator"));
        Assert.True(fanned.Count(p => p.Part == "wire") > plain.Count(p => p.Part == "wire"));
        // No fan reaches past the dipole's own ends.
        Assert.All(fanned.Where(p => p.Part == "insulator"), p => Assert.InRange(p.X, -10.5, 10.5));
    }

    [Fact]
    public void AFlatDipoleHasAMastAtEachEndAndItsFeedInTheMiddle()
    {
        var pieces = Lay(DipoleShape.Flat);
        var masts = pieces.Where(p => p.Part == "mast").Select(p => p.X).OrderBy(x => x).ToList();
        Assert.Equal(new[] { -5.0, 5.0 }, masts);
        Assert.Equal(0, pieces.Single(p => p.Part == "feed").X, 3);
        Assert.Equal(2, pieces.Count(p => p.Part == "insulator"));
        Assert.DoesNotContain(pieces, p => p.Part == "coil" || p.Part == "peg");
    }

    [Fact]
    public void TheWireHangsFromTheMastTops()
    {
        var pieces = Lay(DipoleShape.Flat);
        double top = 4.5 * DipoleLayout.Foot - 4.5 * 0.03;
        var wires = pieces.Where(p => p.Part == "wire").ToList();
        Assert.All(wires, w => Assert.InRange(w.Z, top - 0.2, top));
        Assert.True(wires.Sum(w => w.Width) >= 10);
    }

    [Fact]
    public void AnInvertedVeeHasOneMastAndAPegAtEachEnd()
    {
        var pieces = Lay(DipoleShape.Vee, length: 7);
        Assert.Equal(0, pieces.Single(p => p.Part == "mast").X, 3);
        var pegs = pieces.Where(p => p.Part == "peg").Select(p => p.X).OrderBy(x => x).ToList();
        Assert.Equal(new[] { -3.15, 3.15 }, pegs.Select(x => System.Math.Round(x, 2)));
    }

    [Fact]
    public void AShortenedDipoleCarriesACoilInEachLeg() =>
        Assert.Equal(2, Lay(DipoleShape.Short, length: 4).Count(p => p.Part == "coil"));

    [Fact]
    public void TurnedEastTheStripRunsUpAndTheMastsStillStandUpright()
    {
        var pieces = Lay(DipoleShape.Flat, alongZ: true);
        var masts = pieces.Where(p => p.Part == "mast").ToList();
        Assert.All(masts, m => Assert.Equal(0, m.X, 3));
        Assert.All(masts, m => Assert.Equal(0, m.AngleDegrees, 3));
        Assert.True(masts.Max(m => m.Order) > pieces.Where(p => p.Part == "wire").Max(w => w.Order));
    }

    [Fact]
    public void AnInvertedLHasAMastAtEachEndItsTunerBesideTheNearOneAndAWireUpThenAcross()
    {
        // Radio 0.109.0: the wire climbs from the tuner's feed-through to the near mast's top, then runs across to the far one.
        var pieces = DipoleLayout.Pieces(DipoleShape.InvertedL, 30, 4.5, 1.5, DipoleLayout.Foot, false, Small, Small, Small, Small,
            tuner: (0.6, 1.4));
        var masts = pieces.Where(p => p.Part == "mast").Select(p => p.X).OrderBy(x => x).ToList();
        Assert.Equal(new[] { -14.5, 14.5 }, masts);
        var tuner = pieces.Single(p => p.Part == "tuner");
        Assert.Equal(-14.5 + DipoleLayout.InvertedLTunerStep, tuner.X, 3);
        double top = 4.5 * DipoleLayout.Foot - 4.5 * 0.03;
        var wires = pieces.Where(p => p.Part == "wire").ToList();
        // The upright part: steep, from low by the tuner to the near mast's top.
        Assert.Contains(wires, w => System.Math.Abs(w.AngleDegrees) > 60 && w.X < -13);
        Assert.True(wires.Where(w => System.Math.Abs(w.AngleDegrees) < 10).Sum(w => w.Width) >= 28);
        Assert.All(wires.Where(w => System.Math.Abs(w.AngleDegrees) < 10), w => Assert.InRange(w.Z, top - 0.2, top));
        Assert.DoesNotContain(pieces, p => p.Part is "feed" or "coax" or "coil" or "peg");
    }

    [Fact]
    public void ATallerMastLiftsTheWire()
    {
        double low = Lay(DipoleShape.Flat).Where(p => p.Part == "wire").Max(w => w.Z);
        double high = Lay(DipoleShape.Flat, mast: 8).Where(p => p.Part == "wire").Max(w => w.Z);
        Assert.True(high > low + 2);
    }
}
