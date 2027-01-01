using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;
using Xunit.Abstractions;

namespace Phobos.Framework.Rules.Tests;

/// <summary>
/// The substances and reactions the plant rules are tested on, with their sources. Formation enthalpies and entropies: CODATA Key Values for
/// Thermodynamics (Cox, Wagman and Medvedev, 1989). Heat capacities: NIST Chemistry WebBook's Shomate coefficients (Chase, 1998). Calcite: US Bureau
/// of Mines Report of Investigations 8647 (Ko, Ahmad and Chang, 1982), its entropies fitted by the same equation to within 0.003 J/(mol K).
/// </summary>
static class Chem
{
    public const int N2 = 0, H2 = 1, NH3 = 2, CO2 = 3, O2 = 4, Steam = 5, Water = 6, CaCO3 = 7, CaO = 8, Ar = 9, LiquidNH3 = 10, Carbamate = 11, Urea = 12, Wood = 13, Coal = 14;

    public static readonly Substance[] All =
    {
        new("N2", "N2", MatterPhase.Gas, 0, 191.609, 0, new HeatRange(100, 500, 28.98641, 1.853978, -9.647459, 16.63537, 0.000117),
            new HeatRange(500, 2000, 19.50583, 19.88705, -8.598535, 1.369784, 0.527601)),
        new("H2", "H2", MatterPhase.Gas, 0, 130.680, 0, new HeatRange(298, 1000, 33.066178, -11.363417, 11.432816, -2.772874, -0.158558)),
        new("NH3", "NH3", MatterPhase.Gas, -45.94, 192.77, 0, new HeatRange(298, 1400, 19.99563, 49.77119, -15.37599, 1.921168, 0.189174)),
        new("CO2", "CO2", MatterPhase.Gas, -393.51, 213.785, 0, new HeatRange(298, 1200, 24.99735, 55.18696, -33.69137, 7.948387, -0.136638)),
        new("O2", "O2", MatterPhase.Gas, 0, 205.152, 0, new HeatRange(100, 700, 31.32234, -20.23531, 57.86644, -36.50624, -0.007374)),
        new("Steam", "H2O", MatterPhase.Gas, -241.826, 188.835, 0, new HeatRange(500, 1700, 30.09200, 6.832514, 6.793435, -2.534480, 0.082139)),
        new("Water", "H2O", MatterPhase.Liquid, -285.830, 69.95, 1.0, new HeatRange(298, 500, 75.4)),
        new("CaCO3", "CaCO3", MatterPhase.Solid, -1206.85, 91.71, 2.71, new HeatRange(298, 1500, 99.7389, 26.8902, 0, 0, -2.15888)),
        new("CaO", "CaO", MatterPhase.Solid, -634.92, 38.1, 3.34, new HeatRange(298, 3200, 49.95403, 4.887916, -0.352056, 0.046187, -0.825097)),
        new("Ar", "Ar", MatterPhase.Gas, 0, 154.846, 0, new HeatRange(100, 3000, 20.786)),
        // Liquid ammonia from its vapour: 22.7 kJ/mol at 308 K (Zander and Thomas, 1979, by NIST), boiling at 239.7 K; its heat capacity is authored.
        new("LiquidNH3", "NH3", MatterPhase.Liquid, -45.94 - 23.0, 192.77 - 95.9, 0.61, new HeatRange(200, 400, 80)),
        // The urea melt. Urea: -333.1 kJ/mol and 104.3 J/(mol K) solid (NIST: Kabo, 1990; Andersson, 1993), melting at 406 K with 14.6 kJ/mol. Ammonium
        // carbamate's melt is placed by two figures: turning into urea and water takes 15.5 kJ/mol (Wikipedia, "Urea"), and reaches about half at 185 °C
        // from a three to one mixture short of ammonia (US patent 6,632,967). Heat capacities of the two melts are authored.
        new("Carbamate", "NH4CO2NH2", MatterPhase.Liquid, -619.8, 185.5, 1.4, new HeatRange(298, 600, 215)),
        new("Urea", "CO(NH2)2", MatterPhase.Liquid, -318.5, 140.2, 1.25, new HeatRange(298, 600, 140)),
        // Cellulose for wood: 17.3 MJ/kg burned to liquid water gives what it is made with; its entropy and heat capacity are authored.
        new("Wood", "C6H10O5", MatterPhase.Solid, -985, 180, 0.5, new HeatRange(298, 900, 200)),
        new("Coal", "C7H6O2", MatterPhase.Solid, -364, 170, 0.75, new HeatRange(298, 900, 160)),
        // Town gas (Chemistry 0.41.0): two of hydrogen, one of carbon monoxide and one of methane, reckoned as one gas.
        new("TownGas", "C2H8O", MatterPhase.Gas, -185.4, 645.4, 0, new HeatRange(200, 900, 135)),
        // A fuel's three cuts, each one straight-chain hydrocarbon (Chemistry 0.3.0, FD1): each liquid is placed from its vapour to boil at its compound's
        // boiling point with its heat of boiling there (NIST Chemistry WebBook); vapour and liquid share one authored heat capacity.
        new("NaphthaVapour", "C7H16", MatterPhase.Gas, -187.6, 427.9, 0, new HeatRange(250, 800, 225)),
        new("Naphtha", "C7H16", MatterPhase.Liquid, -219.37, 342.4, 0.684, new HeatRange(250, 800, 225)),
        new("KeroseneVapour", "C12H26", MatterPhase.Gas, -290.9, 622.5, 0, new HeatRange(250, 800, 376)),
        new("Kerosene", "C12H26", MatterPhase.Liquid, -335.0, 532.41, 0.75, new HeatRange(250, 800, 376)),
        new("GasOilVapour", "C16H34", MatterPhase.Gas, -374.8, 778.4, 0, new HeatRange(250, 800, 502)),
        new("GasOil", "C16H34", MatterPhase.Liquid, -426.0, 686.97, 0.773, new HeatRange(250, 800, 502)),
        new("Propane", "C3H8", MatterPhase.Gas, -104.7, 270.3, 0, new HeatRange(200, 900, 100)),
        new("Residue", "C30H62", MatterPhase.Liquid, -817, 886, 0.81, new HeatRange(250, 800, 942)),
        // Air as liquids (FD2): placed from the gas with the heat of boiling at the boiling point (NIST), so each boils there at 1 bar.
        new("LiquidO2", "O2", MatterPhase.Liquid, -1.864, 158.047, 1.141, new HeatRange(54, 155, 53)),
        new("LiquidN2", "N2", MatterPhase.Liquid, 0.588, 157.238, 0.807, new HeatRange(63, 126, 57)),
        // Boron from the ground (FC62): colemanite's figures are authored, boric acid's are CODATA's and NIST-JANAF's.
        new("Colemanite", "Ca2B6H10O16", MatterPhase.Solid, -6940, 320, 2.42, new HeatRange(250, 500, 440)),
        new("BoricAcid", "H3BO3", MatterPhase.Solid, -1094.8, 89.95, 1.435, new HeatRange(298, 1500, 40.82396, 195.2296, -86.64855, 13.60210, -0.919735)),
        new("He", "He", MatterPhase.Gas, 0, 126.153, 0, new HeatRange(100, 3000, 20.786)),
        // Steel as iron (Chemistry 0.42.0): the solid's entropy is CODATA's and its heats NIST-JANAF's; the liquid is placed to melt at 1809 K with 13.8 kJ/mol.
        new("Steel", "Fe", MatterPhase.Solid, 0, 27.32, 7.87, new HeatRange(298, 700, 18.42868, 24.64301, -8.913720, 9.664706, -0.012643),
            new HeatRange(700, 1042, -57767.65, 137919.7, -122773.2, 38682.42, 3993.080), new HeatRange(1042, 1100, -325.8859, 28.92876, 0, 0, 411.9629),
            new HeatRange(1100, 1809, -776.7387, 919.4005, -383.7184, 57.08148, 242.1369)),
        new("MoltenSteel", "Fe", MatterPhase.Liquid, 3.36, 17.12, 6.98, new HeatRange(1809, 3133, 46.024)),
        // What a body is made of (Chemistry 0.43.0): each one a mixture standing as one formula, its figures authored and placed by the heat it gives when burned.
        new("Tallow", "C57H110O6", MatterPhase.Liquid, -2848, 1700, 0.9, new HeatRange(298, 700, 1870)),
        new("BoneMeal", "Ca5(PO4)3OH", MatterPhase.Solid, -6700, 390, 1.9, new HeatRange(298, 900, 385)),
        new("Leavings", "C4H6NO", MatterPhase.Solid, -447, 130, 1.1, new HeatRange(298, 900, 115)),
        // What fire makes of stone and wood (Chemistry 0.46.0): the minerals' and gases' figures are NIST's and Robie and Hemingway's; charcoal and tar are mixtures, authored.
        new("Silica", "SiO2", MatterPhase.Solid, -910.86, 41.46, 2.648, new HeatRange(298, 847, -6.076591, 251.6755, -324.7964, 168.5604, 0.002548), new HeatRange(847, 1996, 58.75340, 10.27925, -0.131384, 0.025210, 0.025601)),
        new("Clinker", "Ca5Si2O9", MatterPhase.Solid, -5239.8, 296.2, 3.22, new HeatRange(298, 1000, 268.958, 313.376, -212.8487, 59.4366, -4.0387), new HeatRange(1000, 1800, 300.305, 184.592, -75.1157, 15.4106, -2.63891)),
        new("Charcoal", "C8H4O", MatterPhase.Solid, -120.7, 100, 0.4, new HeatRange(298, 1800, 140)),
        new("WoodTar", "C8H10O3", MatterPhase.Liquid, -463, 230, 1.16, new HeatRange(298, 900, 308)),
        new("Methanol", "CH4O", MatterPhase.Liquid, -238.4, 127.19, 0.79, new HeatRange(200, 900, 81.13)),
        new("AceticAcid", "C2H4O2", MatterPhase.Liquid, -483.52, 158.0, 1.05, new HeatRange(289, 900, 123.1)),
        new("CarbonMonoxide", "CO", MatterPhase.Gas, -110.53, 197.66, 0, new HeatRange(298, 1300, 25.56759, 6.096130, 4.054656, -2.671301, 0.131021), new HeatRange(1300, 6000, 35.15070, 1.300095, -0.205921, 0.013550, -3.282780)),
        new("Methane", "CH4", MatterPhase.Gas, -74.87, 186.25, 0, new HeatRange(298, 1300, -0.703029, 108.4773, -42.52157, 5.862788, 0.678565), new HeatRange(1300, 6000, 85.81217, 11.26467, -2.114146, 0.138190, -26.42221)),
        // An iron works' (Chemistry 0.47.0): the oxide's figures are NIST-JANAF's, the slag's Robie and Hemingway's for wollastonite, and pig iron is one authored formula.
        new("Haematite", "Fe2O3", MatterPhase.Solid, -825.50, 87.40, 5.276, new HeatRange(298, 950, 93.43834, 108.3577, -50.86447, 25.58683, -1.611330), new HeatRange(950, 1050, 150.6240),
            new HeatRange(1050, 2500, 110.9362, 32.04714, -9.192333, 0.901506, 5.433677)),
        new("PigIron", "Fe5C", MatterPhase.Solid, 25, 150, 7, new HeatRange(298, 2200, 250)),
        new("Slag", "CaSiO3", MatterPhase.Solid, -1634.8, 81.69, 2.911, new HeatRange(298, 1821, 92.559, 54.0355, -28.6403, 5.81757, -1.65021)),
        // A cell hall's (Chemistry 0.49.0): NIST-JANAF, 1998, for salt, soda ash and mercury; for what is met in water, its ions' own figures (CODATA, 1989, and the NBS tables, 1982, for
        // hypochlorite): Na+ -240.34 and 58.45, OH- -230.02 and -10.90, Cl- -167.08 and 56.60, Ca2+ -543.0 and -56.2, ClO- -107.1 and 42.
        new("Salt", "NaCl", MatterPhase.Solid, -411.12, 72.11, 2.165, new HeatRange(298, 1073, 50.72389, 6.672267, -2.517167, 10.15934, -0.200675)),
        new("Hardness", "CaCl2", MatterPhase.Liquid, -543.0 - 2 * 167.08, -56.2 + 2 * 56.6, 2.15, new HeatRange(200, 1200, 75)),
        new("SodaAsh", "Na2CO3", MatterPhase.Solid, -1130.77, 138.80, 2.54, new HeatRange(200, 1200, 112)),
        new("Chlorine", "Cl2", MatterPhase.Liquid, -23.0, 152, 1.47, new HeatRange(200, 1200, 67)),
        new("CausticSoda", "NaOH", MatterPhase.Liquid, -240.34 - 230.02, 58.45 - 10.90, 2.1, new HeatRange(200, 1200, 75)),
        new("HydrogenChloride", "HCl", MatterPhase.Liquid, -167.08, 56.60, 1.7, new HeatRange(200, 1200, 75)),
        new("Bleach", "NaOCl", MatterPhase.Liquid, -240.34 - 107.1, 100, 1.6, new HeatRange(200, 1200, 75)),
        new("Mercury", "Hg", MatterPhase.Liquid, 0, 75.90, 13.53, new HeatRange(200, 1200, 28)),
        // The boron line (Chemistry 0.51.0): CODATA's and NIST-JANAF's figures, the carbide's from the CRC Handbook; the heats of decaborane and carbide are held level.
        new("BoronGlass", "B2O3", MatterPhase.Solid, -1273.5, 53.97, 1.8, new HeatRange(298, 723, 5.431501, 272.5617, -252.4956, 97.65540, -0.377274),
            new HeatRange(723, 3000, 111.5690, 23.17410, -10.32210, 1.533191, 3.539531)),
        new("BoronTrichloride", "BCl3", MatterPhase.Gas, -402.96, 290.17, 0, new HeatRange(298, 700, 35.28970, 137.5072, -157.7067, 66.77204, -0.146399),
            new HeatRange(700, 6000, 82.15702, 0.644587, -0.146435, 0.011063, -2.805340)),
        new("Diborane", "B2H6", MatterPhase.Gas, 41.00, 233.17, 0, new HeatRange(298, 1200, -12.42167, 267.6112, -152.2612, 33.15879, 0.300489)),
        new("Decaborane", "B10H14", MatterPhase.Solid, -28.87, 176.57, 0.94, new HeatRange(250, 1000, 300)),
        new("CalciumCarbide", "CaC2", MatterPhase.Solid, -59.8, 70.0, 2.22, new HeatRange(250, 2600, 62.7)),
        new("Acetylene", "C2H2", MatterPhase.Gas, 226.73, 200.93, 0, new HeatRange(298, 1100, 40.68697, 40.73279, -16.17840, 3.669741, -0.658411)),
        new("SlakedLime", "Ca(OH)2", MatterPhase.Solid, -986.09, 83.36, 2.2, new HeatRange(298, 1000, 130.8253, -82.69216, 122.7690, -50.39210, -2.513146)),
        // A heavy water plant's (Chemistry 0.53.0): authored, near the published ones, with heats held level.
        new("HeavyWater", "[2H]2O", MatterPhase.Liquid, -294.6, 75.94, 1.107, new HeatRange(298, 500, 84)),
        new("HydrogenSulphide", "H2S", MatterPhase.Gas, -20.6, 205.8, 0, new HeatRange(298, 700, 36)),
        // The fermenter's and the extractor's (Chemistry 0.54.0): the heats of forming and the entropies are Joback estimates, since neither molecule's
        // figures are published in the tables the rest come from; the densities and the heats are authored, held level.
        new("Lysine", "C6H14N2O2", MatterPhase.Solid, -550.46, 369.37, 1.25, new HeatRange(250, 470, 205)),
        new("Cadaverine", "C5H14N2", MatterPhase.Liquid, -126.96, 349.39, 0.87, new HeatRange(285, 450, 240)),
    };

