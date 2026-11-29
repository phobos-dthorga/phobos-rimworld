using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class SMeterTests
{
    [Theory]
    // IARU Region 1 R.1 on VHF: S9 is −93 dBm, 6 dB an S-unit.
    [InlineData(-93.0, 146.0, 9, 0, 9)]
    [InlineData(-99.0, 146.0, 8, 0, 8)]
    [InlineData(-101.0, 146.0, 7, 0, 7)]
    [InlineData(-141.0, 146.0, 1, 0, 1)]
    [InlineData(-150.0, 146.0, 0, 0, 0)]
    [InlineData(-83.0, 146.0, 9, 10, 9)]
    [InlineData(-73.0, 146.0, 9, 20, 10)]
    [InlineData(-33.0, 146.0, 9, 60, 12)]
    [InlineData(0.0, 146.0, 9, 90, 12)]
    // On HF S9 is −73 dBm.
    [InlineData(-73.0, 7.1, 9, 0, 9)]
    [InlineData(-97.0, 7.1, 5, 0, 5)]
    [InlineData(-52.0, 14.2, 9, 20, 10)]
    public void ReadsOnTheIaruScale(double dbm, double mhz, int units, int overDb, int lit)
    {
        SReading reading = SMeter.Read(dbm, mhz);
        Assert.Equal(units, reading.Units);
        Assert.Equal(overDb, reading.OverDb);
        Assert.Equal(lit, reading.Lit);
    }

    [Fact]
    public void ThirtyMegahertzIsVhf()
    {
        Assert.Equal(SMeter.S9VhfDbm, SMeter.S9Dbm(30.0));
        Assert.Equal(SMeter.S9HfDbm, SMeter.S9Dbm(29.7));
    }

    [Fact]
    public void NoSignalReadsNothing()
    {
        Assert.Equal(0, SMeter.Read(double.NegativeInfinity, 146.0).Lit);
        Assert.Equal(0, SMeter.Read(double.NaN, 146.0).Units);
    }

    [Fact]
    public void AReportsStrengthIsTheMetersSUnits()
    {
        Assert.Equal(7, SMeter.ReportStrength(SMeter.Read(-101.0, 146.0)));
        Assert.Equal(9, SMeter.ReportStrength(SMeter.Read(-53.0, 146.0)));
        Assert.Equal(1, SMeter.ReportStrength(SMeter.Read(-160.0, 146.0)));
        Assert.Equal(5, SMeter.ReportStrength(SMeter.Read(-97.0, 7.1)));
    }

    [Fact]
    public void PlainWordsRiseWithTheReading()
    {
        Assert.Equal(0, SMeter.PlainStrength(SMeter.Read(-141.0, 146.0)));
        Assert.Equal(2, SMeter.PlainStrength(SMeter.Read(-117.0, 146.0)));
        Assert.Equal(4, SMeter.PlainStrength(SMeter.Read(-80.0, 146.0)));
    }
}
