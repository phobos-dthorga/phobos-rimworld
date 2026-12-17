using System;
using System.Collections.Generic;

namespace Phobos.Framework.Rules;

/// <summary>
/// What a vehicle's tank takes from, or gives to, the stores on one of our pipe runs, by mass, game-free (Framework 0.777.0; the owner's card pu-vehicles-our-pipes
/// of 18 Dec 2026, "Yes, for vehicles with a tank that can hold the good"; docs/development/pipe-undersides.md, slice 2). A tank is no store of the run: it moves
/// only when its pump runs, as it does with Rimefeller's and Vanilla Expanded's pipes, and nothing is made or lost. Every store gives in proportion to what it can
/// spare above its floor, as holders feed takers (<see cref="PipeRunRule.Spare"/>), and takes in proportion to its room.
/// </summary>
public static class PipeDrawRule
{
    /// <summary>
    /// Takes up to <paramref name="kilograms"/> of the good from the stores, each only of the substances <paramref name="only"/> names (null: all of them), and
    /// never below its floor in moles. Returns the kilograms taken.
    /// </summary>
    public static double Take(IReadOnlyList<ProcessVessel> stores, IReadOnlyList<double> floors, IReadOnlyCollection<string>? only, double kilograms)
    {
        if (kilograms <= 0) return 0;
        double spare = 0;
        var spares = new double[stores.Count];
        for (int k = 0; k < stores.Count; k++)
        {
            spares[k] = SpareKilograms(stores[k], floors.Count > k ? floors[k] : 0, only);
            spare += spares[k];
        }
        double taken = Math.Min(spare, kilograms);
        if (taken <= 1e-9) return 0;
        double moved = 0;
        for (int k = 0; k < stores.Count; k++)
        {
            if (spares[k] <= 0) continue;
            double share = taken * spares[k] / spare / Kilograms(stores[k], only);
            ProcessVessel store = stores[k];
            for (int i = 0; i < store.Moles.Length; i++)
            {
                if (!May(only, store.Substances[i].Key)) continue;
                moved += store.Substances[i].Kilograms(store.Take(i, store.Moles[i] * share));
            }
        }
        return moved;
    }

    /// <summary>
    /// Gives up to <paramref name="kilograms"/> of a good made of <paramref name="mixture"/> (substance and share by mass, the shares summing to one) into the
    /// stores, each by its room, and only into a store that has every substance of the mixture. Returns the kilograms given.
    /// </summary>
    public static double Give(IReadOnlyList<ProcessVessel> stores, IReadOnlyList<(string substance, double share)> mixture, double kilograms)
    {
        if (kilograms <= 0 || mixture.Count == 0) return 0;
        var rooms = new double[stores.Count];
        double room = 0;
        for (int k = 0; k < stores.Count; k++)
        {
            rooms[k] = RoomKilograms(stores[k], mixture);
            room += rooms[k];
        }
        double given = Math.Min(room, kilograms);
        if (given <= 1e-9) return 0;
        double moved = 0;
        for (int k = 0; k < stores.Count; k++)
        {
            if (rooms[k] <= 0) continue;
            double into = given * rooms[k] / room;
            ProcessVessel store = stores[k];
            foreach ((string substance, double share) in mixture)
            {
                int i = IndexOf(store, substance);
                double moles = store.Substances[i].MolesIn(into * share);
                store.Add(i, moles, store.Kelvin);
                moved += into * share;
            }
        }
        return moved;
    }

    /// <summary>The mixture a good is given as: its own shares, or all of its one substance. Empty where it names several and no shares.</summary>
    public static IReadOnlyList<(string substance, double share)> MixtureOf(IReadOnlyList<string> substances, IReadOnlyList<(string substance, double share)> shares)
    {
        if (shares.Count > 0)
        {
            double sum = 0;
            foreach ((string _, double share) in shares) sum += Math.Max(0, share);
            if (sum <= 0) return Array.Empty<(string, double)>();
            var scaled = new List<(string, double)>();
            foreach ((string substance, double share) in shares) scaled.Add((substance, Math.Max(0, share) / sum));
            return scaled;
        }
        return substances.Count == 1 ? new[] { (substances[0], 1.0) } : Array.Empty<(string, double)>();
    }

    /// <summary>Kilograms of the named substances a store may spare above its floor of moles.</summary>
    public static double SpareKilograms(ProcessVessel store, double floorMoles, IReadOnlyCollection<string>? only)
    {
        double moles = 0;
        for (int i = 0; i < store.Moles.Length; i++)
        {
            if (May(only, store.Substances[i].Key)) moles += store.Moles[i];
        }
        if (moles <= 0) return 0;
        double spareMoles = PipeRunRule.Spare(moles, floorMoles);
        return Kilograms(store, only) * spareMoles / moles;
    }

    /// <summary>Kilograms of a mixture a store has room for, by its moles of room: none where it lacks one of the mixture's substances.</summary>
    public static double RoomKilograms(ProcessVessel store, IReadOnlyList<(string substance, double share)> mixture)
    {
        if (double.IsInfinity(store.Room)) return 0;
        double freeMoles = Math.Max(0, store.Room - store.AllMoles());
        if (freeMoles <= 0) return 0;
        // Moles in one kilogram of the mixture.
        double molesPerKilogram = 0;
        foreach ((string substance, double share) in mixture)
        {
            int i = IndexOf(store, substance);
            if (i < 0) return 0;
            molesPerKilogram += store.Substances[i].MolesIn(share);
        }
        return molesPerKilogram <= 0 ? 0 : freeMoles / molesPerKilogram;
    }

    static double Kilograms(ProcessVessel store, IReadOnlyCollection<string>? only)
    {
        double kilograms = 0;
        for (int i = 0; i < store.Moles.Length; i++)
        {
            if (May(only, store.Substances[i].Key)) kilograms += store.Substances[i].Kilograms(store.Moles[i]);
        }
        return kilograms;
    }

    static bool May(IReadOnlyCollection<string>? only, string key)
    {
        if (only == null) return true;
        foreach (string one in only)
        {
            if (one == key) return true;
        }
        return false;
    }

    static int IndexOf(ProcessVessel store, string substance)
    {
        for (int i = 0; i < store.Substances.Count; i++)
        {
            if (store.Substances[i].Key == substance) return i;
        }
        return -1;
    }
}
