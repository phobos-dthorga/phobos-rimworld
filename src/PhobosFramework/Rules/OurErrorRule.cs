using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace Phobos.Framework.Rules;

/// <summary>An error that came from our code: the type it came from by its full name, and the methods of ours it passed through as a
/// test list names them ("Class.Method"), the one it came from first.</summary>
public sealed class OurError
{
    public readonly string Type;
    public readonly IReadOnlyList<string> Methods;

    public OurError(string type, IReadOnlyList<string> methods)
    {
        Type = type;
        Methods = methods;
    }

    public string Method => Methods[0];
}

/// <summary>
/// Whether an error came from our code, and through which methods, game-free (Framework 0.877.0; docs/development/accepting-tests.md, TA5):
/// a test row accepted without the owner's word is taken back by an error from the code it stands on. Stricter than
/// <see cref="ErrorAttributionRule"/>, which says our code was anywhere on the path: here the first frame that is not the engine's own must
/// be ours, so a fault inside another mod's method that ours called is that mod's. A fault the game raises on what we handed it is ours.
/// </summary>
public static class OurErrorRule
{
    /// <summary>The most methods a note names: enough to reach the one a test row stands on.</summary>
    public const int MaxMethods = 12;

    /// <summary>Kinds of error a session looks at, and notes: bounds on a storm's cost and on the file (agent defaults).</summary>
    public const int MaxLookedAt = 1000, MaxNoted = 100;

    // The game, Unity, .NET and Harmony: what every mod's error passes through.
    static readonly string[] Engine =
    {
        "Verse.", "RimWorld.", "LudeonTK.", "UnityEngine.", "Unity.", "System.", "Microsoft.", "HarmonyLib.", "Mono.", "Brutal.", "Waylith.",
        "MonoMod.", "DMD<", "SyncProxy<", "(wrapper",
    };

    static readonly Regex PatchedSuffix = new(@"_Patch\d+$", RegexOptions.CultureInvariant);

    static readonly string[] OwnLogging = { "Phobos.Logging.", "Phobos.Framework.Logging.", "Phobos.Framework.Debug.SeenInPlay." };

    /// <summary>The error as ours, or null when it is not. The exception's own trace, in the message, is read before where it was logged.</summary>
    public static OurError? Find(string? message, string? stackTrace)
    {
        string? type = null;
        var methods = new List<string>();
        foreach (string? text in new[] { message, stackTrace })
        {
            if (string.IsNullOrEmpty(text)) continue;
            foreach (string raw in text!.Split('\n'))
            {
                string? name = Frame(raw);
                if (name == null || StartsWithAny(name, OwnLogging)) continue;
                if (!name.StartsWith(ErrorAttributionRule.OurNamespace, StringComparison.Ordinal))
                {
                    if (type == null && !StartsWithAny(name, Engine)) return null;
                    continue;
                }
                string where = ErrorAttributionRule.OurFrame("at " + name) ?? name;
                type ??= ErrorAttributionRule.TypeOf(where).TrimEnd('.');
                string method = Short(where);
                if (methods.Count < MaxMethods && !methods.Contains(method)) methods.Add(method);
            }
        }
        return type == null ? null : new OurError(type, methods);
    }

    /// <summary>The full name a trace line's frame runs in, or null for a line that is no frame.</summary>
    static string? Frame(string raw)
    {
        string line = raw.Trim();
        if (!line.StartsWith("at ", StringComparison.Ordinal)) return null;
        string name = line.Substring(3).TrimStart('.', ' ');
        if (name.StartsWith("(wrapper", StringComparison.Ordinal)) return name;
        int paren = name.IndexOf('(');
        return (paren >= 0 ? name.Substring(0, paren) : name).Trim();
    }

    /// <summary>"Phobos.A.Outer+Type`1.get_Name" as "Type.Name", as the code map names a method: its own type and itself. A constructor
    /// has its type's name.</summary>
    static string Short(string where)
    {
        // Harmony traces a method somebody patched as "Method_Patch1"; the digits are always there, so a class named Foo_Patch is safe.
        where = PatchedSuffix.Replace(where, "");
        bool made = where.EndsWith(".ctor", StringComparison.Ordinal) || where.EndsWith(".cctor", StringComparison.Ordinal);
        string type = ErrorAttributionRule.TypeOf(where).TrimEnd('.');
        string member = where.Substring(where.LastIndexOf('.') + 1);
        type = type.Substring(type.LastIndexOfAny(new[] { '.', '+' }) + 1);
        int generic = type.IndexOf('`');
        if (generic >= 0) type = type.Substring(0, generic);
        if (member.StartsWith("get_", StringComparison.Ordinal) || member.StartsWith("set_", StringComparison.Ordinal)) member = member.Substring(4);
        int argument = member.IndexOf('[');
        if (argument >= 0) member = member.Substring(0, argument);
        return type + "." + (made ? type : member);
    }

    static bool StartsWithAny(string name, string[] starts)
    {
        foreach (string start in starts)
            if (name.StartsWith(start, StringComparison.Ordinal)) return true;
        return false;
    }
}
