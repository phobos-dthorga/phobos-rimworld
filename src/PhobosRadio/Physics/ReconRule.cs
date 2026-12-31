using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.Computing;

namespace Phobos.Radio.Physics;

/// <summary>Which of a camera's two settings took a picture (RS1 in docs/development/recon-satellites.md).</summary>
public enum ReconLook
{
    /// <summary>A strip of tiles either side of the track, coarse; taken by itself wherever there is something to see.</summary>
    Wide,
    /// <summary>One tile, sharp; taken only where the player asked for one.</summary>
    Close,
}

/// <summary>
/// How a recon satellite sweeps for wide looks, chosen for each satellite in orbit (the owner's card, 11 Dec 2026: "offer the ability to
/// choose from all three"). Narrow and rare keeps its memory for close looks; broad and often marks more of the world and fills it faster.
/// </summary>
public enum ReconSweep
{
    /// <summary>The camera's own figures, as its Def gives them.</summary>
    Standard,
    /// <summary>Half the strip, a place pictured again after twice as long.</summary>
    Narrow,
    /// <summary>Twice the strip, a place pictured again after half as long.</summary>
    Broad,
}

/// <summary>What a picture can show at a place no map is loaded for (RS1): what the world holds there, never people.</summary>
public enum ReconSeenKind
{
    Town,
    Camp,
    Convoy,
    Fight,
    Wreck,
    Ruin,
}

/// <summary>
/// How a recon satellite senses a place (Radio 0.402.0; docs/development/recon-satellites.md, RS1 to RS4): its camera, and the payloads fitted to it
/// before launch (the owner's card of 11 Dec 2026: the other payloads as upgrades of the recon satellite). Saved by name with each picture.
/// </summary>
public enum ReconSense
{
    /// <summary>The camera (RS1): seen light, by day only.</summary>
    Light,
    /// <summary>Infra-red (RS2): heat, by day or night.</summary>
    Heat,
    /// <summary>Radar imaging (RS3): by day or night, and it finds metal.</summary>
    Radar,
    /// <summary>Signals listening (RS4): no picture, a log of who transmits and how strongly.</summary>
    Signals,
}

/// <summary>How strongly a station was heard from orbit (RS4) [authored thresholds, <see cref="ReconRule.ClearDbm"/> and <see cref="ReconRule.StrongDbm"/>].</summary>
public enum ReconHeard
{
    Faint,
    Clear,
    Strong,
}

/// <summary>
/// A recon satellite's pictures, as numbers (Radio 0.398.0; docs/development/recon-satellites.md, RS1, RS5, RS6 and RS9). Game-free, so
/// its tests run without the game.
/// <para><b>Sharpness</b> is a picture's detail against a wide look straight under the track in full sun, which is 1. A close look is
/// several times sharper; a quick look (the small copy sent first) a quarter as sharp; a tile towards the edge of the strip, or under a low
/// sun, coarser. At night the camera sees nothing and takes no picture.</para>
/// <para><b>Plainness</b> is how much of a picture a thing fills, in the same measure: a reader finds a thing when plainness times
/// sharpness reaches what the reader needs, which for reading by eye (RS9) is 1. A town is plain in any picture; a lone wreck needs a close
/// look. Every figure here is authored, for the owner to revise; none is a roll.</para>
/// </summary>
public static class ReconRule
{
    /// <summary>What a reader by eye needs (RS9): plainness times sharpness of at least this.</summary>
    public const double ByEye = 1.0;

    /// <summary>
    /// What a computer's work-up needs (Radio 0.436.0; RS10, the owner's card of 13 Dec 2026, "Reads it, finds more"): three quarters of the eye's [authored],
    /// so it finds what the eye misses in a coarse picture.
    /// </summary>
    public const double ByMachine = 0.75;

    /// <summary>
    /// What a work-up needs once Neural picture analysis is researched (Radio 0.437.0; the owner's far-future card of 13 Dec 2026, "All four"): half the
    /// eye's [authored].
    /// </summary>
    public const double ByNeural = 0.5;

    /// <summary>
    /// What a work-up needs on a computer with a mind fitted, such as the game's persona core (Radio 0.441.0; the owner's far-future card of 13 Dec 2026,
    /// "reading beyond the best eye"): a quarter of the eye's [authored].
    /// </summary>
    public const double ByMind = 0.25;

    /// <summary>How far apart in time pictures of one place by different senses may be and still be joined by Picture fusion [authored: six hours].</summary>
    public const double FusionWindowHours = 6;

    /// <summary>
    /// How plainly a thing shows in pictures joined together (Picture fusion): each picture's plainness to its sense times its sharpness, added, so
    /// a thing neither picture shows alone may show in both [authored: a plain sum, an approximation of joining evidence].
    /// </summary>
    public static double Fused(IEnumerable<(double Plainness, double Sharpness)> looks) => looks.Sum(look => look.Plainness * look.Sharpness);

