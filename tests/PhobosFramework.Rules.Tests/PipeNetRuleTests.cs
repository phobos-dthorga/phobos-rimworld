using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class PipeNetRuleTests
{
    static HashSet<PipeCell> Row(int from, int to, int z = 0) => Enumerable.Range(from, to - from + 1).Select(x => new PipeCell(x, z)).ToHashSet();

    static PipePort Port(int x, int z, int side, string gas) => new(new PipeCell(x, z), new PipeCell(x, z).Beside(side), gas);

    [Fact]
    public void A_building_meets_the_cells_all_round_it_and_a_corner_twice()
    {
        // A 2 by 3 building at (0,0)..(1,2): two cells on each of its short sides, three on each long side.
        List<(PipeCell at, PipeCell faces)> edges = PipeNetRule.Edges(0, 0, 1, 2).ToList();
        Assert.Equal(2 * (2 + 3), edges.Count);
        Assert.Equal(edges.Count, edges.Distinct().Count());
        Assert.All(edges, edge => Assert.Equal(1, System.Math.Abs(edge.at.X - edge.faces.X) + System.Math.Abs(edge.at.Z - edge.faces.Z)));
        Assert.All(edges, edge => Assert.False(edge.faces.X is >= 0 and <= 1 && edge.faces.Z is >= 0 and <= 2));
        Assert.Contains((new PipeCell(0, 0), new PipeCell(-1, 0)), edges);
        Assert.Contains((new PipeCell(0, 0), new PipeCell(0, -1)), edges);
        // A pipe on any of those cells joins the building at that edge.
        PipePort[] ports = PipeNetRule.Edges(0, 0, 1, 2).Select(edge => new PipePort(edge.at, edge.faces, "kerosene")).ToArray();
        PipeRun run = Assert.Single(PipeNetRule.Runs(new HashSet<PipeCell> { new(3, 1), new(2, 1) }, ports));
        Assert.Equal("kerosene", run.Gas);
        Assert.Single(run.Ports);
    }

    [Fact]
    public void An_edge_of_a_building_with_several_goods_joins_the_one_on_its_pipe()
    {
        // The launch silo's two inlets, both taking: the pipe's own good decides, and a pipe with none yet takes the first listed.
        string[] silo = { "kerosene", "oxygen" };
        bool[] takes = { false, false };
        Assert.Equal(1, PipeNetRule.PortForEdge(silo, takes, "oxygen"));
        Assert.Equal(0, PipeNetRule.PortForEdge(silo, takes, "kerosene"));
        Assert.Equal(0, PipeNetRule.PortForEdge(silo, takes, ""));
        Assert.Equal(-1, PipeNetRule.PortForEdge(silo, takes, "chemfuel"));
        // The ammonia converter: an empty pipe is for what it makes.
        Assert.Equal(2, PipeNetRule.PortForEdge(new[] { "hydrogen", "nitrogen", "ammonia" }, new[] { false, false, true }, ""));
        // An empty holder among them takes a good none of the others is for.
        Assert.Equal(1, PipeNetRule.PortForEdge(new[] { "kerosene", "" }, new[] { false, false }, "chemfuel"));
    }

    [Fact]
    public void Machines_side_by_side_meet_at_each_pair_of_touching_edges()
    {
        // Two 1 by 2 buildings side by side touch along two cells: two short runs, which the map's pipes count as one join.
        var ports = new List<PipePort>();
        ports.AddRange(PipeNetRule.Edges(0, 0, 0, 1).Select(edge => new PipePort(edge.at, edge.faces, "nitrogen")));
        ports.AddRange(PipeNetRule.Edges(1, 0, 1, 1).Select(edge => new PipePort(edge.at, edge.faces, "nitrogen")));
        List<PipeRun> runs = PipeNetRule.Runs(new HashSet<PipeCell>(), ports);
        Assert.Equal(2, runs.Count);
        Assert.All(runs, run => Assert.Empty(run.Cells));
    }

    /// <summary>Machines of 3 by 3 cells in a row, one free cell between each two, all with a store for one good.</summary>
    static (List<PipePort> ports, List<int> hosts) RowOfSilos(int silos)
    {
        var ports = new List<PipePort>();
        var hosts = new List<int>();
        for (int silo = 0; silo < silos; silo++)
        {
            foreach ((PipeCell at, PipeCell faces) in PipeNetRule.Edges(silo * 4, 0, silo * 4 + 2, 2))
            {
                ports.Add(new PipePort(at, faces, "kerosene"));
                hosts.Add(silo);
            }
        }
        return (ports, hosts);
    }

    // The owner's colony of 22 Dec 2026: a supply pipe to the first silo, and one pipe between each silo and the next. Only the first ever filled.
    [Fact]
    public void Silos_in_a_row_are_one_run_through_one_another()
    {
        (List<PipePort> ports, List<int> hosts) = RowOfSilos(3);
        var pipes = new HashSet<PipeCell> { new(-2, 1), new(-1, 1), new(3, 1), new(7, 1) };
        Assert.Equal(3, PipeNetRule.Runs(pipes, ports).Count);
        PipeRun run = Assert.Single(PipeNetRule.Runs(pipes, ports, null, hosts));
        Assert.Equal(4, run.Cells.Count);
        Assert.Equal(new[] { 0, 1, 2 }, run.Ports.Select(i => hosts[i]).Distinct().OrderBy(host => host));
        Assert.Equal(run.Ports.Count, run.Ports.Distinct().Count());
        // The first two pass it on; the last is only its end.
        Assert.Equal(new[] { 0, 1 }, run.Through.OrderBy(host => host));
        Assert.Equal("", run.Clash);
    }

    [Fact]
    public void A_full_silo_passes_on_what_the_next_wants()
    {
        // One tank feeds the row's one run, so the last silo fills though the first is full.
        Substance[] liquid = { Chem.All[Chem.N2] };
        ProcessVessel Store(double held)
        {
            var store = new ProcessVessel("store", liquid, 60, 0, 288, store: true) { Room = 260 };
            store.Moles[0] = held;
            return store;
        }
        ProcessVessel tank = Store(260), first = Store(260), last = Store(159);
        PipeRunRule.Share(new[] { (tank, PortRole.Holds), (first, PortRole.Takes), (last, PortRole.Takes) }, null, null, true);
        Assert.Equal(260, last.Moles[0], 6);
        Assert.Equal(260, first.Moles[0], 6);
        Assert.Equal(159, tank.Moles[0], 6);
    }

    [Fact]
    public void Runs_that_share_no_machine_stay_apart_and_a_shut_valve_still_parts_them()
    {
        (List<PipePort> ports, List<int> hosts) = RowOfSilos(2);
        // A pipe against each silo and none between them.
        Assert.Equal(2, PipeNetRule.Runs(new HashSet<PipeCell> { new(-1, 1), new(7, 1) }, ports, null, hosts).Count);
        // A shut valve on the one cell between them meets nothing.
        PipeCell valve = new(3, 1);
        List<PipeRun> parted = PipeNetRule.Runs(new HashSet<PipeCell> { new(-1, 1), valve, new(7, 1) }, ports, (a, b) => a != valve && b != valve, hosts);
        Assert.DoesNotContain(parted, run => run.Ports.Select(i => hosts[i]).Distinct().Count() > 1);
    }

    [Fact]
    public void Machines_side_by_side_are_one_run_however_many_edges_touch()
    {
        var ports = new List<PipePort>();
        var hosts = new List<int>();
        for (int machine = 0; machine < 3; machine++)
        {
            foreach ((PipeCell at, PipeCell faces) in PipeNetRule.Edges(machine * 2, 0, machine * 2 + 1, 1))
            {
                ports.Add(new PipePort(at, faces, "nitrogen"));
                hosts.Add(machine);
            }
        }
        PipeRun run = Assert.Single(PipeNetRule.Runs(new HashSet<PipeCell>(), ports, null, hosts));
        Assert.Equal(3, run.Ports.Select(i => hosts[i]).Distinct().Count());
        Assert.Equal(new[] { 1 }, run.Through.Where(host => host == 1));
    }

    [Fact]
    public void A_run_takes_its_gas_from_its_ports_and_one_with_none_has_no_gas()
    {
        PipeRun run = Assert.Single(PipeNetRule.Runs(Row(1, 5), new[] { Port(0, 0, 1, "hydrogen"), Port(6, 0, 3, "hydrogen") }));
        Assert.Equal(5, run.Cells.Count);
        Assert.Equal(new[] { 0, 1 }, run.Ports);
        Assert.Equal("hydrogen", run.Gas);
        Assert.Equal("", run.Clash);
        Assert.Equal("", Assert.Single(PipeNetRule.Runs(Row(1, 5), new PipePort[0])).Gas);
    }

    [Fact]
    public void Breaking_a_run_leaves_two_and_each_keeps_the_gas_of_its_own_ports()
    {
        HashSet<PipeCell> pipes = Row(1, 5);
        pipes.Remove(new PipeCell(3, 0));
        List<PipeRun> runs = PipeNetRule.Runs(pipes, new[] { Port(0, 0, 1, "nitrogen") });
        Assert.Equal(2, runs.Count);
        Assert.Equal(new[] { "", "nitrogen" }, runs.Select(run => run.Gas).OrderBy(gas => gas));
    }

    [Fact]
    public void Two_gases_on_one_run_are_named_as_a_clash()
    {
        PipeRun run = Assert.Single(PipeNetRule.Runs(Row(1, 2), new[] { Port(0, 0, 1, "hydrogen"), Port(3, 0, 3, "ammonia") }));
        Assert.Equal(("hydrogen", "ammonia"), (run.Gas, run.Clash));
    }

    [Fact]
    public void A_port_that_takes_anything_takes_the_runs_gas_and_names_none()
    {
        PipeRun run = Assert.Single(PipeNetRule.Runs(Row(1, 2), new[] { Port(0, 0, 1, ""), Port(3, 0, 3, "ammonia") }));
        Assert.Equal(("ammonia", ""), (run.Gas, run.Clash));
    }

    [Fact]
    public void A_pipe_passing_a_port_on_its_other_side_is_not_joined_to_it()
    {
        // The port looks east; the pipe runs along the machine's north.
        PipeRun run = Assert.Single(PipeNetRule.Runs(Row(-3, 3, 1), new[] { Port(0, 0, 1, "hydrogen") }));
        Assert.Empty(run.Ports);
    }

    [Fact]
    public void Machines_side_by_side_whose_ports_meet_need_no_pipe()
    {
        PipeRun run = Assert.Single(PipeNetRule.Runs(new HashSet<PipeCell>(), new[] { Port(0, 0, 1, "nitrogen"), Port(1, 0, 3, "nitrogen"), Port(5, 5, 1, "nitrogen") }));
        Assert.Equal(new[] { 0, 1 }, run.Ports);
    }

    [Fact]
    public void Nothing_joins_where_the_ground_says_it_cannot()
    {
        List<PipeRun> runs = PipeNetRule.Runs(Row(0, 3), new PipePort[0], (a, b) => a.X < 2 == b.X < 2);
        Assert.Equal(new[] { 2, 2 }, runs.Select(run => run.Cells.Count));
    }

    [Fact]
    public void A_shut_valve_parts_a_run_and_an_open_one_joins_it()
    {
        // The valve lies in the middle of a row, at 3.
        bool shut = true;
        bool Open(PipeCell a, PipeCell b) => !shut || (a.X != 3 && b.X != 3);
        PipePort[] ports = { Port(0, 0, 1, "hydrogen"), Port(6, 0, 3, "") };
        List<PipeRun> parted = PipeNetRule.Runs(Row(1, 5), ports, Open);
        Assert.Equal(new[] { "", "", "hydrogen" }, parted.Select(run => run.Gas).OrderBy(gas => gas));
        shut = false;
        Assert.Equal("hydrogen", Assert.Single(PipeNetRule.Runs(Row(1, 5), ports, Open)).Gas);
    }

    [Fact]
    public void A_holder_is_for_the_gas_in_it_and_for_any_once_it_is_empty_but_for_dregs()
    {
        PlantRun holder = ShippedPlants.Make("PhobosPlant_GasHolder");
        ProcessVessel tank = holder.VesselOf("gas");
        string? Held() => !PipeNetRule.HoldsAnything(tank) ? null : ShippedPlants.Gases.First(gas => PipeNetRule.IsAll(tank, gas.Value)).Key;
        Assert.Null(Held());
        tank.Moles[holder.SubstanceOf("PhobosMatter_Nitrogen")] = 40;
        tank.Moles[holder.SubstanceOf("PhobosMatter_Argon")] = 0.5;
        Assert.Equal("PhobosGas_Nitrogen", Held());
        // Nearly emptied, and hydrogen let in over what the nitrogen left behind.
        tank.Moles[holder.SubstanceOf("PhobosMatter_Nitrogen")] = 0.03;
        tank.Moles[holder.SubstanceOf("PhobosMatter_Argon")] = 0.01;
        Assert.Null(Held());
        tank.Moles[holder.SubstanceOf("PhobosMatter_Hydrogen")] = 12;
        Assert.Equal("PhobosGas_Hydrogen", Held());
    }

    [Fact]
    public void Only_two_different_gases_are_refused()
    {
        Assert.Null(PipeNetRule.WouldClash(new[] { "", "hydrogen", "hydrogen", "" }));
        Assert.Equal(("hydrogen", "nitrogen"), PipeNetRule.WouldClash(new[] { "hydrogen", "", "nitrogen" }));
    }

    [Fact]
    public void Every_shipped_port_is_a_store_that_knows_all_its_gas_may_bring()
    {
        Assert.NotEmpty(ShippedPlants.Gases);
        foreach ((string plant, List<(string vessel, string gas, PortRole role)> ports) in ShippedPlants.Ports)
        {
            PlantSpec spec = ShippedPlants.Plants[plant];
            foreach ((string vessel, string gas, _) in ports)
            {
                Assert.True(spec.vessels.Single(v => v.key == vessel).store, plant + ": " + vessel);
                // A bulk store takes only the gases its plant knows, and must know one whole.
                if (gas == "" && ShippedPlants.BulkStores.Contains(plant))
                {
                    Assert.Contains(ShippedPlants.Gases.Values, substances => substances.All(spec.substances.Contains));
                    continue;
                }
                // A holder's port is for whatever comes, so its tank knows everything that may.
                Assert.All(gas == "" ? ShippedPlants.Gases.Values.SelectMany(all => all) : ShippedPlants.Gases[gas], substance => Assert.Contains(substance, spec.substances));
            }
        }
    }
}
