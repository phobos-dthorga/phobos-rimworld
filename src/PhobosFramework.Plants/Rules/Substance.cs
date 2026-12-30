using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>What state a substance is in. A substance is one state of one compound: water and steam are two substances, joined by a reaction.</summary>
public enum MatterPhase
{
    Gas,
    Liquid,
    Solid,
}

/// <summary>
/// A chemical formula as a count of atoms, read from text as chemists write it: "NH3", "Ca(OH)2", "CO(NH2)2". Game-free. The atomic masses are
/// the abridged standard atomic weights of IUPAC's Commission on Isotopic Abundances and Atomic Weights. A square bracket names one kind of atom
/// (Framework 0.1018.0): "[2H]2O" is heavy water. It is counted apart from the element's natural mix, as no chemistry turns one into the other.
/// </summary>
public static class ChemicalFormula
{
    static readonly Dictionary<string, double> Masses = new(StringComparer.Ordinal)
    {
        ["H"] = 1.0080, ["He"] = 4.0026, ["Li"] = 6.94, ["B"] = 10.81, ["C"] = 12.011, ["N"] = 14.007, ["O"] = 15.999, ["F"] = 18.998,
        ["Na"] = 22.990, ["Mg"] = 24.305, ["Al"] = 26.982, ["Si"] = 28.085, ["P"] = 30.974, ["S"] = 32.06, ["Cl"] = 35.45, ["Ar"] = 39.95,
        ["K"] = 39.098, ["Ca"] = 40.078, ["Ti"] = 47.867, ["V"] = 50.942, ["Cr"] = 51.996, ["Mn"] = 54.938, ["Fe"] = 55.845, ["Co"] = 58.933,
        ["Ni"] = 58.693, ["Cu"] = 63.546, ["Zn"] = 65.38, ["Ag"] = 107.87, ["Sn"] = 118.71, ["I"] = 126.90, ["Ba"] = 137.33, ["Pt"] = 195.08,
        ["Au"] = 196.97, ["Hg"] = 200.59, ["Pb"] = 207.2, ["U"] = 238.03,
    };

    /// <summary>The atoms of a formula, or null with the reason when it cannot be read.</summary>
    public static Dictionary<string, int>? Parse(string formula, out string error)
    {
        error = "";
        var stack = new Stack<Dictionary<string, int>>();
        stack.Push(new Dictionary<string, int>(StringComparer.Ordinal));
        int i = 0;
        while (i < formula.Length)
        {
            char c = formula[i];
            if (c == '(')
            {
                stack.Push(new Dictionary<string, int>(StringComparer.Ordinal));
                i++;
                continue;
            }
            Dictionary<string, int> group;
            if (c == ')')
            {
                if (stack.Count < 2) return Refuse("a bracket closes that was never opened in " + formula, out error);
                group = stack.Pop();
                i++;
            }
            else if (c == '[')
            {
                int end = formula.IndexOf(']', i);
                if (end < 0) return Refuse("a square bracket is never closed in " + formula, out error);
                string name = formula.Substring(i + 1, end - i - 1);
                // A neutron is no part of a compound: it belongs to a nuclear step alone.
                if (Nuclides.Find(name) is not { IsNeutron: false }) return Refuse("no nuclide is called " + name + " in " + formula, out error);
                group = new Dictionary<string, int>(StringComparer.Ordinal) { [name] = 1 };
                i = end + 1;
            }
            else if (char.IsAsciiLetterUpper(c))
            {
                int end = i + 1;
                while (end < formula.Length && char.IsAsciiLetterLower(formula[end])) end++;
                string element = formula.Substring(i, end - i);
                if (!Masses.ContainsKey(element)) return Refuse("no element is called " + element + " in " + formula, out error);
                group = new Dictionary<string, int>(StringComparer.Ordinal) { [element] = 1 };
                i = end;
            }
            else return Refuse("'" + c + "' cannot be read in " + formula, out error);
            int digits = i;
            while (digits < formula.Length && char.IsAsciiDigit(formula[digits])) digits++;
            int count = digits > i ? int.Parse(formula.Substring(i, digits - i), System.Globalization.CultureInfo.InvariantCulture) : 1;
            i = digits;
            foreach (KeyValuePair<string, int> atom in group) stack.Peek()[atom.Key] = stack.Peek().GetValueOrDefault(atom.Key) + atom.Value * count;
        }
        if (stack.Count != 1) return Refuse("a bracket is never closed in " + formula, out error);
        if (stack.Peek().Count == 0) return Refuse("the formula is empty", out error);
        return stack.Pop();
    }

