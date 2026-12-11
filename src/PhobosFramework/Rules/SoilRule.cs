using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a kilogram of something spread on a field gives the soil, as shares of its weight (Framework 0.434.0; docs/development/farming-soil.md). Elements, never
/// oxides: potash's 56.6 % is potassium, where a sack would say 68 % K2O. Game-free; XML fills the fields.
/// </summary>
public sealed class SoilGood
{
    /// <summary>Nitrogen a crop can take at once.</summary>
    public double nitrogen;
    /// <summary>Nitrogen bound in living matter, freed over weeks as it rots.</summary>
    public double slowNitrogen;
    public double phosphorus;
    public double potassium;
    /// <summary>Carbon that is still there as humus once the quick part has rotted away.</summary>
    public double carbon;
    /// <summary>What it does against acid, beside the same weight of pure limestone (1): quicklime 1.78.</summary>
    public double lime;
    /// <summary>The share of its weight that lies on the ground as a cover, a mulch, and rots there over months, 0 to 1 (Framework 0.618.0, wood chips). Its
    /// <see cref="carbon"/> reaches the soil as it rots, not at once.</summary>
    public double cover;
    /// <summary>Ready nitrogen a gram of the cover takes up while it rots, grams. What eats wood takes nitrogen from the soil first and gives it back as the cover
    /// rots away, so it is lent, never lost.</summary>
    public double holdsNitrogen;

    public bool Feeds => nitrogen > 0 || slowNitrogen > 0 || phosphorus > 0 || potassium > 0;
    /// <summary>Whether it is spread as a cover.</summary>
    public bool Covers => cover > 0;
    /// <summary>Whether it is spread for the lime in it. Potash takes up acid too, but is spread for its potassium.</summary>
    public bool Sweetens => lime > 0 && !Feeds;
}

/// <summary>A nutrient a crop can run short of.</summary>
public enum SoilNutrient
{
    Nitrogen,
    Phosphorus,
    Potassium,
}

/// <summary>What has to lie in a square's soil for its crop to want no more of it, in grams, and what the crop leaves behind.</summary>
public readonly struct SoilNeed
{
    public readonly double Nitrogen, Phosphorus, Potassium;
    /// <summary>Nitrogen a legume leaves in the ground for the next crop, grams.</summary>
    public readonly double Leaves;

    public SoilNeed(double nitrogen, double phosphorus, double potassium, double leaves = 0)
    {
        Nitrogen = nitrogen;
        Phosphorus = phosphorus;
        Potassium = potassium;
        Leaves = leaves;
    }

    public double Of(SoilNutrient nutrient) => nutrient switch
    {
        SoilNutrient.Nitrogen => Nitrogen,
        SoilNutrient.Phosphorus => Phosphorus,
        _ => Potassium,
    };
}

/// <summary>What each step of care adds to a harvest, as shares of the plain game's. None is ever below nothing.</summary>
public readonly struct SoilShares
{
    public readonly double Tilled, Nitrogen, Phosphorus, Potassium, Acidity, Carbon;
    /// <summary>What a cover adds by keeping water in, on dry land (Framework 0.618.0).</summary>
    public readonly double Cover;

    public SoilShares(double tilled, double nitrogen, double phosphorus, double potassium, double acidity, double carbon, double cover = 0)
    {
        Tilled = tilled;
        Nitrogen = nitrogen;
        Phosphorus = phosphorus;
        Potassium = potassium;
        Acidity = acidity;
        Carbon = carbon;
        Cover = cover;
    }

    public double Of(SoilNutrient nutrient) => nutrient switch
    {
        SoilNutrient.Nitrogen => Nitrogen,
        SoilNutrient.Phosphorus => Phosphorus,
        _ => Potassium,
    };

    /// <summary>What a harvest is multiplied by.</summary>
    public double Factor => 1 + Tilled + Nitrogen + Phosphorus + Potassium + Acidity + Carbon + Cover;
}

