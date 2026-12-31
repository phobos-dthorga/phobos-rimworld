using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

/// <summary>What people carry to a plant and away, and the mending of its parts.</summary>
public class PlantUpkeepTests
{
    [Theory]
    [InlineData(22, 22, 1)]
    [InlineData(21.9999999, 22, 1)]
    [InlineData(21.5, 22, 0)]
    [InlineData(100, 22, 4)]
    [InlineData(-1, 22, 0)]
    [InlineData(10, 0, 0)]
    public void Only_whole_things_go_in(double room, double each, int fits) => Assert.Equal(fits, PlantGoodsRule.Whole(room, each));

    [Fact]
    public void More_is_brought_once_a_store_is_low_enough()
    {
        Assert.False(PlantGoodsRule.WorthBringing(70, 30, 1.5, 0.6, forced: false));
        Assert.True(PlantGoodsRule.WorthBringing(60, 40, 1.5, 0.6, forced: false));
        Assert.True(PlantGoodsRule.WorthBringing(70, 30, 1.5, 0.6, forced: true));
        Assert.False(PlantGoodsRule.WorthBringing(80, 20, 22, 0.9, forced: true));
    }

    [Fact]
    public void A_bin_is_emptied_by_the_load_or_when_it_is_full()
    {
        Assert.False(PlantGoodsRule.WorthEmptying(6, 50, 1, 10, forced: false));
        Assert.True(PlantGoodsRule.WorthEmptying(6, 50, 1, 10, forced: true));
        Assert.True(PlantGoodsRule.WorthEmptying(10, 46, 1, 10, forced: false));
        Assert.True(PlantGoodsRule.WorthEmptying(6, 0.5, 1, 10, forced: false));
        Assert.False(PlantGoodsRule.WorthEmptying(0.5, 0, 1, 10, forced: true));
    }

    [Fact]
    public void Mending_takes_what_is_worn_and_never_less_for_being_done_often()
    {
        Assert.Equal(10, PlantMendRule.Needs(25, 0.6, whole: false));
        Assert.Equal(25, PlantMendRule.Needs(25, 0, whole: false));
        Assert.Equal(0, PlantMendRule.Needs(25, 1, whole: false));
        Assert.Equal(25, PlantMendRule.Needs(25, 0.6, whole: true));
        foreach (int count in new[] { 1, 2, 3, 25 })
        {
            Assert.True(2 * PlantMendRule.Needs(count, 0.5, false) >= PlantMendRule.Needs(count, 0, false));
            Assert.True(4 * PlantMendRule.Needs(count, 0.75, false) >= PlantMendRule.Needs(count, 0, false));
        }
        Assert.Equal(400, PlantMendRule.Work(1000, 0.6, false), 6);
        Assert.Equal(1000 * PlantMendRule.LeastWork, PlantMendRule.Work(1000, 0.99, false), 6);
        Assert.Equal(1000, PlantMendRule.Work(1000, 0.99, true), 6);
        Assert.Equal(45, PlantMendRule.GivesBack(60, 0.75));
        Assert.Equal(0, PlantMendRule.GivesBack(10, 0));
    }

    [Fact]
    public void A_blow_takes_a_share_of_one_part()
    {
        Assert.Equal(0.8, PlantMendRule.AfterHit(1, 20, 200), 9);
        Assert.Equal(0, PlantMendRule.AfterHit(0.1, 200, 200), 9);
        Assert.Equal(0.7, PlantMendRule.AfterHit(0.7, 0, 200), 9);
    }

    [Fact]
    public void The_part_asked_for_comes_first_then_the_most_worn_and_a_hot_one_holds_up_nobody()
    {
        double[] health = { 0.4, 0.2, 0.9, 1 };
        int Next(int asked = -1, int left = -1, int hot = -1, double above = 0.5) =>
            PlantMendRule.Next(health.Length, part => health[part], part => part == asked, part => part == left, part => part != hot, above);
        Assert.Equal(1, Next());
        Assert.Equal(2, Next(asked: 2));
        Assert.Equal(1, Next(asked: 3));
        Assert.Equal(0, Next(left: 1));
        Assert.Equal(0, Next(hot: 1));
        Assert.Equal(0, Next(asked: 1, hot: 1));
        Assert.Equal(-1, Next(above: 0));
        Assert.Equal(1, Next(asked: 1, above: 0));
    }

