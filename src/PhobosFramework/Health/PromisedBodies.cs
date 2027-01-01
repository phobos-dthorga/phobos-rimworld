using System;
using System.Collections.Generic;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// The one list of bodies that are promised to somebody (Framework 0.1066.0; SV170 and SV181 in docs/development/medical/the-dead-brought-back.md): a dead body that will be
/// mended, or an empty one somebody is to wake in. Whatever uses a body up, buries it or wants one for a plan of its own asks here first, so no body is ever used twice.
/// <para>Each mod that promises bodies keeps its own list and answers for it. With none, as in most games, the answer costs one look at an empty list.</para>
/// </summary>
public static class PromisedBodies
{
    static readonly List<Func<Thing, string?>> keepers = new();

    /// <summary>A mod that promises bodies says, for a body, who it is for, or null. Asked often: it must be a look in a table.</summary>
    public static void Register(Func<Thing, string?> keeper) => keepers.Add(keeper);

    /// <summary>Who this body is promised to, or null where nobody is waiting for it.</summary>
    public static string? For(Thing? body)
    {
        if (body == null) return null;
        for (int i = 0; i < keepers.Count; i++)
        {
            if (keepers[i](body) is { } whom) return whom;
        }
        return null;
    }
}
