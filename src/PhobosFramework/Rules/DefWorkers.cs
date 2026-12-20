using System;

namespace Phobos.Framework.Rules;

/// <summary>
/// A Def's worker, made from its <c>workerClass</c> on first use (Framework 0.475.0; docs/development/ui-kit-2026-12-06.md). Sixteen Defs
/// each wrote this, and their load checks had drifted: some let a missing class, an abstract one or one with no empty constructor through,
/// to fail with a bare cast error in play. One check now names the problem at load, and a Def with a default worker falls back to it, as
/// D'thorga Medical's care needs did. For other modders' Defs too:
/// <code>
/// public MyWorker Worker =&gt; DefWorkers.Made(ref worker, workerClass, typeof(MyWorker), this, static (w, d) =&gt; w.def = d);
/// public override IEnumerable&lt;string&gt; ConfigErrors() { ...; if (DefWorkers.Problem&lt;MyWorker&gt;(workerClass) is { } problem) yield return problem; }
/// </code>
/// </summary>
public static class DefWorkers
{
    /// <summary>Whether a worker of <typeparamref name="T"/> can be made from <paramref name="workerClass"/>: given, of that kind, not
    /// abstract, and with a public empty constructor.</summary>
    public static bool CanMake<T>(Type? workerClass) =>
        workerClass != null && typeof(T).IsAssignableFrom(workerClass) && !workerClass.IsAbstract && workerClass.GetConstructor(Type.EmptyTypes) != null;

    /// <summary>What is wrong with a Def's <c>workerClass</c>, in a few words for its ConfigErrors, or null when a worker can be made.</summary>
    public static string? Problem<T>(Type? workerClass, string field = "workerClass") =>
        workerClass == null ? field + " is missing"
        : CanMake<T>(workerClass) ? null
        : field + " " + workerClass.FullName + " is not a " + typeof(T).Name + " that can be made (of that kind, not abstract, with an empty constructor)";

    /// <summary>
    /// Makes the worker. When <paramref name="workerClass"/> cannot be made, makes <paramref name="fallback"/> instead (the Def's default),
    /// since the load check has already said what is wrong; with no fallback, throws an error that names the class.
    /// </summary>
    public static T Make<T>(Type? workerClass, Type? fallback = null) where T : class
    {
        Type? made = CanMake<T>(workerClass) ? workerClass : CanMake<T>(fallback) ? fallback : null;
        if (made == null) throw new InvalidOperationException(Problem<T>(workerClass));
        return (T)Activator.CreateInstance(made)!;
    }

    /// <summary>
    /// The Def's worker, kept in <paramref name="worker"/>: made on first use as <see cref="Make{T}"/> does, and given its Def by
    /// <paramref name="bind"/> before it is kept. Pass a static lambda (<c>static (w, d) =&gt; w.def = d</c>), so asking costs no
    /// allocation once the worker is made. Gathered on the owner's card rv-merge-def-workers (20 Dec 2026): nineteen Defs each wrote
    /// these lines by hand.
    /// </summary>
    public static T Made<T, TDef>(ref T? worker, Type? workerClass, Type? fallback, TDef def, Action<T, TDef> bind) where T : class
    {
        if (worker != null) return worker;
        T made = Make<T>(workerClass, fallback);
        bind(made, def);
        return worker = made;
    }
}
