using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// The control desk's window (Framework 0.1036.0; docs/development/machines-and-chemistry/running-a-works.md, HM340 to HM343), opened from a computer that reaches a
/// works by data cable: what the last look saw coming, the whole works stopped or started in order, and each machine of it. It reads the works again twice a second
/// and passes each press on; the machines and <see cref="MapComponent_PhobosWorksDesks"/> do the rest.
/// </summary>
public sealed class Window_PhobosWorksDesk : KitPanel
{
    const float ReadEvery = 0.5f, TabHeight = 26f;

    readonly Thing desk;
    readonly WorksDeskView view;
    WorksDeskSheet sheet = new();
    IReadOnlyList<List<CompPhobosPlant>> works = new List<List<CompPhobosPlant>>();
    /// <summary>The works shown, by one of its machines: its place in the list may change.</summary>
    CompPhobosPlant? shown;
    float readAt;

    protected override Vector2 WantedSize => new(860f, 760f);
    protected override string? Title => "PhobosDesk_Title".Translate();
    protected override string? GuideName => "works-desk";

    Window_PhobosWorksDesk(Thing desk)
    {
        this.desk = desk;
        view = new WorksDeskView(RunAll, CallOff, RunOne, unit => Toggle(At(unit)), GoTo);
        resizeable = true;
        Read();
    }

    /// <summary>Opens this computer's control desk, or closes it when it is the one open.</summary>
    public static void Toggle(Thing desk)
    {
        if (Find.WindowStack.WindowOfType<Window_PhobosWorksDesk>()?.desk == desk) Find.WindowStack.TryRemove(typeof(Window_PhobosWorksDesk));
        else Open(new Window_PhobosWorksDesk(desk));
    }

    static void Toggle(CompPhobosPlant? plant)
    {
        if (plant != null) Window_PhobosPlant.Toggle(plant);
    }

    List<CompPhobosPlant>? Now => works.FirstOrDefault(one => shown != null && one.Contains(shown)) ?? works.FirstOrDefault();
    CompPhobosPlant? At(int unit) => Now is { } now && unit < now.Count && now[unit].parent.Spawned ? now[unit] : null;
    MapComponent_PhobosWorksDesks? Desks => desk.Spawned ? MapComponent_PhobosWorksDesks.For(desk.Map) : null;

    void Read()
    {
        readAt = Time.realtimeSinceStartup;
        (IReadOnlyList<List<CompPhobosPlant>> reached, string? why) = WorksDesks.Reach(desk);
        // While it is cut off, the works it last reached stays on the screen, greyed, with the reason.
        if (why == null) works = reached;
        sheet = Now is { } now ? Of(now, why) : new WorksDeskSheet { Refusal = why };
        if (why == null && Seen.Wants("framework.works-desk", desk)) Seen.Note("framework.works-desk", desk, sheet.Units.Count + " machines");
    }

    WorksDeskSheet Of(List<CompPhobosPlant> now, string? why)
    {
        now.RemoveAll(plant => !plant.parent.Spawned || plant.Run == null);
        var made = new WorksDeskSheet { Refusal = why ?? (FrameworkMod.Settings.desksRunWorks ? null : "PhobosDesk_SettingOff".Translate().Resolve()) };
        AddWatch(made, now);
        AddWhole(made, now);
        foreach (CompPhobosPlant plant in now)
        {
            (string words, Color colour) = PlantWords.State(plant, plant.Run!);
            ControlOption? stop = plant.DeskStop, start = plant.DeskStart;
            string setting = plant.SettingWords ?? "";
            made.Units.Add(new WorksDeskSheet.Unit(plant.parent.LabelCap, words, colour, setting, stop != null ? 1 : start != null ? -1 : 0,
                (stop ?? start) is { } to ? "PhobosDesk_RunTip".Translate(to.label.Named("SETTING")).Resolve() : null, plant.HasWindow));
        }
        return made;
    }