    /// <summary>A find's place in a threat order (Neural picture analysis): a fight first, then what a hostile faction holds, then the rest.</summary>
    public static int Threat(ReconSeenKind kind, bool hostile) => kind == ReconSeenKind.Fight ? 0 : hostile ? 1 : 2;

    /// <summary>
    /// A work-up's job (RS10 with the computers kit's CK10 [authored]): a wide look 50 units and 2 GB; a close look 500 units and 8 GB, wide work a graphics part
    /// speeds; a signals log 80 units and 1 GB; a quick look a quarter of its picture's work, in the same memory.
    /// </summary>
    public static (double Units, double MemoryGb, bool Wide) WorkUp(ReconLook look, ReconSense sense, bool quick)
    {
        (double units, double gb, bool wide) = sense == ReconSense.Signals ? (80.0, 1.0, false) : look == ReconLook.Close ? (500.0, 8.0, true) : (50.0, 2.0, false);
        return (quick ? units / 4 : units, gb, wide);
    }

    /// <summary>How much sharper a close look is than a wide one [authored: after Sentinel-2's 10 m against a wide strip's coarser cells].</summary>
    public const double CloseSharpness = 4.0;

    /// <summary>How sharp a quick look is, as a share of its picture [authored].</summary>
    public const double QuickShare = 0.25;

    /// <summary>How much sharpness a tile at the very edge of the strip keeps [authored].</summary>
    public const double EdgeKeeps = 0.5;

    /// <summary>How much sharpness a picture under the lowest sun the camera works in keeps [authored].</summary>
    public const double LowSunKeeps = 0.5;

    /// <summary>The sharpness at which a town's state shows: a siege's camps round it, and at the higher one its hardship (idle fields, empty
    /// yards) [authored]. A wide look in good light shows a siege; only a close look shows hardship.</summary>
    public const double SiegeShows = 1.0, HardshipShows = 2.0;

    /// <summary>How much of a picture a thing fills (see the class's notes) [authored].</summary>
    public static double Plainness(ReconSeenKind kind) => kind switch
    {
        ReconSeenKind.Town => 4.0,
        ReconSeenKind.Camp => 2.0,
        ReconSeenKind.Ruin => 2.0,
        ReconSeenKind.Fight => 1.5,
        ReconSeenKind.Convoy => 1.0,
        _ => 0.75,
    };

    /// <summary>
    /// How much of a picture a thing fills to a sense (Radio 0.402.0) [authored]. The camera's are <see cref="Plainness(ReconSeenKind)"/>. In heat
    /// (RS2) a town's hearths and a camp's or a fight's fires stand out, people on the move less so, and a ruin or a wreck has gone cold. To radar
    /// (RS3) walls and metal stand out: a town, a ruin, a wreck, and a convoy of vehicles or ships (<paramref name="metal"/>), while tents and people
    /// on foot barely show. Signals listening takes no picture: what it hears is decided by <see cref="HeardDbm"/>, so nothing is plain to it.
    /// </summary>
    public static double Plainness(ReconSeenKind kind, ReconSense sense, bool metal) => sense switch
    {
        ReconSense.Heat => kind switch
        {
            ReconSeenKind.Town => 4.0,
            ReconSeenKind.Camp or ReconSeenKind.Fight => 3.0,
            ReconSeenKind.Convoy => 1.5,
            ReconSeenKind.Wreck => 0.5,
            _ => 0.25,
        },
        ReconSense.Radar => kind switch
        {
            ReconSeenKind.Town => 4.0,
            ReconSeenKind.Ruin or ReconSeenKind.Wreck => 2.0,
            ReconSeenKind.Fight => 1.5,
            ReconSeenKind.Convoy => metal ? 3.0 : 0.5,
            _ => 1.0,
        },
        ReconSense.Signals => 0.0,
        _ => Plainness(kind),
    };

    /// <summary>Whether a sense takes pictures in the dark: all but the camera (RS2, RS3; RS4 takes none, but listens day and night).</summary>
    public static bool SeesInDark(ReconSense sense) => sense != ReconSense.Light;

    /// <summary>Whether a sense takes pictures a reader looks at, and close looks: all but signals listening.</summary>
    public static bool Pictures(ReconSense sense) => sense != ReconSense.Signals;

    /// <summary>
    /// A picture's sharpness to a sense (Radio 0.402.0): as <see cref="Sharpness(ReconLook, double, double)"/>, times the sense's own share of the
    /// camera's detail (from its Def), and in full light always for a sense that needs none.
    /// </summary>
    public static double Sharpness(ReconSense sense, ReconLook look, double offTrack, double light, double share) =>
        share * Sharpness(look, offTrack, SeesInDark(sense) ? 1.0 : light);

