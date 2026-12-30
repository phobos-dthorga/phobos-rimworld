using System;
using System.Collections.Generic;

namespace Phobos.Industry.Rules;

/// <summary>What the pit's people do about its bare faces (HM388): cover them when the country is dry, all the time, or never.</summary>
public enum PitCover
{
    WhenDry,
    Always,
    Never,
}

/// <summary>What bare faces and a fire in them go by (docs/development/world/open-cut.md, HM387 to HM391): a part of a pit's Def, for a good that burns. All authored [A].</summary>
public class PitFireFigures
{
    // ---- Bare faces (HM387, HM388) ----
    /// <summary>So many kilograms dug and never covered over leave every face bare.</summary>
    public float bareAll = 150000f;
    /// <summary>What a person of middling skill covers in a day, counted by the kilograms that were dug from it.</summary>
    public float coverPerDay = 800f;
    /// <summary>The most of the people that covering all the time takes.</summary>
    public float coverShare = 0.125f;

    // ---- Dry weather (HM389) ----
    /// <summary>A day whose hottest hour is no warmer than the first dries nothing; from the second it dries all it can.</summary>
    public float coolC = 20f, hotC = 35f;
    /// <summary>Yearly rain in millimetres: country with the first or less dries fully, country with the second hardly at all.</summary>
    public float dryRain = 700f, wetRain = 2000f;
    /// <summary>What a day with no heat in it takes off the sum, and the part of the sum that every day takes off.</summary>
    public float damp = 0.5f, fade = 0.03f;
    /// <summary>The sum at which it catches where everything lies bare. With less bare it takes more of it, up to half as much again.</summary>
    public float takes = 10f;
    /// <summary>The share that must lie bare for it to catch at all, and the share people cover down to when it is dry.</summary>
    public float leastBare = 0.3f, safeBare = 0.2f;

    // ---- Burning (HM390) ----
    /// <summary>How many days it burns with nobody there: at the least that lies bare, and with everything bare.</summary>
    public float leastDays = 30f, mostDays = 60f;
    /// <summary>With so many hands or more it goes half as fast again.</summary>
    public float hands = 12f, handsSpeed = 0.5f;
    /// <summary>With water at hand it goes so many times as fast.</summary>
    public float waterSpeed = 2f;

    // ---- Its smoke (HM391) ----
    /// <summary>How far downwind towns are in the smoke, in tiles, how near they are in it whatever the wind, and how wide it spreads to each side, in degrees.</summary>
    public float smokeTiles = 8f, smokeNear = 2f, smokeWidth = 60f;
    /// <summary>The part of a tile's pollution a day of it puts out with everything bare, and the most of its harvest a town in the smoke loses.</summary>
    public float smokePerDay = 0.002f, harvestLost = 0.4f;
    /// <summary>After so many days a town minds, then again each quadrum it still burns; and what it thinks less of the colony each time.</summary>
    public int mindsAfter = 2, mindsAgain = 15;
    public int minds = 3, mindsMore = 5;

    // ---- Putting it right ----
    /// <summary>What makes up for one point of what a town thinks less: silver, or medicine by its potency. A doctor among those who bring it halves the medicine.</summary>
    public float silverEach = 20f, medicineEach = 1f;
    public int doctorSkill = 6;

    public IEnumerable<string> Errors()
    {
        if (bareAll <= 0f || coverPerDay <= 0f || coverShare is < 0f or > 1f) yield return "bareAll and coverPerDay must be above 0, coverShare from 0 to 1";
        if (hotC <= coolC || wetRain <= dryRain || takes <= 0f || fade is < 0f or >= 1f) yield return "hotC must be above coolC, wetRain above dryRain, takes above 0, fade from 0 to below 1";
        if (leastBare is <= 0f or > 1f || safeBare < 0f || safeBare >= leastBare) yield return "leastBare must be above 0 and not above 1, and safeBare below it";
        if (leastDays <= 0f || mostDays < leastDays || hands <= 0f || handsSpeed < 0f || waterSpeed < 1f) yield return "leastDays and hands must be above 0, mostDays not below leastDays, waterSpeed not below 1";
        if (smokePerDay < 0f || harvestLost is < 0f or > 1f || mindsAfter < 0 || mindsAgain < 1 || minds < 0 || mindsMore < 0) yield return "the smoke's figures must not be below 0, harvestLost not above 1, mindsAgain at least 1";
        if (silverEach <= 0f || medicineEach <= 0f) yield return "silverEach and medicineEach must be above 0";
    }
}