    static void AddWatch(WorksDeskSheet made, List<CompPhobosPlant> now)
    {
        int tick = Find.TickManager.TicksGame;
        CompPhobosPlant? last = now.Where(plant => plant.WatchedTick >= 0).OrderByDescending(plant => plant.WatchedTick).FirstOrDefault();
        made.Looked = last == null ? "PhobosDesk_NeverLooked".Translate().Resolve()
            : "PhobosDesk_Looked".Translate(last.WatchedBy.Named("PAWN"), (tick - last.WatchedTick).ToStringTicksToPeriod(allowSeconds: false).Named("TIME"), WorksDesks.TimeWords(last.WatchedAhead).Named("AHEAD")).Resolve();
        List<CompPhobosPlant> working = now.Where(plant => plant.WorthWatching).ToList();
        int due = working.Count == 0 ? -1 : working.Min(plant => plant.WatchedTick < 0 ? 0 : Mathf.Max(0, plant.WatchedTick + CompPhobosPlant.WatchTicks - tick));
        made.NextLook = (due < 0 ? "PhobosDesk_NoLook".Translate() : due == 0 ? "PhobosDesk_LookDue".Translate() : "PhobosDesk_NextLook".Translate(due.ToStringTicksToPeriod(allowSeconds: false).Named("TIME"))).Resolve();
        foreach (CompPhobosPlant plant in now)
        {
            foreach ((int reading, Drift drift) in plant.Drifts)
                made.Drifts.Add("PhobosDesk_DriftAt".Translate(plant.parent.LabelShortCap.Named("UNIT"), plant.DriftWords(reading, drift).UncapitalizeFirst().Named("DRIFT")).Resolve());
        }
        CompPhobosPlant? next = now.Where(plant => plant.Turnaround.Spec != null && !plant.Turnaround.Holds).OrderBy(plant => PlantTurnaround.DaysToDue(plant.Run!)).FirstOrDefault();
        double days = next == null ? double.PositiveInfinity : PlantTurnaround.DaysToDue(next.Run!);
        made.Quiet = (last == null ? "PhobosDesk_NothingSeenYet".Translate() : "PhobosDesk_NothingDrifting".Translate()).Resolve();
        if (double.IsFinite(days))
            made.Quiet += " " + (days <= 0 ? "PhobosDesk_TurnaroundNow".Translate(next!.parent.LabelShort.Named("UNIT"))
                : "PhobosDesk_NextTurnaround".Translate(next!.parent.LabelShort.Named("UNIT"), PlantTurnaround.DaysWords(days).Named("TIME"))).Resolve();
    }

    void AddWhole(WorksDeskSheet made, List<CompPhobosPlant> now)
    {
        if (Desks?.OrderAt(now) is { } order)
        {
            string words = (order.starts ? "PhobosDesk_Starting" : "PhobosDesk_Stopping").Translate(order.done.Named("DONE"), order.steps.Count.Named("STEPS")).Resolve();
            string next = WorksDesks.StepWords(order.steps[Mathf.Min(order.done, order.steps.Count - 1)].Plants.Select(plant => plant.parent.LabelShort));
            int left = Mathf.Max(0, order.nextAt - Find.TickManager.TicksGame);
            made.UnderWay = new WorksDeskSheet.Order(words, order.done / (float)order.steps.Count, order.waits is { } why ? "PhobosDesk_Waits".Translate(why.Named("WHY")).Resolve()
                : "PhobosDesk_NextStep".Translate(next.Named("UNITS"), left.ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve(), order.waits != null);
            return;
        }
        (made.StopOrder, made.CanStop) = Planned(now, starts: false);
        (made.StartOrder, made.CanStart) = Planned(now, starts: true);
    }

    /// <summary>The order it would follow and how long, before it is given (HM343).</summary>
    static (string words, bool can) Planned(List<CompPhobosPlant> now, bool starts)
    {
        List<List<CompPhobosPlant>> steps = WorksDesks.Steps(now, starts);
        if (steps.Count == 0) return ((starts ? "PhobosDesk_NothingToStart" : "PhobosDesk_NothingToStop").Translate().Resolve(), false);
        return (OrderWords(steps.ConvertAll(step => WorksDesks.StepWords(step.Select(plant => plant.parent.LabelShort)))), true);
    }

    /// <summary>"In order: hydrogen cell; ammonia converter; lime kiln. It takes 2 hours."</summary>
    public static string OrderWords(List<string> steps) => steps.Count == 1 ? "PhobosDesk_OneStep".Translate(steps[0].Named("UNITS")).Resolve()
        : "PhobosDesk_InOrder".Translate(string.Join("; ", steps).Named("STEPS"), WorksDesks.TimeWords((steps.Count - 1) * WorksOrderRule.StepHours).Named("TIME")).Resolve();

    protected override void DrawBody(Rect body, Rect inRect)
    {
        if (!desk.Spawned)
        {
            Close();
            return;
        }
        if (Event.current.type == EventType.Repaint && Time.realtimeSinceStartup - readAt > ReadEvery) Read();
        if (works.Count > 1)
        {
            float width = Mathf.Min(220f, body.width / works.Count - 6f);
            for (int i = 0; i < works.Count; i++)
            {
                if (!KitRows.Toggle(new Rect(body.x + i * (width + 6f), body.y, width, TabHeight), WorksDesks.Name(works[i]), works[i] == Now)) continue;
                shown = works[i][0];
                Read();
            }
            body.yMin += TabHeight + 8f;
        }
        view.Draw(body, sheet);
    }

    // ---- The presses ----

    void RunAll(bool starts)
    {
        if (Now is { } now) Desks?.Give(desk, now, starts);
        Read();
    }

    void CallOff()
    {
        if (Now is { } now && Desks is { } desks && desks.OrderAt(now) is { } order) desks.CallOff(order);
        Read();
    }

    void RunOne(int unit)
    {
        if (At(unit) is { } plant) plant.RunFromDesk(starts: plant.DeskStop == null);
        Read();
    }

    void GoTo(int unit)
    {
        if (At(unit) is { } plant) CameraJumper.TryJumpAndSelect(plant.parent);
    }
}