    public static Reaction Joining() => new("Joining", All, new(NH3, -2), new(CO2, -1), new(Carbamate, 1)) { RateAt = 5, ReferenceKelvin = 453.15, Activation = 40000, Orders = new[] { (NH3, 1.0), (CO2, 0.5) } };
    public static Reaction Drying() => new("Drying", All, new(Carbamate, -1), new(Urea, 1), new(Water, 1)) { Basis = RateBasis.Moles, RateAt = 2, ReferenceKelvin = 453.15, Activation = 100000 };

    public static Reaction Ammonia() => new("Ammonia", All, new(N2, -1), new(H2, -3), new(NH3, 2))
    {
        // Nadiri and others, ChemCatChem 2024, e202400890: 159.4 kJ/mol, order 0.654, on magnetite-based iron. The speed here is a kilogram of
        // catalyst's, half as ammonia is counted (two to a reaction), at 450 °C.
        Basis = RateBasis.Catalyst, RateOfReverse = true, Activation = 159400, ReferenceKelvin = 723.15, RateAt = 35,
        Orders = new[] { (N2, 1.0), (H2, 3 * 0.654), (NH3, -2 * 0.654) },
    };

    /// <summary>Limestone's burning: Silcox's law, by Stanmore and Gilot's review (2005): the reverse rate leans on 4026 K, and the forward one is that times the
    /// equilibrium pressure.</summary>
    public static Reaction Burning() => new("Burning", All, new(CaCO3, -1), new(CaO, 1), new(CO2, 1))
    {
        Basis = RateBasis.Moles, RateOfReverse = true, Activation = 33400, ReferenceKelvin = 1173.15, RateAt = 1.2,
    };