    [Fact]
    public void Goods_go_in_as_far_as_there_is_room_and_come_out_with_their_wet()
    {
        PlantRun kiln = ShippedPlants.Make("PhobosPlant_LimeKiln");
        int wood = kiln.Spec.Vessel("wood"), log = kiln.SubstanceOf("PhobosMatter_Wood");
        (double held, double room) = kiln.Stock(wood, log);
        Assert.Equal(0, held);
        Assert.InRange(room, 55, 75);
        Assert.Equal(30, kiln.Put(wood, log, 30), 6);
        Assert.Equal(room - 30, kiln.Put(wood, log, 1000), 6);
        Assert.Equal(0, kiln.Put(wood, log, 1), 6);

        PlantRun works = ShippedPlants.Make("PhobosPlant_UreaWorks");
        int sacks = works.Spec.Vessel("sacks"), urea = works.SubstanceOf("PhobosMatter_Urea"), water = works.SubstanceOf("PhobosMatter_Water");
        works.Put(sacks, urea, 20);
        works.Put(sacks, water, 4);
        Assert.Equal(5, works.Shovel(sacks, urea, 5), 6);
        Assert.Equal(15, works.Stock(sacks, urea).held, 6);
        Assert.Equal(3, works.Stock(sacks, water).held, 6);
        Assert.Equal(15, works.Shovel(sacks, urea, 100), 6);
    }

    [Fact]
    public void Every_shipped_part_can_be_mended_and_every_hatch_is_on_a_store_of_its_plant()
    {
        Assert.All(ShippedPlants.Plants, plant =>
        {
            Assert.Equal(plant.Value.parts.Select(part => part.key).OrderBy(key => key), ShippedPlants.Services[plant.Key].Select(service => service.part).Concat(ShippedPlants.Cares.Where(care => care.Key == plant.Key).Select(care => care.Value)).OrderBy(key => key));
            Assert.All(ShippedPlants.Services[plant.Key], service => Assert.True(service.cools == "" || plant.Value.Vessel(service.cools) >= 0, plant.Key + " waits for " + service.cools));
            // A catalyst is changed, never mended, and is in the heat of its vessel.
            Assert.All(plant.Value.parts.Where(part => part.catalyst != ""), part =>
                Assert.Contains((part.key, part.catalyst, true), ShippedPlants.Services[plant.Key]));
            Assert.All(ShippedPlants.Hatches[plant.Key], hatch =>
            {
                Assert.True(plant.Value.vessels[plant.Value.Vessel(hatch.vessel)].store);
                Assert.Contains(hatch.substance, plant.Value.substances);
            });
        });
    }

    [Fact]
    public void The_log_keeps_the_newest_and_comes_back_from_a_save()
    {
        var log = new PlantLog();
        for (int i = 0; i < PlantLog.Most + 5; i++) log.Add(i * 250, "shaft", i % 2);
        log.Add(90000, "grate", -1);
        Assert.Equal(PlantLog.Most, log.Lines.Count);
        Assert.Equal(("grate", -1, 90000), (log.Lines[0].Key, log.Lines[0].Stage, log.Lines[0].Tick));
        var back = new PlantLog();
        back.Read(log.Write().Concat(new[] { "", "half a line", "x shaft 1" }).ToList());
        Assert.Equal(log.Lines, back.Lines);
    }

    [Fact]
    public void Every_plant_that_can_be_stopped_says_which_option_stops_it()
    {
        // A tank whose control only says what it is kept for (Framework 0.858.0, the cold sphere) has nothing at work to stop. A saturator stops when its brine is full, and an absorber stands
        // guard at least: only their switches stop them.
        string[] never = { "PhobosPlant_BrineSaturator", "PhobosPlant_ChlorineAbsorber" };
        Assert.All(ShippedPlants.Plants.Where(plant => plant.Value.controls.Count > 0 && plant.Value.devices.Count > 0 && !never.Contains(plant.Key)), plant =>
        {
            PlantRun run = ShippedPlants.Make(plant.Key);
            Assert.False(run.ShutOff);
            // Any of its controls may be the one: a kiln's fire comes after what it makes and what it burns.
            int stops = plant.Value.controls.FindIndex(control => control.options.Exists(option => option.off));
            run.Choose(stops, plant.Value.controls[stops].options.FindIndex(option => option.off));
            Assert.True(run.ShutOff);
        });
    }

