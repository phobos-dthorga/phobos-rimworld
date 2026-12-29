using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// The authored figures of <see cref="FindingRule"/>, each in decibels or metres. Every one is a gameplay choice for the owner to revise
/// (docs/development/submarine-finding-and-depth.md, "Who chose what"); none is a published figure of a real sea, set or boat.
/// </summary>
public sealed class FindingFigures
{
    /// <summary>The sea's own noise in a flat calm, with no ship near (authored).</summary>
    public double calmSeaDb = 60;
    /// <summary>What each metre of wave height adds to it: the sea grows louder with the wind and the waves (authored; the effect, DOSITS citing Wenz, 1962).</summary>
    public double perWaveMetreDb = 6;
    /// <summary>What heavy rain adds at its heaviest (authored; DOSITS gives up to 35 dB in heavy rain, and this is kept well below that, as rain here is a tile's share).</summary>
    public double heavyRainDb = 15;
    /// <summary>The sea's noise under ice: the ice cracking (authored; the effect from Kinda and others, 2015, unverified).</summary>
    public double iceCrackingDb = 70;
    /// <summary>What each degree below freezing adds to the ice's cracking (authored).</summary>
    public double iceCrackingPerDegreeDb = 0.3;
    /// <summary>The layer's depth in a flat calm, out of its cold season (authored).</summary>
    public double layerCalmMetres = 30;
    /// <summary>What each metre of wave height adds to the layer's depth (authored).</summary>
    public double layerPerWaveMetre = 10;
    /// <summary>What its cold season adds to the layer's depth (authored).</summary>
    public double layerColdSeasonMetres = 30;
    /// <summary>The deepest a layer goes (authored).</summary>
    public double layerMostMetres = 150;
    /// <summary>What a listener on one side of the layer loses hearing a vessel on the other (authored; the effect from FAS, "Deep water acoustics").</summary>
    public double layerLossDb = 15;
    /// <summary>How a vessel's noise rises with speed: this many dB for each tenfold of speed (authored: 60, so half speed is 18 dB quieter).</summary>
    public double speedLawDb = 60;
    /// <summary>The slowest share of best speed the law reads: below it, a vessel under way makes its creep noise (authored).</summary>
    public double creepShare = 0.1;
    /// <summary>What rigging for quiet takes off (authored).</summary>
    public double quietDropDb = 15;
    /// <summary>What lying on the bottom, engines stopped, takes off (authored).</summary>
    public double settledDropDb = 12;
    /// <summary>How much louder a vessel is to listeners whose side knows her sound (authored; Framework 0.997.0, SO19 of docs/development/strategic-submarine-order.md): twice as far
    /// off while the sound spreads like a sphere, four times beyond the water's depth.</summary>
    public double knownSoundDb = 6;
    /// <summary>A listener's threshold with an unskilled ear at it (authored).</summary>
    public double thresholdDb = 14;
    /// <summary>What each level of the listener's skill takes off the threshold (authored).</summary>
    public double thresholdPerSkillDb = 0.3;
    /// <summary>The bearing's error with an unskilled ear, in degrees (authored).</summary>
    public double bearingErrorDegrees = 12;
    /// <summary>What each level of skill takes off the bearing's error, in degrees (authored).</summary>
    public double bearingErrorPerSkill = 0.5;
    /// <summary>The narrowest a bearing's error goes, in degrees (authored).</summary>
    public double bearingErrorLeast = 2;
    /// <summary>Stefan's law's coefficient: metres of ice for each square root of a degree-day below freezing (authored, near the 3 cm often given for
    /// sea ice; no source opened). 0.034 grows 1 m in about 865 degree-days, 3 m in a long polar winter.</summary>
    public double iceMetresPerRootDegreeDay = 0.034;
    /// <summary>The longest run of cold days ice is summed over, so ice that never thaws stops growing (authored: a year).</summary>
    public int iceLongestDays = 360;
    /// <summary>A launch's noise for one look, in dB, the loudest moment (authored; SF16).</summary>
    public double launchDb = 180;
    /// <summary>A ping's, heard much further than it finds (authored).</summary>
    public double pingDb = 170;
    /// <summary>A hull breaking up through ice (authored).</summary>
    public double breakingIceDb = 160;
    /// <summary>Blowing the ballast tanks to come up at once (authored).</summary>
    public double blowingBallastDb = 155;
    /// <summary>A hull breaking up on its way down, the loudest of all (authored; LS3, Framework 0.880.0).</summary>
    public double breakingUpDb = 190;
    /// <summary>What the same sound's figure in air gains when it is given in water, in dB: 26 for the two references (20 micropascals in air, 1 in water) and
    /// 35.5 for water's density and speed of sound (DOSITS, "How does sound in air differ from sound in water?"). Not a figure to tune.</summary>
    public double airToWaterDb = 61.5;
    /// <summary>The shallowest two bearings may cross at and still make a place, in degrees (direction finding's own figure, Radio 0.262.0; SF13).</summary>
    public double fixMinCrossDegrees = 30;