    public static Reaction Boiling() => new("Boiling", All, new(Water, -1), new(Steam, 1)) { RateAt = 50 };
    public static Reaction AmmoniaBoiling() => new("AmmoniaBoiling", All, new(LiquidNH3, -1), new(NH3, 1)) { RateAt = 50 };
    public static Reaction WoodBurning() => new("WoodBurning", All, new(Wood, -1), new(O2, -6), new(CO2, 6), new(Steam, 5)) { RateAt = 0 };
    public static Reaction Splitting() => new("Splitting", All, new(Water, -2), new(H2, 2), new(O2, 1)) { RateAt = 0 };

    public static ProcessVessel Vessel(string key, double litres, double wallKilojoules, double celsius = 25, bool store = false) =>
        new(key, All, litres, wallKilojoules * 1000, celsius + 273.15, store);
}

public class SubstanceTests
{
    [Theory]
    [InlineData("NH3", 17.031)]
    [InlineData("CO(NH2)2", 60.056)]
    [InlineData("Ca(OH)2", 74.092)]
    [InlineData("Ca3(PO4)2", 310.174)]
    public void A_formula_is_read_as_chemists_write_it(string formula, double grams)
    {
        Dictionary<string, int>? atoms = ChemicalFormula.Parse(formula, out string error);
        Assert.Equal("", error);
        Assert.Equal(grams, ChemicalFormula.MolarMass(atoms!), 2);
    }

