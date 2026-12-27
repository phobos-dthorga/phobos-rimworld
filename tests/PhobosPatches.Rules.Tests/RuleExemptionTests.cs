using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Phobos.VehiclePatches.Rules;
using Xunit;

namespace Phobos.Patches.Rules.Tests;

/// <summary>
/// The sortie setting's exemption from RimPacts' landing rule, run under the Harmony the mod is built for. The stand-ins below copy the
/// shape of both sides: Vehicle Framework's virtual iterator of arrival choices, and RimPacts' private postfix with its "ref object"
/// result and a delegate to a generic filter (its build of 26 Dec 2026). A fresh set for each order of patching, since a patch stays on.
/// </summary>
public class RuleExemptionTests
{
    public readonly record struct Place(int Id);

    public sealed class Choice
    {
        public string Name = "";
        public Action? ContinueWith;
    }

    /// <summary>The other mod's filter: takes off every choice that goes on to pick a landing spot.</summary>
    public static class Filter<T>
    {
        public static object Run(object values, Place target) => Kept((IEnumerable<T>)values);

        static IEnumerable<T> Kept(IEnumerable<T> values)
        {
            foreach (T value in values)
                if (value is Choice { ContinueWith: null }) yield return value;
        }
    }

    static readonly Func<object, Place, object> TheirFilter = (Func<object, Place, object>)Delegate.CreateDelegate(
        typeof(Func<object, Place, object>), typeof(Filter<>).MakeGenericType(typeof(Choice)).GetMethod("Run")!);

    static IEnumerable<Choice> Choices()
    {
        yield return new Choice { Name = "land", ContinueWith = () => { } };
        yield return new Choice { Name = "edge" };
    }

    // ---- Ours goes on first, as in the game ----

    public class FirstProtocol { public bool Jet; public virtual IEnumerable<Choice> Options(Place target) { foreach (Choice c in Choices()) yield return c; } }
    static class FirstBridge { static void Rule_Postfix(ref object __result, Place target) { if (__result != null) __result = TheirFilter(__result, target); } }
    static bool firstSetting;
    static void DecideFirst(FirstProtocol __instance) => RuleExemption.Decide(firstSetting && __instance.Jet);

    [Fact]
    public void OursFirst_OnlyTheExemptCallSkipsTheRule()
    {
        MethodInfo method = typeof(FirstProtocol).GetMethod("Options")!, rule = Rule(typeof(FirstBridge));
        RuleExemption.Apply(new Harmony("ours.first"), method, rule, Ours(nameof(DecideFirst)));
        Assert.False(RuleExemption.RuleIsOn(method, rule));
        new Harmony("theirs.first").Patch(method, postfix: new HarmonyMethod(rule));
        Assert.True(RuleExemption.RuleIsOn(method, rule));
        Check(on => firstSetting = on, jet => new FirstProtocol { Jet = jet }.Options(new Place(1)));

        // Another mod patching the method afterwards builds it again: the exemption must live through that, as the Harrier's own patch does it.
        new Harmony("third.first").Patch(method, postfix: new HarmonyMethod(typeof(RuleExemptionTests), nameof(ThirdPostfix)));
        Check(on => firstSetting = on, jet => new FirstProtocol { Jet = jet }.Options(new Place(1)));
    }

    // ---- Theirs is on, and in use, before ours ----

    public class LaterProtocol { public bool Jet; public virtual IEnumerable<Choice> Options(Place target) { foreach (Choice c in Choices()) yield return c; } }
    static class LaterBridge { static void Rule_Postfix(ref object __result, Place target) { if (__result != null) __result = TheirFilter(__result, target); } }
    static bool laterSetting;
    static void DecideLater(LaterProtocol __instance) => RuleExemption.Decide(laterSetting && __instance.Jet);

    [Fact]
    public void TheirsFirst_TheRuleIsStillSkipped()
    {
        MethodInfo method = typeof(LaterProtocol).GetMethod("Options")!, rule = Rule(typeof(LaterBridge));
        new Harmony("theirs.later").Patch(method, postfix: new HarmonyMethod(rule));
        for (int i = 0; i < 1000; i++) Assert.Equal("edge", Names(new LaterProtocol { Jet = true }.Options(new Place(1))));
        RuleExemption.Apply(new Harmony("ours.later"), method, rule, Ours(nameof(DecideLater)));
        Check(on => laterSetting = on, jet => new LaterProtocol { Jet = jet }.Options(new Place(1)));
    }

    static void ThirdPostfix(ref IEnumerable<Choice> __result) => __result = __result.ToList();

    /// <summary>Setting off: the rule stands for all. On: the jet keeps its landing, and nothing asked after it does.</summary>
    static void Check(Action<bool> set, Func<bool, IEnumerable<Choice>> ask)
    {
        set(false);
        Assert.Equal("edge", Names(ask(true)));
        set(true);
        Assert.Equal("land,edge", Names(ask(true)));
        Assert.Equal("edge", Names(ask(false)));
        Assert.Equal("land,edge", Names(ask(true)));
        set(false);
        Assert.Equal("edge", Names(ask(true)));
    }

    static string Names(IEnumerable<Choice> choices) => string.Join(",", choices.Select(choice => choice.Name));
    static MethodInfo Rule(Type bridge) => bridge.GetMethod("Rule_Postfix", BindingFlags.Static | BindingFlags.NonPublic)!;
    static MethodInfo Ours(string name) => typeof(RuleExemptionTests).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)!;
}
