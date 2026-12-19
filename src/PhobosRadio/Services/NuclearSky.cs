using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Health;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One large burst's darkened sky: where, how strong, and since when. Saved.</summary>
public sealed class NuclearSkyDark : IExposable
{
    /// <summary>The burst's place, as a direction from the planet's centre.</summary>
    public Vector3 centre;
    public float radiusKm, peakDbAt10MHz, fadeHours;
    public long startTicksAbs;
    /// <summary>The place's name when it began, for players.</summary>
    public string place = "";

    /// <summary>The added loss for a signal of <paramref name="mhz"/> passing at <paramref name="km"/> from the burst, <paramref name="ticksAbs"/>.</summary>
    public double DbAt(double mhz, double km, long ticksAbs)
    {
        if (ticksAbs < startTicksAbs) return 0;
        return SkyAbsorptionRule.Db(peakDbAt10MHz, mhz, km, radiusKm, (ticksAbs - startTicksAbs) / (double)GenDate.TicksPerHour, fadeHours);
    }

    /// <summary>Hours from <paramref name="ticksAbs"/> until the loss at <paramref name="km"/> on <paramref name="mhz"/> falls under <paramref name="db"/>; 0 if it already has.</summary>
    public double HoursUntilUnder(double mhz, double km, long ticksAbs, double db)
    {
        return SkyAbsorptionRule.HoursUntilUnder(DbAt(mhz, km, ticksAbs), db, fadeHours);
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref centre, "PhobosCentre");
        Scribe_Values.Look(ref radiusKm, "PhobosRadiusKm");
        Scribe_Values.Look(ref peakDbAt10MHz, "PhobosPeakDb");
        Scribe_Values.Look(ref fadeHours, "PhobosFadeHours", 2f);
        Scribe_Values.Look(ref startTicksAbs, "PhobosStart");
        Scribe_Values.Look(ref place, "PhobosPlace", "");
    }
}

/// <summary>
/// A large nuclear burst's darkened sky over HF (Radio 0.276.0; docs/development/nuclear-pulse-and-radio.md, PU8, PU15, PU16 and PU18; the owner's
/// cards of 7 Dec 2026: "the sky first", "a loss that grows and fades", "honest"). The burst ionises the low layer, which soaks up HF passing
/// through it: an added loss in dB, times (10/f)² for f MHz (Glasstone and Dolan 1977, §10.78), falling off to nothing at the blackout's edge and
/// fading by an e-fold every few hours, so the low bands come back last (§10.102). Every HF sky path takes it through
/// <see cref="HfService.OpenLossDb"/>, so calls, mail and data weaken before they fail, and plans made ahead see when it clears; the HF board
/// says so, and mail held on the way says why. Nothing is broken: it all comes back by itself.
/// <para>The figures come from the weapon (Framework's <see cref="PhobosSkyBlackout"/>); a small burst carries none.</para>
/// <para>Cost: with no blackout, one count read per sky path weighed. While one lasts (hours), a dot product and an arc cosine per path for each,
/// and once an hour a pass to drop those that faded.</para>
/// </summary>
public static class NuclearSky
{
    /// <summary>The lowest HF band's centre, in MHz: a blackout is kept until even it is clear.</summary>
    const double LowestHfMHz = 1.8;
    /// <summary>A loss under this is no longer worth keeping, in dB [authored].</summary>
    const double ForgetDb = 0.5;
    /// <summary>A loss over this counts as the sky being dark for players' words, in dB [authored]: about half an S-unit.</summary>
    public const double DarkDb = 3;

    static List<NuclearSkyDark> darks = new();
    static bool listening;

    public static IReadOnlyList<NuclearSkyDark> Darks => darks;

    /// <summary>Starts listening for bursts, once (from the mod's start).</summary>
    public static void Listen()
    {
        if (listening) return;
        listening = true;
        SkyBlackouts.Happened += Began;
    }

