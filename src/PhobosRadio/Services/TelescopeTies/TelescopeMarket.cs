using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Vanilla Trading Expanded and the huge telescopes (Radio 0.195.0; docs/development/radio-huge-telescopes.md, "The ties"): a rock of something worth selling, seen on its way down, is news. The
/// price of what it is made of falls when it lands, and comes back some days later. Whoever saw it first may sell before that. By name, and for any mod's ore.
/// <para>The prices are moved from here when the time comes, and what is still to come back is kept in our own save: a rock that never lands moves nothing, and that mod's save holds nothing of ours
/// but a line of text.</para>
/// <para>Cost: nothing until a rock is seen; then one comparison every 250 ticks until the price is back.</para>
/// </summary>
internal static class TelescopeMarket
{
    /// <summary>A price that fell and is still to come back.</summary>
    public sealed class Fallen : IExposable
    {
        public ThingDef? ore;
        public float by;
        public int backAt;

        public void ExposeData()
        {
            Scribe_Defs.Look(ref ore, "PhobosFallenOre");
            Scribe_Values.Look(ref by, "PhobosFallenBy");
            Scribe_Values.Look(ref backAt, "PhobosFallenBackAt");
        }
    }

    static List<Fallen> fallen = new();

    /// <summary>What is found by name, looked up only once its mod is known to be there.</summary>
    static class Its
    {
        public static readonly Type? News = AccessTools.TypeByName("VanillaTradingExpanded.News"), Context = AccessTools.TypeByName("VanillaTradingExpanded.NewsContext"),
            NewsDef = AccessTools.TypeByName("VanillaTradingExpanded.NewsDef");
        public static readonly FieldInfo? Manager = AccessTools.Field(AccessTools.TypeByName("VanillaTradingExpanded.TradingManager"), "Instance");
        public static readonly MethodInfo? Register = AccessTools.Method(AccessTools.TypeByName("VanillaTradingExpanded.TradingManager"), "RegisterNews");
        public static readonly MethodInfo? Move =
            AccessTools.Method(AccessTools.TypeByName("VanillaTradingExpanded.TradingManager"), "AffectPrice", new[] { typeof(ThingDef), typeof(bool), typeof(float) });
        public static readonly FieldInfo? Ignored = AccessTools.Field(AccessTools.TypeByName("VanillaTradingExpanded.Utils"), "tradeableItemsToIgnore");
        public static readonly FieldInfo? Text = AccessTools.Field(AccessTools.TypeByName("VanillaTradingExpanded.News"), "text");
        public static readonly FieldInfo? Made = AccessTools.Field(AccessTools.TypeByName("VanillaTradingExpanded.News"), "creationTick");
        public static readonly FieldInfo? Impact = AccessTools.Field(AccessTools.TypeByName("VanillaTradingExpanded.News"), "priceImpact");
        public static readonly FieldInfo? Def = AccessTools.Field(AccessTools.TypeByName("VanillaTradingExpanded.News"), "def");
        public static readonly FieldInfo? About = AccessTools.Field(AccessTools.TypeByName("VanillaTradingExpanded.News"), "newsContext");
        public static readonly FieldInfo? Settings = AccessTools.Field(AccessTools.TypeByName("VanillaTradingExpanded.VanillaTradingExpandedMod"), "settings");
        public static readonly FieldInfo? Strength =
            AccessTools.Field(Settings?.FieldType, "newsPriceImpactMultiplier");
        /// <summary>The nearest of its own kinds of news, for metal that came to somebody by luck: what it saves with the line is then a Def of its own.</summary>
        public static readonly Def? Kind = NewsDef == null ? null : GenDefDatabase.GetDefSilentFail(NewsDef, "VTE_SettlementMechanoidShipsSalvaged");
    }

    static readonly OptionalTie Tie = new("VanillaExpanded.VanillaTradingExpanded", "a rich rock on its way is news to traders", static () => new object?[]
        { Its.News, Its.Context, Its.Manager, Its.Register, Its.Move, Its.Ignored, Its.Text, Its.Made, Its.Impact, Its.Def, Its.About, Its.Settings, Its.Strength, Its.Kind });

