using System;
using System.Collections.Generic;
using System.Linq;

namespace Phobos.Industry.Rules;

/// <summary>What size does to a plant that is copied large (D'thorga Industry 0.30.0; docs/development/world/scale-up.md, HM440 to HM457). Every figure is authored [A] unless it says otherwise.</summary>
public class ScaleUpFigures
{
    /// <summary>A quadrum counts as worked with this many hours at work, of its 360, and this many such quadrums are a working year (HM441).</summary>
    public double workingHours = 180.0;
    public int workingQuadrums = 4;
    /// <summary>What it costs grows by size to this power: the six-tenths rule of plant builders (HM446).</summary>
    public double costPower = 0.6;
    /// <summary>How many people it wants grows by size to this power (HM452), and how long one of them works in a day.</summary>
    public double handsPower = 0.3, shiftHours = 8.0;
    /// <summary>A process that gives off heat yields so much less for each ten times in size, where its reaction gives <see cref="fullHeat"/> megajoules a kilogram or more; less heat, less lost (HM448).</summary>
    public double lossEachTen = 0.04, fullHeat = 3.0;
    /// <summary>What extra cooling adds to the cost; with it, nothing is lost.</summary>
    public double coolingCost = 0.15;
    /// <summary>A process that wants heat burns so much less for each ten times in size (HM449), and never less than this share.</summary>
    public double savedEachTen = 0.08, leastBurnt = 0.7;
    /// <summary>How many components mend a part that is worn through, in a plant of the pilot's size.</summary>
    public double componentsEachPart = 2.0;
    /// <summary>The smoke of a tonne of fuel a day, as the part of a tile's pollution it puts out in a quadrum, and the most any works does.</summary>
    public double smokeEachTonne = 0.01, mostSmoke = 0.03;
    /// <summary>The cement its foundations and shell take, for each of steel in the pilot, where the pilot has none of its own.</summary>
    public double cementEachSteel = 0.5;
    /// <summary>How long a stage takes one person, in days, in a works of the pilot's size.</summary>
    public double stageDays = 4.0;
    // ---- A works at work (0.31.0) ----
    /// <summary>How many places there are for each person it wants, so that more of the less skilled can do the same.</summary>
    public double placesEach = 1.5;
    /// <summary>It has room for so many days of what it takes and of what it makes, and for no less than this, in kilograms.</summary>
    public double daysOfFeed = 15.0, daysOfGoods = 20.0, leastRoom = 3000.0;
    /// <summary>By-products over so many days' make are tipped.</summary>
    public int tipDays = 10;
    /// <summary>How long it stands still while it is changed to newer plans, in days (HM443).</summary>
    public int refitDays = 5;
}

/// <summary>A works' run: so many days, and so many whole pieces of each good in them.</summary>
public sealed record WorksRun(int Days, IReadOnlyList<int> Pieces);

/// <summary>
/// The sums of a works copied from a pilot plant (D'thorga Industry 0.30.0). Game-free, with tests, and no chance anywhere: <b>what the plans say is what the works does</b> (HM450).
/// </summary>
public static class ScaleUpRule
{
    /// <summary>The sizes offered, in times the pilot: round figures, as far as anybody could pay for (HM445).</summary>
    public static readonly IReadOnlyList<int> Sizes = new[] { 2, 3, 4, 5, 6, 8, 10, 12, 15, 20, 25, 30, 40, 50, 60, 80, 100, 125, 150, 200, 300, 400, 500, 750, 1000 };

    /// <summary>The size offered that is nearest to one asked for.</summary>
    public static int Nearest(double size) => Sizes.OrderBy(each => Math.Abs(each - size)).First();

    /// <summary>Which quadrums of a book make up its working year: the latest that count, or none when there are too few yet.</summary>
    /// <param name="hoursWorked">The hours it worked in each quadrum kept, the oldest first.</param>
    public static IReadOnlyList<int> Year(IReadOnlyList<double> hoursWorked, ScaleUpFigures f)
    {
        List<int> good = Enumerable.Range(0, hoursWorked.Count).Where(i => hoursWorked[i] >= f.workingHours).ToList();
        return good.Count < f.workingQuadrums ? Array.Empty<int>() : good.Skip(good.Count - f.workingQuadrums).ToList();
    }

    public static int Counted(IReadOnlyList<double> hoursWorked, ScaleUpFigures f) => Math.Min(f.workingQuadrums, hoursWorked.Count(hours => hours >= f.workingHours));

    static double Tens(double size) => Math.Log10(Math.Max(1.0, Clean(size)));

    /// <summary>How many times the pilot's cost it costs.</summary>
    public static double Cost(double size, bool cooled, ScaleUpFigures f) => Math.Pow(Math.Max(1.0, Clean(size)), f.costPower) * (cooled ? 1.0 + f.coolingCost : 1.0);

    /// <summary>The share of what it makes that is lost because it runs hotter than its pilot did. Nothing for a process that gives off no heat, or with extra cooling.</summary>
    /// <param name="heat">The heat its reaction gives, megajoules for each kilogram made; below 0 it wants heat.</param>
    public static double Lost(double size, double heat, bool cooled, ScaleUpFigures f) =>
        cooled || !(heat > 0.0) ? 0.0 : Math.Clamp(f.lossEachTen * Tens(size) * Math.Min(1.0, heat / f.fullHeat), 0.0, 0.5);

    /// <summary>The share of the pilot's fuel it burns, piece for piece: less in a process that wants heat, as less is lost through its walls.</summary>
    public static double Burnt(double size, bool wantsHeat, ScaleUpFigures f) => wantsHeat ? Math.Max(f.leastBurnt, 1.0 - f.savedEachTen * Tens(size)) : 1.0;

