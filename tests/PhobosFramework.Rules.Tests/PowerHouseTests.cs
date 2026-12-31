using System;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>The turbine house and the cooling tower as they ship (Framework 0.1040.0; docs/development/machines-and-chemistry/works-heat.md, HM123 to HM132).</summary>
public class PowerHouseTests
{
    const string House = "PhobosPlant_TurbineHouse", Tower = "PhobosPlant_CoolingTower";
    /// <summary>As often as the game looks at a machine, hours.</summary>
    const double Look = 0.1;

    static PlantRun Make(string plant, string option = "")
    {
        PlantRun run = ShippedPlants.Make(plant);
        run.WearFactor = 0;
        if (option != "") run.Choose(0, run.Spec.controls[0].options.FindIndex(each => each.key == option));
        return run;
    }

    static double Celsius(PlantRun run, string vessel) => run.VesselOf(vessel).Kelvin - PlantSpec.ZeroCelsius;

    /// <summary>A turbine for so long, with so much steam there and so much taken of what it leaves; the means of its electricity, its steam and what it gave on, kilowatts.</summary>
    static (double made, double took, double low, double warm) Turn(PlantRun run, double hours, double steam, double wanted = 1000)
    {
        (double made, double took, double low, double warm) sum = default;
        int looks = (int)Math.Round(hours / Look);
        for (int look = 0; look < looks; look++)
        {
            sum.took += ShippedPlants.Gets(run, "steamIn", steam) / looks;
            sum.low += ShippedPlants.Take(run, wanted, on: "lowOut") / looks;
            sum.warm += ShippedPlants.Take(run, wanted, on: "warmOut") / looks;
            run.Advance(Look, PlantSpec.Kelvin(15), true);
            sum.made += run.Electricity / looks;
        }
        return sum;
    }

    [Theory]
    [InlineData("works", 0.18, 1000, 90)]
    [InlineData("power", 0.30, 1000, 90)]
    [InlineData("works", 0.18, 20, 18)]
    [InlineData("power", 0.30, 80, 75)]
    public void It_makes_its_share_of_the_steam_electricity_and_gives_the_rest_on(string option, double share, double steam, double least)
    {
        PlantRun run = Make(House, option);
        Turn(run, 72, steam);
        (double made, double took, double low, double warm) = Turn(run, 48, steam);
        string told = $"{made:0.0} of {took:0.0}, {low:0.0} low, {warm:0.0} warm, {Celsius(run, "chest"):0} and {Celsius(run, "exhaust"):0} °C";
        Assert.True(took >= least && took <= Math.Min(steam, 105) + 1e-6, told);
        // A little of the heat leaves through its lagging.
        Assert.True(made / took > share * 0.9 && made / took <= share + 1e-6, told);
        Assert.True(Math.Abs(took - made - low - warm) < 2.2, told);
        Assert.Equal(0, option == "works" ? warm : low);
        Assert.Equal(made, run.Electricity, 0.5);
        Assert.Equal(PlantCause.Working, PlantStandingRule.Of(run, Look, true, false).Cause);
    }

    /// <summary>All the heat that came in went out again, became electricity, or is in its iron.</summary>
    [Fact]
    public void No_heat_is_lost_or_made()
    {
        PlantRun run = Make(House);
        run.Book.Turn(0, 0, 0);
        double Held() => run.Plant.Vessels.Where(vessel => !vessel.Store).Sum(vessel => vessel.HeatCapacity() * vessel.Kelvin);
        double before = Held(), in_ = 0;
        for (int look = 0; look < 300; look++)
        {
            in_ += ShippedPlants.Gets(run, "steamIn", 90) - ShippedPlants.Take(run, 60, on: "lowOut");
            run.Advance(Look, PlantSpec.Kelvin(15), true);
        }
        double left = in_ * Look * 3.6e6 - run.Plant.MadeJoules - run.Plant.LostJoules;
        Assert.Equal(left, Held() - before, left * 1e-6);
        Assert.True(run.Plant.MadeJoules > 0);
        Assert.Equal(-run.Plant.MadeJoules, run.Plant.ElectricJoules, 1);
        Assert.Equal(run.Plant.MadeJoules / 3.6e6, run.Book.Sum(0, 1).MadePower, 6);
    }

    [Theory]
    [InlineData(80, 1, 2)]
    [InlineData(20, 5, 7)]
    public void It_warms_through_before_it_turns(double steam, double least, double most)
    {
        PlantRun run = Make(House);
        double hours = 0;
        for (; hours < 48 && run.Electricity <= 0; hours += Look) Turn(run, Look, steam);
        Assert.InRange(hours, least, most);
        Assert.Equal(PlantCause.Working, PlantStandingRule.Of(run, Look, true, false).Cause);
    }