    /// <summary>Whether a thing is found by a reader in a picture of this sense and sharpness.</summary>
    public static bool Finds(ReconSeenKind kind, ReconSense sense, bool metal, double sharpness, double needs = ByEye) =>
        Plainness(kind, sense, metal) * sharpness >= needs;

    /// <summary>Whether a town's hard times show to a sense: idle fields and empty yards by light, cold hearths in heat; never to radar [authored].</summary>
    public static bool ShowsHardship(ReconSense sense, double sharpness, double needs = ByEye) =>
        sense is ReconSense.Light or ReconSense.Heat && ShowsHardship(sharpness, needs);

    // ---- Signals listening (RS4) ----

    /// <summary>The weakest signal a listening satellite logs, in dBm [authored: a narrow voice channel's noise is about -130 dBm, and it wants
    /// some 10 dB over that to tell a station apart].</summary>
    public const double ListenDbm = -120.0;

    /// <summary>Above these a station is logged as clear, and as strong [authored].</summary>
    public const double ClearDbm = -110.0, StrongDbm = -95.0;

    /// <summary>
    /// The straight line from a satellite <paramref name="heightMetres"/> up to a place <paramref name="angleRadians"/> round the planet from the
    /// point beneath it, in metres (the law of cosines across the planet's centre).
    /// </summary>
    public static double SlantMetres(double planetRadiusMetres, double heightMetres, double angleRadians)
    {
        double up = planetRadiusMetres + heightMetres;
        return Math.Sqrt(Math.Max(0.0, planetRadiusMetres * planetRadiusMetres + up * up - 2.0 * planetRadiusMetres * up * Math.Cos(angleRadians)));
    }

    /// <summary>Whether a place <paramref name="angleRadians"/> round the planet from beneath a satellite sees it above its horizon.</summary>
    public static bool InView(double planetRadiusMetres, double heightMetres, double angleRadians) =>
        Math.Cos(angleRadians) >= planetRadiusMetres / (planetRadiusMetres + heightMetres);

    /// <summary>What a satellite hears of a station sending <paramref name="watts"/> through <paramref name="gainDbi"/> on
    /// <paramref name="megahertz"/>, from <paramref name="metres"/> away, in dBm: its power, its antenna, and the loss in free space.</summary>
    public static double HeardDbm(double watts, double gainDbi, double megahertz, double metres) =>
        10.0 * Math.Log10(Math.Max(1e-9, watts) * 1000.0) + gainDbi - PathLossRule.FreeSpaceDb(metres, megahertz);

    /// <summary>How a level heard reads in the log; null below what is logged.</summary>
    public static ReconHeard? Heard(double dbm) => dbm < ListenDbm ? null : dbm >= StrongDbm ? ReconHeard.Strong : dbm >= ClearDbm ? ReconHeard.Clear : ReconHeard.Faint;

    /// <summary>How much of the light the camera has, 0 to 1: none below the least sun it works in (night, or near it), 1 at full sun.</summary>
    public static double Light(double sunGlow, double leastGlow)
    {
        if (sunGlow < leastGlow || leastGlow >= 1) return 0;
        return Math.Clamp((sunGlow - leastGlow) / (1 - leastGlow), 0, 1);
    }

    /// <summary>Whether the camera can take a picture at all: the sun is up enough.</summary>
    public static bool Lit(double sunGlow, double leastGlow) => sunGlow >= leastGlow && leastGlow < 1;

    /// <summary>
    /// A picture's sharpness: its look, how far off the track its tile lies (0 under it, 1 at the strip's edge), and its light (from
    /// <see cref="Light"/>; a picture taken at all has light above 0, and keeps <see cref="LowSunKeeps"/> of its detail at the least).
    /// </summary>
    public static double Sharpness(ReconLook look, double offTrack, double light)
    {
        double off = Math.Clamp(offTrack, 0, 1), sun = Math.Clamp(light, 0, 1);
        double edge = 1 - (1 - EdgeKeeps) * off * off;
        double lit = LowSunKeeps + (1 - LowSunKeeps) * sun;
        return (look == ReconLook.Close ? CloseSharpness : 1.0) * edge * lit;
    }

    /// <summary>The sharpness of a picture's quick look.</summary>
    public static double Quick(double sharpness) => sharpness * QuickShare;

    /// <summary>Whether a reader who needs <paramref name="needs"/> finds a thing in a picture of this sharpness.</summary>
    public static bool Finds(ReconSeenKind kind, double sharpness, double needs = ByEye) => Plainness(kind) * sharpness >= needs;

    /// <summary>Whether a town's siege shows, and whether its hardship does, to a reader who needs <paramref name="needs"/>.</summary>
    public static bool ShowsSiege(double sharpness, double needs = ByEye) => sharpness >= SiegeShows * needs;

