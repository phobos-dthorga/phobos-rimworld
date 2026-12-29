using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Phobos.Framework.Vehicles.Rules;
using Xunit;

namespace Phobos.Framework.Vehicles.Rules.Tests;

/// <summary>
/// The real helicopters as shipped (D'thorga Vehicles' loadouts), read as the game reads them: each hovers inside its rotor gearbox's limit at its real
/// weight, fully armed, and its hover figure is the one its own rotor gives (docs/development/vehicle-real-figures-design.md, "Helicopters at their real
/// weights"). The sums are the shipped rule's; what each carries is counted from its author's guns and Combat Extended's rounds.
/// </summary>
public class HelicopterWeightsTests
{
    const string Prefix = "Phobos.VehicleSystems.";
    static readonly string[] Profiles = { "PhobosFlightProfile_Helicopter", "PhobosFlightProfile_StockRotorcraft" };
    /// <summary>Standard air, °C, and what the cabin heater bleeds from the engines (the profiles' cabinBleed).</summary>
    const double Mild = 15, CabinBleed = 0.005;

    /// <summary>A loadout's helicopter: what it was worked out from (rotor diameter in metres, how many rotors' discs count, what the tail rotor and
    /// other losses add, both engines' continuous kilowatts) and what it carries besides fuel, armed as heavily as it can be.</summary>
    sealed record Real(double Rotor, double Discs, double Losses, double Kilowatts, double Load, double Hook = 0);

    /// <summary>A tail rotor and other losses take about a tenth again (authored); two rotors turning against each other need none.</summary>
    const double Tail = 1.10, NoTail = 1.0;
    /// <summary>The share of the ideal a real rotor reaches, its figure of merit (authored: 0.7 to 0.8 is usual), and the Chinook's rotors overlapping.</summary>
    const double FigureOfMerit = 0.70, Overlap = 0.85;

    static readonly Dictionary<string, Real> Known = new()
    {
        ["Hind"] = new(17.3, 1, Tail, 2952, 210 + 250 + 32 * 4.82 + 4 * 46 + 100, 2400),
        ["Mongoose"] = new(11.9, 1, Tail, 1216, 140 + 400 * .26 + 24 * 4.82 + 4 * 47 + 800 * .025),
        ["AH64"] = new(14.63, 1, Tail, 2479, 170 + 600 * .35 + 76 * 17),
        ["Ka52"] = new(14.5, 1, NoTail, 2610, 170 + 300 * .832 + 24 * 59),
        ["AH1W"] = new(14.63, 1, Tail, 2143, 170 + 750 * .26 + 16 * 43),
        ["RimArrow_Ka27"] = new(15.8, 1, NoTail, 2952, 210, 5000),
        ["RimArrow_Mi38"] = new(21.1, 1, Tail, 3780, 210, 5000),
        ["UH60"] = new(16.36, 1, Tail, 2559, 280, 4082),
        ["Chinook"] = new(18.29, 2 * Overlap, NoTail, 4474, 280, 11793),
        ["Caracal"] = new(16.2, 1, Tail, 2606, 280, 4750),
        ["Griffon"] = new(14.02, 1, Tail, 1193, 280, 2000),
    };

    /// <summary>One helicopter's figures as the game would settle them: its loadout's own over its drivetrain's.</summary>
    sealed record Shipped(double Empty, double Fuel, double Heaviest, double Limit, double Hover)
    {
        public double Demand(double kilograms, double ambient = Mild) =>
            BleedRule.Demand(TurbineModel.HoverPowerNeeded(Hover, kilograms / Heaviest, ambient), CabinBleed);
    }

    static readonly Lazy<Dictionary<string, Shipped>> All = new(Read);