    [Theory]
    [InlineData("Xq2")]
    [InlineData("Ca(OH")]
    [InlineData("OH)2")]
    [InlineData("")]
    [InlineData("h2o")]
    public void A_formula_that_cannot_be_read_says_why(string formula)
    {
        Assert.Null(ChemicalFormula.Parse(formula, out string error));
        Assert.NotEqual("", error);
    }

    [Fact]
    public void Heat_and_entropy_run_on_across_ranges()
    {
        Substance n2 = Chem.All[Chem.N2];
        Assert.Equal(0, n2.Enthalpy(298.15), 6);
        Assert.Equal(191.609, n2.Entropy(298.15), 6);
        Assert.True(Math.Abs(n2.Enthalpy(500.001) - n2.Enthalpy(499.999)) < 1);
        Assert.True(Math.Abs(n2.Entropy(500.001) - n2.Entropy(499.999)) < 0.01);
    }
}

public class ReactionTests
{
    static double Log10(Reaction r, double kelvin) => r.LogEquilibrium(kelvin) / Math.Log(10);

    [Fact]
    public void Every_reaction_balances_and_an_unbalanced_one_says_what_is_missing()
    {
        Assert.All(new[] { Chem.Ammonia(), Chem.Burning(), Chem.Boiling(), Chem.AmmoniaBoiling(), Chem.Splitting() }, r => Assert.Null(r.Unbalanced()));
        string? wrong = new Reaction("Wrong", Chem.All, new(Chem.N2, -1), new(Chem.H2, -2), new(Chem.NH3, 2)).Unbalanced();
        Assert.Equal("Wrong: 2 H come from nowhere", wrong);
    }

    /// <summary>Table 2 of US Bureau of Mines RI 8647: minus the common logarithm of carbon dioxide's pressure in atmospheres over calcite and lime.</summary>
    [Theory]
    [InlineData(600, 7.254)]
    [InlineData(800, 3.458)]
    [InlineData(1000, 1.217)]
    [InlineData(1100, 0.414)]
    [InlineData(1200, -0.248)]
    public void Limestones_pressure_is_the_measured_one(double kelvin, double minusLogAtm) =>
        Assert.Equal(-minusLogAtm, Log10(Chem.Burning(), kelvin) - Math.Log10(1.01325), 1.5e-2 * 10 / 10);

    /// <summary>The equilibrium constants Wikipedia's "Haber process" tables, per bar squared, to within 12 per cent (the two sources differ by that).</summary>
    [Theory]
    [InlineData(300, 434e-5)]
    [InlineData(400, 16.4e-5)]
    [InlineData(450, 4.51e-5)]
    [InlineData(500, 1.45e-5)]
    [InlineData(600, 0.225e-5)]
    public void Ammonias_ceiling_is_the_measured_one(double celsius, double constant) =>
        Assert.InRange(Math.Exp(Chem.Ammonia().LogEquilibrium(celsius + 273.15)) / constant, 0.88, 1.12);

    [Fact]
    public void Heats_of_reaction_come_out_of_the_tables()
    {
        Assert.Equal(-91.88, Chem.Ammonia().Heat(298.15) / 1000, 2);
        Assert.Equal(178.42, Chem.Burning().Heat(298.15) / 1000, 2);
        Assert.Equal(571.66, Chem.Splitting().Heat(298.15) / 1000, 2);
    }

    /// <summary>Over liquid ammonia: NIST's Antoine equation after Stull (1947) gives 10 bar at 25 °C and 4.3 at 0 °C.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(25)]
    public void Liquid_ammonias_pressure_is_about_right(double celsius)
    {
        double kelvin = celsius + 273.15, antoine = Math.Pow(10, 4.86886 - 1113.928 / (kelvin - 10.409));
        Assert.InRange(Math.Exp(Chem.AmmoniaBoiling().LogEquilibrium(kelvin)) / antoine, 0.85, 1.15);
    }

    [Theory]
    [InlineData(400, 200, 0.33, 0.40)]
    [InlineData(450, 200, 0.22, 0.28)]
    [InlineData(500, 100, 0.08, 0.13)]
    public void Left_long_enough_a_vessel_reaches_the_ceiling_and_stays(double celsius, double bar, double least, double most)
    {
        ProcessVessel bed = Chem.Vessel("bed", 10, 1e6, celsius);
        bed.CatalystKilograms = 5;
        Reaction ammonia = Chem.Ammonia();
        // Kept at its pressure by topping up with the three to one mixture, as a loop is.
        for (int i = 0; i < 2000; i++)
        {
            double short_ = (bar - bed.Bar()) / bed.BarPerMole();
            bed.Moles[Chem.N2] += short_ / 4;
            bed.Moles[Chem.H2] += short_ * 3 / 4;
            ReactionRule.Run(ammonia, bed, 0.025);
            bed.Kelvin = celsius + 273.15;
        }
        Assert.InRange(bed.GasShare(Chem.NH3), least, most);
    }

    [Fact]
    public void However_long_the_step_nothing_goes_below_nothing_or_past_the_ceiling()
    {
        Reaction burning = Chem.Burning();
        ProcessVessel shaft = Chem.Vessel("shaft", 200, 1e7, 1000);
        shaft.Moles[Chem.CaCO3] = 100;
        ReactionRule.Run(burning, shaft, 1e6);
        Assert.True(shaft.Moles[Chem.CaCO3] >= 0);
        // Its own gas holds it back: the pressure stands at equilibrium for the heat it ended at.
        ReactionRule.Run(burning, shaft, 1e6);
        Assert.InRange(shaft.Bar() / Math.Exp(burning.LogEquilibrium(shaft.Kelvin)), 0.98, 1.02);
    }

