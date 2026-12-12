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

    /// <summary>A size, from bits: bytes, kB, MB or GB.</summary>
    public static string Size(double bits)
    {
        double bytes = bits / 8.0;
        if (bytes >= 1e9) return "PhobosFramework_SizeGiga".Translate(Short(bytes / 1e9).Named("SIZE")).Resolve();
        if (bytes >= 1e6) return "PhobosFramework_SizeMega".Translate(Short(bytes / 1e6).Named("SIZE")).Resolve();
        if (bytes >= 1e3) return "PhobosFramework_SizeKilo".Translate(Short(bytes / 1e3).Named("SIZE")).Resolve();
        return "PhobosFramework_SizePlain".Translate(Short(bytes).Named("SIZE")).Resolve();
    }

    static string Short(double x) => x.ToString(x >= 99.95 ? "0" : "0.#");
}