    public static readonly FindingFigures Default = new();
}

/// <summary>A moment loud enough to stand out for one look (SF16). Never saved.</summary>
public enum LoudMoment
{
    Launch,
    Ping,
    BreakingIce,
    BlowingBallast,
    /// <summary>A lost hull giving way on its way down (LS3).</summary>
    BreakingUp,
}

/// <summary>How a vessel came to be found. Never saved.</summary>
public enum FoundBy
{
    /// <summary>Eyes that watched until they were sure (SF9's exposure): nothing the crew could notice.</summary>
    Sight,
    /// <summary>Someone in plain view watched it go down, and the crew saw them watching.</summary>
    SeenGoingDown,
    /// <summary>A hit, which shows where it is.</summary>
    Hit,
    /// <summary>A listener that only listens: silent, so the crew never knows.</summary>
    Heard,
    /// <summary>Another's ping found it, and the crew heard the ping.</summary>
    Pinged,
    /// <summary>Its own ping gave it away.</summary>
    OwnPing,
    /// <summary>A tool or a test says so outright.</summary>
    Told,
}

/// <summary>
/// Finding a vessel by sums, game-free (Framework 0.729.0; SF4, SF8, SF10, SF11, SF15, SF16 and SF19's flow law of
/// docs/development/submarine-finding-and-depth.md). The passive sonar equation in decibels:
/// <c>signal excess = source level − transmission loss − (noise − array gain) − detection threshold</c>, and a vessel is heard while the
/// excess is above 0. The active form, with an echo, is on DOSITS's page on the detection threshold, which says passive sonar uses a slightly
/// different version; this form drops the echo and adds the listener's array gain [our inference]. Nothing is rolled: the same sea, vessel
/// and listener give the same answer, and the player can see every term. Nothing here names a submarine: a surface ship is a vessel at 0 m.
/// </summary>
/// <remarks>
/// For the next game: a caller needs ranges and depths in metres, a source level and a listener's gain in dB, and a sea's wave height, rain
/// and ice. RimWorld reads them from <c>SeaRule</c>, the tile's weather and biome, and the vessel's own Def.
/// </remarks>
public static class FindingRule
{
    /// <summary>Whether a vessel's own crew would know it had been found this way (SF14, the owner's answers to sf-crew-knows and sf-map-told):
    /// a hull seen going down, a hit, a ping (another's, heard aboard, or its own, which gives it away) or a hand on the scales; never quiet eyes
    /// that build up a sighting or a listener who only listens.</summary>
    public static bool CrewKnows(FoundBy way) => way is FoundBy.SeenGoingDown or FoundBy.Hit or FoundBy.Pinged or FoundBy.OwnPing or FoundBy.Told;

    /// <summary>Levels in dB added as powers, not as numbers: two equal sources are 3 dB louder than one. None: silence (negative infinity).</summary>
    public static double AddPowers(IEnumerable<double> levels)
    {
        double sum = 0;
        foreach (double level in levels)
        {
            if (!double.IsNegativeInfinity(level) && !double.IsNaN(level)) sum += Math.Pow(10, level / 10);
        }
        return sum <= 0 ? double.NegativeInfinity : 10 * Math.Log10(sum);
    }

    public static double AddPowers(double a, double b) => AddPowers(new[] { a, b });