    static Dictionary<string, int>? Refuse(string why, out string error)
    {
        error = why;
        return null;
    }

    /// <summary>Grams a mole.</summary>
    public static double MolarMass(IReadOnlyDictionary<string, int> atoms)
    {
        double grams = 0;
        foreach (KeyValuePair<string, int> atom in atoms) grams += (Nuclides.Find(atom.Key)?.Mass ?? Masses[atom.Key]) * atom.Value;
        return grams;
    }
}

/// <summary>
/// A heat capacity over a range of temperatures, in joules a mole a kelvin: A + Bt + Ct² + Dt³ + E/t², with t in thousands of kelvin. It is the
/// Shomate equation the US National Institute of Standards and Technology's Chemistry WebBook prints, so its coefficients go in as printed.
/// </summary>
public sealed class HeatRange
{
    public double From, To, A, B, C, D, E;

    public HeatRange(double from, double to, double a, double b = 0, double c = 0, double d = 0, double e = 0)
    {
        (From, To, A, B, C, D, E) = (from, to, a, b, c, d, e);
    }

    public double Cp(double kelvin)
    {
        double t = kelvin / 1000;
        return A + B * t + C * t * t + D * t * t * t + E / (t * t);
    }

    /// <summary>Joules a mole from a fixed point, so only a difference means anything.</summary>
    internal double EnthalpyAt(double kelvin)
    {
        double t = kelvin / 1000;
        return 1000 * (A * t + B * t * t / 2 + C * t * t * t / 3 + D * t * t * t * t / 4 - E / t);
    }

    /// <summary>Joules a mole a kelvin from a fixed point, so only a difference means anything.</summary>
    internal double EntropyAt(double kelvin)
    {
        double t = kelvin / 1000;
        return A * Math.Log(t) + B * t + C * t * t / 2 + D * t * t * t / 3 - E / (2 * t * t);
    }
}

/// <summary>
/// One substance in one state, with the few measured figures everything else is worked out from: its formation enthalpy and entropy at
/// 298.15 K and its heat capacity. A reaction's heat and its equilibrium at any temperature follow from them (<see cref="Reaction"/>), so neither
/// is ever typed in. Game-free.
/// </summary>
public sealed class Substance
{
    /// <summary>The temperature the tables are for, 25 °C.</summary>
    public const double Standard = 298.15;

    public readonly string Key;
    public readonly string Formula;
    public readonly MatterPhase Phase;
    public readonly IReadOnlyDictionary<string, int> Atoms;
    /// <summary>Grams a mole, from the formula.</summary>
    public readonly double MolarMass;
    /// <summary>Formation enthalpy at 298.15 K, joules a mole.</summary>
    public readonly double FormationEnthalpy;
    /// <summary>Standard entropy at 298.15 K and 1 bar, joules a mole a kelvin.</summary>
    public readonly double StandardEntropy;
    /// <summary>Litres a mole takes up; nothing for a gas, which fills what it is given.</summary>
    public readonly double LitresPerMole;
    readonly HeatRange[] heat;
    /// <summary>For each range, what it adds so that the enthalpy and the entropy run on without a step from 298.15 K.</summary>
    readonly double[] enthalpyShift, entropyShift;