    [Fact]
    public void It_runs_backwards_past_the_ceiling()
    {
        ProcessVessel shaft = Chem.Vessel("shaft", 200, 1e4, 700);
        shaft.Moles[Chem.CaO] = 50;
        shaft.Moles[Chem.CO2] = 20;
        double before = shaft.Kelvin;
        Assert.True(ReactionRule.Run(Chem.Burning(), shaft, 10) < 0);
        Assert.True(shaft.Moles[Chem.CaCO3] > 1);
        Assert.True(shaft.Kelvin > before, "lime taking up carbon dioxide gives off heat");
    }

    [Fact]
    public void A_blocked_catalyst_works_slower_and_a_dead_one_not_at_all()
    {
        ProcessVessel bed = Chem.Vessel("bed", 10, 1e6, 450);
        bed.Moles[Chem.N2] = 8;
        bed.Moles[Chem.H2] = 24;
        Reaction ammonia = Chem.Ammonia();
        double log = ammonia.LogEquilibrium(bed.Kelvin);
        Assert.Equal(0, ReactionRule.Speed(ammonia, bed, log));
        bed.CatalystKilograms = 1;
        double clean = ReactionRule.Speed(ammonia, bed, log);
        bed.Moles[Chem.Steam] = 0.01;
        ammonia.Blockers = new[] { (Chem.Steam, 100.0) };
        Assert.True(ReactionRule.Speed(ammonia, bed, log) < clean / 2);
    }

    [Fact]
    public void A_catalyst_ages_far_faster_too_hot()
    {
        var spec = new CatalystSpec { AgePerHour = 1e-4, Activation = 250000 };
        Assert.Equal(Math.Exp(-0.0060), spec.Left(723.15, 60), 4);
        Assert.True(spec.Left(823.15, 60) < Math.Pow(spec.Left(723.15, 60), 50));
    }
}

public class ProcessPlantTests
{
    readonly ITestOutputHelper output;

    public ProcessPlantTests(ITestOutputHelper output) => this.output = output;

    static void Balanced(ProcessPlant plant, IReadOnlyDictionary<string, double> atoms, double energy, double scale)
    {
        foreach (KeyValuePair<string, double> atom in plant.Atoms()) Assert.Equal(atoms[atom.Key], atom.Value, 1e-6 * Math.Max(1, Math.Abs(atoms[atom.Key])));
        Assert.Equal(energy, plant.Energy(), Math.Max(1, scale * 1e-4));
    }

    /// <summary>
    /// A sealed shaft in a hot box: heat crosses the wall, the limestone gives up its carbon dioxide, and the gas leaves at the pressure of the air. A
    /// charge of 50 kg takes a working day or two and the heat of its reaction, and the gas that leaves is all carbon dioxide.
    /// </summary>
    [Fact]
    public void A_sealed_kiln_burns_its_charge_and_gives_pure_carbon_dioxide()
    {
        ProcessVessel shaft = Chem.Vessel("shaft", 150, 200), gas = Chem.Vessel("gas", 1000, 0, store: true);
        gas.Room = 1e6;
        double charge = Chem.All[Chem.CaCO3].MolesIn(50);
        shaft.Moles[Chem.CaCO3] = charge;
        var plant = new ProcessPlant(Chem.All, new[] { Chem.Burning() }, new[] { shaft, gas }, new[]
        {
            new ProcessDevice("heater", ProcessDeviceKind.Heater) { To = 0, Rating = 6, SetKelvin = 1223 },
            new ProcessDevice("walls", ProcessDeviceKind.Wall) { From = 0, Rating = 0.0015 },
            new ProcessDevice("offtake", ProcessDeviceKind.Valve) { From = 0, To = 1, Rating = 500, OpensAtBar = 1.05 },
        });
        IReadOnlyDictionary<string, double> atoms = plant.Atoms();
        double energy = plant.Energy();
        double hours = 0;
        while (shaft.Moles[Chem.CaCO3] > charge * 0.02 && hours < 72)
        {
            plant.Advance(0.1);
            hours += 0.1;
            if (Math.Abs(hours % 4) < 0.05) output.WriteLine($"{hours:0} h: {shaft.Kelvin - 273.15:0} °C, {1 - shaft.Moles[Chem.CaCO3] / charge:P0} burned, {plant.Speeds[0, 0]:0.0} mol/h");
        }
        output.WriteLine($"{hours:0.0} h, {plant.ElectricJoules / 3.6e6:0.0} kWh");
        Assert.InRange(hours, 4, 48);
        // The reaction alone is 178 kJ a mole, 25 kWh for this charge. The rest warms the brickwork and goes out through it: a batch kiln is about a fifth
        // efficient (Wikipedia, "Lime kiln"), and so is this one, by itself.
        Assert.InRange(25 / (plant.ElectricJoules / 3.6e6), 0.15, 0.35);
        Assert.Equal(gas.AllMoles(), gas.Moles[Chem.CO2], 6);
        Balanced(plant, atoms, energy, plant.ElectricJoules);
    }

