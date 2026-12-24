using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The over-the-horizon radar's sum (docs/development/radio-over-the-horizon.md, OH1), run on the shipped HF tables: the record's own tables are its tests.</summary>
public class OverHorizonRuleTests
{
    [Fact]
    public void AResidentialPlaceStandsAboutTwentyDbOverAQuietOne()
    {
        // P.372 at 10 MHz: residential 72.5 − 27.7 = 44.8 dB over kT₀; quiet rural 53.6 − 28.6 = 25.0 dB.
        Assert.Equal(-159.2, OverHorizonRule.ResidentialNoiseDbwPerHz(10.0), 6);
        double quiet = 53.6 - 28.6 + OverHorizonRule.ReferenceNoiseDbwPerHz;
        Assert.Equal(19.8, OverHorizonRule.PowerSumDb(quiet, OverHorizonRule.ResidentialNoiseDbwPerHz(10.0)) - quiet, 1);
    }

    [Fact]
    public void TwoEqualNoisesStandThreeDbOverEither() => Assert.Equal(-160.99, OverHorizonRule.PowerSumDb(-164.0, -164.0), 2);

    [Fact]
    public void TheTownCountsLittleWhereTheSkyIsLoud()
    {
        // At night on the low bands the sky's own noise can stand 30 dB over the town's: the town then adds under a tenth of a dB.
        double town = OverHorizonRule.ResidentialNoiseDbwPerHz(4.0);
        Assert.True(OverHorizonRule.PowerSumDb(town + 30.0, town) - (town + 30.0) < 0.01);
    }

    static readonly Lazy<HfTable> table = new(() =>
    {
        DirectoryInfo? at = new(AppContext.BaseDirectory);
        while (at != null && !Directory.Exists(Path.Combine(at.FullName, "mods", "PhobosRadioFramework"))) at = at.Parent;
        return HfTable.Read(File.ReadAllBytes(Path.Combine(at!.FullName, "mods", "PhobosRadioFramework", "Common", "Data", "HF", "hf-propagation.bin")));
    });

    static readonly Lazy<XElement> rules = new(() => ShippedDefs.Load("OverHorizon", "Defs", "OverHorizonRules.xml").Elements().Single());

    static double Figure(string name) => ShippedDefs.Figure(rules.Value, name);

    static OverHorizonFigures Set => new(Figure("powerDbw"), Figure("sendDbi"), Figure("receiveDbi"), Figure("dwellSeconds"), Figure("lossDb"), Figure("wantedDb"));

    /// <summary>The share of a year's hours a target is followed at this distance.</summary>
    static double Share(double squareMetres, double km, double sunspots, double latitude = 40)
    {
        int followed = 0;
        for (int month = 0; month < 12; month++)
            for (int hour = 0; hour < 24; hour++)
                if (OverHorizonRule.Look(table.Value, Set, (month + 0.5) / 12, sunspots, latitude, km, hour).Follows(squareMetres)) followed++;
        return followed / 288.0;
    }

    [Theory]
    // The record's table at 40 degrees with a middling sun.
    [InlineData(100, 500, 50, 1.00)]
    [InlineData(100, 1000, 50, 0.93)]
    [InlineData(100, 2000, 50, 0.40)]
    [InlineData(20, 500, 50, 0.97)]
    [InlineData(20, 1000, 50, 0.38)]
    [InlineData(1, 500, 50, 0.29)]
    [InlineData(100, 2000, 150, 0.76)]
    public void ItSeesWhatTheRecordSays(double squareMetres, double km, double sunspots, double share) =>
        Assert.InRange(Share(squareMetres, km, sunspots), share - 0.04, share + 0.04);

    [Fact]
    public void AQuietSunMakesItShortSighted() => Assert.True(Share(100, 2000, 10) < Share(100, 2000, 150) / 2);

    [Fact]
    public void NearIsBetterThanFarAndBigThanSmall()
    {
        Assert.True(Share(100, 1000, 50) > Share(100, 2500, 50));
        Assert.True(Share(20, 1000, 50) < Share(100, 1000, 50));
    }

