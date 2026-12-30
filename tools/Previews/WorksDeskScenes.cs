using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Plants;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>The control desk of a works (Framework 0.1036.0). The plants are the fertiliser works' of the player's guide; every figure is made up.</summary>
public sealed class WorksDeskScenes : IScenes
{
    static readonly Vector2 Size = new(824f, 724f);

    public void Add(SceneList scenes)
    {
        scenes.Part("works-desk", "A works at work, with two readings on their way to trouble", Size, rect => Draw(rect, Working()));
        scenes.Part("works-desk-stopping", "The same being stopped", Size, rect => Draw(rect, Stopping(waits: false)));
        scenes.Part("works-desk-waits", "An order that waits, its cable cut", Size, rect => Draw(rect, Stopping(waits: true)));
        scenes.Part("works-desk-new", "A new works nobody has looked at, all of it off", Size, rect => Draw(rect, New()));
    }

    static void Draw(Rect rect, WorksDeskSheet sheet)
    {
        rect = rect.ContractedBy(10f);
        new WorksDeskView(_ => { }, () => { }, _ => { }, _ => { }, _ => { }).Draw(KitText.Title(rect, "PhobosDesk_Title".Translate(), 30f), sheet);
    }

    static string Drift(string unit, string reading, string stage, double hours) =>
        "PhobosDesk_DriftAt".Translate(unit.Named("UNIT"), "PhobosDesk_Drift".Translate(reading.Named("READING"), stage.Named("STAGE"), WorksDesks.TimeWords(hours).Named("TIME")).Resolve().Named("DRIFT")).Resolve();

    static void Units(WorksDeskSheet sheet, bool on)
    {
        Color good = PhobosWidgets.Good, off = PhobosWidgets.Off;
        string works = "PhobosPlant_StateAtWork".Translate(), rests = "PhobosPlant_StateOff".Translate();
        void Unit(string name, string setting, string? state = null, Color? colour = null) =>
            sheet.Units.Add(new WorksDeskSheet.Unit(name, state ?? (on ? works : rests), colour ?? (on ? good : off), setting, on ? 1 : -1, "PhobosDesk_RunTip".Translate("off".Named("SETTING")).Resolve(), true));
        Unit("Hydrogen cell", on ? "full" : "off");
        Unit("Air separator", on ? "on" : "off");
        Unit("Ammonia converter", on ? "on" : "off");
        Unit("Lime kiln", on ? "full" : "out", on ? null : "PhobosPlant_StateFireOut".Translate(), on ? null : PhobosWidgets.Caution);
        Unit("Urea works", on ? "on" : "off");
        Unit("Works boiler", on ? "steam up" : "out");
        sheet.Units.Add(new WorksDeskSheet.Unit("Gas holder", "PhobosPlant_StateAtRest".Translate(), off, "", 0, null, false));
        sheet.Units.Add(new WorksDeskSheet.Unit("Cold sphere", works, good, "", 0, null, true));
    }

    static WorksDeskSheet Working()
    {
        var sheet = new WorksDeskSheet
        {
            Looked = "PhobosDesk_Looked".Translate("Ren".Named("PAWN"), "2 hours".Named("TIME"), "6 hours".Named("AHEAD")).Resolve(),
            NextLook = "PhobosDesk_NextLook".Translate("4 hours".Named("TIME")).Resolve(),
            StopOrder = Window_PhobosWorksDesk.OrderWords(new List<string> { "hydrogen cell and air separator", "lime kiln", "ammonia converter", "urea works", "works boiler" }), CanStop = true,
            StartOrder = "PhobosDesk_NothingToStart".Translate(),
        };
        sheet.Drifts.Add(Drift("Ammonia converter", "bed heat", "too hot for the catalyst", 3.2));
        sheet.Drifts.Add(Drift("Lime kiln", "wood left", "nearly out", 1.1));
        Units(sheet, on: true);
        return sheet;
    }

    static WorksDeskSheet Stopping(bool waits)
    {
        WorksDeskSheet sheet = Working();
        sheet.Drifts.Clear();
        sheet.Quiet = "PhobosDesk_NothingDrifting".Translate() + " " + "PhobosDesk_NextTurnaround".Translate("urea works".Named("UNIT"), "1.3 years".Named("TIME"));
        string why = "PhobosDesk_NoCable".Translate();
        if (waits) sheet.Refusal = why;
        sheet.UnderWay = new WorksDeskSheet.Order("PhobosDesk_Stopping".Translate(2.Named("DONE"), 5.Named("STEPS")).Resolve(), 0.4f,
            waits ? "PhobosDesk_Waits".Translate(why.Named("WHY")).Resolve() : "PhobosDesk_NextStep".Translate("ammonia converter".Named("UNITS"), "0.6 hours".Named("TIME")).Resolve(), waits);
        return sheet;
    }

    static WorksDeskSheet New()
    {
        var sheet = new WorksDeskSheet
        {
            Looked = "PhobosDesk_NeverLooked".Translate(), NextLook = "PhobosDesk_NoLook".Translate(), Quiet = "PhobosDesk_NothingSeenYet".Translate(),
            StopOrder = "PhobosDesk_NothingToStop".Translate(), CanStart = true,
            StartOrder = Window_PhobosWorksDesk.OrderWords(new List<string> { "works boiler", "urea works", "ammonia converter", "lime kiln", "hydrogen cell and air separator" }),
        };
        Units(sheet, on: false);
        return sheet;
    }
}
