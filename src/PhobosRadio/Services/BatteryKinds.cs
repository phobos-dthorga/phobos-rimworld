using System.Collections.Generic;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Which buildings make up a battery of one system (Radio 0.551.0; docs/development/radar-and-air-defence.md, RD37): its fire-control
/// radars and its launchers, so a text can name the very building a launcher waits for as the build menu names it, and the placing
/// preview can show what a new one would join. Read from the Defs once.
/// </summary>
public static class BatteryKinds
{
    private static readonly Dictionary<string, List<ThingDef>> controls = new(), launchers = new();
    private static readonly List<ThingDef> none = new();
    private static bool read;

    public static List<ThingDef> Controls(string system) => Of(controls, system);

    public static List<ThingDef> Launchers(string system) => Of(launchers, system);

    private static List<ThingDef> Of(Dictionary<string, List<ThingDef>> table, string system)
    {
        if (!read)
        {
            read = true;
            foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
            {
                if (def.GetCompProperties<CompProperties_FireControlRadar>() is { } control) Add(controls, control.system, def);
                if (def.GetCompProperties<CompProperties_SamLauncher>() is { } launcher) Add(launchers, launcher.system, def);
            }
        }
        return table.TryGetValue(system, out List<ThingDef>? found) ? found : none;
    }

    private static void Add(Dictionary<string, List<ThingDef>> table, string system, ThingDef def)
    {
        if (!table.TryGetValue(system, out List<ThingDef>? list)) table[system] = list = new List<ThingDef>();
        list.Add(def);
    }
}