    /// <summary>The ammonia loop: make-up gas squeezed in, round a hot bed, through a cold separator where ammonia runs out as liquid, and back.</summary>
    public static ProcessPlant Loop(double setCelsius = 450, double argon = 0.0005, double purge = 0.4, double catalyst = 2)
    {
        ProcessVessel feed = Chem.Vessel("feed", 1000, 0, store: true), bed = Chem.Vessel("bed", 8, 40), cold = Chem.Vessel("cold", 8, 20),
            tank = Chem.Vessel("tank", 1000, 0, store: true), flare = Chem.Vessel("purge", 1000, 0, store: true);
        feed.Room = 1e9;
        feed.FullBar = 1;
        feed.Moles[Chem.N2] = 2.5e5 * (1 - argon);
        feed.Moles[Chem.Ar] = 2.5e5 * argon * 4;
        feed.Moles[Chem.H2] = 7.5e5;
        tank.Room = flare.Room = 1e9;
        bed.CatalystKilograms = catalyst;
        return new ProcessPlant(Chem.All, new[] { Chem.Ammonia(), Chem.AmmoniaBoiling() }, new[] { feed, bed, cold, tank, flare }, new[]
        {
            new ProcessDevice("compressor", ProcessDeviceKind.Mover) { From = 0, To = 1, Rating = 60, MostBar = 150, Efficiency = 0.55 },
            new ProcessDevice("through", ProcessDeviceKind.Mover) { From = 1, To = 2, Rating = 300 },
            new ProcessDevice("return", ProcessDeviceKind.Valve) { From = 2, To = 1, Rating = 5000 },
            new ProcessDevice("interchanger", ProcessDeviceKind.Wall) { From = 1, To = 2, Rating = 0.0002 },
            new ProcessDevice("start heater", ProcessDeviceKind.Heater) { To = 1, Rating = 4, SetKelvin = setCelsius + 273.15 },
            new ProcessDevice("bed cooler", ProcessDeviceKind.Wall) { From = 1, Rating = 0.02, SetKelvin = setCelsius + 283.15 },
            new ProcessDevice("chiller", ProcessDeviceKind.Wall) { From = 2, Rating = 0.5 },
            new ProcessDevice("lagging", ProcessDeviceKind.Wall) { From = 1, Rating = 0.0008 },
            new ProcessDevice("drain", ProcessDeviceKind.Mover) { From = 2, To = 3, Rating = 400, Only = new[] { Chem.LiquidNH3 } },
            new ProcessDevice("purge", ProcessDeviceKind.Mover) { From = 2, To = 4, Rating = purge },
        }) { AirKelvin = 278.15 };
    }

    [Fact]
    public void An_ammonia_loop_lights_runs_and_keeps_its_books()
    {
        ProcessPlant plant = Loop();
        IReadOnlyDictionary<string, double> atoms = plant.Atoms();
        double energy = plant.Energy();
        for (int hour = 0; hour < 48; hour++)
        {
            plant.Advance(1);
            if (hour % 6 == 5) output.WriteLine($"{hour + 1} h: bed {plant.Vessels[1].Kelvin - 273.15:0.000} °C {plant.Vessels[1].Bar():0.0000} bar {plant.Vessels[1].GasShare(Chem.NH3):0.000000} NH3, cold "
                + $"{plant.Vessels[2].Kelvin - 273.15:0} °C {plant.Vessels[2].Bar():0} bar, {plant.Speeds[1, 0] * 2 * 17.031 / 1000:0.00000} kg/h, {plant.Kilowatts():0.00000} kW, tank {plant.Substances[Chem.LiquidNH3].Kilograms(plant.Vessels[3].AllMoles()):0.0000} kg");
        }
        Assert.InRange(plant.Vessels[1].Kelvin - 273.15, 400, 520);
        Assert.InRange(plant.Vessels[1].Bar(), 100, 151);
        Assert.True(plant.Vessels[3].AllMoles() > 300, "a day's ammonia for a sack of urea and more");
        Balanced(plant, atoms, energy, 1e9);
    }

    [Fact]
    public void Hotter_is_quicker_until_the_ceiling_comes_down()
    {
        double Made(double celsius)
        {
            ProcessPlant plant = Loop(celsius, catalyst: 0.5);
            plant.Advance(24);
            double before = plant.Vessels[3].AllMoles();
            plant.Advance(24);
            double made = plant.Vessels[3].AllMoles() - before;
            output.WriteLine($"{celsius} °C: {made / 24 * 17.031 / 1000:0.000} kg/h");
            return made;
        }
        double cool = Made(320), right = Made(430), hot = Made(600);
        Assert.True(right > cool * 1.3 && right > hot * 1.3);
    }

    [Fact]
    public void Argon_gathers_in_the_loop_until_it_is_purged()
    {
        double Share(double purge)
        {
            ProcessPlant plant = Loop(argon: 0.01, purge: purge);
            plant.Advance(96);
            output.WriteLine($"purge {purge}: {plant.Vessels[2].GasShare(Chem.Ar):P1} argon, {plant.Vessels[3].AllMoles():0} mol");
            return plant.Vessels[2].GasShare(Chem.Ar);
        }
        Assert.True(Share(0) > 2 * Share(3));
    }

    /// <summary>The US Department of Energy's 2022 status for an alkaline stack: 51 kWh a kilogram of hydrogen.</summary>
    [Fact]
    public void A_hydrogen_cell_splits_water_and_warms()
    {
        ProcessVessel cell = Chem.Vessel("cell", 60, 80, 20), hydrogen = Chem.Vessel("hydrogen", 1, 0, store: true), oxygen = Chem.Vessel("oxygen", 1, 0, store: true);
        hydrogen.Room = oxygen.Room = 1e6;
        cell.Moles[Chem.Water] = Chem.All[Chem.Water].MolesIn(40);
        double perMole = 51 * 2 * 2.016 / 1000;
        var plant = new ProcessPlant(Chem.All, new[] { Chem.Splitting() }, new[] { cell, hydrogen, oxygen }, new[]
        {
            new ProcessDevice("stack", ProcessDeviceKind.Cell) { From = 0, Rating = 2.4, Reaction = 0, KilowattHoursPerMole = perMole, Outlets = new[] { (Chem.H2, 1), (Chem.O2, 2) } },
            new ProcessDevice("radiator", ProcessDeviceKind.Wall) { From = 0, Rating = 0.05, SetKelvin = 343.15 },
            new ProcessDevice("walls", ProcessDeviceKind.Wall) { From = 0, Rating = 0.003 },
        });
        IReadOnlyDictionary<string, double> atoms = plant.Atoms();
        double energy = plant.Energy();
        plant.Advance(24);
        output.WriteLine($"{cell.Kelvin - 273.15:0} °C, {plant.Substances[Chem.H2].Kilograms(hydrogen.AllMoles()):0.00} kg");
        Assert.Equal(24 * 2.4 / 51, plant.Substances[Chem.H2].Kilograms(hydrogen.AllMoles()), 2);
        Assert.Equal(hydrogen.AllMoles() / 2, oxygen.AllMoles(), 6);
        Assert.InRange(cell.Kelvin - 273.15, 55, 75);
        Balanced(plant, atoms, energy, plant.ElectricJoules);
    }