/// <summary>
/// The soil's starting figures, in one place: XML may change any of them. Those from a source say so in docs/development/farming-soil.md; the rest are authored.
/// The great squeeze is <see cref="soilKilograms"/>: a crop here grows in days and a colony lives a few years, so a square's soil is a ninth as much as a real one's,
/// and sours, sweetens and gathers humus nine times as fast. What a crop takes, and what lime and fertiliser hold, are real weights.
/// </summary>
public sealed class SoilFigures
{
    // ---- The land as it was found ----
    /// <summary>The pH that soils gather at where more water could evaporate than falls (limestone holds it there), and where more falls (aluminium does): Slessarev
    /// and others, Nature, 2016, as measured in water.</summary>
    public double dryPh = 8.2, wetPh = 5.1;
    /// <summary>How much lower the same soil reads in weak calcium chloride, the way Australian laboratories measure it and this mod shows it.</summary>
    public double saltReadsLower = 0.6;
    /// <summary>Evaporation a year for each degree of the year's mean warmth, millimetres (Holdridge).</summary>
    public double evaporationPerDegree = 58.93;
    /// <summary>How far either side of the balance the step from one kind of soil to the other is spread, millimetres a year.</summary>
    public double balanceWidth = 200;
    /// <summary>How much higher the pH stands over limestone or marble.</summary>
    public double limestoneLifts = 0.9;
    /// <summary>How far one field may differ from the land's own pH, either way.</summary>
    public double fieldsDiffer = 0.25;
    /// <summary>Carbon in the soil, per cent of its weight: dry land, wet land, and what cold adds, as rot is slow there.</summary>
    public double dryCarbon = 0.8, wetCarbon = 2, coldCarbon = 1.5;
    /// <summary>The year's mean warmth at and above which cold adds nothing, and the one at and below which it adds all of it, °C.</summary>
    public double warm = 15, cold = -5;

    // ---- The soil that is worked ----
    /// <summary>The soil a crop roots in under one square, kilograms: a ninth of the real top ten centimetres.</summary>
    public double soilKilograms = 32;
    /// <summary>Pure limestone that raises a square's pH by one in soil of 2 % carbon, grams: a ninth of a real loam's four tonnes a hectare.</summary>
    public double limestonePerPh = 100;
    /// <summary>What the pH's firmness owes to humus: the share it keeps with no carbon at all, rising in a straight line through 1 at 2 %.</summary>
    public double firmnessBare = 0.5;
    public double carbonReference = 2;
    /// <summary>Half of what lime or acid is in the ground has acted after this many days.</summary>
    public double limeHalfDays = 4;
    /// <summary>Half of the way back to the land's own pH and carbon, days.</summary>
    public double phHalfDays = 360, carbonHalfDays = 240;
    /// <summary>Half of the ready nitrogen has washed away after this many days, at a metre of rain a year and 2 % carbon.</summary>
    public double washHalfDays = 20;
    /// <summary>Half of the bound nitrogen has been freed after this many days: a real season, squeezed as a crop is.</summary>
    public double slowHalfDays = 20;
    /// <summary>Pure limestone that undoes the acid a gram of nitrogen makes, grams (Limestone Coast Landscape Board, 2021, for urea).</summary>
    public double limestonePerNitrogen = 1.8;
    public double leastPh = 3.5, mostPh = 8.5;

    // ---- What a crop wants ----
    /// <summary>The share of the nitrogen in the ground that a crop gets into its harvest; phosphorus and potassium that are not taken stay where they are.</summary>
    public double nitrogenTaken = 0.5;
    /// <summary>The least nitrogen any crop wants, grams a square: a flower weighs nothing at harvest and still grew.</summary>
    public double leastNitrogen = 1;
    /// <summary>The share of a legume's nitrogen it leaves behind for the next crop.</summary>
    public double legumeLeaves = 0.5;

