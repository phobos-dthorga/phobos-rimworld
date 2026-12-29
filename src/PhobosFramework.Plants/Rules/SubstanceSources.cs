using System.Collections.Generic;

namespace Phobos.Framework.Rules;

// Where each figure of a substance came from, as plain data (Framework 0.1001.0; docs/development/chemistry-fine-chemicals.md, FC2): the game reads these
// classes from a mod's XML and the tests read the same files. Field names are the XML's. The kit's substance-estimate reads the same elements and works
// every estimated figure out again in the gate; what a method covers is its rule alone, so nothing here knows a method.

/// <summary>The three words a figure's source may be. A source that writes none of them is a config error.</summary>
public enum FigureKind
{
    Unsaid,
    /// <summary>Read from a publication, which <see cref="FigureSource.source"/> names.</summary>
    Measured,
    /// <summary>Worked out from the structure by a named method of a named library.</summary>
    Estimated,
    /// <summary>Ours: placed, rounded, derived or made up, and said so.</summary>
    Authored,
}

/// <summary>Where one figure came from.</summary>
public class FigureSource
{
    public FigureKind kind;
    /// <summary>The publication for a measured figure; for the others, what it rests on, in words.</summary>
    public string source = "";
    /// <summary>For an estimate: the method's name, as the kit's substance-estimate knows it (Joback, Benson).</summary>
    public string method = "";
    /// <summary>For an estimate: the library and its version, so that it can be worked out again years later.</summary>
    public string library = "";
}

/// <summary>A source for each figure a substance carries (<see cref="SubstanceFigures"/>).</summary>
public class SubstanceSources
{
    public FigureSource? formation;
    public FigureSource? entropy;
    public FigureSource? heat;
    public FigureSource? density;
    public FigureSource? airShare;

    public IEnumerable<(string Figure, FigureSource? Source)> All()
    {
        yield return ("formation", formation);
        yield return ("entropy", entropy);
        yield return ("heat", heat);
        yield return ("density", density);
        yield return ("airShare", airShare);
    }
}

/// <summary>What is wrong with how a substance says where its figures came from, in words for whoever wrote it. Game-free.</summary>
public static class SubstanceSourceRule
{
    /// <param name="everyFigure">
    /// Every figure the substance carries must have a source of its own. Always so for an invented substance; our own shipped ones are held to it by the tests
    /// and the gate, while another mod's real compound may still say it in the one older line (<paramref name="overall"/>).
    /// </param>
    public static List<string> Problems(SubstanceFigures figures, bool invented, string structure, string overall, SubstanceSources? sources, bool everyFigure = false)
    {
        var problems = new List<string>();
        bool any = false;
        foreach ((string figure, FigureSource? source) in (sources ?? new SubstanceSources()).All())
        {
            if (source == null)
            {
                if ((invented || everyFigure) && Carries(figures, figure))
                    problems.Add("does not say where its " + figure + " comes from" + (invented ? " (every figure of an invented substance has a source of its own)" : ""));
                continue;
            }
            any = true;
            switch (source.kind)
            {
                case FigureKind.Unsaid:
                    problems.Add("its " + figure + "'s source says none of Measured, Estimated or Authored (kind)");
                    break;
                case FigureKind.Measured when source.source.Trim().Length == 0:
                    problems.Add("its " + figure + " says measured and cites nothing (source)");
                    break;
                case FigureKind.Estimated when source.method.Trim().Length == 0 || source.library.Trim().Length == 0:
                    problems.Add("its " + figure + " says estimated and does not name the method and the library that worked it out");
                    break;
                case FigureKind.Estimated when structure.Trim().Length == 0:
                    problems.Add("its " + figure + " says estimated, and the substance gives no structure to work it out from");
                    break;
            }
        }
        if (!any && !invented && !everyFigure && overall.Trim().Length == 0) problems.Add("does not say where its figures come from (sources, or the one line source)");
        return problems;
    }

    /// <summary>A figure left at nothing is not carried: an element's heat of formation, a gas's density, a share of the air it has not.</summary>
    static bool Carries(SubstanceFigures figures, string figure) => figure switch
    {
        "formation" => figures.formationKj != 0,
        "entropy" => figures.entropy != 0,
        "heat" => figures.heat.Count > 0,
        "density" => figures.density != 0,
        _ => figures.airShare != 0,
    };
}