    public static bool ShowsHardship(double sharpness, double needs = ByEye) => sharpness >= HardshipShows * needs;

    /// <summary>How far off the track a place lies, as a share of the strip's half width: its angle off the track over the half width's angle.</summary>
    public static double OffTrack(double angleOff, double halfWidthAngle) => halfWidthAngle <= 0 ? 1 : Math.Clamp(angleOff / halfWidthAngle, 0, 1);

    /// <summary>
    /// How large a strip of ground is (Radio 0.633.0; PR11), in megabytes: a wide look takes in every tile within its half width of a place, so each tile of a strip takes that share of a wide
    /// look's size.
    /// </summary>
    public static double StripMegabytes(double wideMegabytes, double wideHalfTiles, int tiles) => Math.Max(0, tiles) * wideMegabytes / TilesWithin(wideHalfTiles);

    /// <summary>The tiles within so many tiles of one, itself with them, on a world of six-sided tiles: 1, 7, 19, 37.</summary>
    static double TilesWithin(double tiles) => 1 + 3 * Math.Max(0, tiles) * (Math.Max(0, tiles) + 1);

    /// <summary>Whether an orbit ever passes within <paramref name="reach"/> of a latitude: its track climbs as far from the equator as it leans, whichever way round it goes. All in radians.</summary>
    public static bool PassesOver(double inclination, double latitude, double reach) => Math.Abs(latitude) <= Math.Min(inclination, Math.PI - inclination) + reach;

    /// <summary>A size in megabytes (1,000,000 bytes) as bits.</summary>
    public static double Bits(double megabytes) => megabytes * 8e6;

    /// <summary>
    /// Making room aboard for a new picture of <paramref name="needBits"/> (RS6): which of the pictures aboard go, oldest first, so it fits in
    /// <paramref name="capacityBits"/>. Only pictures nobody asked for go (<c>Tasked</c> false), and none already partly sent down. Null when
    /// even that leaves too little room, and nothing should go: the new picture is not taken.
    /// </summary>
    /// <param name="aboard">Each picture aboard, oldest first: its size, whether it was asked for, and whether any of it is down yet.</param>
    /// <remarks>Since Framework 0.640.0 the sums are the Framework's <see cref="StoreRule"/>, shared with a home server's disks (computers kit, CK14).</remarks>
    public static List<int>? MakeRoom(IReadOnlyList<(double Bits, bool Tasked, bool Started)> aboard, double needBits, double capacityBits) =>
        StoreRule.MakeRoom(Files(aboard), needBits, capacityBits);

    /// <summary>The pictures aboard as a store's files: one asked for, or partly down, is kept.</summary>
    public static List<StoredFile> Files(IReadOnlyList<(double Bits, bool Tasked, bool Started)> aboard)
    {
        var files = new List<StoredFile>(aboard.Count);
        foreach (var picture in aboard) files.Add(new StoredFile(picture.Bits, picture.Tasked || picture.Started));
        return files;
    }

    /// <summary>
    /// Whether the memory is near enough full that the next picture nobody asked for will push out an older one unseen (RS6's warning): the room
    /// left is less than <paramref name="pictureBits"/>, and something that could be lost is aboard.
    /// </summary>
    public static bool NearlyFull(double usedBits, double capacityBits, double pictureBits, bool anyLosable) =>
        StoreRule.NearlyFull(usedBits, capacityBits, pictureBits, anyLosable);

    /// <summary>How much wider a sweep's strip is than the camera's own [authored]: a half for narrow, twice for broad.</summary>
    public static double SweepWidth(ReconSweep sweep) => sweep switch { ReconSweep.Narrow => 0.5, ReconSweep.Broad => 2.0, _ => 1.0 };

    /// <summary>How much longer a sweep lets a place be before a wide look again [authored]: twice for narrow, a half for broad.</summary>
    public static double SweepWait(ReconSweep sweep) => 1.0 / SweepWidth(sweep);

    /// <summary>How long reading a picture by eye takes, in hours [authored]: a quick look a quarter of an hour, a wide look one, a close look two.</summary>
    public static double ReadHours(ReconLook look, bool quick) => quick ? 0.25 : look == ReconLook.Close ? 2.0 : 1.0;

    /// <summary>The same for a sense (Radio 0.402.0) [authored]: a radar picture takes half as long again, its shapes being strange to the eye; a
    /// signals log, a list, a quarter of an hour.</summary>
    public static double ReadHours(ReconSense sense, ReconLook look, bool quick) => sense switch
    {
        ReconSense.Signals => 0.25,
        ReconSense.Radar => 1.5 * ReadHours(look, quick),
        _ => ReadHours(look, quick),
    };
}