    /// <param name="formationKj">Formation enthalpy at 298.15 K, kJ/mol.</param>
    /// <param name="entropy">Standard entropy at 298.15 K, J/(mol K).</param>
    /// <param name="density">For a liquid or a solid, grams a cubic centimetre.</param>
    /// <param name="heat">Heat capacity ranges, in rising order; below the first and above the last, the end's own value is held.</param>
    public Substance(string key, string formula, MatterPhase phase, double formationKj, double entropy, double density, params HeatRange[] heat)
    {
        Key = key;
        Formula = formula;
        Phase = phase;
        Atoms = ChemicalFormula.Parse(formula, out string error) ?? throw new ArgumentException(key + ": " + error);
        MolarMass = ChemicalFormula.MolarMass(Atoms);
        FormationEnthalpy = formationKj * 1000;
        StandardEntropy = entropy;
        if (phase != MatterPhase.Gas && density <= 0) throw new ArgumentException(key + ": a liquid or a solid needs a density");
        LitresPerMole = phase == MatterPhase.Gas ? 0 : MolarMass / density / 1000;
        if (heat.Length == 0) throw new ArgumentException(key + ": no heat capacity");
        this.heat = heat;
        enthalpyShift = new double[heat.Length];
        entropyShift = new double[heat.Length];
        int at = RangeOf(Standard);
        (enthalpyShift[at], entropyShift[at]) = (FormationEnthalpy - RawEnthalpy(at, Standard), StandardEntropy - RawEntropy(at, Standard));
        for (int i = at + 1; i < heat.Length; i++) Join(i, i - 1, heat[i].From);
        for (int i = at - 1; i >= 0; i--) Join(i, i + 1, heat[i].To);
    }

    void Join(int range, int known, double kelvin)
    {
        enthalpyShift[range] = RawEnthalpy(known, kelvin) + enthalpyShift[known] - RawEnthalpy(range, kelvin);
        entropyShift[range] = RawEntropy(known, kelvin) + entropyShift[known] - RawEntropy(range, kelvin);
    }

    int RangeOf(double kelvin)
    {
        for (int i = 0; i < heat.Length - 1; i++)
        {
            if (kelvin < heat[i].To) return i;
        }
        return heat.Length - 1;
    }

    double RawEnthalpy(int range, double kelvin)
    {
        HeatRange r = heat[range];
        double held = Math.Clamp(kelvin, r.From, r.To);
        return r.EnthalpyAt(held) + r.Cp(held) * (kelvin - held);
    }

    double RawEntropy(int range, double kelvin)
    {
        HeatRange r = heat[range];
        double held = Math.Clamp(kelvin, r.From, r.To);
        return r.EntropyAt(held) + (kelvin == held ? 0 : r.Cp(held) * Math.Log(kelvin / held));
    }

    /// <summary>Heat capacity, joules a mole a kelvin.</summary>
    public double Cp(double kelvin)
    {
        HeatRange r = heat[RangeOf(kelvin)];
        return r.Cp(Math.Clamp(kelvin, r.From, r.To));
    }

    /// <summary>Enthalpy, joules a mole, counted from the elements at 298.15 K.</summary>
    public double Enthalpy(double kelvin)
    {
        int i = RangeOf(kelvin);
        return RawEnthalpy(i, kelvin) + enthalpyShift[i];
    }

    /// <summary>Entropy at 1 bar, joules a mole a kelvin.</summary>
    public double Entropy(double kelvin)
    {
        int i = RangeOf(kelvin);
        return RawEntropy(i, kelvin) + entropyShift[i];
    }

    /// <summary>Moles in a number of kilograms.</summary>
    public double MolesIn(double kilograms) => kilograms * 1000 / MolarMass;

    /// <summary>Kilograms in a number of moles.</summary>
    public double Kilograms(double moles) => moles * MolarMass / 1000;
}