    public static void Clear() => darks = new List<NuclearSkyDark>();

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref darks, "PhobosNuclearSkyDarks", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) darks ??= new List<NuclearSkyDark>();
    }

    /// <summary>A burst darkened the sky: kept, and a letter where the colony has HF to notice it.</summary>
    static void Began(PlanetTile tile, PhobosSkyBlackout sky, string source)
    {
        if (Current.ProgramState != ProgramState.Playing || !tile.Valid) return;
        var dark = new NuclearSkyDark
        {
            centre = Find.WorldGrid.GetTileCenter(tile).normalized,
            radiusKm = sky.radiusKm,
            peakDbAt10MHz = sky.peakDbAt10MHz,
            fadeHours = sky.fadeHours,
            startTicksAbs = Find.TickManager.TicksAbs,
            place = PlaceName(tile),
        };
        darks.Add(dark);
        RadioMod.Logger.Info("A nuclear burst (" + source + ") darkened the sky for HF near " + dark.place + ": " + dark.peakDbAt10MHz.ToString("0.#")
            + " dB at 10 MHz over it, to " + dark.radiusKm.ToString("0") + " km, fading by an e-fold every " + dark.fadeHours.ToString("0.#") + " h.");
        if (Seen.Wants("radio.nuclear-sky", null))
            Seen.Note("radio.nuclear-sky", null, source, null, new[] { new KeyValuePair<string, double>("peakDb", dark.peakDbAt10MHz), new KeyValuePair<string, double>("radiusKm", dark.radiusKm) });
        if (!Find.Maps.Any(map => map.IsPlayerHome && RadioNet.For(map).Stations.Any(s => s.Bands.Any(b => b.path == BandPath.Hf)))) return;
        Find.LetterStack.ReceiveLetter("PhobosRadioNuclearSky_Label".Translate(), "PhobosRadioNuclearSky_Text".Translate(dark.place.Named("PLACE"),
            ((int)dark.radiusKm).Named("KM")), LetterDefOf.NegativeEvent, new GlobalTargetInfo(tile));
    }

    static string PlaceName(PlanetTile tile) =>
        Find.WorldObjects.ObjectsAt(tile).FirstOrDefault(o => o is Settlement || o is MapParent)?.LabelCap.ToString()
        ?? "PhobosRadioNuclearSky_Somewhere".Translate().Resolve();

    /// <summary>The added loss, in dB, for a signal of <paramref name="mhz"/> whose sky path's midpoint is <paramref name="midpoint"/>, at <paramref name="ticksAbs"/>.</summary>
    public static double AddedDb(double mhz, Vector3 midpoint, long ticksAbs)
    {
        if (darks.Count == 0) return 0;
        Vector3 at = midpoint.normalized;
        double sum = 0;
        for (int i = 0; i < darks.Count; i++) sum += darks[i].DbAt(mhz, KmBetween(at, darks[i].centre), ticksAbs);
        return sum;
    }

    /// <summary>Whether a sky path between two tiles is darkened past <see cref="DarkDb"/> on <paramref name="mhz"/> now.</summary>
    public static bool Darkens(PlanetTile a, PlanetTile b, double mhz)
    {
        if (darks.Count == 0 || !a.Valid || !b.Valid) return false;
        Vector3 mid = (Find.WorldGrid.GetTileCenter(a).normalized + Find.WorldGrid.GetTileCenter(b).normalized).normalized;
        bool dark = AddedDb(mhz, mid, Find.TickManager.TicksAbs) >= DarkDb;
        if (dark && Seen.Wants("radio.nuclear-sky-mail", null)) Seen.Note("radio.nuclear-sky-mail");
        return dark;
    }

    /// <summary>The kilometres between two directions from the planet's centre, on the radio's HF scale.</summary>
    static double KmBetween(Vector3 a, Vector3 b)
    {
        float tiles = WorldPlaces.TilesOfAngle(GenMath.SphericalDistance(a, b));
        return tiles * RadioRulesDef.Current.hfMetresPerWorldTile / 1000.0;
    }

    /// <summary>The HF board's line for a station at <paramref name="tile"/>: the darkest blackout over it, and when its lowest and highest bands come back. Null when none is over it.</summary>
    public static string? BoardText(PlanetTile tile, IEnumerable<BandDef> bands)
    {
        if (darks.Count == 0 || !tile.Valid) return null;
        List<BandDef> hf = bands.Where(band => band.centreMHz > 0).OrderBy(band => band.centreMHz).ToList();
        if (hf.Count == 0) return null;
        Vector3 here = Find.WorldGrid.GetTileCenter(tile).normalized;
        long now = Find.TickManager.TicksAbs;
        NuclearSkyDark? worst = darks.OrderByDescending(d => d.DbAt(hf[0].centreMHz, KmBetween(here, d.centre), now)).First();
        double km = KmBetween(here, worst.centre);
        if (worst.DbAt(hf[0].centreMHz, km, now) < DarkDb) return null;
        BandDef low = hf[0], high = hf[hf.Count - 1];
        string Back(BandDef band) => ((int)(worst.HoursUntilUnder(band.centreMHz, km, now, DarkDb) * GenDate.TicksPerHour)).ToStringTicksToPeriod();
        if (Seen.Wants("radio.nuclear-sky-board", null)) Seen.Note("radio.nuclear-sky-board");
        return "PhobosRadioNuclearSky_Board".Translate(worst.place.Named("PLACE"), low.label.Named("LOW"), Back(low).Named("LOWTIME"),
            high.label.Named("HIGH"), Back(high).Named("HIGHTIME")).Resolve();
    }

    /// <summary>Once a game hour: drops blackouts that faded even on the lowest band.</summary>
    public static void Hourly()
    {
        if (darks.Count == 0) return;
        long now = Find.TickManager.TicksAbs;
        darks.RemoveAll(d => d.DbAt(LowestHfMHz, 0, now) < ForgetDb && now >= d.startTicksAbs);
    }
}

/// <summary>Keeps the darkened skies in the save (Radio 0.276.0, PU8) and drops faded ones each hour.</summary>
public class GameComponent_PhobosNuclearSky : GameComponent
{
    public GameComponent_PhobosNuclearSky(Game game) => NuclearSky.Clear();

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour == 113) NuclearSky.Hourly();
    }

    public override void ExposeData() => NuclearSky.ExposeData();
}
