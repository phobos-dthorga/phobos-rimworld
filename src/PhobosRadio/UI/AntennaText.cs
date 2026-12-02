using System;
using System.Collections.Generic;
using Phobos.Framework.Upgrades;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// What an upgrade would do to one HF antenna, in words (Radio 0.167.0; the owner, 3 Dec 2026, of a mast whose words were for another dipole): its signal by the
/// sky to places near, further off and far away, with and without the upgrade, by the links' own rules. Presentation only.
/// </summary>
public static class AntennaText
{
    /// <summary>The three distances it is told for, in world tiles at HF's own scale: close by, the middle distance and far away. Authored.</summary>
    private static readonly int[] Tiles = { 5, 30, 80 };
    /// <summary>Under this many dB nothing is noticed, then a little, then clearly, then much. Authored.</summary>
    private const double Nothing = 0.75, Little = 2.5, Much = 5.5;

    public static string? UpgradeNote(CompAntenna antenna, UpgradeView without, UpgradeView with)
    {
        List<BandDef> bands = antenna.Props.bands.FindAll(band => band.path == BandPath.Hf);
        if (bands.Count == 0) return null;
        AntennaFigures before = AntennaFigures.With(antenna, without), after = AntennaFigures.With(antenna, with);
        string? lowest = Line(bands[0], before, after);
        string? highest = bands.Count > 1 ? Line(bands[bands.Count - 1], before, after) : null;
        return lowest == null ? highest : highest == null ? lowest : lowest + "\n" + highest;
    }

    private static string? Line(BandDef band, in AntennaFigures before, in AntennaFigures after)
    {
        var parts = new string[Tiles.Length];
        bool any = false;
        for (int i = 0; i < Tiles.Length; i++)
        {
            double km = Tiles[i] * RadioRulesDef.Current.hfMetresPerWorldTile / 1000.0, up = Skywave.TakeoffDegrees(km);
            double change = after.TowardDbi(band, up) - before.TowardDbi(band, up);
            any |= Math.Abs(change) >= Nothing;
            parts[i] = "PhobosRadio_UpgradeAt".Translate(Tiles[i].Named("TILES"), Words(change).Named("CHANGE"));
        }
        return any ? "PhobosRadio_UpgradeBySky".Translate(band.ShortLabel.Named("BAND"), parts[0].Named("NEAR"), parts[1].Named("MIDDLE"), parts[2].Named("FAR")).Resolve() : null;
    }

    private static string Words(double db)
    {
        double size = Math.Abs(db);
        string words = (size < Nothing ? "PhobosRadio_UpgradeSame"
            : db > 0 ? size < Little ? "PhobosRadio_UpgradeLittleStronger" : size < Much ? "PhobosRadio_UpgradeStronger" : "PhobosRadio_UpgradeMuchStronger"
            : size < Little ? "PhobosRadio_UpgradeLittleWeaker" : size < Much ? "PhobosRadio_UpgradeWeaker" : "PhobosRadio_UpgradeMuchWeaker").Translate();
        return RadioMod.Settings.displayMode == DisplayMode.Plain || size < Nothing ? words : words + " (" + db.ToString("+0.0;-0.0") + " dB)";
    }
}
