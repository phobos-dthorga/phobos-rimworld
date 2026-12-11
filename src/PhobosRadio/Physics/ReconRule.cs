using System;
using System.Collections.Generic;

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

    /// <summary>A size in megabytes (1,000,000 bytes) as bits.</summary>
    public static double Bits(double megabytes) => megabytes * 8e6;

    /// <summary>
    /// Making room aboard for a new picture of <paramref name="needBits"/> (RS6): which of the pictures aboard go, oldest first, so it fits in
    /// <paramref name="capacityBits"/>. Only pictures nobody asked for go (<c>Tasked</c> false), and none already partly sent down. Null when
    /// even that leaves too little room, and nothing should go: the new picture is not taken.
    /// </summary>
    /// <param name="aboard">Each picture aboard, oldest first: its size, whether it was asked for, and whether any of it is down yet.</param>
    public static List<int>? MakeRoom(IReadOnlyList<(double Bits, bool Tasked, bool Started)> aboard, double needBits, double capacityBits)
    {
        double used = 0;
        foreach (var picture in aboard) used += picture.Bits;
        var drop = new List<int>();
        for (int i = 0; i < aboard.Count && used + needBits > capacityBits; i++)
        {
            if (aboard[i].Tasked || aboard[i].Started) continue;
            drop.Add(i);
            used -= aboard[i].Bits;
        }
        return used + needBits <= capacityBits ? drop : null;
    }

    /// <summary>
    /// Whether the memory is near enough full that the next picture nobody asked for will push out an older one unseen (RS6's warning): the room
    /// left is less than <paramref name="pictureBits"/>, and something that could be lost is aboard.
    /// </summary>
    public static bool NearlyFull(double usedBits, double capacityBits, double pictureBits, bool anyLosable) =>
        anyLosable && capacityBits - usedBits < pictureBits;

    /// <summary>How long reading a picture by eye takes, in hours [authored]: a quick look a quarter of an hour, a wide look one, a close look two.</summary>
    /// <summary>How much wider a sweep's strip is than the camera's own [authored]: a half for narrow, twice for broad.</summary>
    public static double SweepWidth(ReconSweep sweep) => sweep switch { ReconSweep.Narrow => 0.5, ReconSweep.Broad => 2.0, _ => 1.0 };

    /// <summary>How much longer a sweep lets a place be before a wide look again [authored]: twice for narrow, a half for broad.</summary>
    public static double SweepWait(ReconSweep sweep) => 1.0 / SweepWidth(sweep);

    public static double ReadHours(ReconLook look, bool quick) => quick ? 0.25 : look == ReconLook.Close ? 2.0 : 1.0;
}