    [Fact]
    public void TheSumIsTheHandbooksOwn()
    {
        // 4 pi / wavelength squared at 10 MHz (30 m): 4 pi / 898.8 = 0.01398, which is -18.5 dB.
        Assert.Equal(-18.5, OverHorizonRule.SquareMetreDb(10), 1);
        // The sky's loss counts twice, everything else once.
        var set = new OverHorizonFigures(52, 21, 32, 20, 10, 13);
        double at = OverHorizonRule.MarginDb(set, 10, 110, -155);
        Assert.Equal(2.0, at - OverHorizonRule.MarginDb(set, 10, 111, -155), 6);
        Assert.Equal(52 + 21 + 32 + 13.01 - 18.55 - 220 - 10 + 155 - 13, at, 1);
    }

    [Fact]
    public void ItLooksOnlyIntoItsQuarterAndNeverClose()
    {
        bool In(double km, double bearing, double facing) => OverHorizonRule.InView(km, bearing, facing, 90, 500, 3000);
        Assert.True(In(1000, 10, 45));
        Assert.True(In(1000, 350, 0));
        Assert.True(In(1000, 44, 0));
        Assert.False(In(1000, 46, 0));
        Assert.False(In(1000, 180, 0));
        Assert.False(In(499, 0, 0));
        Assert.False(In(3001, 0, 0));
        Assert.Equal(-20, OverHorizonRule.Off(350, 10));
        Assert.Equal(20, OverHorizonRule.Off(10, 350));
    }

    [Fact]
    public void LessElectricityIsLessPowerUntilThereIsTooLittle()
    {
        Assert.Null(OverHorizonRule.PowerLossDb(999, 1000, 3600));
        Assert.Equal(0.0, OverHorizonRule.PowerLossDb(3600, 1000, 3600));
        Assert.Equal(0.0, OverHorizonRule.PowerLossDb(9000, 1000, 3600));
        Assert.Equal(3.01, OverHorizonRule.PowerLossDb(1800, 1000, 3600)!.Value, 2);
        Assert.Equal(4.77, OverHorizonRule.PowerLossDb(1200, 1000, 3600)!.Value, 2);
    }

    [Fact]
    public void ARaidIsFollowedFromItsFirstSightToItsLast()
    {
        // Seen at 20, 19, 18, lost, seen at 15 to 11, then it is too near.
        OverHorizonWatch watch = OverHorizonRule.Follow(24, hour => hour is <= 20 and >= 18 or <= 15 and >= 11);
        Assert.Equal(new OverHorizonWatch(20, 11, 2 + 11), watch);
        Assert.True(watch.Ever);
        Assert.False(OverHorizonRule.Follow(24, _ => false).Ever);
        // At the landing itself it is no warning.
        Assert.False(OverHorizonRule.Follow(24, hour => hour == 0).Ever);
    }

    /// <summary>The record's finding on where to put it: beside home the first sight is a day ahead and the last half a day; far behind home it is followed almost to the door.</summary>
    [Fact]
    public void BehindHomeItSeesThemAlmostToTheDoor()
    {
        (double First, double Last) Mean(double behindKm)
        {
            double first = 0, last = 0;
            int warned = 0;
            for (int month = 0; month < 12; month++)
                for (int landing = 0; landing < 24; landing++)
                {
                    OverHorizonWatch watch = OverHorizonRule.Follow(24, hour =>
                    {
                        double km = hour * 45 + behindKm;
                        return km is >= 500 and <= 3000 && OverHorizonRule.Look(table.Value, Set, (month + 0.5) / 12, 50, 40, km, ((landing - hour) % 24 + 24) % 24).Follows(20);
                    });
                    if (!watch.Ever) continue;
                    warned++;
                    first += watch.FirstHour;
                    last += watch.LastHour;
                }
            Assert.True(warned > 270);
            return (first / warned, last / warned);
        }
        var beside = Mean(0);
        var behind = Mean(510);
        Assert.InRange(beside.First, 20, 24);
        Assert.InRange(beside.Last, 11, 14);
        Assert.InRange(behind.First, 12, 18);
        Assert.InRange(behind.Last, 0, 2);
    }

    [Theory]
    [InlineData(0, "000°")]
    [InlineData(45, "045°")]
    [InlineData(-45, "315°")]
    [InlineData(359.6, "000°")]
    [InlineData(360, "000°")]
    [InlineData(405, "045°")]
    public void ABearingIsAlwaysThreeFigures(double degrees, string words) => Assert.Equal(words, OverHorizonRule.BearingWords(degrees));
}
