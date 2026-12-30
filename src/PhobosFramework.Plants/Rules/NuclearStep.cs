using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

// Nuclear steps (Framework 0.1018.0; docs/development/machines-and-chemistry/chemistry-fine-chemicals.md, FC53 to FC55 and FC59): a reaction in which one
// atom becomes another. It happens only where a neutron source drives it, and the neutron is in the change alone: no vessel ever holds one.

/// <summary>What goes into a nuclear change and what comes out, as a mod's XML writes it: "10B", "n".</summary>
public class NuclearChangeFigures
{
    public List<string> from = new();
    public List<string> to = new();
}

/// <summary>The nuclear part of a reaction (<see cref="ReactionFigures.nuclear"/>).</summary>
public class NuclearFigures : NuclearChangeFigures
{
    /// <summary>
    /// The share of what it could turn that it turns, 0 to 1, after which its source rests: so a weak source takes longer and gives the same (FC70). It is
    /// counted between the substance that holds the changed atom and the first the reaction makes. 1 turns all of it.
    /// </summary>
    public double turns = 1;
    /// <summary>The share of its heat that leaves the vessel as gamma rays, 0 to 1.</summary>
    public double escapes;
}

/// <summary>
/// A change of nuclides, with the heat it gives. The heat is never written: it is the mass that goes missing, by the published weights, times the speed of
/// light squared. Game-free.
/// </summary>
public sealed class NuclearChange
{
    /// <summary>Metres a second (exact by the SI).</summary>
    const double LightSpeed = 299792458;

    public readonly IReadOnlyList<Nuclide> From, To;
    public readonly int NeutronsIn, NeutronsOut;
    /// <summary>Joules given off each time a mole of it happens.</summary>
    public readonly double Heat;

    NuclearChange(IReadOnlyList<Nuclide> from, IReadOnlyList<Nuclide> to)
    {
        (From, To) = (from, to);
        double grams = 0;
        foreach (Nuclide nuclide in from)
        {
            grams += nuclide.Mass;
            if (nuclide.IsNeutron) NeutronsIn++;
        }
        foreach (Nuclide nuclide in to)
        {
            grams -= nuclide.Mass;
            if (nuclide.IsNeutron) NeutronsOut++;
        }
        Heat = grams / 1000 * LightSpeed * LightSpeed;
    }

    /// <summary>The change, or null with why it cannot be one: a nuclide the table has not, or protons or nucleons that come from nowhere.</summary>
    public static NuclearChange? Make(NuclearChangeFigures figures, out string error)
    {
        error = "";
        List<Nuclide> from = Read(figures.from, ref error), to = Read(figures.to, ref error);
        if (error != "") return null;
        if (from.Count == 0 || to.Count == 0) error = "a nuclear change turns nothing, or into nothing";
        else if (Sum(from, nuclide => nuclide.Protons) is var p && Sum(to, nuclide => nuclide.Protons) is var q && p != q) error = "a nuclear change has " + p + " protons before it and " + q + " after";
        else if (Sum(from, nuclide => nuclide.Nucleons) is var a && Sum(to, nuclide => nuclide.Nucleons) is var b && a != b)
            error = "a nuclear change has " + a + " protons and neutrons before it and " + b + " after";
        return error == "" ? new NuclearChange(from, to) : null;
    }

    static List<Nuclide> Read(List<string> names, ref string error)
    {
        var found = new List<Nuclide>();
        foreach (string name in names)
        {
            if (Nuclides.Find(name) is { } nuclide) found.Add(nuclide);
            else error = "no nuclide is called " + name;
        }
        return found;
    }

    static int Sum(List<Nuclide> nuclides, Func<Nuclide, int> figure)
    {
        int sum = 0;
        foreach (Nuclide nuclide in nuclides) sum += figure(nuclide);
        return sum;
    }
}

/// <summary>
/// A nuclear change laid on a reaction's own substances: which of their atoms it takes and gives, how much is turned before it is done, and how much of its
/// heat stays. Game-free.
/// </summary>
public sealed class NuclearStep
{
    public readonly NuclearChange Change;
    public readonly double Turns, Escapes;
    /// <summary>What it does to the count of each atom, for one mole of the reaction: one B fewer, one Li and one He more.</summary>
    public readonly IReadOnlyDictionary<string, int> Atoms;
    /// <summary>What it turns, and what that becomes: the substance that holds the changed atom, and the first the reaction makes.</summary>
    readonly ReactionTerm turned, made;

