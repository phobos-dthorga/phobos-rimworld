using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Verse;

namespace Phobos.Framework.Interface;

/// <summary>
/// Who posted a message, read from inside a patch on the game's message method (Framework 0.585.0; gathered from the vehicle message
/// level, Framework 0.187.0, for the quiet hour after a load): the first caller past the game's own Messages class, and whether the
/// player asked for it. A message posted during the game's GUI pass (Root.OnGUI on the stack), where every click, gizmo and menu choice
/// runs, was asked for; ticks run in the Update pass, so a message from them is one nobody asked for. Reads the stack: call it only
/// after the cheap tests have passed.
/// </summary>
public static class MessageOrigin
{
    static readonly Dictionary<(Assembly, string), bool> named = new();

    /// <summary>Whether the code that posted the message is in an assembly whose name starts with <paramref name="prefix"/>, and if so
    /// whether a click asked for it. <paramref name="patch"/> is the calling patch's class, skipped with the game's own.</summary>
    public static bool PostedBy(string prefix, Type patch, out Assembly? caller, out bool askedFor)
    {
        askedFor = false;
        caller = null;
        var trace = new StackTrace(1, false);
        for (int i = 0; i < trace.FrameCount; i++)
        {
            MethodBase? method = trace.GetFrame(i)?.GetMethod();
            Type? type = method?.DeclaringType;
            if (type == null) continue;
            if (caller == null)
            {
                if (type == typeof(Messages) || type == patch) continue;
                caller = type.Assembly;
                if (!NameStarts(caller, prefix)) return false;
                continue;
            }
            if (method!.Name == nameof(Root.OnGUI) && typeof(Root).IsAssignableFrom(type))
            {
                askedFor = true;
                break;
            }
        }
        return caller != null;
    }

    /// <summary>Whether an assembly's name starts so, remembered per assembly.</summary>
    public static bool NameStarts(Assembly assembly, string prefix)
    {
        if (!named.TryGetValue((assembly, prefix), out bool starts))
        {
            starts = assembly.GetName().Name?.StartsWith(prefix, StringComparison.Ordinal) == true;
            named[(assembly, prefix)] = starts;
        }
        return starts;
    }
}
