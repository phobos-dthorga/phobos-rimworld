using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Plants;
using Phobos.Framework.Rules;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>The flow sheet of a whole works (Framework 0.1026.0). The plants are the fertiliser works' of the player's guide; where each stands and every figure is made up.</summary>
public sealed class WorksScenes : IScenes
{
    static readonly Vector2 Size = new(1304f, 784f);

    public void Add(SceneList scenes)
    {
        scenes.Part("works-held", "A fertiliser works whose hydrogen cell has no power", Size, rect => Draw(rect, Fertiliser(powered: false)));
        scenes.Part("works-moles", "The same at work, in moles", Size, rect => Draw(rect, Fertiliser(powered: true), moles: true));
        scenes.Part("works-large", "A works of twenty plants, larger than its room", Size, rect => Draw(rect, Large()));
        scenes.Part("works-none", "A plant joined to nothing", Size, rect => Draw(rect, Alone()));
    }

    static void Draw(Rect rect, WorksSheet sheet, bool moles = false)
    {
        rect = rect.ContractedBy(10f);
        var view = new WorksSheetView(_ => { }, _ => { }) { Moles = moles };
        view.Show(sheet);
        Rect body = KitText.Title(rect, "PhobosWorks_Title".Translate(), 540f);
        Window_PhobosWorks.DrawUnits(rect, view);
        view.Draw(body, 9f);
    }

    static WorksSheet Fertiliser(bool powered)
    {
        var sheet = new WorksSheet { Counted = 23.4 };
        Unit(sheet, "hydrogen cell", 10, 40, powered ? PlantCause.Working : PlantCause.NoPower, 6, powered ? 20.6 : 4.1, 2);
        Unit(sheet, "air separator", 10, 28, PlantCause.Working, 40, 96, 28);
        Unit(sheet, "gas holder", 12, 52, PlantCause.None, 0, 3, 2);
        Unit(sheet, "ammonia converter", 28, 36, powered ? PlantCause.Working : PlantCause.NoFeed, 5, powered ? 112 : 22, 17, waits: powered ? -1 : 0);
        Unit(sheet, "lime kiln", 28, 18, PlantCause.Full, 3.5, 610, 50);
        Unit(sheet, "lime kiln", 28, 8, PlantCause.Working, 60, 590, 50);
        Unit(sheet, "urea works", 46, 30, powered ? PlantCause.Working : PlantCause.NoFeed, 4, powered ? 190 : 38, 60, waits: powered ? -1 : 2);
        Unit(sheet, "carbonation tower", 46, 14, PlantCause.SwitchedOff, 300, 0, 100);
        Unit(sheet, "cold sphere", 48, 44, PlantCause.None, 0, 0, 17);
        Stream(sheet, "hydrogen", new Color(0.93f, 0.55f, 0.55f), powered ? 20.6 : 4.1, 2, false, (0, PortRole.Gives), (2, PortRole.Holds), (3, PortRole.Takes));
        Stream(sheet, "nitrogen", new Color(0.45f, 0.62f, 0.95f), powered ? 92 : 18, 28, false, (1, PortRole.Gives), (3, PortRole.Takes));
        Stream(sheet, "ammonia", new Color(0.85f, 0.75f, 0.3f), powered ? 112 : 22, 17, false, (3, PortRole.Gives), (6, PortRole.Takes), (8, PortRole.Holds));
        Stream(sheet, "carbon dioxide", new Color(0.3f, 0.32f, 0.33f), 140, 44, false, (4, PortRole.Gives), (5, PortRole.Gives), (6, PortRole.Takes));
        Stream(sheet, "quicklime", new Color(0.9f, 0.88f, 0.82f), 0, 56, true, (4, PortRole.Gives), (5, PortRole.Gives), (7, PortRole.Takes));
        sheet.From = 3;
        sheet.Finish();
        return sheet;
    }

    static WorksSheet Large()
    {
        var sheet = new WorksSheet { Counted = 5.2 };
        for (int i = 0; i < 20; i++) Unit(sheet, i % 3 == 0 ? "crude oil column" : i % 3 == 1 ? "catalytic reforming works" : "liquids tank", i % 5 * 14, i / 5 * 13 + i % 2 * 7, i == 7 ? PlantCause.Broken : i % 3 == 2 ? PlantCause.None : PlantCause.Working, 12, 40 * i, 100);
        for (int i = 0; i < 19; i++) Stream(sheet, i % 2 == 0 ? "rocket kerosene" : "chemfuel", i % 2 == 0 ? new Color(0.9f, 0.6f, 0.3f) : new Color(0.75f, 0.3f, 0.5f), 31 * i, 100, i % 4 == 3, (i, PortRole.Gives), (i + 1, i % 3 == 1 ? PortRole.Holds : PortRole.Takes));
        sheet.From = 8;
        sheet.Finish();
        return sheet;
    }

    static WorksSheet Alone()
    {
        var sheet = new WorksSheet { Counted = 23 };
        Unit(sheet, "lime kiln", 0, 0, PlantCause.Working, 3, 60, 50);
        sheet.Finish();
        return sheet;
    }

    static void Unit(WorksSheet sheet, string name, double east, double north, PlantCause cause, double hours, double kilograms, double gramsAMole, int waits = -1)
    {
        sheet.Units.Add(new SheetUnit { East = east, North = north, Cause = cause, Hours = hours, WaitsFor = waits });
        sheet.Faces.Add(new WorksSheet.Face(name, cause != PlantCause.None, kilograms, kilograms * 1000 / gramsAMole, name != "gas holder"));
    }

    static void Stream(WorksSheet sheet, string good, Color colour, double kilograms, double gramsAMole, bool carried, params (int unit, PortRole role)[] ends)
    {
        var stream = new SheetStream { Good = good, Carried = carried };
        foreach ((int unit, PortRole role) in ends) stream.Join(unit, role);
        sheet.Streams.Add(stream);
        sheet.Flows.Add(new WorksSheet.Flow(good, colour, kilograms, kilograms * 1000 / gramsAMole));
    }
}
