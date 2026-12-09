using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Vanilla Trading Expanded's faction banks, read and written by name (MD18 slice E, the owner's card of 9 Dec 2026: show its balance, and
/// transfer between). Only when VTE is active; no VTE assembly in our build. Every member is VTE's public one as its source of 14 Oct 2026 has
/// it (Vanilla-Expanded/VanillaTradingExpanded, 1.6/Source/VanillaTradingExpanded): <c>TradingManager.Instance</c>, its <c>banksByFaction</c>,
/// and on each <c>Bank</c> its <c>DepositAmount</c> (written only through VTE's own setter, so its overdue-loan servicing runs as VTE
/// intends), <c>Fees</c> (by goodwill) and <c>Name</c>. Any missing, the tie-in stands down with one line in the log, never an error.
/// <para>Cost: nothing per tick. One look over VTE's banks when the Ledger asks (it caches by its books' version).</para>
/// </summary>
public static class VteBanks
{
    public const string PackageId = "VanillaExpanded.VanillaTradingExpanded";

    static readonly bool Active = Phobos.Framework.OptionalMods.IsActive(PackageId);
    static FieldInfo? Instance => Active ? Its.Instance : null;
    static FieldInfo? ByFaction => Active ? Its.ByFaction : null;
    static PropertyInfo? Deposit => Active ? Its.Deposit : null;
    static PropertyInfo? FeesOf => Active ? Its.Fees : null;
    static PropertyInfo? NameOf => Active ? Its.Name : null;
    static bool warned;

    /// <summary>What is found by name, each written out in full so check-targets can hold it, and looked up only once VTE is known to be there.</summary>
    static class Its
    {
        public static readonly FieldInfo? Instance = AccessTools.Field(AccessTools.TypeByName("VanillaTradingExpanded.TradingManager"), "Instance");
        public static readonly FieldInfo? ByFaction = AccessTools.Field(AccessTools.TypeByName("VanillaTradingExpanded.TradingManager"), "banksByFaction");
        public static readonly PropertyInfo? Deposit = AccessTools.Property(AccessTools.TypeByName("VanillaTradingExpanded.Bank"), "DepositAmount");
        public static readonly PropertyInfo? Fees = AccessTools.Property(AccessTools.TypeByName("VanillaTradingExpanded.Bank"), "Fees");
        public static readonly PropertyInfo? Name = AccessTools.Property(AccessTools.TypeByName("VanillaTradingExpanded.Bank"), "Name");
    }

    /// <summary>Whether VTE is active and every member we read was found.</summary>
    public static bool Ready
    {
        get
        {
            if (!Active) return false;
            bool ready = Instance != null && ByFaction != null && Deposit != null && FeesOf != null && NameOf != null;
            if (!ready && !warned)
            {
                warned = true;
                Log.Message("[D'thorga Radio] Vanilla Trading Expanded is active, but its banks are not where its source of 14 Oct 2026 had them; the Ledger leaves them out.");
            }
            return ready;
        }
    }

    /// <summary>VTE's bank for a faction, or null.</summary>
    static object? BankOf(Faction faction)
    {
        if (!Ready || Instance!.GetValue(null) is not { } manager || ByFaction!.GetValue(manager) is not IDictionary banks) return null;
        return banks.Contains(faction) ? banks[faction] : null;
    }

    /// <summary>The factions with a VTE bank the colony could use (not hostile), with their balances, for the Ledger.</summary>
    public static List<(Faction Faction, string Name, int Balance)> All()
    {
        var all = new List<(Faction, string, int)>();
        if (!Ready || Instance!.GetValue(null) is not { } manager || ByFaction!.GetValue(manager) is not IDictionary banks) return all;
        foreach (DictionaryEntry entry in banks)
            if (entry.Key is Faction { defeated: false } faction && !faction.HostileTo(Faction.OfPlayer) && entry.Value is { } bank)
                all.Add((faction, NameOf!.GetValue(bank) as string ?? faction.Name, Balance(bank)));
        return all;
    }

    static int Balance(object bank) => Deposit!.GetValue(bank) is int amount ? amount : 0;

    public static int Balance(Faction faction) => BankOf(faction) is { } bank ? Balance(bank) : 0;

    /// <summary>VTE's own fee for this faction's bank now, as a share (0 to 1).</summary>
    public static float Fee(Faction faction) => BankOf(faction) is { } bank && FeesOf!.GetValue(bank) is float fee ? Math.Max(0f, Math.Min(1f, fee)) : 0f;

    /// <summary>Adds to (or, negative, takes from) a faction's VTE balance through VTE's own setter. False when there is no such bank or too little in it.</summary>
    public static bool Add(Faction faction, int amount)
    {
        if (BankOf(faction) is not { } bank) return false;
        int now = Balance(bank);
        if (now + amount < 0) return false;
        Deposit!.SetValue(bank, now + amount);
        return true;
    }
}
