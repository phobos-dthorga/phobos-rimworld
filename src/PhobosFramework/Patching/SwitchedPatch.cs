using System;
using System.Reflection;
using HarmonyLib;

namespace Phobos.Framework.Patching;

/// <summary>
/// One Harmony patch that a setting puts in and takes out while the game runs (Framework 0.269.0, first for rain soaking the fields):
/// while its setting is off the method is left exactly as the game wrote it, so a patch on a busy method costs nothing until the player
/// asks for it, and no restart is needed either way. The target is found the first time the patch goes in; a target that is gone
/// leaves the patch out with <see cref="Problem"/> saying why, never an error the player sees twice. <b>A patch that could not go in is
/// not tried again</b> while the game runs (fault-read B10, 16 Dec 2026): a tie-in whose target changed warns once, not at every use.
/// </summary>
public sealed class SwitchedPatch
{
    readonly Harmony harmony;
    readonly Func<MethodBase?> findTarget;
    readonly MethodInfo? prefix, postfix, transpiler;
    MethodBase? target;
    /// <summary>The patch could not go in: it stays out until the game restarts, and says so once.</summary>
    bool failed;

    /// <summary>A patch by <paramref name="harmony"/> on what <paramref name="findTarget"/> finds (write the target's full name in it, so
    /// scripts/check-targets.py can read it). Give at least one of a prefix, a postfix and a transpiler (0.442.2).</summary>
    public SwitchedPatch(Harmony harmony, Func<MethodBase?> findTarget, MethodInfo? prefix = null, MethodInfo? postfix = null, MethodInfo? transpiler = null)
    {
        this.harmony = harmony;
        this.findTarget = findTarget;
        this.prefix = prefix;
        this.postfix = postfix;
        this.transpiler = transpiler;
    }

    /// <summary>Whether the patch is in the game now.</summary>
    public bool Applied { get; private set; }

    /// <summary>Why the patch could not go in or come out, or null.</summary>
    public string? Problem { get; private set; }

    /// <summary>Puts the patch in or takes it out; nothing happens when it is already as asked. True when it is now as asked.</summary>
    public bool Set(bool on)
    {
        if (on == Applied) return true;
        if (on && failed) return false;
        try
        {
            if (on)
            {
                target ??= findTarget();
                if (target == null)
                {
                    Problem = "the method it patches was not found";
                    failed = true;
                    return false;
                }
                harmony.Patch(target, prefix: prefix == null ? null : new HarmonyMethod(prefix), postfix: postfix == null ? null : new HarmonyMethod(postfix),
                    transpiler: transpiler == null ? null : new HarmonyMethod(transpiler));
                Applied = true;
            }
            else
            {
                if (prefix != null) harmony.Unpatch(target, prefix);
                if (postfix != null) harmony.Unpatch(target, postfix);
                if (transpiler != null) harmony.Unpatch(target, transpiler);
                Applied = false;
            }
            Problem = null;
            return true;
        }
        catch (Exception error)
        {
            Problem = error.GetType().Name + ": " + error.Message;
            string what = "could not " + (on ? "put in" : "take out") + " the patch on " + (target?.DeclaringType?.Name + "." + target?.Name);
            if (on)
            {
                failed = true;
                FrameworkMod.Logger.Warn(what + "; it stays out until the game restarts: " + error);
            }
            else FrameworkMod.Logger.Error(what + ": " + error);
            return false;
        }
    }
}