    // ---- What care adds to a harvest ----
    public double ploughedAdds = 0.04, cultivatedAdds = 0.02, nitrogenAdds = 0.10, phosphorusAdds = 0.04, potassiumAdds = 0.03, acidityAdds = 0.06, carbonAdds = 0.03;
    /// <summary>The pH (in calcium chloride) that earns nothing on the sour side, the two it earns all between, and the one that earns nothing on the chalky side.</summary>
    public double sourPh = 4.8, goodFromPh = 5.5, goodToPh = 7.2, chalkyPh = 8;
    /// <summary>Carbon above the land's own that earns all of its share, per cent of the soil's weight.</summary>
    public double carbonForAll = 1.5;
    /// <summary>The share of its carbon a ploughing burns off, and a cultivating.</summary>
    public double ploughedBurns = 0.03, cultivatedBurns = 0.01;

    // ---- When hands act ----
    /// <summary>The pH lime is spread to reach.</summary>
    public double limeToPh = 6.2;
    /// <summary>A nutrient is topped up once less than this share of what the crop wants is there, to this share.</summary>
    public double feedBelow = 0.6, feedTo = 1.15;

    // ---- A cover of mulch (Framework 0.618.0) ----
    /// <summary>A full cover, grams a square: a thin layer of wood chips, a ninth of a real one's weight as the soil is a ninth [A]. One log's chips cover a square.</summary>
    public double coverFull = 400;
    /// <summary>Half of a cover has rotted after this many days: wood chips last about a real year on the ground, squeezed as everything else in the soil is [A].</summary>
    public double coverHalfDays = 40;
    /// <summary>A cover is topped up once less than this share of a full one is left.</summary>
    public double coverTopUp = 0.5;
    /// <summary>What a full cover adds to a harvest by keeping water in the ground, on the driest land [A]. Mulch matters most where water is short.</summary>
    public double coverDryAdds = 0.05;
    /// <summary>The rain a year, as a share of a metre, at and below which a cover earns all of its dry-land share; it earns nothing at a metre or more.</summary>
    public double coverDryBelow = 0.25;
    /// <summary>What a full cover adds to a harvest where the soil rules are off: one flat share, generous by the owner's word ("much more generous than just
    /// 2.5%", 12 Dec 2026) [A].</summary>
    public double coverPlainAdds = 0.20;
}

/// <summary>What the land gives a field to begin with, and how hard the rain washes it.</summary>
public readonly struct SoilSite
{
    /// <summary>In calcium chloride.</summary>
    public readonly double Ph;
    /// <summary>Per cent of the soil's weight.</summary>
    public readonly double Carbon;
    /// <summary>How fast nitrogen washes away beside a metre of rain a year.</summary>
    public readonly double Washing;

    public SoilSite(double ph, double carbon, double washing)
    {
        Ph = ph;
        Carbon = carbon;
        Washing = washing;
    }
}

/// <summary>
/// One field's soil, as averages over its squares, in grams a square. A nutrient is kept in two parts, so that a field cut plant by plant is never counted twice: what
/// lies under the squares still to be cut, and what is left under those already cut (<see cref="cut"/> of them).
/// </summary>
public sealed class SoilState
{
    public double ph, carbon;
    /// <summary>Lime that has not acted yet, as pure limestone, grams a square; below nothing it is acid still to come.</summary>
    public double pending;
    /// <summary>Nitrogen bound in living matter, grams a square.</summary>
    public double slow;
    public double nitrogen, phosphorus, potassium;
    public double nitrogenLeft, phosphorusLeft, potassiumLeft;
    /// <summary>The share of the field cut since it was last whole, 0 to below 1.</summary>
    public double cut;
    /// <summary>What the last tilling adds to this crop, until the whole field has been cut.</summary>
    public double tilled;
    /// <summary>A cover lying on the ground, grams a square, and the carbon in it still to reach the soil as it rots (Framework 0.618.0).</summary>
    public double cover, coverCarbon;
    /// <summary>Nitrogen the rotting cover has taken up, grams a square, given back as it rots away.</summary>
    public double held;

    public static SoilState Found(SoilSite site) => new() { ph = site.Ph, carbon = site.Carbon };