/// <summary>
/// Bare coal, dry weather and fire (D'thorga Industry 0.14.0; docs/development/world/open-cut.md, HM387 to HM391). Game-free, with tests. <b>No chance anywhere</b>: heat and rain fill a sum day by day,
/// what lies bare says how much of it is needed, and it is said at half.
/// </summary>
public static class PitFireRule
{
    static double Ramp(double value, double none, double full) => Math.Clamp((value - none) / (full - none), 0.0, 1.0);

    /// <summary>The share of the faces that lies bare, 0 to 1, from the kilograms dug and never covered over.</summary>
    public static double Bare(double open, PitFireFigures f) => Math.Clamp(open / f.bareAll, 0.0, 1.0);

    /// <summary>What a day did to the sum of dry days: heat fills it, the more the less it rains there in a year; cool days empty it, and some of it goes every day.</summary>
    public static double Dry(double before, double hottestC, double rainMm, PitFireFigures f)
    {
        double heat = Ramp(hottestC, f.coolC, f.hotC), country = 1.0 - 0.85 * Ramp(rainMm, f.dryRain, f.wetRain);
        return Math.Max(0.0, before * (1.0 - f.fade) + heat * country - f.damp * (1.0 - heat));
    }

    /// <summary>The sum at which faces so bare catch; null where too little lies bare to catch at all.</summary>
    public static double? CatchesAt(double bare, PitFireFigures f) => bare < f.leastBare ? null : f.takes * (1.0 + 0.5 * (1.0 - bare) / Math.Max(1e-6, 1.0 - f.leastBare));

    /// <summary>Whether it is dry enough to say so: half of what they would catch at.</summary>
    public static bool Warns(double dry, double bare, PitFireFigures f) => CatchesAt(bare, f) is { } at && dry >= at / 2.0;

    public static bool Catches(double dry, double bare, PitFireFigures f) => CatchesAt(bare, f) is { } at && dry >= at;

    /// <summary>
    /// The part of the people who cover now, 0 to 1. All the time: no more than an eighth, and no more than there is to cover. When it is dry: everybody, until too little lies bare to catch.
    /// </summary>
    /// <param name="hands">How many people's work a day of those there comes to.</param>
    /// <param name="idle">There is nothing to dig, or no room for it, so nobody is taken from the digging.</param>
    public static double Covering(PitCover order, double open, double dry, double hands, bool idle, PitFireFigures f)
    {
        if (order == PitCover.Never || open <= 0.0 || hands <= 0.0) return 0.0;
        if (idle) return 1.0;
        double bare = Bare(open, f);
        // By the sum at which the least bare would be warned of, so that they do not stop and start as they cover.
        if (order == PitCover.WhenDry) return bare > f.safeBare && dry >= f.takes / 2.0 ? 1.0 : 0.0;
        return Math.Min(f.coverShare, open / (hands * f.coverPerDay));
    }

    /// <summary>What still lies open after a day's digging and covering, in kilograms.</summary>
    public static double Open(double before, double dug, double coveredBy, PitFireFigures f) => Math.Max(0.0, before + Math.Max(0.0, dug) - Math.Max(0.0, coveredBy) * f.coverPerDay);

    /// <summary>How many days a fire takes to burn out with nobody at it.</summary>
    public static double Lasts(double bare, PitFireFigures f) => f.leastDays + (f.mostDays - f.leastDays) * Ramp(bare, f.leastBare, 1.0);

    /// <summary>How many of those days one day is worth, by who fights it and whether there is water.</summary>
    public static double Fought(double hands, bool water, PitFireFigures f) => (1.0 + f.handsSpeed * Math.Clamp(hands / f.hands, 0.0, 1.0)) * (water ? f.waterSpeed : 1.0);

    /// <summary>Whether a town lies in the smoke: near enough, and downwind of it or right beside it.</summary>
    /// <param name="offWind">How far its direction is from straight downwind, in degrees.</param>
    public static bool InSmoke(double tiles, double offWind, PitFireFigures f) => tiles <= f.smokeNear || tiles <= f.smokeTiles && Math.Abs(offWind) <= f.smokeWidth;

    /// <summary>What towns in the smoke think less of whoever's pit it is, after so many days of it; 0 on most days.</summary>
    public static int Minds(int day, PitFireFigures f) => day == f.mindsAfter ? f.minds : day > f.mindsAfter && (day - f.mindsAfter) % f.mindsAgain == 0 ? f.mindsMore : 0;

    /// <summary>What makes up for it: silver, and medicine by its potency with a doctor or without.</summary>
    public static int Silver(int owed, PitFireFigures f) => (int)Math.Ceiling(owed * f.silverEach);
    public static double Medicine(int owed, bool doctor, PitFireFigures f) => owed * f.medicineEach * (doctor ? 0.5 : 1.0);
}
