using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// One kind of atom of an element, or the neutron: how many protons it has, how many protons and neutrons together, and what it weighs (Framework
/// 0.1018.0; docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC53). Game-free.
/// </summary>
public sealed class Nuclide
{
    /// <summary>As it is written: "10B", "2H"; "n" for the neutron.</summary>
    public readonly string Name;
    /// <summary>The element's symbol; none for the neutron.</summary>
    public readonly string Element;
    public readonly int Protons, Nucleons;
    /// <summary>Grams a mole of the neutral atom.</summary>
    public readonly double Mass;
    /// <summary>The share of the element's atoms that are this kind, as nature has it; 0 for one that is only ever made.</summary>
    public readonly double NaturalShare;

    internal Nuclide(string element, int protons, int nucleons, double mass, double naturalShare)
    {
        Name = element == "" ? "n" : nucleons.ToString(System.Globalization.CultureInfo.InvariantCulture) + element;
        (Element, Protons, Nucleons, Mass, NaturalShare) = (element, protons, nucleons, mass, naturalShare);
    }

    public bool IsNeutron => Element == "";
}

/// <summary>
/// The nuclides a formula or a nuclear step may name: the few our mods use, and no more. Weights are the Ame2026 atomic mass evaluation's (Huang, Chakma,
/// Wang, Kondev and Naimi, Chinese Physics C 50, 120003, 2026, by the Atomic Mass Data Center's file mass_1.mas26). Shares are from the US National Institute
/// of Standards and Technology's Atomic Weights and Isotopic Compositions. phobos-modkit's substance-estimate holds the same table, and
/// tests/test_nuclide_tables.py holds the two together.
/// </summary>
public static class Nuclides
{
    public static readonly Nuclide Neutron = new("", 0, 1, 1.00866491590, 0);

    public static readonly IReadOnlyList<Nuclide> All = new[]
    {
        Neutron,
        new Nuclide("H", 1, 1, 1.00782503191, 0.999885), new Nuclide("H", 1, 2, 2.01410177784, 0.000115), new Nuclide("H", 1, 3, 3.01604928140, 0),
        new Nuclide("He", 2, 3, 3.01602932199, 0.00000134), new Nuclide("He", 2, 4, 4.00260325465, 0.99999866),
        new Nuclide("Li", 3, 6, 6.01512288740, 0.0759), new Nuclide("Li", 3, 7, 7.01600343429, 0.9241),
        new Nuclide("B", 5, 10, 10.012936861, 0.199), new Nuclide("B", 5, 11, 11.009305166, 0.801),
        new Nuclide("C", 6, 12, 12.0, 0.9893), new Nuclide("C", 6, 13, 13.00335483522, 0.0107), new Nuclide("C", 6, 14, 14.00324198852, 0),
        new Nuclide("N", 7, 14, 14.00307400414, 0.99636), new Nuclide("N", 7, 15, 15.00010889826, 0.00364),
        new Nuclide("O", 8, 16, 15.99491461902, 0.99757),
    };

    static readonly Dictionary<string, Nuclide> ByName = Named();

    static Dictionary<string, Nuclide> Named()
    {
        var named = new Dictionary<string, Nuclide>(StringComparer.Ordinal);
        foreach (Nuclide nuclide in All) named[nuclide.Name] = nuclide;
        return named;
    }

    /// <summary>The nuclide written so, or null for one the table has not.</summary>
    public static Nuclide? Find(string name) => ByName.GetValueOrDefault(name);
}