    /// <summary>
    /// Ammonia and carbon dioxide, hot and squeezed: they join at once and give off heat, then the melt slowly turns to urea and water, and stops part
    /// way. Nothing here says how far. Real reactors of 180 to 250 °C and 150 to 400 bar turn 64 to 68 per cent of the carbon dioxide with an excess of ammonia
    /// (US patent 6,632,967); this melt holds no loose ammonia, so the ideal one stops near the half that a plain mixture gives.
    /// </summary>
    [Fact]
    public void A_urea_reactor_stops_part_way()
    {
        ProcessVessel reactor = Chem.Vessel("reactor", 10, 40), co2 = Chem.Vessel("co2", 1, 0, store: true), ammonia = Chem.Vessel("ammonia", 1, 0, store: true);
        co2.Room = ammonia.Room = 1e6;
        co2.Moles[Chem.CO2] = ammonia.Moles[Chem.NH3] = 1e5;
        var plant = new ProcessPlant(Chem.All, new[] { Chem.Joining(), Chem.Drying(), Chem.Boiling() }, new[] { reactor, co2, ammonia }, new[]
        {
            new ProcessDevice("co2 pump", ProcessDeviceKind.Mover) { From = 1, To = 0, Rating = 8, MostBar = 160, Efficiency = 0.5 },
            new ProcessDevice("ammonia pump", ProcessDeviceKind.Mover) { From = 2, To = 0, Rating = 18, MostBar = 160, Efficiency = 0.5 },
            new ProcessDevice("heater", ProcessDeviceKind.Heater) { To = 0, Rating = 2, SetKelvin = 458 },
            new ProcessDevice("cooler", ProcessDeviceKind.Wall) { From = 0, Rating = 0.05, SetKelvin = 463 },
            new ProcessDevice("walls", ProcessDeviceKind.Wall) { From = 0, Rating = 0.001 },
        });
        IReadOnlyDictionary<string, double> atoms = plant.Atoms();
        double energy = plant.Energy();
        for (int i = 0; i < 12; i++)
        {
            plant.Advance(1);
            output.WriteLine($"{i + 1} h: {reactor.Kelvin - 273.15:0} °C {reactor.Bar():0} bar, carbamate {reactor.Moles[Chem.Carbamate]:0} urea {reactor.Moles[Chem.Urea]:0} water {reactor.Moles[Chem.Water]:0} mol, gas NH3 {reactor.Moles[Chem.NH3]:0.0} CO2 {reactor.Moles[Chem.CO2]:0.0}");
        }
        double turned = reactor.Moles[Chem.Urea] / (reactor.Moles[Chem.Urea] + reactor.Moles[Chem.Carbamate]);
        Assert.InRange(turned, 0.4, 0.7);
        Assert.InRange(reactor.Bar(), 60, 220);
        Balanced(plant, atoms, energy, 1e8);
    }

    [Fact]
    public void Feeds_that_go_together_keep_their_proportions_when_one_runs_short()
    {
        ProcessVessel a = Chem.Vessel("h2", 1, 0, store: true), b = Chem.Vessel("n2", 1, 0, store: true), bed = Chem.Vessel("bed", 10, 10);
        a.Moles[Chem.H2] = 1000;
        b.Moles[Chem.N2] = 10;
        var plant = new ProcessPlant(Chem.All, Array.Empty<Reaction>(), new[] { a, b, bed }, new[]
        {
            new ProcessDevice("h2", ProcessDeviceKind.Mover) { From = 0, To = 2, Rating = 30, Together = 1 },
            new ProcessDevice("n2", ProcessDeviceKind.Mover) { From = 1, To = 2, Rating = 10, Together = 1 },
        });
        plant.Advance(5);
        Assert.Equal(3, bed.Moles[Chem.H2] / bed.Moles[Chem.N2], 6);
        Assert.InRange(bed.Moles[Chem.N2], 9.9, 10);
        plant.Devices[1].Working = 0;
        double held = bed.Moles[Chem.H2];
        plant.Advance(1);
        Assert.Equal(held, bed.Moles[Chem.H2]);
    }

    [Fact]
    public void Feeds_that_go_together_keep_their_proportions_at_the_top_pressure()
    {
        ProcessVessel h2 = Chem.Vessel("h2", 1000, 0, store: true), n2 = Chem.Vessel("n2", 1000, 0, store: true), loop = Chem.Vessel("loop", 8, 40, 450), outside = Chem.Vessel("out", 1000, 0, store: true);
        h2.Moles[Chem.H2] = n2.Moles[Chem.N2] = 1e5;
        outside.Room = 1e9;
        var plant = new ProcessPlant(Chem.All, Array.Empty<Reaction>(), new[] { h2, n2, loop, outside }, new[]
        {
            new ProcessDevice("h2", ProcessDeviceKind.Mover) { From = 0, To = 2, Rating = 54, Together = 1, MostBar = 150 },
            new ProcessDevice("n2", ProcessDeviceKind.Mover) { From = 1, To = 2, Rating = 18, Together = 1, MostBar = 150 },
            new ProcessDevice("purge", ProcessDeviceKind.Mover) { From = 2, To = 3, Rating = 2 },
        });
        plant.Advance(24 * 10);
        Assert.InRange(loop.Bar(), 140, 150.01);
        Assert.Equal(0.75, loop.GasShare(Chem.H2), 3);
    }

    [Fact]
    public void A_feed_fills_to_its_level_and_a_watching_one_waits_for_its_heat()
    {
        ProcessVessel hopper = Chem.Vessel("hopper", 1, 0, store: true), shaft = Chem.Vessel("shaft", 100, 100);
        hopper.Moles[Chem.CaCO3] = 1000;
        var feed = new ProcessDevice("feed", ProcessDeviceKind.Mover) { From = 0, To = 1, Rating = 100, Only = new[] { Chem.CaCO3 }, MostMoles = 120, Watch = 1, WatchAbove = 600 };
        var plant = new ProcessPlant(Chem.All, Array.Empty<Reaction>(), new[] { hopper, shaft }, new[] { feed });
        plant.Advance(5);
        Assert.Equal(0, shaft.Moles[Chem.CaCO3]);
        shaft.Kelvin = 1500;
        plant.Advance(5);
        Assert.InRange(shaft.Moles[Chem.CaCO3], 110, 120.001);
    }

