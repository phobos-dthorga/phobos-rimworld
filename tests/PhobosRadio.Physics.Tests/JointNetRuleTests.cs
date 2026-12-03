using System.Linq;
using Phobos.Radio.Physics;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

public class JointNetRuleTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(12345)]
    [InlineData(-7)]
    [InlineData(int.MinValue)]
    public void TheDaysToTheNetCountDownToItsEvening(int seed)
    {
        for (long day = 0; day < 70; day++)
        {
            int to = JointNetRule.DaysTo(day, seed, 7);
            Assert.InRange(to, 0, 6);
            Assert.Equal(to == 0 ? 6 : to - 1, JointNetRule.DaysTo(day + 1, seed, 7));
        }
    }

    [Fact]
    public void ItIsSevenDaysFromOneToTheNextOverTheYearsEndToo()
    {
        // A year of 60 days is no whole number of weeks, so the day of the year could not say which evening it is.
        long[] evenings = Enumerable.Range(0, 180).Select(day => (long)day).Where(day => JointNetRule.DaysTo(day, 3, 7) == 0).ToArray();
        Assert.All(evenings.Zip(evenings.Skip(1)), pair => Assert.Equal(7, pair.Second - pair.First));
    }

    [Fact]
    public void WorldsDifferAndANetEveryDayOrLessIsEveryDay()
    {
        Assert.Equal(7, Enumerable.Range(0, 7).Select(seed => JointNetRule.DaysTo(0, seed, 7)).Distinct().Count());
        Assert.All(new[] { 1, 0, -3 }, every => Assert.Equal(0, JointNetRule.DaysTo(11, 5, every)));
    }

    [Theory]
    [InlineData(5.9, NetHeard.No)]
    [InlineData(6.0, NetHeard.Faint)]
    [InlineData(14.9, NetHeard.Faint)]
    [InlineData(15.0, NetHeard.Clear)]
    [InlineData(double.NegativeInfinity, NetHeard.No)]
    public void AStationComesInByWhatItHasToSpare(double margin, NetHeard heard) => Assert.Equal(heard, JointNetRule.Heard(margin, 6, 15));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(0.32, 0)]
    [InlineData(0.34, 1)]
    [InlineData(0.67, 2)]
    [InlineData(1, 2)]
    public void ASeasonsWorkComesAlong(double part, int along) => Assert.Equal(along, JointNetRule.Along(part));
}