    /// <summary>
    /// The kiln as a colony keeps it, by the hatches' own rules: logs and chunks in when it is low, lime out by the load, and the fire lit once. It is the whole of a kiln's
    /// keep, and so the figures the guide may give.
    /// </summary>
    [Fact]
    public void A_kiln_kept_by_hand_runs_for_days_on_about_twenty_logs_and_a_chunk_and_a_bit()
    {
        PlantRun kiln = ShippedPlants.Make("PhobosPlant_LimeKiln");
        int wood = kiln.Spec.Vessel("wood"), stone = kiln.Spec.Vessel("stone"), bin = kiln.Spec.Vessel("lime");
        int log = kiln.SubstanceOf("PhobosMatter_Wood"), lump = kiln.SubstanceOf("PhobosMatter_Limestone"), lime = kiln.SubstanceOf("PhobosMatter_Quicklime");
        int logs = 0, chunks = 0, sacks = 0, lit = 0;
        for (int look = 0; look < 8 * 240; look++)
        {
            if (look == 2 * 240) logs = chunks = sacks = 0;
            Bring(wood, log, 1.5, ref logs);
            Bring(stone, lump, 22, ref chunks);
            (double held, double room) = kiln.Stock(bin, lime);
            if (PlantGoodsRule.WorthEmptying(held, room, 1, 10, false)) sacks += (int)(kiln.Shovel(bin, lime, PlantGoodsRule.Whole(held, 1)) + 0.5);
            if (kiln.WantsLighting())
            {
                kiln.Light();
                lit++;
            }
            if (look % 360 == 0) ShippedPlants.Tend(kiln);
            kiln.Advance(0.1, PlantSpec.Kelvin(15), true);
            // The pipe takes the gas away.
            kiln.VesselOf("gas").Moles[kiln.SubstanceOf("PhobosMatter_CarbonDioxide")] = 0;
        }
        Assert.Equal(1, lit);
        Assert.InRange(logs / 6.0, 17, 23);
        Assert.InRange(chunks / 6.0, 1, 1.6);
        Assert.InRange(sacks / 6.0, 13, 17);

        void Bring(int vessel, int substance, double each, ref int count)
        {
            (double held, double room) = kiln.Stock(vessel, substance);
            while (PlantGoodsRule.WorthBringing(held, room, each, 0.6, false))
            {
                int fits = each > 10 ? 1 : PlantGoodsRule.Whole(room, each);
                kiln.Put(vessel, substance, fits * each);
                count += fits;
                (held, room) = kiln.Stock(vessel, substance);
            }
        }
    }

    public static TheoryData<string> Tended => new(ShippedPlants.Cares.Keys.Where(plant => plant != ShippedPlants.Furnace).ToArray());

    /// <summary>For each machine, the device and the good that show what it makes, and what it makes it from: a fuel, or electricity.</summary>
    static readonly Dictionary<string, (string device, string makes, string burner)> Makes = new()
    {
        ["PhobosPlant_LimeKiln"] = ("draw", "PhobosMatter_Quicklime", "burner"),
        ["PhobosPlant_HydrogenCell"] = ("stack", "PhobosMatter_Hydrogen", ""),
        ["PhobosPlant_CellHall"] = ("stack", "PhobosMatter_Chlorine", ""),
        ["PhobosPlant_MercuryHall"] = ("stack", "PhobosMatter_Chlorine", ""),
        ["PhobosPlant_AirSeparator"] = ("beds", "PhobosMatter_Nitrogen", ""),
        ["PhobosPlant_AmmoniaConverter"] = ("drain", "PhobosMatter_LiquidAmmonia", ""),
        ["PhobosPlant_UreaWorks"] = ("pour", "PhobosMatter_Urea", ""),
        ["PhobosPlant_LeachingTank"] = ("drawOff", "PhobosMatter_BoricAcid", ""),
        ["PhobosPlant_BoneWorks"] = ("grinder", "PhobosMatter_BoneMeal", "burner"),
        ["PhobosPlant_CharcoalRetort"] = ("draw", "PhobosMatter_Charcoal", "burner"),
        ["PhobosPlant_RotaryKiln"] = ("clinkerOut", "PhobosMatter_Clinker", "chemfuelBurner"),
        ["PhobosPlant_KeroseneStill"] = ("keroseneDraw", "PhobosMatter_Kerosene", ""),
        ["PhobosPlant_CrudeColumn"] = ("keroseneDraw", "PhobosMatter_Kerosene", ""),
        ["PhobosPlant_CryogenicAirPlant"] = ("drain", "PhobosMatter_LiquidOxygen", ""),
        // It makes heat, so what it makes is what its main gives.
        ["PhobosPlant_WorksBoiler"] = ("steam", "", "burner"),
        ["PhobosPlant_BoilerHouse"] = ("steam", "", "burner"),
        // Electricity, from the high steam it takes.
        ["PhobosPlant_TurbineHouse"] = ("turbine", "", "steamIn"),
    };

