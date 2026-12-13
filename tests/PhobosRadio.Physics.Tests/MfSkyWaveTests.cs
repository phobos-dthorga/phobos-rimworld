using System;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The MF sky wave by ITU-R P.1147-4 (living region LR51): each term against the Recommendation's own figures, and the whole against what
/// MF does at night and by day.</summary>
public class MfSkyWaveTests
{
    [Fact]
    public void Slant_distance_is_equation_9()
    {
        Assert.Equal(200, MfSkyWave.SlantKm(0), 6);
        Assert.Equal(Math.Sqrt(1000 * 1000 + 40000), MfSkyWave.SlantKm(1000), 6);
    }

    /// <summary>k = 2π at the equator and 2π + 4.95 × 3 at 60°, held there beyond (equation 11).</summary>
    [Fact]
    public void Absorption_follows_k_and_holds_at_sixty_degrees()
    {
        Assert.Equal(2 * Math.PI, MfSkyWave.AbsorptionDb(1000, 0), 6);
        Assert.Equal(2 * Math.PI + 4.95 * 3, MfSkyWave.AbsorptionDb(1000, 60), 3);
        Assert.Equal(MfSkyWave.AbsorptionDb(1000, 60), MfSkyWave.AbsorptionDb(1000, 80), 6);
        Assert.Equal(MfSkyWave.AbsorptionDb(500, 30), MfSkyWave.AbsorptionDb(500, -30), 6);
    }

    /// <summary>Equation (8): 180/6 − 2 = 28 dB at the magnetic equator along east-west; nothing where the dip is beyond 45°.</summary>
    [Fact]
    public void Coupling_loss_is_largest_east_west_on_the_magnetic_equator()
    {
        Assert.Equal(28, MfSkyWave.CouplingLossDb(0, 0), 6);
        Assert.True(MfSkyWave.CouplingLossDb(0, 90) < MfSkyWave.CouplingLossDb(0, 0));
        Assert.Equal(0, MfSkyWave.CouplingLossDb(50, 0), 6);
        Assert.Equal(0, MfSkyWave.CouplingLossDb(-60, 10), 6);
    }

    [Fact]
    public void Dipole_dip_is_zero_at_the_equator_and_steep_toward_the_poles()
    {
        Assert.Equal(0, MfSkyWave.DipDegrees(0), 6);
        Assert.Equal(Math.Atan(2) * 180 / Math.PI, MfSkyWave.DipDegrees(45), 6);
        Assert.True(MfSkyWave.DipDegrees(-30) < -45);
    }

    /// <summary>Below 45° the sun's activity costs nothing; beyond, more with more sunspots (equations 12 and 13).</summary>
    [Fact]
    public void Solar_loss_only_beyond_forty_five_degrees()
    {
        Assert.Equal(0, MfSkyWave.SolarLossDb(1000, 40, 200), 6);
        Assert.Equal((54 - 45) / 3.0 * 1.0 * 1.0, MfSkyWave.SolarLossDb(1000, 54, 100), 6);
        Assert.True(MfSkyWave.SolarLossDb(1000, 60, 200) > MfSkyWave.SolarLossDb(1000, 60, 50));
    }

    /// <summary>Fig. 2's MF curve: nothing on a short path, 10 dB beyond 6 500 km, and between its points in between.</summary>
    [Fact]
    public void Sea_gain_runs_from_nothing_to_ten_decibels()
    {
        Assert.Equal(0, MfSkyWave.SeaGainDb(0), 6);
        Assert.Equal(10, MfSkyWave.SeaGainDb(9000), 6);
        Assert.Equal((0.5 + 1.2) / 2, MfSkyWave.SeaGainDb(375), 6);
    }

