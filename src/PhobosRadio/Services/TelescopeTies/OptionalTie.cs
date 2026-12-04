using System;
using Phobos.Framework;

namespace Phobos.Radio.Services;

/// <summary>
/// One tie with another author's mod, found by name (Radio 0.195.0; docs/development/radio-huge-telescopes.md, "The ties"). Without that mod it is off and costs one check of a flag. With a
/// version of it that lacks what the tie uses, or one that throws, it says so once in the log and stays off for the rest of the session: the telescopes go on without it.
/// </summary>
internal sealed class OptionalTie
{
    readonly string packageId, what;
    readonly Func<object?[]> needs;
    bool? works;

    /// <param name="packageId">The other mod.</param>
    /// <param name="what">What the tie does, for the log.</param>
    /// <param name="needs">Everything it finds by name there. Asked once, and only with that mod: a type that is not there takes a walk over every loaded assembly.</param>
    public OptionalTie(string packageId, string what, Func<object?[]> needs) => (this.packageId, this.what, this.needs) = (packageId, what, needs);

    public bool Works => works ??= Look();

    bool Look()
    {
        if (!OptionalMods.IsActive(packageId)) return false;
        try
        {
            if (Array.IndexOf(needs(), null) < 0) return true;
        }
        catch (Exception e)
        {
            RadioMod.Logger.Warn(packageId + " could not be looked into, so this is off: " + what + ". " + (e.InnerException ?? e));
            return false;
        }
        RadioMod.Logger.Warn(packageId + " has changed, so this is off: " + what + ".");
        return false;
    }

    /// <summary>Does it, if the tie works. False when it does not, or when the other mod threw.</summary>
    public bool Try(Action action)
    {
        if (!Works) return false;
        try
        {
            action();
            return true;
        }
        catch (Exception e)
        {
            works = false;
            RadioMod.Logger.Warn(packageId + " could not do its part, so this is off until the game is started again: " + what + ". " + (e.InnerException ?? e));
            return false;
        }
    }

    /// <summary>Asks the other mod something, if the tie works; otherwise the answer is <paramref name="without"/>.</summary>
    public T Ask<T>(Func<T> question, T without)
    {
        T answer = without;
        return Try(() => answer = question()) ? answer : without;
    }
}
