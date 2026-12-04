using System;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// The porthole (Framework 0.424.0; BS10): the molecules inside one vessel, as <see cref="PortholeScene"/> has them, with a key of what they are and their true shares.
/// A window of its own, so it can stay open beside the plant's. It explains and changes nothing.
/// </summary>
public sealed class Window_PhobosPorthole : Window
{
    const string GuardKey = "A plant's porthole";
    const float TitleHeight = 26f, RowHeight = 20f, Gap = 8f;

    static readonly Color Glass = new(0.04f, 0.05f, 0.067f), Frame = new(0.42f, 0.45f, 0.48f), Faint = new(0.66f, 0.68f, 0.7f);

    readonly CompPhobosPlant comp;
    readonly PlantRun run;
    readonly PortholeSpec porthole;
    readonly PortholeScene scene;
    readonly string[] names;
    readonly SceneColour[] colours;

    public override Vector2 InitialSize => new(Mathf.Min(560f, UI.screenWidth - 20f), Mathf.Min(560f, UI.screenHeight - 60f));

    Window_PhobosPorthole(CompPhobosPlant comp, PlantRun run, PortholeSpec porthole)
    {
        this.comp = comp;
        this.run = run;
        this.porthole = porthole;
        scene = new PortholeScene(run, run.Spec.Vessel(porthole.vessel));
        colours = PlantPictures.ColoursOf(run.Spec);
        names = new string[colours.Length];
        for (int i = 0; i < names.Length; i++) names[i] = DefDatabase<PhobosSubstanceDef>.GetNamedSilentFail(run.Spec.substances[i])?.LabelCap ?? run.Spec.substances[i];
        doCloseX = true;
        draggable = true;
        resizeable = true;
        preventCameraMotion = false;
        absorbInputAroundWindow = false;
        closeOnClickedOutside = false;
    }

    public static bool Shows(CompPhobosPlant comp, string vessel)
    {
        foreach (Window window in Find.WindowStack.Windows)
        {
            if (window is Window_PhobosPorthole open && open.comp == comp && open.porthole.vessel == vessel) return true;
        }
        return false;
    }

    public static void Open(CompPhobosPlant comp, PlantRun run, PortholeSpec porthole)
    {
        if (Shows(comp, porthole.vessel)) return;
        Find.WindowStack.Add(new Window_PhobosPorthole(comp, run, porthole));
        if (Seen.Wants("framework.plant-porthole", comp.parent)) Seen.Note("framework.plant-porthole", comp.parent, porthole.vessel, comp.parent.def.defName);
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (UiGuard.Resting(GuardKey)) { UiGuard.Fallback(inRect); return; }
        try { DrawInner(inRect); }
        catch (Exception e) { UiGuard.Report(GuardKey, e); }
    }

    void DrawInner(Rect inRect)
    {
        if (!comp.parent.Spawned)
        {
            Close();
            return;
        }
        ProcessVessel vessel = run.VesselOf(porthole.vessel);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
        {
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 30f, TitleHeight), "PhobosPlant_PortholeTitle".Translate(porthole.label.CapitalizeFirst().Named("VESSEL"),
                ((float)(vessel.Kelvin - PlantSpec.ZeroCelsius)).ToStringTemperature("F0").Named("HEAT"), ((float)vessel.Bar()).ToString("0.##").Named("BAR")));
        }
        int rows = 1;
        foreach (int shown in scene.Shown) rows += shown > 0 ? 1 : 0;
        var glass = new Rect(inRect.x, inRect.y + TitleHeight + 4f, inRect.width, inRect.height - TitleHeight - 4f - Gap - Mathf.Max(4, rows) * RowHeight);
        if (Event.current.type == EventType.Repaint) scene.Draw(PlantPictures.Passed, glass.width / glass.height);
        Widgets.DrawBoxSolid(glass, Glass);
        // A ring may reach past the glass: the group cuts it off.
        Widgets.BeginGroup(glass);
        try { PlantPictures.Draw(Vector2.zero, glass.size, scene.Pieces); }
        finally { Widgets.EndGroup(); }
        GUI.color = Frame;
        Widgets.DrawBox(glass, 3);
        GUI.color = Color.white;
        DrawKey(new Rect(inRect.x, glass.yMax + Gap, inRect.width, inRect.yMax - glass.yMax - Gap), vessel);
    }

    void DrawKey(Rect space, ProcessVessel vessel)
    {
        float y = space.y;
        double all = vessel.AllMoles();
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft))
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (scene.Shown[i] <= 0 || all <= 0) continue;
                Widgets.DrawBoxSolid(new Rect(space.x + 2f, y + 5f, 10f, 10f), new Color((float)colours[i].R, (float)colours[i].G, (float)colours[i].B));
                Widgets.Label(new Rect(space.x + 18f, y, space.width - 18f, RowHeight), "PhobosPlant_PortholeKey".Translate(names[i].Named("SUBSTANCE"),
                    ((float)(100 * vessel.Moles[i] / all)).ToString("0.#").Named("SHARE")));
                y += RowHeight;
            }
            GUI.color = Faint;
            Widgets.Label(new Rect(space.x, y, space.width, RowHeight), "PhobosPlant_PortholeRings".Translate());
            GUI.color = Color.white;
        }
    }
}