    /// <summary>What lies in the ground over the whole field, cut or not, grams a square.</summary>
    public double All(SoilNutrient nutrient) => nutrient switch
    {
        SoilNutrient.Nitrogen => nitrogen + nitrogenLeft,
        SoilNutrient.Phosphorus => phosphorus + phosphorusLeft,
        _ => potassium + potassiumLeft,
    };

    /// <summary>What lies under a square that still has its crop, grams.</summary>
    public double Under(SoilNutrient nutrient)
    {
        double standing = nutrient switch
        {
            SoilNutrient.Nitrogen => nitrogen,
            SoilNutrient.Phosphorus => phosphorus,
            _ => potassium,
        };
        return standing / Math.Max(1 - cut, SoilRule.Least);
    }
}

/// <summary>
/// How a field's soil changes and what it gives a crop (Framework 0.434.0; docs/development/farming-soil.md, "Field care"). Everything here is worked out in one step
/// over any stretch of time, so a field costs nothing between events and could be worked out for a farm nobody is watching. Game-free.
/// </summary>
public static class SoilRule
{
    internal const double Least = 1e-9;

    /// <summary>
    /// The land's own soil from its weather and rock. Where less rain falls than could evaporate, limestone gathers in the ground and holds it alkaline; where more
    /// falls, it is washed out and the ground turns sour. Soils in between are few, so the step is steep.
    /// </summary>
    /// <param name="rainfall">Millimetres a year.</param>
    /// <param name="celsius">The year's mean.</param>
    /// <param name="differs">Where this field lies in the spread between fields, -1 to 1.</param>
    public static SoilSite Site(SoilFigures f, double rainfall, double celsius, bool limestone, double differs = 0)
    {
        double evaporation = f.evaporationPerDegree * Math.Clamp(celsius, 0, 30);
        double wet = Step((rainfall - evaporation + f.balanceWidth) / Math.Max(2 * f.balanceWidth, Least));
        double ph = f.dryPh + (f.wetPh - f.dryPh) * wet - f.saltReadsLower;
        if (limestone) ph = Math.Max(ph, Math.Min(ph + f.limestoneLifts, f.dryPh - f.saltReadsLower));
        ph = Math.Clamp(ph + f.fieldsDiffer * Math.Clamp(differs, -1, 1), f.leastPh, f.mostPh);
        double chill = Math.Clamp((f.warm - celsius) / Math.Max(f.warm - f.cold, Least), 0, 1);
        double carbon = f.dryCarbon + (f.wetCarbon - f.dryCarbon + f.coldCarbon * chill) * wet;
        return new SoilSite(ph, carbon, Math.Clamp(rainfall / 1000, 0.2, 2.5));
    }

    static double Step(double x)
    {
        x = Math.Clamp(x, 0, 1);
        return x * x * (3 - 2 * x);
    }

    /// <summary>Pure limestone that raises this soil's pH by one, grams a square: humus takes up acid and lime alike.</summary>
    public static double PerPh(SoilFigures f, SoilState s) =>
        Math.Max(f.limestonePerPh * (f.firmnessBare + (1 - f.firmnessBare) * s.carbon / Math.Max(f.carbonReference, Least)), Least);

    /// <summary>Nitrogen's rate of washing away, a day: rain drives it and humus holds on.</summary>
    static double Washing(SoilFigures f, SoilSite site, SoilState s) =>
        Rate(f.washHalfDays) * site.Washing * Math.Clamp(f.carbonReference / Math.Max(s.carbon, Least), 0.4, 2);

    static double Rate(double halfDays) => Math.Log(2) / Math.Max(halfDays, Least);

