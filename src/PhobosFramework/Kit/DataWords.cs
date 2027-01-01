using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// Speeds and sizes of data as a player reads them (Framework 0.637.0; moved from the Radio's RadioData, Radio 0.142.0 and 0.144.0, when the data network
/// became their second user: docs/development/computers-kit.md, CK19). Two or three figures; a thousand of each makes the next.
/// </summary>
public static class DataWords
{
    /// <summary>A speed, from bits a second: bit/s, kbit/s, Mbit/s or Gbit/s.</summary>
    public static string Speed(double bitsPerSecond)
    {
        if (bitsPerSecond >= 1e9) return "PhobosFramework_SpeedGiga".Translate(Short(bitsPerSecond / 1e9).Named("SPEED")).Resolve();
        if (bitsPerSecond >= 1e6) return "PhobosFramework_SpeedMega".Translate(Short(bitsPerSecond / 1e6).Named("SPEED")).Resolve();
        if (bitsPerSecond >= 1e3) return "PhobosFramework_SpeedKilo".Translate(Short(bitsPerSecond / 1e3).Named("SPEED")).Resolve();
        return "PhobosFramework_SpeedPlain".Translate(Short(bitsPerSecond).Named("SPEED")).Resolve();
    }

    /// <summary>A size, from bits: bytes, kB, MB, GB or TB.</summary>
    public static string Size(double bits)
    {
        double bytes = bits / 8.0;
        if (bytes >= 1e12) return "PhobosFramework_SizeTera".Translate(Short(bytes / 1e12).Named("SIZE")).Resolve();
        if (bytes >= 1e9) return "PhobosFramework_SizeGiga".Translate(Short(bytes / 1e9).Named("SIZE")).Resolve();
        if (bytes >= 1e6) return "PhobosFramework_SizeMega".Translate(Short(bytes / 1e6).Named("SIZE")).Resolve();
        if (bytes >= 1e3) return "PhobosFramework_SizeKilo".Translate(Short(bytes / 1e3).Named("SIZE")).Resolve();
        return "PhobosFramework_SizePlain".Translate(Short(bytes).Named("SIZE")).Resolve();
    }

    /// <summary>
    /// How much of something is across, from bits, both in the unit of the whole (Framework 0.1064.0; docs/development/mail-and-data/files-and-sizes.md, DF2): "6.2 of 14.5 kB".
    /// </summary>
    public static string PartOf(double bits, double all)
    {
        double bytes = all / 8.0, unit = bytes >= 1e12 ? 1e12 : bytes >= 1e9 ? 1e9 : bytes >= 1e6 ? 1e6 : bytes >= 1e3 ? 1e3 : 1.0;
        // Never more than the whole, and never the whole while a part of it is left: "14.5 of 14.5 kB" reads as done.
        double part = System.Math.Floor(System.Math.Clamp(bits / 8.0, 0.0, bytes) / unit * 10.0) / 10.0;
        return "PhobosFramework_SizePart".Translate(Short(part).Named("PART"), Size(all).Named("SIZE")).Resolve();
    }

    static string Short(double x) => x.ToString(x >= 99.95 ? "0" : "0.#");
}