    /// <summary>The loss to spreading over a range, in dB: like a sphere out to the water's depth (20 log r), then like a cylinder beyond
    /// (10 log r), as DOSITS and the University of Washington's Ocean 285 give it, a rough approximation that ignores refraction and the bottom.
    /// No depth known: a sphere all the way. Within a metre: none.</summary>
    public static double SpreadingLoss(double rangeMetres, double waterDepthMetres)
    {
        double r = Math.Max(1, rangeMetres);
        if (double.IsInfinity(waterDepthMetres) || waterDepthMetres <= 1 || r <= waterDepthMetres) return 20 * Math.Log10(r);
        return 20 * Math.Log10(waterDepthMetres) + 10 * Math.Log10(r / waterDepthMetres);
    }

    /// <summary>The range at which spreading costs this many dB: the inverse of <see cref="SpreadingLoss"/>. No loss allowed: 0.</summary>
    public static double ReachFor(double allowedLossDb, double waterDepthMetres)
    {
        if (allowedLossDb <= 0) return 0;
        if (double.IsInfinity(waterDepthMetres) || waterDepthMetres <= 1) return Math.Pow(10, allowedLossDb / 20);
        double toDepth = 20 * Math.Log10(waterDepthMetres);
        if (allowedLossDb <= toDepth) return Math.Pow(10, allowedLossDb / 20);
        return waterDepthMetres * Math.Pow(10, (allowedLossDb - toDepth) / 10);
    }

    /// <summary>The depth of the layer at the bottom of the warm, mixed surface water, in metres: deeper with a rougher sea and in its cold season,
    /// capped. None (NaN) where the floor is no deeper than the layer would be.</summary>
    public static double LayerDepth(double waveHeightMetres, bool coldSeason, double floorMetres, FindingFigures f)
    {
        double layer = Math.Min(f.layerMostMetres, f.layerCalmMetres + f.layerPerWaveMetre * Math.Max(0, waveHeightMetres) + (coldSeason ? f.layerColdSeasonMetres : 0));
        return floorMetres <= layer ? double.NaN : layer;
    }

    /// <summary>Whether two depths are on opposite sides of the layer. No layer: never.</summary>
    public static bool AcrossLayer(double listenerDepth, double vesselDepth, double layerDepth) =>
        !double.IsNaN(layerDepth) && (listenerDepth < layerDepth) != (vesselDepth < layerDepth);

    /// <summary>What the water between them costs, in dB: spreading, and the layer where they are on opposite sides. Absorption is left out at
    /// these low frequencies [authored].</summary>
    public static double TransmissionLoss(double rangeMetres, double waterDepthMetres, double listenerDepth, double vesselDepth, double layerDepth, FindingFigures f) =>
        SpreadingLoss(rangeMetres, waterDepthMetres) + (AcrossLayer(listenerDepth, vesselDepth, layerDepth) ? f.layerLossDb : 0);

    /// <summary>The sea's own noise at a place and hour, in dB: wind and waves, rain (0 to 1 of its heaviest), the ice cracking where there is
    /// ice (colder is louder), and each ship near enough to be heard there, added as powers. Ships make most of the background noise in many
    /// places (DOSITS), so a busy lane is a place to hide.</summary>
    public static double SeaNoise(double waveHeightMetres, double rainShare, double? iceDegreesBelowFreezing, IEnumerable<double> shipsHeardHereDb, FindingFigures f)
    {
        var parts = new List<double>
        {
            iceDegreesBelowFreezing is { } cold
                ? f.iceCrackingDb + f.iceCrackingPerDegreeDb * Math.Max(0, cold)
                : f.calmSeaDb + f.perWaveMetreDb * Math.Max(0, waveHeightMetres),
        };
        if (rainShare > 0 && iceDegreesBelowFreezing == null) parts.Add(f.calmSeaDb + f.heavyRainDb * Math.Clamp(rainShare, 0, 1));
        parts.AddRange(shipsHeardHereDb);
        return AddPowers(parts);
    }