    /// <summary>Appendix 1's equations at their stated points: 12.4 dB at sunset, 9.6 dB at sunrise, none near midnight, 30 dB by day.</summary>
    [Fact]
    public void Hourly_loss_by_the_appendix_equations()
    {
        Assert.Equal(12.40, MfSkyWave.HourlyLossDb(0, -12, false), 6);
        Assert.Equal(9.6, MfSkyWave.HourlyLossDb(-11, 0, false), 6);
        Assert.Equal(0, MfSkyWave.HourlyLossDb(6, -6, false), 6);
        Assert.Equal(MfSkyWave.MiddayLossDb, MfSkyWave.HourlyLossDb(-6, 6, true), 6);
        Assert.True(MfSkyWave.HourlyLossDb(3, -9, false) < MfSkyWave.HourlyLossDb(1, -11, false), "the night deepens after sunset");
        Assert.Equal(0, MfSkyWave.HourlyLossDb(null, null, false), 6);
        Assert.Equal(MfSkyWave.MiddayLossDb, MfSkyWave.HourlyLossDb(null, null, true), 6);
    }

    /// <summary>E's form: for V = 0, Lt = 0 and no sea, polarisation or sun, E = A − 20 log p − k p/1000 (equation 1).</summary>
    [Fact]
    public void Field_is_equation_one()
    {
        double p = MfSkyWave.SlantKm(800);
        double expected = MfSkyWave.A - 20 * Math.Log10(p) - MfSkyWave.AbsorptionDb(p, 50);
        // Dip at 50° is beyond 45°, so no coupling loss; 50° costs some solar loss at sunspots 0: none.
        Assert.Equal(expected, MfSkyWave.FieldDbuV(800, 50, 50, 50, 0, false, false, 0), 6);
    }

    /// <summary>The loss turns field into isotropic loss as P.525 does: 141.97 − E + 20 log f(MHz).</summary>
    [Fact]
    public void Loss_from_field_is_the_cymomotive_conversion()
    {
        Assert.Equal(141.97 - 40 + 20 * Math.Log10(0.518), MfSkyWave.LossFromField(40, 518), 6);
    }

    /// <summary>At night 518 kHz over 800 km of sea at 50° loses about a hundred decibels, and by day thirty more; nothing under 50 km.</summary>
    [Fact]
    public void Night_carries_and_day_does_not()
    {
        double night = MfSkyWave.LossDb(518, 800, 50, 50, 50, 0, true, true, 100, 6, -6, false)!.Value;
        double day = MfSkyWave.LossDb(518, 800, 50, 50, 50, 0, true, true, 100, -6, 6, true)!.Value;
        Assert.InRange(night, 90, 115);
        Assert.Equal(MfSkyWave.MiddayLossDb, day - night, 6);
        Assert.Null(MfSkyWave.LossDb(518, 30, 50, 50, 50, 0, true, true, 100, 6, -6, false));
    }

    /// <summary>The sun rises before it sets at mid-latitudes; the long days of summer and the polar night.</summary>
    [Fact]
    public void Sun_times_by_the_appendix()
    {
        var equinox = MfSkyWave.SunTimes(80, 0, out _)!.Value;
        Assert.InRange(equinox.Rise, 5.6, 6.4);
        Assert.InRange(equinox.Set, 17.6, 18.4);
        var juneNorth = MfSkyWave.SunTimes(172, 50, out _)!.Value;
        Assert.True(juneNorth.Set - juneNorth.Rise > 15, "a June day at 50° N lasts over fifteen hours");
        Assert.Null(MfSkyWave.SunTimes(172, 80, out bool polarDay));
        Assert.True(polarDay);
        Assert.Null(MfSkyWave.SunTimes(355, 80, out bool winterDay));
        Assert.False(winterDay);
    }

    [Fact]
    public void Hours_since_wraps_round_midnight()
    {
        Assert.Equal(2, MfSkyWave.HoursSince(1, 23), 6);
        Assert.Equal(-2, MfSkyWave.HoursSince(23, 1), 6);
        Assert.Equal(0, MfSkyWave.HoursSince(18, 18), 6);
    }
}
