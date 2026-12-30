using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// A space in a plant with things in it: a kiln's shaft, a converter's bed, a separator, a hopper. It holds moles of each of the plant's
/// substances and one temperature; its pressure follows from them. Game-free.
/// </summary>
public sealed class ProcessVessel
{
    /// <summary>Bar litres a mole a kelvin.</summary>
    public const double GasConstantBarLitres = Reaction.GasConstant / 100;
    /// <summary>The share of a vessel always left to gas, however full of solids or liquid it gets.</summary>
    const double LeastGasShare = 0.02;
    internal const double ColdestKelvin = 50, HottestKelvin = 4000;

    public readonly string Key;
    public readonly IReadOnlyList<Substance> Substances;
    public readonly double[] Moles;
    /// <summary>Its size. Changed only by an upgrade that makes it larger.</summary>
    public double Litres;
    /// <summary>The heat its own walls and packing take, joules a kelvin.</summary>
    public readonly double WallHeat;
    /// <summary>A store: kept at the outside temperature, nothing reacts in it, and it holds no more than <see cref="Room"/> moles.</summary>
    public readonly bool Store;
    /// <summary>A store's room in moles, or no limit.</summary>
    public double Room = double.PositiveInfinity;
    /// <summary>For a gas store, the bar it reads when full; it reads a share of that when part full.</summary>
    public double FullBar = 1;
    public double Kelvin;
    public double CatalystKilograms;
    /// <summary>How active the catalyst still is, 1 new to 0 dead.</summary>
    public double CatalystActivity = 1;
    public CatalystSpec? Catalyst;

    public ProcessVessel(string key, IReadOnlyList<Substance> substances, double litres, double wallHeat, double kelvin, bool store = false)
    {
        Key = key;
        Substances = substances;
        Moles = new double[substances.Count];
        Litres = litres;
        WallHeat = wallHeat;
        Kelvin = kelvin;
        Store = store;
    }

    public double Total(MatterPhase phase)
    {
        double moles = 0;
        for (int i = 0; i < Moles.Length; i++)
        {
            if (Substances[i].Phase == phase) moles += Moles[i];
        }
        return moles;
    }

    public double AllMoles()
    {
        double moles = 0;
        foreach (double n in Moles) moles += n;
        return moles;
    }

    /// <summary>The share of it that solids and liquids take up.</summary>
    public double Filled()
    {
        double litres = 0;
        for (int i = 0; i < Moles.Length; i++) litres += Moles[i] * Substances[i].LitresPerMole;
        return litres / Litres;
    }

    /// <summary>The litres left to gas.</summary>
    public double GasLitres() => Litres * Math.Max(1 - Filled(), LeastGasShare);

    /// <summary>The bar one mole of gas makes here.</summary>
    public double BarPerMole() => GasConstantBarLitres * Kelvin / GasLitres();

    /// <summary>Its pressure in bar, by the ideal gas law (a store: by how full it is). At 200 bar real ammonia mixtures differ from the ideal by some
    /// per cent: a simplification, on purpose.</summary>
    public double Bar() => Store ? (double.IsInfinity(Room) || Room <= 0 ? FullBar : FullBar * AllMoles() / Room) : Total(MatterPhase.Gas) * BarPerMole();

    /// <summary>The share of the gas that is one substance.</summary>
    public double GasShare(int substance)
    {
        double gas = Total(MatterPhase.Gas);
        return gas <= 0 || Substances[substance].Phase != MatterPhase.Gas ? 0 : Moles[substance] / gas;
    }

    /// <summary>
    /// A substance's strength as the equilibrium counts it: a gas, its pressure in bar; a solid, 1 while there is any; a liquid, its share of the
    /// liquid's moles.
    /// </summary>
    public double Activity(int substance, double moles, double barPerMole, double liquid) => Substances[substance].Phase switch
    {
        MatterPhase.Gas => moles * barPerMole,
        MatterPhase.Liquid => liquid <= 0 ? 0 : moles / liquid,
        _ => 1,
    };

    /// <summary>The heat in it, joules, counted from the elements at 298.15 K.</summary>
    public double HeatContent() => HeatContent(Kelvin);

    double HeatContent(double kelvin)
    {
        double joules = WallHeat * (kelvin - Substance.Standard);
        for (int i = 0; i < Moles.Length; i++)
        {
            if (Moles[i] > 0) joules += Moles[i] * Substances[i].Enthalpy(kelvin);
        }
        return joules;
    }

    /// <summary>Joules to warm it one kelvin.</summary>
    public double HeatCapacity()
    {
        double joules = WallHeat;
        for (int i = 0; i < Moles.Length; i++)
        {
            if (Moles[i] > 0) joules += Moles[i] * Substances[i].Cp(Kelvin);
        }
        return joules;
    }

    /// <summary>Sets its temperature to the one at which it holds this much heat: so whatever happened in it, no energy was made or lost. Heat rises
    /// with temperature everywhere, so Newton's steps find it in a few.</summary>
    public void SettleTo(double joules)
    {
        double kelvin = Kelvin;
        for (int step = 0; step < 12; step++)
        {
            double capacity = WallHeat;
            for (int i = 0; i < Moles.Length; i++)
            {
                if (Moles[i] > 0) capacity += Moles[i] * Substances[i].Cp(kelvin);
            }
            if (capacity <= 1e-9) return;
            double change = (joules - HeatContent(kelvin)) / capacity;
            kelvin = Math.Clamp(kelvin + change, ColdestKelvin, HottestKelvin);
            if (Math.Abs(change) < 1e-7) break;
        }
        Kelvin = kelvin;
    }

    /// <summary>Puts moles in, at a temperature.</summary>
    public void Add(int substance, double moles, double kelvin)
    {
        if (moles <= 0) return;
        if (Store || Math.Abs(kelvin - Kelvin) < 1e-9)
        {
            Moles[substance] += moles;
            return;
        }
        double heat = HeatContent() + moles * Substances[substance].Enthalpy(kelvin);
        Moles[substance] += moles;
        SettleTo(heat);
    }

    /// <summary>Takes moles out, as much as there is. What is left keeps its temperature.</summary>
    public double Take(int substance, double moles)
    {
        double taken = Math.Min(Math.Max(0, moles), Moles[substance]);
        Moles[substance] -= taken;
        return taken;
    }

    /// <summary>Gives it heat in joules, or takes it.</summary>
    public void Warm(double joules)
    {
        if (!Store && joules != 0) SettleTo(HeatContent() + joules);
    }
}