    static (double made, double used) ADay(string plant, double setting)
    {
        (string device, string makes, string burner) = Makes[plant];
        PlantRun run = ShippedPlants.Make(plant);
        run.WearFactor = 0;
        run.SetHealth(run.Spec.Part(ShippedPlants.Cares[plant]), setting);
        double made = 0, used = 0;
        for (int look = 0; look < 1440; look++)
        {
            ShippedPlants.Feed(plant, run);
            if (plant == "PhobosPlant_LimeKiln") Array.Clear(run.VesselOf("lime").Moles);
            if (run.WantsLighting()) run.Light();
            run.Advance(0.1, PlantSpec.Kelvin(15), true);
            if (look < 720) continue;
            made += (makes == "" ? PlantReading.Read(run, new ReadingSpec { kind = PlantReadingKind.Kilowatts, device = device }) : PlantReading.FlowPerDay(run, run.Spec.Device(device), run.SubstanceOf(makes))) / 720;
            used += burner == "" ? run.Plant.Kilowatts() / 720 : run.DeviceOf(burner) is { Kind: ProcessDeviceKind.Burner } fire ? fire.Flow / 720 : Math.Abs(run.DeviceOf(burner).MainKilowatts) / 720;
        }
        return (made, used);
    }

    [Theory]
    [MemberData(nameof(Tended))]
    public void A_machine_nobody_sees_to_costs_a_little_more_and_never_stops(string plant)
    {
        (double made, double used) well = ADay(plant, 1), badly = ADay(plant, 0);
        double costs = badly.used / badly.made / (well.used / well.made), makes = badly.made / well.made;
        string told = $"{plant}: {costs:0.000} times the cost, {makes:0.000} of what it makes";
        Assert.True(costs > 1.05 || makes < 0.95, told);
        Assert.True(costs < 1.35 && makes > 0.75, told);
    }

    [Fact]
    public void An_adjustment_drifts_for_days_and_is_put_right_by_whoever_knows_better()
    {
        PlantRun cell = ShippedPlants.Make("PhobosPlant_HydrogenCell");
        int part = cell.Spec.Part("adjustment");
        for (int look = 0; look < 240; look++)
        {
            ShippedPlants.Feed("PhobosPlant_HydrogenCell", cell);
            cell.Advance(0.1, PlantSpec.Kelvin(15), true);
        }
        double drifted = cell.HealthOf(part);
        Assert.InRange(drifted, 0.75, 0.85);
        Assert.Equal(1, PlantCareRule.Set(10));
        Assert.Equal(1, PlantCareRule.Set(20));
        Assert.Equal(0.75, PlantCareRule.Set(0));
        Assert.False(PlantCareRule.Betters(drifted, 0));
        Assert.True(PlantCareRule.Betters(drifted, 10));
        // Nobody makes it worse.
        Assert.Equal(0.9, PlantCareRule.After(0.9, 0));
    }

    [Fact]
    public void With_wear_off_nothing_wears_ages_or_drifts()
    {
        Assert.Equal(0, WearRule.Factor(on: false, pace: 2));
        Assert.Equal(new[] { 0.5, 1, 2 }, WearRule.Paces.Select(pace => WearRule.Factor(true, pace)));
        Assert.Equal(1, WearRule.Factor(true, 0));
        Assert.Equal(2, WearRule.Factor(true, 50));
        foreach (string plant in ShippedPlants.Cares.Keys)
        {
            double[] off = Worn(plant, 0), slow = Worn(plant, 0.5), normal = Worn(plant, 1), fast = Worn(plant, 2);
            Assert.All(off, health => Assert.Equal(1, health));
            Assert.Contains(normal, health => health < 0.95);
            for (int part = 0; part < off.Length; part++) Assert.True(off[part] >= slow[part] && slow[part] >= normal[part] && normal[part] >= fast[part], plant + " part " + part);
        }
    }

    static double[] Worn(string plant, double factor)
    {
        PlantRun run = ShippedPlants.Make(plant);
        run.WearFactor = factor;
        for (int look = 0; look < 720; look++)
        {
            ShippedPlants.Feed(plant, run);
            if (run.WantsLighting()) run.Light();
            run.Advance(0.1, PlantSpec.Kelvin(15), true);
        }
        return Enumerable.Range(0, run.Spec.parts.Count).Select(run.HealthOf).ToArray();
    }
}
