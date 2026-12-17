using System.Collections.Generic;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// What a tank takes, and emptying it out (Framework 0.746.0; docs/development/tank-farm.md, "What a tank takes, and emptying it"): a piped good is one of a
/// hatch's goods when it is made as that good is, and an emptied tank gives out every whole thing whatever its levels.
/// </summary>
public class TankFilterTests
{
    // The fuel tank's substances, by their place: kerosene, naphtha, gas oil. Its hatch's goods: rocket kerosene (kerosene), chemfuel (all three).
    static readonly IReadOnlyList<IReadOnlyList<int>> FuelTank = new IReadOnlyList<int>[] { new[] { 0 }, new[] { 1, 0, 2 } };

    [Fact]
    public void A_piped_good_is_the_hatch_good_made_just_as_it_is()
    {
        Assert.Equal(0, OneGoodRule.Match(FuelTank, new[] { 0 }));
        // Chemfuel down a pipe names its cuts in another order: still the tank's chemfuel.
        Assert.Equal(1, OneGoodRule.Match(FuelTank, new[] { 0, 1, 2 }));
    }

    [Fact]
    public void A_piped_good_no_hatch_good_is_made_as_is_none_of_them()
    {
        // The heavy cut alone, and kerosene with naphtha: neither is rocket kerosene nor chemfuel.
        Assert.Equal(-1, OneGoodRule.Match(FuelTank, new[] { 2 }));
        Assert.Equal(-1, OneGoodRule.Match(FuelTank, new[] { 0, 1 }));
    }

    [Fact]
    public void Emptying_takes_out_every_whole_thing_whatever_the_levels_and_stops_below_one()
    {
        // Keep at least 50 % and the colony holding plenty: emptying (as by hand) still takes all 4,000.
        Assert.Equal(4000, TwoWayHatchRule.ToGive(4000, 4000, 1, 0.5, outside: 900, keepOut: 25, forced: true));
        // Under one chemfuel unit (0.8 kg) is left: nothing more comes out, so the tank is done and what is left drains away.
        Assert.Equal(0, TwoWayHatchRule.ToGive(0.7, 6969, 0.8, 0, outside: 0, keepOut: 25, forced: true));
        Assert.True(TwoWayHatchRule.Emptied(0.7, 0.8));
        Assert.False(TwoWayHatchRule.Emptied(0.8, 0.8));
    }
}