    /// <summary>Lets days pass: living matter rots and frees its nitrogen, rain washes nitrogen out, lime and acid act, and the land draws the soil back towards what it
    /// was. Each is solved exactly; the rates are those at the start, so a long stretch in one go differs a little from the same stretch day by day.</summary>
    public static void Pass(SoilFigures f, SoilSite site, SoilState s, double days)
    {
        if (days <= 0) return;
        Rot(f, s, days);
        double wash = Washing(f, site, s), rot = Rate(f.slowHalfDays);
        double kept = Math.Exp(-wash * days), still = Math.Exp(-rot * days);
        double freed = s.slow * (1 - still);
        // What is freed washes away as it comes: the sum of the two, solved.
        double reached = Math.Abs(wash - rot) < 1e-6 ? s.slow * rot * days * kept : s.slow * rot / (wash - rot) * (still - kept);
        s.slow *= still;
        s.nitrogen *= kept;
        s.nitrogenLeft *= kept;
        Give(s, SoilNutrient.Nitrogen, reached);
        s.pending -= f.limestonePerNitrogen * freed;

        double acts = s.pending * (1 - Math.Exp(-Rate(f.limeHalfDays) * days));
        s.pending -= acts;
        s.ph += acts / PerPh(f, s);
        s.ph = site.Ph + (s.ph - site.Ph) * Math.Exp(-Rate(f.phHalfDays) * days);
        s.ph = Math.Clamp(s.ph, f.leastPh, f.mostPh);
        s.carbon = site.Carbon + (s.carbon - site.Carbon) * Math.Exp(-Rate(f.carbonHalfDays) * days);
    }

    /// <summary>A cover rots away (Framework 0.618.0): its carbon goes into the soil as humus and the nitrogen it took up comes back, both in step with it.</summary>
    static void Rot(SoilFigures f, SoilState s, double days)
    {
        if (s.cover <= 0 && s.held <= 0) return;
        double rotted = 1 - Math.Exp(-Rate(f.coverHalfDays) * days);
        s.carbon += s.coverCarbon * rotted / (f.soilKilograms * 1000) * 100;
        s.coverCarbon -= s.coverCarbon * rotted;
        s.cover -= s.cover * rotted;
        double back = s.held * rotted;
        s.held -= back;
        Give(s, SoilNutrient.Nitrogen, back);
        if (s.cover < Least) s.cover = s.coverCarbon = 0;
    }

    /// <summary>How much of a full cover lies on the ground, 0 to 1.</summary>
    public static double CoverShare(SoilFigures f, SoilState s) => Math.Clamp(s.cover / Math.Max(f.coverFull, Least), 0, 1);

    /// <summary>How dry the land is for a cover's sake, 0 (a metre of rain a year or more) to 1 (<see cref="SoilFigures.coverDryBelow"/> or less).</summary>
    public static double Dryness(SoilFigures f, SoilSite site) => Math.Clamp((1 - site.Washing) / Math.Max(1 - f.coverDryBelow, Least), 0, 1);

    /// <summary>What a harvest is multiplied by where the soil rules are off and only the cover counts.</summary>
    public static double PlainFactor(SoilFigures f, SoilState s) => 1 + f.coverPlainAdds * CoverShare(f, s);

    /// <summary>The grams of this to spread on each square to bring the cover back to full. Nothing while more than <see cref="SoilFigures.coverTopUp"/> of it is left.</summary>
    public static double CoverWanted(SoilFigures f, SoilState s, SoilGood good) =>
        !good.Covers || CoverShare(f, s) >= f.coverTopUp ? 0 : Math.Max(0, f.coverFull - s.cover) / good.cover;

    static void Give(SoilState s, SoilNutrient nutrient, double grams)
    {
        double standing = grams * (1 - s.cut), left = grams * s.cut;
        switch (nutrient)
        {
            case SoilNutrient.Nitrogen:
                s.nitrogen += standing;
                s.nitrogenLeft += left;
                break;
            case SoilNutrient.Phosphorus:
                s.phosphorus += standing;
                s.phosphorusLeft += left;
                break;
            default:
                s.potassium += standing;
                s.potassiumLeft += left;
                break;
        }
    }

