using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>One substance's part in a reaction: how many of it are made, or used when negative.</summary>
public readonly struct ReactionTerm
{
    /// <summary>The substance's place in the plant's list.</summary>
    public readonly int Substance;
    public readonly double Count;

    public ReactionTerm(int substance, double count) => (Substance, Count) = (substance, count);
}

/// <summary>What a reaction's speed is counted for each of.</summary>
public enum RateBasis
{
    /// <summary>Each litre of the vessel.</summary>
    Litre,
    /// <summary>Each kilogram of catalyst, times how active it still is.</summary>
    Catalyst,
    /// <summary>Each mole left of the reaction's first solid or liquid used: limestone burning from its face inward.</summary>
    Moles,
}

/// <summary>
/// A reaction as chemistry has it: what goes in and comes out, and how fast. <b>Its heat and its equilibrium are not figures here</b>: both are
/// worked out from the substances' own (<see cref="Substance"/>), so a reaction cannot make energy, and its ceiling at any heat and pressure is
/// the real one. The speed is an Arrhenius rate times the pressures it leans on, times how far it is from equilibrium, so it slows by itself as it
/// nears the ceiling and runs backwards past it. Game-free.
/// </summary>
public sealed class Reaction
{
    /// <summary>The gas constant, joules a mole a kelvin (exact by the 2019 SI).</summary>
    public const double GasConstant = 8.314462618;

    public readonly string Key;
    public readonly IReadOnlyList<Substance> Substances;
    public readonly ReactionTerm[] Terms;
    public RateBasis Basis = RateBasis.Litre;
    /// <summary>Moles of reaction an hour, for each of <see cref="Basis"/>, at <see cref="ReferenceKelvin"/> with every pressure at 1 bar, far from
    /// equilibrium.</summary>
    public double RateAt;
    public double ReferenceKelvin = Substance.Standard;
    /// <summary>The Arrhenius activation energy, joules a mole.</summary>
    public double Activation;
    /// <summary>The rate is the reverse reaction's, as a measured law often gives it (ammonia on iron; lime taking up carbon dioxide): the forward
    /// one is that times the equilibrium constant.</summary>
    public bool RateOfReverse;
    /// <summary>The powers of pressure (bar) or strength the speed leans on, by substance; none of it leans on nothing.</summary>
    public (int substance, double power)[] Orders = Array.Empty<(int, double)>();
    /// <summary>Gases that sit on the catalyst and block it while they are there: the speed is divided by one plus the sum of each one's figure
    /// times its pressure in bar.</summary>
    public (int substance, double perBar)[] Blockers = Array.Empty<(int, double)>();
    /// <summary>For a nuclear step (Framework 0.1018.0), the atom it changes: it runs one way, only where a neutron source drives it, and has no equilibrium.
    /// Null for chemistry.</summary>
    public NuclearStep? Nuclear;
    /// <summary>Below this strength a substance the speed leans on is read as this, so a power below nothing stays finite.</summary>
    public const double LeastActivity = 1e-3;

    public Reaction(string key, IReadOnlyList<Substance> substances, params ReactionTerm[] terms)
    {
        Key = key;
        Substances = substances;
        Terms = terms;
    }

    /// <summary>What is wrong with the reaction's atoms, or null when every atom that goes in comes out, but for those a nuclear step says it changes.</summary>
    public string? Unbalanced()
    {
        var sum = new SortedDictionary<string, double>(StringComparer.Ordinal);
        foreach (ReactionTerm term in Terms)
        {
            foreach (KeyValuePair<string, int> atom in Substances[term.Substance].Atoms) sum[atom.Key] = sum.GetValueOrDefault(atom.Key) + atom.Value * term.Count;
        }
        if (Nuclear != null)
        {
            foreach (KeyValuePair<string, int> atom in Nuclear.Atoms) sum[atom.Key] = sum.GetValueOrDefault(atom.Key) - atom.Value;
        }
        foreach (KeyValuePair<string, double> atom in sum)
        {
            if (Math.Abs(atom.Value) > 1e-9) return Key + ": " + Math.Abs(atom.Value).ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " "
                + atom.Key + (atom.Value > 0 ? " come from nowhere" : " vanish");
        }
        return null;
    }

    /// <summary>Joules for each mole of reaction, by its bonds: negative gives off heat. A nuclear step's own heat is <see cref="NuclearChange.Heat"/>.</summary>
    public double Heat(double kelvin)
    {
        double joules = 0;
        foreach (ReactionTerm term in Terms) joules += term.Count * Substances[term.Substance].Enthalpy(kelvin);
        return joules;
    }

    /// <summary>The natural logarithm of the equilibrium constant, pressures in bar: minus the Gibbs energy over RT.</summary>
    public double LogEquilibrium(double kelvin)
    {
        double gibbs = 0;
        foreach (ReactionTerm term in Terms)
        {
            Substance s = Substances[term.Substance];
            gibbs += term.Count * (s.Enthalpy(kelvin) - kelvin * s.Entropy(kelvin));
        }
        return -gibbs / (GasConstant * kelvin);
    }

    /// <summary>The Arrhenius part of the speed.</summary>
    public double RateConstant(double kelvin) => RateAt * Math.Exp(-Activation / GasConstant * (1 / kelvin - 1 / ReferenceKelvin));
}

/// <summary>What ages a catalyst: heat, far more the hotter it is. Game-free.</summary>
public sealed class CatalystSpec
{
    /// <summary>The share lost in an hour at <see cref="ReferenceKelvin"/>.</summary>
    public double AgePerHour;
    public double ReferenceKelvin = 723.15;
    /// <summary>The activation energy of its ageing, joules a mole: high, so a little too hot costs a lot.</summary>
    public double Activation;

    /// <summary>The share of its activity left after some hours at a heat.</summary>
    public double Left(double kelvin, double hours) =>
        Math.Exp(-AgePerHour * hours * Math.Exp(-Activation / Reaction.GasConstant * (1 / kelvin - 1 / ReferenceKelvin)));
}
