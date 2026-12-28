using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.Tapes;

/// <summary>One line of the list of screens: things of a recreation kind, of a class, or named. Names are plain words, so a line for a mod that is not there is no error.</summary>
public class PhobosScreenLine
{
    /// <summary>The recreation kind of the thing, as its Def names it (the game's televisions; other mods' computers).</summary>
    public string? joyKind;
    /// <summary>The thing's class, by its full name or its last part.</summary>
    public string? thingClass;
    /// <summary>Things by their own names.</summary>
    public List<string> things = new();
}

/// <summary>
/// What counts as a screen (Framework 0.466.0; docs/development/radio-care-mail.md, CL20): a list in XML that any mod may add lines to with a Def of its own, since every such Def is
/// read. A recording with pictures is worth more than a voice only where there is one, with its power on.
/// </summary>
public class PhobosScreensDef : Def
{
    public List<PhobosScreenLine> screens = new();
}

/// <summary>A thing that says for itself whether it is a screen. It wins over the list.</summary>
public class PhobosScreenExtension : DefModExtension
{
    public bool screen = true;
}

/// <summary>
/// Whether a thing is a screen, and whether a room has one (Framework 0.466.0). Each kind of thing is judged once and kept; a room is searched only when a recording with pictures is
/// about to be played.
/// <para>Cost: nothing on its own.</para>
/// </summary>
public static class PhobosScreens
{
    static Dictionary<ThingDef, bool>? listed;

    static bool Listed(ThingDef def)
    {
        if (listed == null)
        {
            listed = new Dictionary<ThingDef, bool>();
            List<PhobosScreensDef> lists = DefDatabase<PhobosScreensDef>.AllDefsListForReading;
            foreach (ThingDef each in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (each.category != ThingCategory.Building && each.category != ThingCategory.Item) continue;
                foreach (PhobosScreensDef list in lists)
                    foreach (PhobosScreenLine line in list.screens)
                        if (Names(line, each)) listed[each] = true;
            }
        }
        return listed.ContainsKey(def);
    }

    static bool Names(PhobosScreenLine line, ThingDef def) =>
        line.joyKind != null && def.building?.joyKind?.defName == line.joyKind
        || line.thingClass != null && def.thingClass is { } type && ClassIs(type, line.thingClass)
        || line.things.Contains(def.defName);

    /// <summary>Whether a class or one it comes from has this name, in full or by its last part.</summary>
    static bool ClassIs(Type type, string name)
    {
        for (Type? each = type; each != null && each != typeof(Thing); each = each.BaseType)
            if (each.FullName == name || each.Name == name) return true;
        return false;
    }

    /// <summary>Whether this thing is a screen that works now.</summary>
    public static bool IsScreen(Thing thing)
    {
        bool? own = thing.def.GetModExtension<PhobosScreenExtension>()?.screen;
        if (own == null && !Listed(thing.def)) return false;
        CompPowerTrader? power = thing.TryGetComp<CompPowerTrader>();
        return ScreenRule.IsScreen(own, own == null, power != null, power is { PowerOn: true });
    }

    /// <summary>A working screen in a room, or null. Rooms that are no rooms (the open air, a doorway) have none.</summary>
    public static Thing? In(Room? room)
    {
        if (room is not { ProperRoom: true }) return null;
        foreach (Thing thing in room.ContainedAndAdjacentThings)
            if ((thing.def.category == ThingCategory.Building || thing.def.category == ThingCategory.Item) && IsScreen(thing)) return thing;
        return null;
    }
}