    /// <summary>Something is spread, this many grams of it on every square (an average: half the field at 10 grams is 5).</summary>
    public static void Spread(SoilFigures f, SoilState s, SoilGood good, double grams)
    {
        if (grams <= 0) return;
        Give(s, SoilNutrient.Nitrogen, good.nitrogen * grams);
        Give(s, SoilNutrient.Phosphorus, good.phosphorus * grams);
        Give(s, SoilNutrient.Potassium, good.potassium * grams);
        s.slow += good.slowNitrogen * grams;
        // A cover's share lies on top and gives its carbon as it rots (Rot); the rest is mixed in at once.
        double covering = Math.Clamp(good.cover, 0, 1) * grams;
        s.cover += covering;
        s.coverCarbon += good.carbon * covering;
        s.carbon += good.carbon * (grams - covering) / (f.soilKilograms * 1000) * 100;
        double taken = Math.Min(Math.Max(s.nitrogen, 0), good.holdsNitrogen * covering);
        s.nitrogen -= taken;
        s.held += taken;
        s.pending += (good.lime - good.nitrogen * f.limestonePerNitrogen) * grams;
    }

    /// <summary>What a crop wants in the ground, from its harvest's weight on a square and what a kilogram of that harvest holds, in grams.</summary>
    public static SoilNeed Need(SoilFigures f, double harvestKilograms, double nitrogen, double phosphorus, double potassium, bool legume)
    {
        double kilograms = Math.Max(0, harvestKilograms);
        double taken = nitrogen * kilograms;
        if (legume) return new SoilNeed(0, phosphorus * kilograms, potassium * kilograms, taken * f.legumeLeaves);
        return new SoilNeed(Math.Max(taken / Math.Max(f.nitrogenTaken, Least), f.leastNitrogen), phosphorus * kilograms, potassium * kilograms);
    }

    /// <summary>What care adds to the harvest of a square that still has its crop.</summary>
    public static SoilShares Shares(SoilFigures f, SoilSite site, SoilState s, SoilNeed need) => new(
        Math.Max(0, s.tilled),
        f.nitrogenAdds * Met(s, need, SoilNutrient.Nitrogen),
        f.phosphorusAdds * Met(s, need, SoilNutrient.Phosphorus),
        f.potassiumAdds * Met(s, need, SoilNutrient.Potassium),
        f.acidityAdds * PhShare(f, s.ph),
        f.carbonAdds * Math.Clamp((s.carbon - site.Carbon) / Math.Max(f.carbonForAll, Least), 0, 1),
        f.coverDryAdds * CoverShare(f, s) * Dryness(f, site));

    /// <summary>How much of what the crop wants is there, 0 to 1; nothing for a crop that wants none (a legume and nitrogen).</summary>
    public static double Met(SoilState s, SoilNeed need, SoilNutrient nutrient)
    {
        double wanted = need.Of(nutrient);
        return wanted <= 0 ? 0 : Math.Clamp(s.Under(nutrient) / wanted, 0, 1);
    }

    /// <summary>How much of acidity's share this pH earns, 0 to 1.</summary>
    public static double PhShare(SoilFigures f, double ph)
    {
        if (ph < f.goodFromPh) return Math.Clamp((ph - f.sourPh) / Math.Max(f.goodFromPh - f.sourPh, Least), 0, 1);
        if (ph > f.goodToPh) return Math.Clamp((f.chalkyPh - ph) / Math.Max(f.chalkyPh - f.goodToPh, Least), 0, 1);
        return 1;
    }

    /// <summary>
    /// One plant is cut from a field of this many squares: it has used what lay under it, up to what it wants; what it did not want stays there, and a legume leaves its
    /// own. Once as many have been cut as the field has squares, the field is whole again and the last tilling is spent.
    /// </summary>
    public static void Cut(SoilFigures f, SoilState s, SoilNeed need, int squares)
    {
        if (squares <= 0) return;
        double one = 1.0 / squares;
        Take(s, ref s.nitrogen, ref s.nitrogenLeft, need.Nitrogen, one);
        Take(s, ref s.phosphorus, ref s.phosphorusLeft, need.Phosphorus, one);
        Take(s, ref s.potassium, ref s.potassiumLeft, need.Potassium, one);
        s.nitrogenLeft += need.Leaves * one;
        s.pending -= f.limestonePerNitrogen * need.Leaves * one;
        s.cut += one;
        if (s.cut < 1 - one / 2) return;
        Whole(s);
        s.tilled = 0;
    }

