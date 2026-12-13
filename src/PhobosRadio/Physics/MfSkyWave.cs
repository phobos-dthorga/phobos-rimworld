using System;

namespace Phobos.Radio.Physics;

/// <summary>
/// The sky wave on MF, below VOACAP's range (Radio 0.457.0; docs/development/living-region.md, LR51, the owner's card of 13 Dec 2026: "Model
/// the night sky wave"): ITU-R Recommendation P.1147-4 (08/2007, in force), "Prediction of sky-wave field strength at frequencies between
/// about 150 and 1 700 kHz", for path lengths of 50 to 12 000 km. Its equation (1), for a cymomotive force of 300 V (V = 0):
/// <c>E = GS − Lp + A − 20 log p − La − Lt − Lr</c>, the annual median field strength in dB(µV/m), turned into a basic transmission loss
/// between isotropic antennas so the link sum adds each antenna's own gain toward the sky, as it does to VOACAP's.
/// <para>Where the game has no data the Recommendation asks for, these simplifications are the agent's [A], labelled in the record:
/// a RimWorld planet has no magnetic field, so <b>the geographic latitude stands in for the geomagnetic</b> and the magnetic dip is the
/// dipole's (tan I = 2 tan Φ); the hourly loss is <b>Appendix 1's equations</b>, which the Recommendation calls equivalent to its Fig. 3
/// within 0.5 dB (read against the drawn curves they differ by up to 4 dB an hour before sunset); midday takes §2.7's limit of 30 dB; the
/// times are taken at the path's midpoint, as §2.7 says for paths under 2 000 km, for any length; a path is never split into halves for its
/// absorption (§2.6 asks it beyond 3 000 km); A is 107, the MF value, as Region 3's exception is Earth's own. Nothing here rolls: it is the
/// median, every night alike (the shared rule: honest data, not dice).</para>
/// <para>Cost: a few dozen floating-point operations per path; the caller keeps the answer for a game hour, as for VOACAP's paths.</para>
/// </summary>
public static class MfSkyWave
{
    /// <summary>The top of P.1147's range, in MHz ("about 1 700 kHz"): above it the HF tables answer.</summary>
    public const double TopMHz = 1.7;

    /// <summary>Its shortest path, in km: below it the sky wave is not predicted, and the ground wave carries the link.</summary>
    public const double ShortestKm = 50;

    /// <summary>The height it turns back at, in km: the E layer, as equation (9)'s 40 000 (2h = 200 km) stands for (the agent's reading).</summary>
    public const double LayerKm = 100;

    /// <summary>A, the MF constant (§2.4; P.1147-4).</summary>
    public const double A = 107.0;

    /// <summary>The hourly loss factor's limit near midday, in dB (§2.7).</summary>
    public const double MiddayLossDb = 30.0;

    /// <summary>
    /// The basic transmission loss between isotropic antennas, in dB, of an MF sky wave of <paramref name="kHz"/> over <paramref name="km"/> of
    /// ground; null under <see cref="ShortestKm"/>. <paramref name="midLatitude"/> is the path's midpoint, in degrees north; <paramref name="latA"/>
    /// and <paramref name="latB"/> the two ends', for their magnetic dip; <paramref name="bearingFromEastWest"/> the path's bearing from east-west, in
    /// degrees; <paramref name="seaA"/> and <paramref name="seaB"/> whether each end is on the sea or its coast; <paramref name="sunspots"/> the
    /// smoothed sunspot number; <paramref name="hoursAfterSunset"/> and <paramref name="hoursAfterSunrise"/> the midpoint's hours since its sunset
    /// and sunrise (negative before them), or null where the sun neither rises nor sets that day; <paramref name="sunUp"/> whether it is day there.
    /// </summary>
    public static double? LossDb(double kHz, double km, double midLatitude, double latA, double latB, double bearingFromEastWest, bool seaA,
        bool seaB, double sunspots, double? hoursAfterSunset, double? hoursAfterSunrise, bool sunUp)
    {
        if (km < ShortestKm) return null;
        double e = FieldDbuV(km, midLatitude, latA, latB, bearingFromEastWest, seaA, seaB, sunspots)
            - HourlyLossDb(hoursAfterSunset, hoursAfterSunrise, sunUp);
        return LossFromField(e, kHz);
    }

