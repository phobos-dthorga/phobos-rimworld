using System.IO;
using System.Linq;
using Phobos.Framework.Machines;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using RimWorld;
using Verse;

namespace Phobos.Previews;

/// <summary>
/// The Machine tab and the parts window, on a desktop and a server rack: empty, being fitted, and hard at work in a warm room. Each machine
/// is the mod's own comp and lives under its own rules, so its figures are worked out, never written here.
/// </summary>
public sealed class ComputerScenes : IScenes
{
    const string Radio = "PhobosRadio_", Part = Radio + "Part";
    const int LookTicks = 250;

    static readonly (string, float)[] Desk = { ("ProcessorPlain", .01f), ("SupplyMedium", 0f), ("MemorySmall", .02f) };
    static readonly (string, float)[] Full = new[] { ("ProcessorFast", .12f), ("ProcessorFast", .31f), ("GraphicsCard", .05f) }
        .Concat(Enumerable.Range(0, 6).Select(i => ("MemoryLarge", .03f * i)))
        .Concat(new[] { ("SolidState", .4f), ("HardDisk", .93f), ("HardDisk", 1f), ("TapeModern", .01f), ("NetworkCard", .01f), ("SupplyLarge", .02f), ("CoolerTower", 0f) }).ToArray();

    public void Add(SceneList scenes)
    {
        string mods = Path.Combine(scenes.Root, "mods");
        DefFiles.Read(Path.Combine(mods, "PhobosFramework/Common/Defs/Phobos/Framework/Computing.xml"),
            Path.Combine(mods, "PhobosRadioFramework/Common/Defs/ThingDefs/Computers.xml"));

        scenes.Window("parts-desk-empty", "A desktop's parts, with nothing in it", () => new Dialog_PhobosMachineParts(Machine("Desktop")));
        scenes.Window("parts-desk-ordered", "A desktop with a cooler and a disk on their way", () => new Dialog_PhobosMachineParts(Ordered()));
        scenes.Window("parts-desk-pick", "The same, after a click on its free memory slot", () => new Dialog_PhobosMachineParts(Ordered())).Click("Free slot", 3).Away();
        scenes.Window("parts-rack", "A full server rack's parts", () => new Dialog_PhobosMachineParts(Rack()));
        scenes.Window("parts-rack-point", "The same, pointing at a part that would fit", () => new Dialog_PhobosMachineParts(Rack())).Point("Fit", 3);

        scenes.Tab<ITab_PhobosMachine>("machine-desk-empty", "The Machine tab of a desktop with nothing in it", () => Machine("Desktop").parent);
        scenes.Tab<ITab_PhobosMachine>("machine-desk", "The Machine tab of a desktop being fitted", () => Ordered().parent);
        scenes.Tab<ITab_PhobosMachine>("machine-rack", "The Machine tab of a full server rack in a hot room", () => Rack().parent);
        scenes.Tab<ITab_PhobosMachine>("machine-rack-foot", "The same, scrolled to its readings and its log", () => Rack().parent).Scroll("Parts", 2000f);
    }

    /// <summary>A machine with these parts, and the same shelf of spares in the stores each time.</summary>
    static CompPhobosMachine Machine(string name, (string Part, float Wear)[]? parts = null, float room = 21f)
    {
        RimWorldScenes.Lay(new[]
        {
            ("ProcessorPlain", 2), ("ProcessorFast", 1), ("GraphicsCard", 1), ("MemorySmall", 3), ("MemoryLarge", 6), ("HardDisk", 4), ("TapeModern", 1),
            ("NetworkCard", 2), ("SupplySmall", 1), ("SupplyLarge", 1), ("CoolerStock", 2), ("CoolerTower", 1),
        }.Select(p => (Part + p.Item1, p.Item2)).ToArray());
        CompPhobosMachine machine = RimWorldScenes.Stand(Radio + name, room).GetComp<CompPhobosMachine>();
        foreach ((string part, float wear) in parts ?? System.Array.Empty<(string, float)>())
        {
            ThingDef def = DefDatabase<ThingDef>.GetNamed(Part + part);
            Inside.Call(machine, "FitPart", def, machine.PartKit!.RoleOf(def), wear);
        }
        machine.UpdateNow();
        return machine;
    }

    /// <summary>Lets it run for so many days, at work or idle.</summary>
    static CompPhobosMachine Live(CompPhobosMachine machine, float days)
    {
        for (int ticks = 0; ticks < days * GenDate.TicksPerDay; ticks += LookTicks)
        {
            Find.TickManager.TicksGame += LookTicks;
            machine.UpdateNow();
        }
        return machine;
    }

    static CompPhobosMachine Ordered()
    {
        CompPhobosMachine desk = Live(Machine("Desktop", Desk), 0.5f);
        desk.OrderFit(DefDatabase<ThingDef>.GetNamed(Part + "CoolerStock"));
        desk.OrderFit(DefDatabase<ThingDef>.GetNamed(Part + "HardDisk"));
        return desk;
    }

    static CompPhobosMachine Rack() => Live(Machine("ServerRack", Full, 38f), 2f);
}
