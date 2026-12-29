using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Xunit;

namespace PhobosFramework.Rules.Tests;

public class LauncherLimitRuleTests
{
    static readonly LauncherLimitFigures F = new();

    [Fact]
    public void Offers_run_from_none_to_a_little_more_than_is_held()
    {
        Assert.Equal(Enumerable.Range(0, 17), LauncherLimitRule.Offers(8, F));
        Assert.Equal(Enumerable.Range(0, 9), LauncherLimitRule.Offers(0, F));
        Assert.Equal(Enumerable.Range(0, 9), LauncherLimitRule.Offers(-3, F));
    }

    [Theory]
    [InlineData(17)]
    [InlineData(20)]
    [InlineData(40)]
    [InlineData(101)]
    public void Many_launchers_are_offered_in_steps_with_none_and_the_number_held_among_them(int held)
    {
        List<int> offers = LauncherLimitRule.Offers(held, F);
        Assert.InRange(offers.Count, 9, 26);
        Assert.Equal(0, offers[0]);
        Assert.Contains(held, offers);
        Assert.Equal(offers.OrderBy(static each => each).Distinct(), offers);
        Assert.True(offers[^1] <= held + F.mostMore);
    }

    [Fact]
    public void Room_to_build_asks_for_trust_and_fewer_asks_for_none()
    {
        Assert.Equal(0f, LauncherLimitRule.TrustExtra(8, 8, F));
        Assert.Equal(0f, LauncherLimitRule.TrustExtra(2, 8, F));
        Assert.Equal(6f, LauncherLimitRule.TrustExtra(11, 8, F));
        Assert.Equal(0f, LauncherLimitRule.TrustExtra(0, 0, F));
    }

    [Fact]
    public void Whoever_holds_too_many_has_days_to_come_down()
    {
        Assert.Equal(1000, LauncherLimitRule.DueFrom(1000, 8, 8, 900000));
        Assert.Equal(1000, LauncherLimitRule.DueFrom(1000, 9, 8, 900000));
        Assert.Equal(901000, LauncherLimitRule.DueFrom(1000, 7, 8, 900000));
    }

    [Theory]
    [InlineData(9, 9, 8, 1000, 1000, LimitVerdict.Broken)]
    [InlineData(9, 8, 8, 1000, 1000, LimitVerdict.Miscounted)]
    [InlineData(8, 12, 8, 1000, 1000, LimitVerdict.Holds)]
    [InlineData(9, 9, 8, 999, 1000, LimitVerdict.Holds)]
    [InlineData(1, 1, 0, 1000, 1000, LimitVerdict.Broken)]
    [InlineData(0, 0, 0, 1000, 1000, LimitVerdict.Holds)]
    public void A_partner_judges_by_what_it_knows_and_is_shown_the_truth(int known, int held, int limit, int now, int due, LimitVerdict verdict) =>
        Assert.Equal(verdict, LauncherLimitRule.Judge(known, held, limit, now, due));

    [Theory]
    // A silo of nine cells: open before, a new roof over all of it.
    [InlineData(9, 0, 9, true)]
    // The roof stood before.
    [InlineData(9, 0, 0, false)]
    // A new roof over two cells leaves it plain to see.
    [InlineData(9, 7, 2, false)]
    // Half roofed before; the new roof over the rest is what hides it.
    [InlineData(100, 20, 30, true)]
    // Three quarters roofed before: it could not be made out then either.
    [InlineData(100, 10, 15, false)]
    [InlineData(0, 0, 0, false)]
    public void Only_a_roof_built_since_that_hides_it_is_concealment(int cells, int open, int fresh, bool hides) =>
        Assert.Equal(hides, LauncherLimitRule.HiddenByNewRoof(cells, open, fresh, 0.25f));

    [Fact]
    public void Marks_keep_each_cell()
    {
        byte[] marks = LauncherLimitRule.NewMarks(20);
        Assert.Equal(3, marks.Length);
        foreach (int cell in new[] { 0, 7, 8, 19 }) LauncherLimitRule.Mark(marks, cell);
        Assert.Equal(new[] { 0, 7, 8, 19 }, Enumerable.Range(-1, 40).Where(cell => LauncherLimitRule.Marked(marks, cell)));
    }

    [Fact]
    public void Its_figures_hold_together()
    {
        Assert.Null(F.Error());
        Assert.NotNull(new LauncherLimitFigures { comeDownDays = -1f }.Error());
        Assert.NotNull(new LauncherLimitFigures { bayWork = 0f }.Error());
        Assert.NotNull(new LauncherLimitFigures { baySkill = 21 }.Error());
    }
}
