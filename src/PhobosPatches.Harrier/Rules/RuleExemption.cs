using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace Phobos.VehiclePatches.Rules;

/// <summary>
/// Lets chosen calls of a method skip another mod's postfix on it, while that postfix stands for every other call. Game-free, so
/// tests/PhobosPatches.Rules.Tests runs it against stand-ins under the Harmony the mod is built for.
///
/// The postfix itself is given a prefix that can skip it, and the method a prefix that decides, call by call: the postfix is seldom
/// told who is asking (RimPacts' is not), and the method always knows. The postfix is patched first and the method second, and
/// that order matters. Harmony's built copy of a method can go on calling a postfix as it was when the copy was built, so a hook put
/// on the postfix afterwards does nothing until the copy is built again. Patching the method last builds it again.
/// </summary>
public static class RuleExemption
{
    static bool exempt;

    /// <summary>Puts both prefixes on. <paramref name="decider"/> is a prefix for <paramref name="method"/> that calls <see cref="Decide"/>.</summary>
    public static void Apply(Harmony harmony, MethodInfo method, MethodInfo rule, MethodInfo decider)
    {
        harmony.Patch(rule, prefix: new HarmonyMethod(typeof(RuleExemption), nameof(RuleRuns)));
        harmony.Patch(method, prefix: new HarmonyMethod(decider));
    }

    /// <summary>Whether the call now starting is exempt. Asked at every call, so one answer never reaches the next.</summary>
    public static void Decide(bool isExempt) => exempt = isExempt;

    /// <summary>The prefix on the other mod's postfix. It skips the original for an exempt call: that is the whole of the exemption.</summary>
    public static bool RuleRuns() => !exempt;

    /// <summary>Whether the other mod's postfix is on the method, by Harmony's own record.</summary>
    public static bool RuleIsOn(MethodInfo method, MethodInfo rule) =>
        Harmony.GetPatchInfo(method)?.Postfixes.Any(patch => patch.PatchMethod == rule) == true;
}
