using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// How far a reaction goes in a vessel in a short time. It finds where equilibrium lies for what is in there now, then closes that gap at the
/// reaction's own speed: the step can never pass the ceiling or use what is not there, however quick the reaction or long the step. Game-free.
/// </summary>
public static class ReactionRule
{
    /// <summary>Halvings while looking for equilibrium: past the last figure that matters.</summary>
    const int Halvings = 34;

    /// <summary>How far short of equilibrium it is: the natural logarithm of (equilibrium constant over reaction quotient) after
    /// <paramref name="extent"/> more moles of reaction. Above nothing it wants to go forward, below nothing back.</summary>
    public static double Drive(Reaction reaction, ProcessVessel vessel, double extent, double logEquilibrium)
    {
        double barPerMole = vessel.BarPerMole(), liquid = vessel.Total(MatterPhase.Liquid);
        foreach (ReactionTerm term in reaction.Terms)
        {
            if (reaction.Substances[term.Substance].Phase == MatterPhase.Liquid) liquid += term.Count * extent;
        }
        double log = logEquilibrium;
        foreach (ReactionTerm term in reaction.Terms)
        {
            double moles = Math.Max(1e-12, vessel.Moles[term.Substance] + term.Count * extent);
            log -= term.Count * Math.Log(vessel.Activity(term.Substance, moles, barPerMole, Math.Max(liquid, 1e-12)));
        }
        return log;
    }

    /// <summary>The moles of reaction to equilibrium, or to the end of whatever runs out first. Below nothing when it runs back.</summary>
    public static double ToEquilibrium(Reaction reaction, ProcessVessel vessel, double logEquilibrium)
    {
        double forward = double.PositiveInfinity, back = double.PositiveInfinity;
        foreach (ReactionTerm term in reaction.Terms)
        {
            double moles = vessel.Moles[term.Substance];
            if (term.Count < 0) forward = Math.Min(forward, moles / -term.Count);
            else if (term.Count > 0) back = Math.Min(back, moles / term.Count);
        }
        double drive = Drive(reaction, vessel, 0, logEquilibrium);
        if (drive == 0) return 0;
        double end = drive > 0 ? forward : -back;
        if (Math.Abs(end) < 1e-12 || double.IsInfinity(end)) return 0;
        // Still wanting to go on with almost nothing left: it runs to the end.
        if (Drive(reaction, vessel, end * (1 - 1e-9), logEquilibrium) * drive > 0) return end;
        double near = 0, far = end;
        for (int i = 0; i < Halvings; i++)
        {
            double middle = (near + far) / 2;
            if (Drive(reaction, vessel, middle, logEquilibrium) * drive > 0) near = middle;
            else far = middle;
        }
        return (near + far) / 2;
    }

    /// <summary>Moles of reaction an hour, forward above nothing, as things stand: the net of both directions.</summary>
    public static double Speed(Reaction reaction, ProcessVessel vessel, double logEquilibrium)
    {
        double basis = Basis(reaction, vessel);
        if (basis <= 0) return 0;
        double constant = Math.Log(reaction.RateConstant(vessel.Kelvin) * basis);
        if (reaction.RateOfReverse) constant += logEquilibrium;
        double barPerMole = vessel.BarPerMole(), liquid = vessel.Total(MatterPhase.Liquid);
        foreach ((int substance, double power) in reaction.Orders)
        {
            constant += power * Math.Log(Math.Max(Reaction.LeastActivity, vessel.Activity(substance, vessel.Moles[substance], barPerMole, liquid)));
        }
        double blocked = 1;
        foreach ((int substance, double perBar) in reaction.Blockers) blocked += perBar * vessel.Moles[substance] * barPerMole;
        // The held figures keep the sum finite for a reaction so one-sided that its constant runs off any scale, such as burning.
        double gap = 1 - Math.Exp(Math.Min(200, -Drive(reaction, vessel, 0, logEquilibrium)));
        return Math.Exp(Math.Clamp(constant, -200, 200)) * gap / blocked;
    }

    static double Basis(Reaction reaction, ProcessVessel vessel)
    {
        switch (reaction.Basis)
        {
            case RateBasis.Catalyst:
                return vessel.CatalystKilograms * vessel.CatalystActivity;
            case RateBasis.Moles:
                // A face needs something there to grow on either way: running back, it is counted by what it is made from.
                double most = 0;
                foreach (ReactionTerm term in reaction.Terms)
                {
                    if (reaction.Substances[term.Substance].Phase != MatterPhase.Gas) most = Math.Max(most, term.Count < 0 ? vessel.Moles[term.Substance] : 0);
                }
                if (most > 0) return most;
                foreach (ReactionTerm term in reaction.Terms)
                {
                    if (reaction.Substances[term.Substance].Phase != MatterPhase.Gas) most = Math.Max(most, vessel.Moles[term.Substance]);
                }
                return most;
            default:
                return vessel.Litres;
        }
    }

    /// <summary>
    /// Runs it for some hours and says how many moles of reaction there were. The vessel's heat is settled after, so a reaction that gives off heat
    /// warms it and one that takes heat cools it, by exactly what the substances hold.
    /// </summary>
    public static double Run(Reaction reaction, ProcessVessel vessel, double hours)
    {
        // A nuclear step is a neutron source's to drive (ProcessPlant), and never happens by itself.
        if (vessel.Store || hours <= 0 || reaction.Nuclear != null) return 0;
        foreach (ReactionTerm term in reaction.Terms)
        {
            // Nothing to go forward from: only worth looking further when there is something to run back from.
            if (term.Count < 0 && vessel.Moles[term.Substance] <= 1e-12 && !CanRunBack(reaction, vessel)) return 0;
        }
        double log = reaction.LogEquilibrium(vessel.Kelvin);
        double whole = ToEquilibrium(reaction, vessel, log);
        if (Math.Abs(whole) < 1e-12) return 0;
        double speed = Speed(reaction, vessel, log);
        if (speed * whole <= 0) return 0;
        double extent = whole * (1 - Math.Exp(-speed * hours / whole));
        double heat = vessel.HeatContent();
        foreach (ReactionTerm term in reaction.Terms) vessel.Moles[term.Substance] = Math.Max(0, vessel.Moles[term.Substance] + term.Count * extent);
        vessel.SettleTo(heat);
        return extent;
    }

    static bool CanRunBack(Reaction reaction, ProcessVessel vessel)
    {
        foreach (ReactionTerm term in reaction.Terms)
        {
            if (term.Count > 0 && vessel.Moles[term.Substance] <= 1e-12) return false;
        }
        return true;
    }
}
