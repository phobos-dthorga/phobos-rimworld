using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The one mending rule for every building machine (Framework 0.812.0; docs/development/machine-systems.md, slice 4): a plant's parts and a machine's
/// services chosen and costed by the same sums, each answer what it was before the two were joined.
/// </summary>
public class MendRuleTests
{
    [Fact]
    public void A_plant_part_reads_the_same_by_either_name()
    {
        double[] health = { 0.4, 0.2, 0.9, 1 };
        for (int asked = -1; asked < health.Length; asked++)
        {
            for (int hot = -1; hot < health.Length; hot++)
            {
                int a = asked, h = hot;
                Assert.Equal(
                    PlantMendRule.Next(health.Length, part => health[part], part => part == a, _ => false, part => part != h, 0.5),
                    MendRule.Next(health.Length, part => health[part], part => part == a, _ => false, part => part != h, 0.5));
            }
        }
        Assert.Equal(PlantMendRule.Needs(25, 0.6, false), MendRule.Needs(25, 0.6, false));
        Assert.Equal(PlantMendRule.Work(1000, 0.6, false), MendRule.Work(1000, 0.6, false), 9);
        Assert.Equal(PlantMendRule.AfterHit(1, 20, 200), MendRule.AfterHit(1, 20, 200), 9);
    }

    [Fact]
    public void A_machine_service_is_the_whole_job_its_Def_lists()
    {
        Assert.Equal(12, MendRule.Needs(12, 0, whole: true));
        Assert.Equal(12, MendRule.Needs(12, 0.9, whole: true));
        Assert.Equal(0, MendRule.Needs(0, 0, whole: true));
        Assert.Equal(2500, MendRule.Work(2500, 0, whole: true), 9);
    }

    [Fact]
    public void Of_several_services_the_first_wanted_in_the_order_listed_comes_next()
    {
        bool[] wanted = { false, true, true, false };
        Assert.Equal(1, MendRule.First(wanted.Length, job => wanted[job]));
        Assert.Equal(-1, MendRule.First(wanted.Length, _ => false));
        Assert.Equal(0, MendRule.First(3, _ => true));
        Assert.Equal(-1, MendRule.First(0, _ => true));
    }
}