    [Fact]
    public void An_overflow_leaves_its_level_behind()
    {
        ProcessVessel full = Chem.Vessel("full", 10, 10), sump = Chem.Vessel("sump", 10, 0, store: true);
        full.Moles[Chem.Water] = 100;
        var plant = new ProcessPlant(Chem.All, Array.Empty<Reaction>(), new[] { full, sump },
            new[] { new ProcessDevice("overflow", ProcessDeviceKind.Mover) { From = 0, To = 1, Rating = 500, Only = new[] { Chem.Water }, LeastMoles = 40 } });
        plant.Advance(10);
        Assert.Equal(40, full.Moles[Chem.Water], 6);
        Assert.Equal(60, sump.Moles[Chem.Water], 6);
    }

    [Theory]
    [InlineData(288.15)]
    [InlineData(313.15)]
    public void A_chiller_costs_more_the_colder_it_holds_and_the_hotter_the_day(double air)
    {
        double Cost(double set)
        {
            ProcessVessel cold = Chem.Vessel("cold", 8, 20, air - 273.15);
            var chiller = new ProcessDevice("chiller", ProcessDeviceKind.Chiller) { From = 0, Rating = 2, SetKelvin = set, Efficiency = 0.4 };
            var plant = new ProcessPlant(Chem.All, Array.Empty<Reaction>(), new[] { cold }, new[] { chiller, new ProcessDevice("walls", ProcessDeviceKind.Wall) { From = 0, Rating = 0.01 } }) { AirKelvin = air };
            double energy = plant.Energy();
            plant.Advance(12);
            Assert.InRange(cold.Kelvin, set - 0.1, set + 4);
            Assert.Equal(energy, plant.Energy(), 1.0);
            return plant.ElectricJoules;
        }
        Assert.True(Cost(243.15) > 2 * Cost(268.15));
    }

    [Fact]
    public void A_flue_that_gives_its_heat_back_burns_less()
    {
        double Burnt(double recovery)
        {
            ProcessVessel wood = Chem.Vessel("wood", 400, 0, store: true), box = Chem.Vessel("box", 90, 60, 1050);
            wood.Moles[Chem.Wood] = 1000;
            var plant = new ProcessPlant(Chem.All, new[] { Chem.WoodBurning() }, new[] { wood, box }, new[]
            {
                new ProcessDevice("burner", ProcessDeviceKind.Burner) { From = 0, To = 1, Rating = 12, Reaction = 0, Lit = true, Watch = 1, WatchBelow = 1340, FlueRecovery = recovery },
                new ProcessDevice("walls", ProcessDeviceKind.Wall) { From = 1, Rating = 0.002 },
            }, (Chem.N2, 0.7808), (Chem.O2, 0.2095), (Chem.Ar, 0.0093), (Chem.CO2, 0.0004));
            double energy = plant.Energy();
            plant.Advance(24);
            Assert.Equal(energy, plant.Energy(), 1e4);
            return 1000 - wood.Moles[Chem.Wood];
        }
        output.WriteLine($"wood: {Burnt(0):0} mol, with half the flue's heat back {Burnt(0.5):0}");
        Assert.True(Burnt(0.5) < 0.75 * Burnt(0));
    }

    /// <summary>A wood fire under a kiln: it will not burn until it is lit, then holds its heat, and the hotter the box the more goes up the flue.</summary>
    [Fact]
    public void A_fire_has_to_be_lit_and_loses_more_up_the_flue_the_hotter_it_is()
    {
        ProcessVessel wood = Chem.Vessel("wood", 400, 0, store: true), box = Chem.Vessel("box", 90, 60);
        wood.Moles[Chem.Wood] = 1000;
        var burner = new ProcessDevice("burner", ProcessDeviceKind.Burner) { From = 0, To = 1, Rating = 6, Reaction = 0, Watch = 1, WatchBelow = 1340 };
        var walls = new ProcessDevice("walls", ProcessDeviceKind.Wall) { From = 1, Rating = 0.002 };
        var plant = new ProcessPlant(Chem.All, new[] { Chem.WoodBurning() }, new[] { wood, box }, new[] { burner, walls }, (Chem.N2, 0.7808), (Chem.O2, 0.2095), (Chem.Ar, 0.0093), (Chem.CO2, 0.0004));
        // 17.3 MJ a kilogram to liquid water, less boiling it: wood as it burns in the open.
        Assert.InRange(-plant.Reactions[0].Heat(298.15) / 162.14 / 1000, 15, 17);
        plant.Advance(2);
        Assert.Equal(1000, wood.Moles[Chem.Wood]);
        IReadOnlyDictionary<string, double> atoms = plant.Atoms();
        double energy = plant.Energy();
        burner.Lit = true;
        plant.Advance(1);
        double early = burner.HeatKilowatts, earlyBurnt = burner.Flow;
        plant.Advance(48);
        output.WriteLine($"{box.Kelvin - 273.15:0} °C, keeps {burner.HeatKilowatts / burner.Flow / (early / earlyBurnt):P0} of what it kept cooler");
        Assert.InRange(box.Kelvin, 1200, 1341);
        Assert.True(burner.Lit, "banked by its thermostat, and still alight");
        Assert.True(burner.HeatKilowatts / burner.Flow < early / earlyBurnt);
        plant.Advance(24 * 30);
        Assert.Equal(0, wood.Moles[Chem.Wood], 9);
        Assert.False(burner.Lit);
        Balanced(plant, atoms, energy, 1e9);
    }

    [Fact]
    public void Nothing_happens_to_a_plant_left_cold_and_off()
    {
        ProcessPlant plant = Loop();
        foreach (ProcessDevice device in plant.Devices) device.Working = 0;
        double before = plant.Vessels[0].AllMoles();
        plant.Advance(24);
        Assert.Equal(before, plant.Vessels[0].AllMoles());
        Assert.Equal(0, plant.Kilowatts());
    }

    [Fact]
    public void A_step_costs_little()
    {
        ProcessPlant plant = Loop();
        plant.Advance(10);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 1000; i++) plant.Advance(0.1);
        output.WriteLine($"{watch.Elapsed.TotalMilliseconds:0.0} µs for each look (250 ticks) of the busiest plant");
        Assert.True(watch.Elapsed.TotalSeconds < 5);
    }
}