    static Dictionary<string, Shipped> Read()
    {
        DirectoryInfo? at = new(AppContext.BaseDirectory);
        while (at != null && !Directory.Exists(Path.Combine(at.FullName, "mods", "PhobosVehicles"))) at = at.Parent;
        Assert.NotNull(at);
        string mod = Path.Combine(at!.FullName, "mods", "PhobosVehicles");
        List<XElement> defs = Directory.GetFiles(Path.Combine(mod, "Defs"), "Drivetrains_*.xml")
            .Concat(Directory.GetDirectories(Path.Combine(mod, "Mods")).Select(folder => Path.Combine(folder, "Defs")).Where(Directory.Exists)
                .SelectMany(folder => Directory.GetFiles(folder, "Loadouts_*.xml")))
            .SelectMany(file => XDocument.Load(file).Root!.Elements()).ToList();
        Dictionary<string, XElement> drivetrains = defs.Where(def => def.Name.LocalName == Prefix + "PhobosVehicleDrivetrainDef")
            .ToDictionary(def => (string)def.Element("defName")!);
        var found = new Dictionary<string, Shipped>();
        foreach (XElement loadout in defs.Where(def => def.Name.LocalName == Prefix + "PhobosVehicleLoadoutDef"
            && Profiles.Contains((string?)def.Element("flightProfile"))))
        {
            string name = ((string)loadout.Element("defName")!).Replace("PhobosVehicleLoadout_", "");
            // Vanilla Vehicles Expanded's have no published weights: theirs stay worked out from what they carry.
            if (name.StartsWith("VVE_", StringComparison.Ordinal)) continue;
            XElement? set = loadout.Element("drivetrain")!.Element("set"), mass = drivetrains[(string)loadout.Element("drivetrain")!.Element("def")!].Element("mass");
            double Figure(string field) => double.Parse((set?.Element(field) ?? mass?.Element(field))?.Value ?? "NaN", CultureInfo.InvariantCulture);
            found[name] = new(Figure("emptyKilograms"), Figure("fuelKilogramsFull"), Figure("maxTakeoffKilograms"), Figure("transmissionLimit"), Figure("hoverPowerAtMaxGross"));
        }
        return found;
    }

    public static TheoryData<string> Helicopters()
    {
        var names = new TheoryData<string>();
        foreach (string name in Known.Keys) names.Add(name);
        return names;
    }

    [Fact]
    public void Every_real_helicopter_is_looked_at() => Assert.Equal(Known.Keys.Order(), All.Value.Keys.Order());

    [Theory]
    [MemberData(nameof(Helicopters))]
    public void Fully_armed_with_full_tanks_it_hovers_inside_its_gearbox(string name)
    {
        Shipped craft = All.Value[name];
        double demand = craft.Demand(craft.Empty + craft.Fuel + Known[name].Load);
        Assert.True(demand <= craft.Limit, $"{name} asks {demand:0.00} of a gearbox that takes {craft.Limit:0.00}");
    }

    [Theory]
    [MemberData(nameof(Helicopters))]
    public void Its_hover_figure_is_its_own_rotors(string name)
    {
        Real real = Known[name];
        double newtons = All.Value[name].Heaviest * DrivetrainModel.Gravity, area = Math.PI * real.Rotor * real.Rotor / 4 * real.Discs;
        double kilowatts = newtons * Math.Sqrt(newtons / (2 * TurbineModel.Density(Mild) * area)) / FigureOfMerit * real.Losses / 1000;
        Assert.Equal(kilowatts / real.Kilowatts, All.Value[name].Hover, 0.0101);
    }

    [Theory]
    [MemberData(nameof(Helicopters))]
    public void With_little_fuel_it_lifts_nearly_what_its_hook_is_rated_for(string name)
    {
        if (Known[name].Hook <= 0) return;
        Shipped craft = All.Value[name];
        // Half a tank and its crew: the lightest a slung trip of any length starts. The hook is never far beyond what the rotors lift.
        double room = Most(craft) - craft.Empty - craft.Fuel / 2 - Known[name].Load;
        Assert.InRange(room / Known[name].Hook, 0.70, 1.5);
    }

    /// <summary>The heaviest it hovers at in mild air inside its gearbox's limit, kilograms: the shipped demand turned round.</summary>
    static double Most(Shipped craft)
    {
        double low = 0, high = craft.Heaviest * 2;
        for (int i = 0; i < 60; i++)
        {
            double middle = (low + high) / 2;
            if (craft.Demand(middle) <= craft.Limit) low = middle; else high = middle;
        }
        return low;
    }

    [Fact]
    public void A_hot_day_costs_the_heaviest_gunship_its_margin()
    {
        // The Ka-52 with twenty-four missiles is a little over her heaviest: she hovers in mild air and not at 35 degrees.
        Shipped craft = All.Value["Ka52"];
        double loaded = craft.Empty + craft.Fuel + Known["Ka52"].Load;
        Assert.True(loaded > craft.Heaviest);
        Assert.True(craft.Demand(loaded, 35) > craft.Limit);
    }
}