    NuclearStep(NuclearChange change, NuclearFigures figures, IReadOnlyDictionary<string, int> atoms, ReactionTerm turned, ReactionTerm made) =>
        (Change, Turns, Escapes, Atoms, this.turned, this.made) = (change, figures.turns, figures.escapes, atoms, turned, made);

    /// <summary>The step over a reaction's terms, or null with why it cannot be one.</summary>
    public static NuclearStep? Make(NuclearFigures figures, IReadOnlyList<Substance> substances, IReadOnlyList<ReactionTerm> terms, out string error)
    {
        if (NuclearChange.Make(figures, out error) is not { } change) return null;
        if (change.NeutronsIn == 0) error = "a nuclear step takes no neutron, so no source could drive it";
        // A step that gave neutrons back could feed itself. None of ours does: a source's neutrons are all there are.
        else if (change.NeutronsOut > 0) error = "a nuclear step gives neutrons back, and nothing here may feed itself";
        else if (figures.turns is not (> 0 and <= 1)) error = "a nuclear step turns a share that is not above 0 and at most 1";
        else if (figures.escapes is not (>= 0 and <= 1)) error = "a nuclear step loses a share of its heat that is not between 0 and 1";
        else if (change.Heat <= 0) error = "a nuclear step takes in heat, and nothing here gives a nucleus any";
        if (error != "") return null;
        var atoms = new SortedDictionary<string, int>(StringComparer.Ordinal);
        ReactionTerm turned = default, made = default;
        foreach (Nuclide nuclide in change.From)
        {
            if (nuclide.IsNeutron) continue;
            bool named = Holder(substances, terms, nuclide.Name, used: true, ref turned);
            if (!named && (nuclide.NaturalShare <= 0 || !Holder(substances, terms, nuclide.Element, used: true, ref turned)))
            {
                error = "a nuclear step turns " + nuclide.Name + ", which nothing it uses holds";
                return null;
            }
            if (!named && figures.turns > nuclide.NaturalShare * substances[turned.Substance].Atoms[nuclide.Element])
            {
                error = "a nuclear step turns more " + nuclide.Name + " than nature puts in " + substances[turned.Substance].Key;
                return null;
            }
            Count(atoms, named ? nuclide.Name : nuclide.Element, -1);
        }
        foreach (Nuclide nuclide in change.To) Count(atoms, Holder(substances, terms, nuclide.Name, used: false, ref made) ? nuclide.Name : nuclide.Element, 1);
        // How far it has come is read from the first thing it makes, whichever holds the new atom.
        foreach (ReactionTerm term in terms)
        {
            if (term.Count <= 0) continue;
            made = term;
            break;
        }
        return new NuclearStep(change, figures, atoms, turned, made);
    }

    static void Count(SortedDictionary<string, int> atoms, string atom, int more) => atoms[atom] = atoms.GetValueOrDefault(atom) + more;

    /// <summary>Whether something the reaction uses, or makes, has such an atom, and which.</summary>
    static bool Holder(IReadOnlyList<Substance> substances, IReadOnlyList<ReactionTerm> terms, string atom, bool used, ref ReactionTerm holder)
    {
        foreach (ReactionTerm term in terms)
        {
            if (term.Count < 0 != used || !substances[term.Substance].Atoms.ContainsKey(atom)) continue;
            holder = term;
            return true;
        }
        return false;
    }

    /// <summary>Joules that stay in the vessel for each mole of the reaction, on top of what its bonds give.</summary>
    public double HeatKept => Change.Heat * (1 - Escapes);

    /// <summary>The share of what it could turn that is turned, 0 to 1.</summary>
    public double Turned(ProcessVessel vessel)
    {
        (double done, double left) = Counts(vessel);
        return done + left <= 0 ? 0 : done / (done + left);
    }

    /// <summary>The moles of the reaction until it has turned its share.</summary>
    public double Left(ProcessVessel vessel)
    {
        (double done, double left) = Counts(vessel);
        return Math.Max(0, Turns * (done + left) - done);
    }

    (double done, double left) Counts(ProcessVessel vessel) => (vessel.Moles[made.Substance] / made.Count, vessel.Moles[turned.Substance] / -turned.Count);
}