    public static void Clear() => fallen = new List<Fallen>();

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref fallen, "PhobosRockPricesFallen", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        fallen ??= new List<Fallen>();
        fallen.RemoveAll(one => one?.ore == null);
    }

    /// <summary>What a rock has in it that traders put a price on and that mod moves, or null.</summary>
    static ThingDef? Ore(SkyRock rock) => rock.Stuff?.building is { isResourceRock: true, mineableThing: { } ore } && Its.Ignored!.GetValue(null) is ICollection<ThingDef> ignored && !ignored.Contains(ore)
        ? ore : null;

    /// <summary>How far a price falls, by that mod's own setting for how strongly news moves prices: it never moves one by more than double or half.</summary>
    static float Falls() => Mathf.Clamp01(TelescopeRulesDef.Current.rockPriceFall * (Its.Settings!.GetValue(null) is { } settings && Its.Strength!.GetValue(settings) is float set ? set : 1f));

    /// <summary>A rock was seen. What its letter says of prices, or null when it is no news.</summary>
    public static string? Announce(SkyRock rock)
    {
        if (!Tie.Works) return null;
        string? says = null;
        Tie.Try(() =>
        {
            if (Ore(rock) is not { } ore || Its.Manager!.GetValue(null) is not { } manager || Falls() is not (> 0f and var falls)) return;
            object news = Activator.CreateInstance(Its.News!)!;
            Its.Text!.SetValue(news, "PhobosRadioRock_News".Translate(rock.across.ToString("0.#").Named("METRES"), ore.label.Named("ORE"), rock.map!.Parent.LabelCap.Named("COLONY")).Resolve());
            Its.Made!.SetValue(news, Find.TickManager.TicksAbs);
            // Enough to stand among the falling ones in its window, and nothing to a price.
            Its.Impact!.SetValue(news, -0.000001f);
            Its.Def!.SetValue(news, Its.Kind);
            // Its window asks every piece of news whom it is about.
            Its.About!.SetValue(news, Activator.CreateInstance(Its.Context!));
            Its.Register!.Invoke(manager, new[] { news });
            says = "PhobosRadioRock_Prices".Translate(ore.label.Named("ORE"), (1f - 1f / (1f + falls)).ToStringPercent().Named("FALL"),
                TelescopeRulesDef.Current.rockPriceDays.ToString("0.#").Named("DAYS")).Resolve();
        });
        return says;
    }

    /// <summary>It is down: the price falls.</summary>
    public static void Landed(SkyRock rock)
    {
        if (!Tie.Works) return;
        Tie.Try(() =>
        {
            if (Ore(rock) is not { } ore || Its.Manager!.GetValue(null) is not { } manager || Falls() is not (> 0f and var falls)) return;
            Its.Move!.Invoke(manager, new object[] { ore, false, falls });
            fallen.Add(new Fallen { ore = ore, by = falls, backAt = Find.TickManager.TicksGame + Mathf.RoundToInt(TelescopeRulesDef.Current.rockPriceDays * GenDate.TicksPerDay) });
            if (Seen.Wants("radio.telescope-market")) Seen.Note("radio.telescope-market", null, ore.defName + " fell by " + falls.ToStringPercent());
        });
    }

    /// <summary>Every 250 ticks: prices whose time has come are back. That mod divides to lower one and multiplies to raise it, so the same figure undoes it.</summary>
    public static void Look()
    {
        for (int i = fallen.Count - 1; i >= 0; i--)
        {
            Fallen one = fallen[i];
            if (Find.TickManager.TicksGame < one.backAt) continue;
            fallen.RemoveAt(i);
            Tie.Try(() => { if (Its.Manager!.GetValue(null) is { } manager) Its.Move!.Invoke(manager, new object[] { one.ore!, true, one.by }); });
        }
    }
}