    /// <summary>How many people it wants: the pilot's hours by size, and never nobody.</summary>
    /// <param name="hoursADay">The hours a day people spent on the pilot, mending counted in.</param>
    public static int Hands(double hoursADay, double size, ScaleUpFigures f) => Math.Max(1, (int)Math.Ceiling(Math.Max(Clean(hoursADay), 1.0) / f.shiftHours * Math.Pow(Math.Max(1.0, Clean(size)), f.handsPower) - 1e-9));

    /// <summary>How many people can work in one that wants so many.</summary>
    public static int Places(int wanted, ScaleUpFigures f) => Math.Max(1, (int)Math.Ceiling(Math.Max(1, wanted) * f.placesEach - 1e-9));

    /// <summary>How much of its full day's work is done by those who are there: all of it with as many of middling skill as it wants, and never more.</summary>
    /// <param name="middling">What those there do, in people of middling skill.</param>
    public static double Crew(double middling, int wanted) => Math.Clamp(Clean(middling) / Math.Max(1, wanted), 0.0, 1.0);

    /// <summary>What it has room for, in kilograms: days of feed and goods, and always three runs of feed, since a third of the room is kept for goods.</summary>
    public static double Holds(double feedADay, double goodsADay, int runDays, ScaleUpFigures f) =>
        Math.Max(f.leastRoom, Math.Max(Clean(feedADay) * f.daysOfFeed + Clean(goodsADay) * f.daysOfGoods, 3.0 * Math.Max(1, runDays) * Math.Max(Clean(feedADay), Clean(goodsADay))));

    /// <summary>What is worn after a day at work, in components.</summary>
    /// <param name="due">What was worn before, in components.</param>
    /// <param name="aQuadrum">What a quadrum of full work wears.</param>
    /// <param name="share">How much of a full day's work was done.</param>
    public static double Worn(double due, int aQuadrum, int daysInQuadrum, double share) => Clean(due) + Math.Max(0, aQuadrum) * Math.Clamp(Clean(share), 0.0, 1.0) / Math.Max(1, daysInQuadrum);

    /// <summary>How many whole components would mend what is worn.</summary>
    public static int Wants(double due) => (int)Math.Min(int.MaxValue / 4, Math.Floor(Clean(due) + 1e-9));

    /// <summary>Whether it can go on: what is worn and not mended is still less than a quadrum's.</summary>
    public static bool Mended(double due, int aQuadrum) => aQuadrum <= 0 || Clean(due) < Math.Max(1, aQuadrum) - 1e-9;

    /// <summary>The components it wants each quadrum for what its work wears out: larger parts, not more of them.</summary>
    /// <param name="wornADay">Parts of the pilot worn through in a day.</param>
    public static int Components(double wornADay, double size, int days, ScaleUpFigures f) =>
        Clean(wornADay) <= 0.0 ? 0 : Math.Max(1, (int)Math.Round(Clean(wornADay) * days * f.componentsEachPart * Math.Pow(Math.Max(1.0, Clean(size)), f.costPower), MidpointRounding.AwayFromZero));

    /// <summary>What it smokes in a quadrum of full work, as the part of a tile's pollution.</summary>
    public static double Smoke(double fuelKilogramsADay, ScaleUpFigures f) => Math.Min(f.mostSmoke, Clean(fuelKilogramsADay) / 1000.0 * f.smokeEachTonne);

    /// <summary>How far whole pieces may be from what is really made, as a share.</summary>
    public const double Near = 0.03;
    /// <summary>The longest run, in days.</summary>
    public const int LongestRun = 15;

    /// <summary>
    /// The shortest run in which every good comes out near enough in whole pieces; where none does, the nearest. So a works that makes two and a half a day runs two days at a time, and what it takes and
    /// makes is what the plans say.
    /// </summary>
    public static WorksRun Run(IReadOnlyList<double> aDay)
    {
        WorksRun? best = null;
        double least = double.PositiveInfinity;
        for (int days = 1; days <= LongestRun; days++)
        {
            var pieces = new int[aDay.Count];
            double off = 0.0;
            for (int i = 0; i < pieces.Length; i++)
            {
                double exact = Math.Max(1e-9, Clean(aDay[i]) * days);
                pieces[i] = (int)Math.Clamp(Math.Round(exact, MidpointRounding.AwayFromZero), 1.0, int.MaxValue / 4);
                off = Math.Max(off, Math.Abs(pieces[i] - exact) / exact);
            }
            if (off >= least - 1e-12) continue;
            (best, least) = (new WorksRun(days, pieces), off);
            if (off <= Near) break;
        }
        return best!;
    }

    /// <summary>The part of each of five stages in a cost, for the goods of walls and frames and for those of the works inside them: the ground, the frame, the vessels, pipes and wiring, the first run.</summary>
    static readonly double[] Shell = { 0.35, 0.40, 0.15, 0.05, 0.05 }, Inside = { 0.0, 0.10, 0.40, 0.35, 0.15 };
    public const int Stages = 5;

    /// <summary>So many of one good shared over the stages: whole pieces that add up to all of them.</summary>
    public static int[] Share(int count, bool shell)
    {
        var shares = new int[Stages];
        double upTo = 0.0;
        int given = 0;
        for (int i = 0; i < Stages; i++)
        {
            upTo += (shell ? Shell : Inside)[i];
            int all = i == Stages - 1 ? count : (int)Math.Round(count * upTo, MidpointRounding.AwayFromZero);
            (shares[i], given) = (all - given, all);
        }
        return shares;
    }

    static double Clean(double value) => double.IsNaN(value) || double.IsInfinity(value) ? 0.0 : Math.Max(0.0, value);
}