    /// <summary>The annual median night-time field strength six hours after sunset, in dB(µV/m), for a cymomotive force of 300 V: equation (1)
    /// with Lt = 0.</summary>
    public static double FieldDbuV(double km, double midLatitude, double latA, double latB, double bearingFromEastWest, bool seaA, bool seaB,
        double sunspots)
    {
        double p = SlantKm(km);
        double gs = (seaA ? SeaGainDb(km) : 0) + (seaB ? SeaGainDb(km) : 0);
        double lp = CouplingLossDb(DipDegrees(latA), bearingFromEastWest) + CouplingLossDb(DipDegrees(latB), bearingFromEastWest);
        return gs - lp + A - 20 * Math.Log10(p) - AbsorptionDb(p, midLatitude) - SolarLossDb(p, midLatitude, sunspots);
    }

    /// <summary>The slant distance, in km: equation (9), p = (d² + 40 000)^½, for paths of any length.</summary>
    public static double SlantKm(double km) => Math.Sqrt(km * km + 40000.0);

    /// <summary>La, the absorption loss, in dB: equations (10) and (11), k p / 1000 with k = 2π + 4.95 tan² Φ, Φ held within ±60°.</summary>
    public static double AbsorptionDb(double slantKm, double latitude)
    {
        double phi = Math.Clamp(latitude, -60, 60) * Math.PI / 180;
        double tan = Math.Tan(phi);
        return (2 * Math.PI + 4.95 * tan * tan) * slantKm / 1000.0;
    }

    /// <summary>Lr, the loss from the sun's activity, in dB: equations (12) and (13) at MF, b (R/100)(p/1000) with b = (|Φ| − 45)/3 beyond 45°,
    /// else none (Europe's b = 1 is Earth's own, and left out).</summary>
    public static double SolarLossDb(double slantKm, double latitude, double sunspots)
    {
        double b = (Math.Abs(latitude) - 45) / 3;
        return b <= 0 ? 0 : b * Math.Max(0, sunspots) / 100.0 * slantKm / 1000.0;
    }

    /// <summary>The magnetic dip of a dipole field at a latitude, in degrees: tan I = 2 tan Φ (the agent's stand-in for a planet with no field).</summary>
    public static double DipDegrees(double latitude) => Math.Atan(2 * Math.Tan(Math.Clamp(latitude, -89.9, 89.9) * Math.PI / 180)) * 180 / Math.PI;

    /// <summary>Lp, the excess polarisation coupling loss at one end, in dB: equation (8) at MF, 180 (36 + θ² + I²)^−½ − 2 for |I| ≤ 45°,
    /// else none; θ is the path's bearing from east-west, held within ±90°.</summary>
    public static double CouplingLossDb(double dipDegrees, double bearingFromEastWest)
    {
        double i = Math.Abs(dipDegrees);
        if (i > 45) return 0;
        double theta = Math.Clamp(Math.Abs(bearingFromEastWest), 0, 90);
        return Math.Max(0, 180 / Math.Sqrt(36 + theta * theta + i * i) - 2);
    }

    // Fig. 2's MF curve (A), the sea gain G0 against distance, as digitised from the Recommendation's vector drawing on 13 Dec 2026 (the
    // research agent's reading, its end of 10 dB beyond 6 500 km matching the text).
    static readonly double[] SeaKm = { 0, 250, 500, 750, 1000, 1250, 1500, 1750, 2000, 2250, 2500, 2750, 3000, 3250, 3500, 3750, 4000, 4250, 4500,
        4750, 5000, 5250, 5500, 5750, 6000, 6250, 6500 };
    static readonly double[] SeaDb = { 0.0, 0.5, 1.2, 2.0, 3.0, 4.2, 5.6, 7.3, 8.4, 7.0, 4.7, 4.4, 5.3, 6.7, 8.0, 9.2, 9.6, 9.1, 7.2, 6.1, 6.6,
        7.8, 8.6, 9.2, 9.6, 9.9, 10.0 };

    /// <summary>G0, the sea gain of one end on the coast with no land beyond, in dB (Fig. 2, MF): the terminal is taken right on the sea, so
    /// equation (3)'s corrections c1 and c2 for land between are none [A].</summary>
    public static double SeaGainDb(double km)
    {
        if (km >= SeaKm[SeaKm.Length - 1]) return SeaDb[SeaDb.Length - 1];
        int i = Math.Max(0, Array.FindLastIndex(SeaKm, d => d <= km));
        double t = (km - SeaKm[i]) / (SeaKm[i + 1] - SeaKm[i]);
        return SeaDb[i] + t * (SeaDb[i + 1] - SeaDb[i]);
    }

