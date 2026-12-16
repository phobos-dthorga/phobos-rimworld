using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace Phobos.Framework.Places;

/// <summary>
/// Maps another mod rests itself, left to it (PS13 in docs/development/places-that-sleep.md; config/place-rest.json, "left-to-it"). Today one:
/// Custom Base Framework (evileyeguy) rests its dungeon levels, pocket maps its own generators make, through a map component of its own
/// [C: read 16 Dec 2026 from its installed 1.7 build, summarised in our words]. Ours never rests such a map and never skips its map ticks, or its
/// own wake check, which sits in its prefixes on the same map ticks, would never run. Read by name: no reference to its assembly.
/// </summary>
public static class OtherModsRest
{
    /// <summary>Custom Base Framework's package ID, to tell "not loaded" from "loaded, but its rest is not where we read it".</summary>
    const string CbfPackageId = "EvilEyeGuy.CustomBaseFramework";

    /// <summary>Custom Base Framework's flag, on its per-map rest component, for a map that is one of its levels.</summary>
    const string CbfIsLevel = "IstEbene";

    static Type? cbfType;
    static Func<object, bool>? cbfIsLevel;
    static bool looked;
    /// <summary>Custom Base Framework is loaded but its rest type is gone or renamed: every pocket map is left to it (fault-read B6).</summary>
    static bool cbfUnread;

    /// <summary>Whether another mod rests or owns this map's rest, so ours leaves it alone.</summary>
    public static bool Owns(Map map)
    {
        if (!map.IsPocketMap) return false;   // Custom Base Framework rests only pocket maps of its own
        if (!looked) Look();
        if (cbfUnread) return true;
        if (cbfType == null || cbfIsLevel == null) return false;
        List<MapComponent> components = map.components;
        for (int i = 0; i < components.Count; i++)
            if (components[i].GetType() == cbfType) return cbfIsLevel(components[i]);
        return false;
    }

    static void Look()
    {
        looked = true;
        cbfType = OptionalMods.TypeNamed("CustomBaseFramework.Ebenenruhe");
        if (cbfType == null)
        {
            // Not loaded: nothing to leave alone. Loaded with its type missing: we cannot tell its levels, so leave every pocket map to it.
            if (!OptionalMods.IsActive(CbfPackageId)) return;
            cbfUnread = true;
            FrameworkMod.Logger.Warn("Custom Base Framework is loaded but its level rest was not found; every pocket map is left out of resting places.");
            return;
        }
        MethodInfo? getter = AccessTools.PropertyGetter(cbfType, CbfIsLevel);
        if (getter == null || getter.ReturnType != typeof(bool))
        {
            // A later build may have renamed it: rather leave every one of its pocket maps alone than rest one of its levels.
            cbfIsLevel = static _ => true;
            FrameworkMod.Logger.Warn("Custom Base Framework's level rest has changed; its pocket maps are left out of resting places.");
            return;
        }
        cbfIsLevel = component => getter.Invoke(component, null) is true;
    }
}