    [Theory]
    [InlineData("works", 176)]
    [InlineData("power", 106)]
    public void With_nobody_to_take_what_it_leaves_it_stops_and_says_so(string option, double most)
    {
        PlantRun run = Make(House, option);
        Turn(run, 72, 1000, 0);
        Assert.True(Turn(run, 24, 1000, 0).made < 0.5);
        Assert.InRange(Celsius(run, "exhaust"), most - 6, most);
        Assert.True(Celsius(run, "chest") <= 250.001);
        Assert.Contains(PlantStandingRule.Of(run, Look, true, false).Cause, new[] { PlantCause.NoTakers, PlantCause.Working });
        // Somebody takes it again, and it turns again within the hour.
        Turn(run, 1, 1000);
        Assert.True(run.Electricity > 10);
    }

    [Fact]
    public void With_no_steam_it_says_so_and_stopped_it_cools_enough_to_mend()
    {
        PlantRun run = Make(House);
        Turn(run, 1, 0);
        Assert.Equal(PlantCause.NoHeat, PlantStandingRule.Of(run, Look, true, false).Cause);
        Turn(run, 48, 1000);
        run.Choose(0, 0);
        double hours = 0;
        for (; hours < 24 && (Celsius(run, "chest") > 65 || Celsius(run, "exhaust") > 65); hours += Look) Assert.Equal(0, Turn(run, Look, 1000, 0).took);
        Assert.InRange(hours, 3, 7);
        Assert.Equal(PlantCause.SwitchedOff, PlantStandingRule.Of(run, Look, true, false).Cause);
    }

    [Theory]
    [InlineData("rotor", 0.4, 0.6)]
    [InlineData("casing", 0.6, 0.8)]
    [InlineData("generator", 0, 0)]
    [InlineData("governor", 0, 0)]
    public void Worn_out_a_part_takes_from_its_electricity(string part, double least, double most)
    {
        PlantRun sound = Make(House), worn = Make(House);
        worn.SetHealth(worn.Spec.Part(part), 0);
        Turn(sound, 48, 1000);
        Turn(worn, 48, 1000);
        Assert.InRange(Turn(worn, 24, 1000).made / Turn(sound, 24, 1000).made, least, most);
    }

    /// <summary>A tower for two days in this weather with all the heat it could want; the kilowatts it sheds, and the kilograms of water a day that went with them.</summary>
    static (double shed, double water) Shed(PlantRun run, double outside, bool watered = true)
    {
        double shed = 0, water = 0;
        for (int look = 0; look < 480; look++)
        {
            if (watered) run.VesselOf("basin").Moles[run.SubstanceOf("PhobosMatter_Water")] = 80000;
            double before = PlantReading.Kilograms(run.VesselOf("basin"), -1);
            double took = ShippedPlants.Gets(run, "take", 1000);
            if (look >= 240) (shed, water) = (shed + took / 240, water + before - PlantReading.Kilograms(run.VesselOf("basin"), -1));
            run.Advance(Look, PlantSpec.Kelvin(outside), false);
        }
        return (shed, water);
    }

    [Theory]
    [InlineData(-10, 130, 150)]
    [InlineData(21, 70, 85)]
    [InlineData(40, 35, 45)]
    [InlineData(60, 0, 0.01)]
    public void A_tower_sheds_by_the_weather_without_electricity(double outside, double least, double most)
    {
        PlantRun run = Make(Tower);
        (double shed, double water) = Shed(run, outside);
        Assert.InRange(shed, least, most);
        // 1.6 kg for each kilowatt-hour, about 38 kg a day for each kilowatt.
        Assert.Equal(shed * 38.4, water, 1);
        Assert.Equal(outside < 60 ? PlantCause.Working : PlantCause.NoHeat, PlantStandingRule.Of(run, Look, true, false).Cause);
    }

    [Fact]
    public void Dry_or_shut_it_sheds_nothing_and_says_so()
    {
        PlantRun run = Make(Tower);
        Shed(run, 21);
        run.VesselOf("basin").Moles[run.SubstanceOf("PhobosMatter_Water")] = 0;
        Assert.Equal(0, Shed(run, 21, watered: false).shed);
        PlantStanding dry = PlantStandingRule.Of(run, Look, true, false);
        Assert.Equal((PlantCause.NoFeed, run.Spec.Vessel("basin")), (dry.Cause, dry.Vessel));
        run.Choose(0, 0);
        Assert.Equal(0, Shed(run, 21).shed);
        Assert.Equal(PlantCause.SwitchedOff, PlantStandingRule.Of(run, Look, true, false).Cause);
    }

    /// <summary>Two boiler houses' worth of steam makes no more than the building says it can, and one tower carries off what one turbine leaves on a mild day.</summary>
    [Fact]
    public void One_tower_serves_one_turbine_house_on_a_mild_day()
    {
        PlantRun turbine = Make(House, "power");
        Turn(turbine, 72, 1000);
        (double made, _, _, double warm) = Turn(turbine, 24, 1000);
        Assert.InRange(made, 26, 30);
        Assert.InRange(Shed(Make(Tower), 21).shed, warm, warm * 1.3);
    }

    /// <summary>A whole works starts in its order: what gives heat before what takes it (HM343).</summary>
    [Fact]
    public void Both_are_started_as_what_deals_in_heat()
    {
        Assert.All(new[] { House, Tower }, plant => Assert.Equal(OrderTurn.Heats, WorksOrderRule.Turn(ShippedPlants.Plants[plant])));
    }
}