    /// <summary>A vessel's source level now, in dB: its level at best speed, falling by the speed law below it to its creep noise; less when rigged
    /// for quiet or lying on the bottom; and the loudest of its loud moments this look, added as power (a launch, a ping, ice breaking, blowing
    /// ballast). Stopped and settled, it makes only its creep noise less the settled drop.</summary>
    public static double SourceLevel(double atBestSpeedDb, double speedShare, bool riggedQuiet, bool settled, double loudMomentDb, FindingFigures f)
    {
        double share = Math.Max(f.creepShare, Math.Clamp(speedShare, 0, 1));
        double level = atBestSpeedDb + f.speedLawDb * Math.Log10(share);
        if (riggedQuiet) level -= f.quietDropDb;
        if (settled) level -= f.settledDropDb;
        return AddPowers(level, loudMomentDb);
    }

    /// <summary>
    /// The same, with the noise of the machines running inside her that gets out through her hull, already in water's decibels
    /// (<see cref="InWater"/>), added as power (Framework 0.899.0; SH24, SB16). Neither her speed nor rigging for quiet nor the bottom takes
    /// anything off it: it stops when they do, and only her hull's own quiet makes it less.
    /// </summary>
    public static double SourceLevel(double atBestSpeedDb, double speedShare, bool riggedQuiet, bool settled, double loudMomentDb, double machineryDb, FindingFigures f) =>
        AddPowers(SourceLevel(atBestSpeedDb, speedShare, riggedQuiet, settled, loudMomentDb, f), machineryDb);

    /// <summary>
    /// A vessel's level as one side's listeners find it (Framework 0.997.0; SO19): louder by <see cref="FindingFigures.knownSoundDb"/> to those who know her sound, since
    /// they know what to listen for in the noise. She makes no more noise by it: what others hear, and what she adds to the sea's own noise, stay as they are.
    /// </summary>
    public static double AsHeard(double sourceLevel, bool soundKnown, FindingFigures f) => soundKnown ? sourceLevel + f.knownSoundDb : sourceLevel;

    /// <summary>What a noise given as in air (a machine's decibels at a metre, less what her hull keeps in) is in water, in dB. Nothing heard (0 or
    /// less): silence. The hull is taken to pass it on as it is, at every pitch alike [A: a simplification].</summary>
    public static double InWater(double inAirDb, FindingFigures f) => inAirDb > 0 ? inAirDb + f.airToWaterDb : double.NegativeInfinity;

    /// <summary>A listener's detection threshold, in dB: the set's own, better with a skilled ear (0 to 20) and the person's hearing (1 is ordinary;
    /// none: not heard at all).</summary>
    public static double Threshold(double setThresholdDb, int skill, double hearing, FindingFigures f)
    {
        if (hearing <= 0) return double.PositiveInfinity;
        return setThresholdDb - f.thresholdPerSkillDb * Math.Clamp(skill, 0, 20) - 10 * Math.Log10(Math.Max(0.01, hearing));
    }

    /// <summary>The signal excess: what is left of a vessel's sound at a listener after the water, the sea's noise and the listener's threshold, in dB.</summary>
    public static double SignalExcess(double sourceLevel, double transmissionLoss, double noise, double arrayGain, double threshold) =>
        sourceLevel - transmissionLoss - (noise - arrayGain) - threshold;

    /// <summary>Whether the vessel is heard: its excess is above 0.</summary>
    public static bool Heard(double signalExcess) => signalExcess > 0;

    /// <summary>The furthest a listener could hear this vessel, in metres, with nothing between but spreading: how far to look at all, and the
    /// "a typical array would hear us within about" figure a crew reads of their own noise.</summary>
    public static double HeardWithin(double sourceLevel, double noise, double arrayGain, double threshold, double waterDepthMetres) =>
        ReachFor(sourceLevel - (noise - arrayGain) - threshold, waterDepthMetres);

    /// <summary>A bearing's error, in degrees, from the listener's skill (0 to 20).</summary>
    public static double BearingError(int skill, FindingFigures f) => Math.Max(f.bearingErrorLeast, f.bearingErrorDegrees - f.bearingErrorPerSkill * Math.Clamp(skill, 0, 20));

    /// <summary>Whether a hunter pings now (SF10): it has held a bearing it cannot turn into a place for this many looks, and something hostile is
    /// within its set's reach. Never by chance.</summary>
    public static bool PingsNow(int looksOnBearingOnly, int looksNeeded, bool hostileWithinReach) => hostileWithinReach && looksOnBearingOnly >= Math.Max(1, looksNeeded);