    /// <summary>
    /// Lt, the hourly loss factor, in dB (§2.7, by Appendix 1's equations): after sunset (−1 to 4 hours) 12.40 − 9.248 t + 2.892 t² − 0.3343 t³;
    /// about sunrise (−3 to 1 hours) 9.6 + 12.2 t + 5.62 t² + 0.86 t³; between them, near midnight, none; by day the limit of 30 dB. Where the
    /// sun neither rises nor sets, polar night is night and polar day is day (§2.7 says not to work it out there; the agent's reading).
    /// </summary>
    public static double HourlyLossDb(double? hoursAfterSunset, double? hoursAfterSunrise, bool sunUp)
    {
        if (hoursAfterSunset is not { } set || hoursAfterSunrise is not { } rise) return sunUp ? MiddayLossDb : 0;
        if (set > -1 && set < 4) return Math.Min(MiddayLossDb, Math.Max(0, 12.40 - 9.248 * set + 2.892 * set * set - 0.3343 * set * set * set));
        if (rise > -3 && rise < 1) return Math.Min(MiddayLossDb, Math.Max(0, 9.6 + 12.2 * rise + 5.62 * rise * rise + 0.86 * rise * rise * rise));
        return sunUp ? MiddayLossDb : 0;
    }

    /// <summary>
    /// The field strength's basic transmission loss between isotropic antennas, in dB, for a cymomotive force of 300 V: that is a short monopole
    /// over perfect ground radiating 1 kW, whose horizon gain is 3 (4.77 dBi), so 34.77 dBW e.i.r.p.; an isotropic antenna there receives
    /// E − 20 log f(MHz) − 107.2 dBW (ITU-R P.525's relation). So Lb = 141.97 − E + 20 log f(MHz). [The agent's derivation: P.1147 gives no
    /// conversion, and E is defined for a loop at ground level, here taken as an isotropic aperture.]
    /// </summary>
    public static double LossFromField(double fieldDbuV, double kHz) => 141.97 - fieldDbuV + 20 * Math.Log10(kHz / 1000.0);

    /// <summary>
    /// The local times of sunrise and sunset, in hours of local mean time, on a day of the year (1 January = 1) at a latitude, by P.1147-4's
    /// Appendix 1 §2 (accurate to about two minutes within 65° of the equator), or null where the sun does not rise or set that day; then
    /// <paramref name="polarDay"/> says whether it stays up.
    /// </summary>
    public static (double Rise, double Set)? SunTimes(int dayOfYear, double latitude, out bool polarDay)
    {
        polarDay = false;
        double? rise = SunEvent(dayOfYear, latitude, 6.0, true, out bool upRise);
        double? set = SunEvent(dayOfYear, latitude, 18.0, false, out bool upSet);
        if (rise is { } r && set is { } s) return (r, s);
        polarDay = upRise || upSet;
        return null;
    }

    static double? SunEvent(int dayOfYear, double latitude, double approximate, bool rising, out bool alwaysUp)
    {
        const double Deg = Math.PI / 180;
        alwaysUp = false;
        double y = dayOfYear + approximate / 24.0;
        double m = 0.985600 * y - 3.289;
        double l = Wrap(m + 1.916 * Math.Sin(m * Deg) + 0.020 * Math.Sin(2 * m * Deg) + 282.634);
        double ra = Wrap(Math.Atan2(0.91746 * Math.Sin(l * Deg), Math.Cos(l * Deg)) / Deg);
        double sinS = 0.39782 * Math.Sin(l * Deg), cosS = Math.Sqrt(1 - sinS * sinS);
        double x = (Math.Cos(90.8333 * Deg) - sinS * Math.Sin(latitude * Deg)) / (cosS * Math.Cos(latitude * Deg));
        if (x < -1) { alwaysUp = true; return null; }
        if (x > 1) return null;
        double h = Math.Acos(x) / Deg;
        if (rising) h = 360 - h;
        double s = h / 15 + ra / 15 - 0.065710 * y - 6.622;
        return ((s % 24) + 24) % 24;
    }

    static double Wrap(double degrees) => ((degrees % 360) + 360) % 360;

    /// <summary>The signed hours from <paramref name="eventHour"/> to <paramref name="hour"/>, in (−12, 12].</summary>
    public static double HoursSince(double hour, double eventHour)
    {
        double d = (hour - eventHour) % 24;
        if (d <= -12) d += 24;
        if (d > 12) d -= 24;
        return d;
    }
}