    static void Take(SoilState s, ref double standing, ref double left, double wanted, double one)
    {
        double there = standing / Math.Max(1 - s.cut, one);
        double share = Math.Min(there * one, standing);
        standing -= share;
        left += Math.Max(0, share - wanted * one);
    }

    static void Whole(SoilState s)
    {
        s.nitrogen += s.nitrogenLeft;
        s.phosphorus += s.phosphorusLeft;
        s.potassium += s.potassiumLeft;
        s.nitrogenLeft = s.phosphorusLeft = s.potassiumLeft = 0;
        s.cut = 0;
    }

    /// <summary>The field has been turned over, deeply (ploughed) or lightly (cultivated): better for the crop to come, and air burns off a little humus, whose
    /// nitrogen is not counted.</summary>
    public static void Till(SoilFigures f, SoilState s, bool deeply)
    {
        Whole(s);
        s.tilled = Math.Max(s.tilled, deeply ? f.ploughedAdds : f.cultivatedAdds);
        s.carbon *= 1 - (deeply ? f.ploughedBurns : f.cultivatedBurns);
    }

    /// <summary>The field has been made larger: the new squares are the land as it was found, with nothing spread on them.</summary>
    public static void Grow(SoilSite site, SoilState s, int before, int now)
    {
        if (before <= 0 || now <= before) return;
        double old = (double)before / now;
        s.ph = site.Ph + (s.ph - site.Ph) * old;
        s.carbon = site.Carbon + (s.carbon - site.Carbon) * old;
        s.pending *= old;
        s.slow *= old;
        s.nitrogen *= old;
        s.phosphorus *= old;
        s.potassium *= old;
        s.nitrogenLeft *= old;
        s.phosphorusLeft *= old;
        s.potassiumLeft *= old;
        s.cut *= old;
        s.tilled *= old;
        s.cover *= old;
        s.coverCarbon *= old;
        s.held *= old;
    }

    /// <summary>The grams of this to spread on each square to bring the soil to the pH wanted, counting lime and acid that have not acted yet. Nothing for soil already
    /// sweet enough to earn its share.</summary>
    public static double LimeWanted(SoilFigures f, SoilState s, SoilGood good)
    {
        if (!good.Sweetens) return 0;
        double perPh = PerPh(f, s), comes = s.ph + s.pending / perPh;
        return comes >= f.goodFromPh ? 0 : (f.limeToPh - comes) * perPh / good.lime;
    }

    /// <summary>The nutrient something is spread for: the one it holds most of beside what a crop wants, which is the one it holds most of.</summary>
    public static SoilNutrient MainOf(SoilGood good) => good.nitrogen + good.slowNitrogen >= Math.Max(good.phosphorus, good.potassium) ? SoilNutrient.Nitrogen
        : good.phosphorus >= good.potassium ? SoilNutrient.Phosphorus : SoilNutrient.Potassium;

    /// <summary>The grams of this to spread on each square to feed the crop, counted by its main nutrient. Nothing while there is still enough.</summary>
    public static double FeedWanted(SoilFigures f, SoilState s, SoilNeed need, SoilGood good)
    {
        if (!good.Feeds) return 0;
        SoilNutrient main = MainOf(good);
        double wanted = need.Of(main), holds = main switch
        {
            SoilNutrient.Nitrogen => good.nitrogen + good.slowNitrogen,
            SoilNutrient.Phosphorus => good.phosphorus,
            _ => good.potassium,
        };
        double there = s.Under(main);
        return wanted <= 0 || holds <= 0 || there >= wanted * f.feedBelow ? 0 : (wanted * f.feedTo - there) / holds;
    }
}