    /// <summary>A watcher's exposure to a hull after one look (SF9): it builds by what this look gives and fades by a share otherwise. Found at 1.</summary>
    public static double ExposureAfter(double exposure, double gain, double fadeShare) =>
        gain > 0 ? Math.Min(1, Math.Max(0, exposure) + gain) : Math.Max(0, exposure * (1 - Math.Clamp(fadeShare, 0, 1)));

    /// <summary>Whether an exposure has found the hull.</summary>
    public static bool Seen(double exposure) => exposure >= 1;

    /// <summary>What one look by eyes gives (SF9): most right on top of the hull, nothing at the edge of sight, more on the move and with a wake,
    /// scaled by how well the watcher sees now. Only a hull shallow enough to be seen gives any.</summary>
    public static double SightGain(double perLookAtContact, double distance, double range, double visibility, bool moving, double movingFactor, double noise, bool shallowEnough) =>
        SightGain(perLookAtContact, distance, range, visibility, moving ? Math.Max(1, movingFactor) : 1, noise, shallowEnough);

    /// <summary>What one look by eyes gives, with what her wake shows already worked out (Framework 0.807.0: <see cref="WakeRule.SeenFactor"/>,
    /// her feather and her snorkel's haze, FX21 and FX23). Never less than the look gives a still hull.</summary>
    public static double SightGain(double perLookAtContact, double distance, double range, double visibility, double wakeFactor, double noise, bool shallowEnough)
    {
        if (!shallowEnough || range <= 0 || distance >= range) return 0;
        double closeness = 1 - Math.Max(0, distance) / range;
        return Math.Max(0, perLookAtContact * closeness * Math.Clamp(visibility, 0, 1) * Math.Max(1, wakeFactor) * Math.Max(0, noise));
    }

    /// <summary>Ice's thickness in metres from the cold summed over the days, in degree-days below freezing, by Stefan's law: it grows with the square
    /// root of the cold (a standard law; the coefficient is authored, and no source was opened).</summary>
    public static double IceThickness(double freezingDegreeDays, double metresPerRootDegreeDay) => metresPerRootDegreeDay * Math.Sqrt(Math.Max(0, freezingDegreeDays));

    /// <summary>The cold summed over the days, in degree-days below freezing, for ice that formed since the last day above freezing: each day's mean
    /// below 0 counts its degrees, back from today to the last thaw or the longest run the figures allow. Newest first.</summary>
    public static double FreezingDegreeDays(IEnumerable<double> dailyMeansNewestFirst, FindingFigures f)
    {
        double sum = 0;
        int days = 0;
        foreach (double mean in dailyMeansNewestFirst)
        {
            if (mean >= 0 || days++ >= f.iceLongestDays) break;
            sum -= mean;
        }
        return sum;
    }

    /// <summary>How loud a loud moment is, in dB (SF16).</summary>
    public static double LoudMomentDb(LoudMoment moment, FindingFigures f) => moment switch
    {
        LoudMoment.Launch => f.launchDb,
        LoudMoment.Ping => f.pingDb,
        LoudMoment.BreakingIce => f.breakingIceDb,
        LoudMoment.BreakingUp => f.breakingUpDb,
        _ => f.blowingBallastDb,
    };

    /// <summary>How far eyes at one height see something of another height over the sea, in metres: each height's horizon added, about 3.57 km for
    /// the square root of each metre (the usual rule with the air's bending; no source opened).</summary>
    public static double HorizonMetres(double eyeMetres, double targetMetres) => 3570 * (Math.Sqrt(Math.Max(0, eyeMetres)) + Math.Sqrt(Math.Max(0, targetMetres)));

    /// <summary>Whether a hull can come up through ice this thick.</summary>
    public static bool BreaksThrough(double iceMetres, double breaksUpToMetres) => iceMetres <= breaksUpToMetres;

    /// <summary>How fast water comes through a hole at this depth, as a multiple of the rate at a reference depth: flow through a hole grows with the
    /// square root of the pressure (standard physics; no source opened). At the surface: none.</summary>
    public static double FloodFactor(double depthMetres, double referenceDepthMetres) =>
        depthMetres <= 0 || referenceDepthMetres <= 0 ? 0 : Math.Sqrt(depthMetres / referenceDepthMetres);
}
