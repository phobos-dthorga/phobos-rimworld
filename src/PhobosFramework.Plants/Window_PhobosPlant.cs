using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>
/// A plant's window (Framework 0.424.0; docs/development/building-systems.md, BS9): the machine cut open and at work, its controls, every reading with its last two
/// days, and the health of its parts. It shows what <see cref="CompPhobosPlant"/> holds and passes on the player's choices; it works nothing out. The picture is
/// drawn only while the window is open, and stands still while the game is paused.
/// </summary>
public sealed class Window_PhobosPlant : KitPanel
{
    const float TitleHeight = KitText.TitleHeight, Gap = 10f, SideWidth = 330f, ControlHeight = 26f, ControlLabelWidth = PlantControls.LabelWidth, OptionWidth = PlantControls.OptionWidth, LeastGraph = 112f, ReadingHeight = 42f, PartHeight = 30f, HatchHeight = 58f, MendWidth = 62f;
    const float StepsHeight = 40f, TagHeight = 20f, LevelHeight = 26f, LevelLabelWidth = 110f;
    const int HistoryHours = CompPhobosPlant.HistoryHours;

    static readonly Color Ground = new(0.11f, 0.12f, 0.13f), TagGround = new(0.04f, 0.05f, 0.06f, 0.82f), TagEdge = new(1f, 1f, 1f, 0.22f), Faint = KitColours.Quiet;

    readonly CompPhobosPlant comp;
    readonly PhobosPlantDef def;
    readonly PlantScene? scene;
    readonly Texture2D? painting;
    /// <summary>A sibling comp's own rows under the settings (Framework 0.1069.0): batches begun by hand.</summary>
    readonly IPlantWindowRows? rows;
    /// <summary>The readings' figures in words, made again only when the plant has been looked at.</summary>
    readonly string[] values;
    int valuesOf = -1, chosen, bookSpan;
    /// <summary>Whether a turnaround planned here is planned for the whole works (Framework 0.1027.0).</summary>
    bool wholeWorks;
    Vector2 scroll;
    float sideHeight;

    protected override Vector2 WantedSize => new(1200f, 800f);

    Window_PhobosPlant(CompPhobosPlant comp, PlantRun run)
    {
        this.comp = comp;
        def = comp.Props.plant!;
        values = new string[def.plant.readings.Count];
        if (def.view.Painted)
        {
            SceneColour[] colours = PlantPictures.ColoursOf(def.plant);
            scene = new PlantScene(run, def.view, i => colours[i], comp.Fitted);
            painting = ContentFinder<Texture2D>.Get(def.view.picture, reportFailure: false);
        }
        rows = comp.parent.AllComps.OfType<IPlantWindowRows>().FirstOrDefault();
        resizeable = true;
    }

    /// <summary>The button's press: opens this plant's window, or closes it when it is open.</summary>
    public static void Toggle(CompPhobosPlant comp)
    {
        foreach (Window window in Find.WindowStack.Windows)
        {
            if (window is not Window_PhobosPlant open || open.comp != comp) continue;
            open.Close();
            return;
        }
        if (comp.Run is not { } run) return;
        Find.WindowStack.Add(new Window_PhobosPlant(comp, run));
        if (Seen.Wants("framework.plant-window", comp.parent)) Seen.Note("framework.plant-window", comp.parent, null, comp.parent.def.defName);
    }

    /// <summary>Its title row is its own: the plant's name, what it is doing, and its portholes' buttons.</summary>
    protected override void DrawBody(Rect body, Rect inRect)
    {
        if (!comp.parent.Spawned || comp.Run is not { } run)
        {
            Close();
            return;
        }
        if (valuesOf != comp.Looks)
        {
            valuesOf = comp.Looks;
            for (int i = 0; i < values.Length; i++) values[i] = PlantWords.Value(def.plant.readings[i], comp.Reading(i));
        }
        DrawTitle(new Rect(inRect.x, inRect.y, inRect.width - KitText.CloseXRoom, TitleHeight), run);
        float top = inRect.y + TitleHeight + Gap, height = inRect.yMax - top;
        var left = new Rect(inRect.x, top, inRect.width - SideWidth - Gap, height);
        float controls = def.plant.controls.Count * (ControlHeight + 4f) + (run.Batch == null ? 0f : StepsHeight + 4f) + (rows?.RowsHeight ?? 0f);
        float picture = scene == null ? 0f : Mathf.Min(left.width * (float)(def.view.height / def.view.width), left.height - controls - LeastGraph - 2 * Gap);
        if (scene != null) DrawPicture(new Rect(left.x, left.y, left.width, picture), run);
        float y = left.y + picture + (picture > 0f ? Gap : 0f);
        if (run.Batch is { } batch)
        {
            PlantSteps.Draw(new Rect(left.x, y, left.width, StepsHeight), batch.Steps, batch.At, batch.Waiting?.waits ?? comp.ArcWaits, ControlLabelWidth, batch.Making, batch.ByHand);
            y += StepsHeight + 4f;
        }
        DrawControls(ref y, left, run);
        if (rows != null)
        {
            rows.DrawRows(new Rect(left.x, y, left.width, rows.RowsHeight));
            y += rows.RowsHeight;
        }
        DrawGraph(new Rect(left.x, y + 4f, left.width, left.yMax - y - 4f));
        DrawSide(new Rect(left.xMax + Gap, top, SideWidth, height), run);
    }

    // ---- The title, with what the plant is doing and its portholes ----

    void DrawTitle(Rect row, PlantRun run)
    {
        float right = row.xMax;
        // The whole works on one sheet (Framework 0.1026.0, HM334): from every plant's window, so the command bar gains no button.
        string works = "PhobosWorks_Button".Translate();
        float worksWidth;
        using (new TextBlock(GameFont.Tiny)) worksWidth = Text.CalcSize(works).x + 18f;
        right -= worksWidth;
        if (KitRows.Switch(new Rect(right, row.y + 4f, worksWidth, 24f), works, Window_PhobosWorks.Shows(comp), "PhobosWorks_ButtonTip".Translate())) Window_PhobosWorks.Toggle(comp);
        right -= 6f;
        foreach (PortholeSpec porthole in def.view.portholes)
        {
            string label = "PhobosPlant_PortholeButton".Translate(porthole.label.Named("VESSEL"));
            float width;
            using (new TextBlock(GameFont.Tiny)) width = Text.CalcSize(label).x + 18f;
            right -= width;
            if (KitRows.Toggle(new Rect(right, row.y + 4f, width, 24f), label, Window_PhobosPorthole.Shows(comp, porthole.vessel), "PhobosPlant_PortholeTip".Translate()))
                Window_PhobosPorthole.Open(comp, run, porthole);
            right -= 6f;
        }
        string name = comp.parent.LabelCap;
        float nameWidth;
        using (new TextBlock(GameFont.Medium, TextAnchor.MiddleLeft))
        {
            nameWidth = Mathf.Min(Text.CalcSize(name).x + 14f, right - row.x);
            Widgets.Label(new Rect(row.x, row.y, nameWidth, row.height), name.Truncate(nameWidth));
        }
        (string words, Color colour) = PlantWords.State(comp, run);
        if (right - row.x - nameWidth > 60f) PhobosWidgets.WarningLight(new Rect(row.x + nameWidth, row.y, right - row.x - nameWidth, row.height), colour, words);
    }

    // ---- The machine cut open ----

    void DrawPicture(Rect space, PlantRun run)
    {
        Widgets.DrawBoxSolid(space, Ground);
        (double scale, double x, double y) = SchematicRule.Fit(def.view.width, def.view.height, space.width, space.height);
        var picture = new Rect(space.x + (float)x, space.y + (float)y, (float)(def.view.width * scale), (float)(def.view.height * scale));
        var by = new Vector2((float)scale, (float)scale);
        if (Event.current.type == EventType.Repaint) scene!.Draw(PlantPictures.Passed);
        PlantPictures.Draw(picture.position, by, scene!.Behind);
        if (painting != null) GUI.DrawTexture(picture, painting);
        PlantPictures.Draw(picture.position, by, scene.Over);
        foreach (ViewTag tag in def.view.tags) DrawTag(tag, picture.position + new Vector2((float)tag.at.x, (float)tag.at.y) * (float)scale, run);
    }

    void DrawTag(ViewTag tag, Vector2 middle, PlantRun run)
    {
        int reading = tag.reading == "" ? -1 : def.plant.Reading(tag.reading);
        int part = reading >= 0 ? -1 : def.plant.Part(tag.part);
        float health = part < 0 ? 1f : (float)run.HealthOf(part);
        string words = reading >= 0 ? values[reading] : PhobosWidgets.HealthPercent(health);
        Color ink = reading >= 0 ? PlantWords.Colour(comp.Stage(reading)) : PhobosWidgets.HealthColour(health);
        using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleCenter, ink))
        {
            float width = Text.CalcSize(words).x + 12f;
            var rect = new Rect(middle.x - width / 2f, middle.y - TagHeight / 2f, width, TagHeight);
            Widgets.DrawBoxSolid(rect, TagGround);
            GUI.color = reading >= 0 && reading == chosen ? Color.white : TagEdge;
            Widgets.DrawBox(rect);
            GUI.color = ink;
            Widgets.Label(rect, words);
            if (!Mouse.IsOver(rect)) return;
            TooltipHandler.TipRegion(rect, reading >= 0 ? ReadingTip(reading) : PartTip(def.plant.parts[part], health));
            if (reading >= 0 && Widgets.ButtonInvisible(rect)) chosen = reading;
        }
    }

    string ReadingTip(int reading)
    {
        string label = def.plant.readings[reading].label.CapitalizeFirst();
        return comp.Stage(reading) is { } stage ? "PhobosPlant_ReadingLine".Translate(label.Named("READING"), stage.label.Named("STAGE")).Resolve() : label;
    }

    static string PartTip(PartSpec part, float health) =>
        "PhobosPlant_PartTip".Translate(part.label.CapitalizeFirst().Named("PART"), PhobosWidgets.HealthPercent(health).Named("HEALTH"), part.description.Named("DESCRIPTION")).Resolve();

    // ---- The controls, and the graph of the reading chosen ----

    void DrawControls(ref float y, Rect left, PlantRun run)
    {
        for (int c = 0; c < def.plant.controls.Count; c++, y += ControlHeight + 4f)
        {
            int control = c;
            // The setting it turns itself down by as the batteries run low has the switch for that at the end of its row (HM152).
            PlantControls.DrawRow(new Rect(left.x, y, left.width, ControlHeight), def.plant.controls[c], run.Chosen[c], run.Option(c), Needs, option => comp.Choose(control, option),
                comp.Eases && c == def.plant.EaseControl ? !comp.KeepOn : null, () => comp.KeepOn = !comp.KeepOn);
        }
    }

    /// <summary>The upgrade an option needs that is not fitted, by its label, or null where it may be chosen.</summary>
    string? Needs(ControlOption option) => comp.Allows(option) ? null : DefDatabase<PhobosBuildingUpgradeDef>.GetNamedSilentFail(option.needs)?.label ?? option.needs;

    void DrawGraph(Rect space)
    {
        if (values.Length == 0 || space.height < 60f) return;
        ReadingSpec reading = def.plant.readings[chosen];
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Faint))
            Widgets.Label(new Rect(space.x, space.y, space.width, 18f), "PhobosPlant_GraphTitle".Translate(reading.label.CapitalizeFirst().Named("READING")));
        if (comp.History(chosen) is not { Count: > 1 } history)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Faint)) Widgets.Label(space, "PhobosPlant_GraphEmpty".Translate());
            return;
        }
        PhobosWidgets.HistoryGraph(new Rect(space.x, space.y + 18f, space.width, space.height - 18f), history, (float)reading.least, (float)reading.most, PlantWords.Colour(comp.Stage(chosen)), HistoryHours);
    }

    // ---- The readings and the parts ----

    void DrawSide(Rect space, PlantRun run)
    {
        var inner = new Rect(0f, 0f, space.width - (sideHeight > space.height ? GenUI.ScrollBarWidth : 0f), Mathf.Max(sideHeight, space.height));
        Widgets.BeginScrollView(space, ref scroll, inner);
        float y = 0f;
        PhobosWidgets.Section(ref y, 0f, inner.width, "PhobosPlant_Readings".Translate());
        for (int i = 0; i < values.Length; i++) if (!Idle(i)) DrawReading(ref y, inner.width, i);
        y += Gap;
        if (comp.Hatches.Count > 0)
        {
            PhobosWidgets.Section(ref y, 0f, inner.width, "PhobosPlant_Hatches".Translate());
            foreach (PlantHatch hatch in comp.Hatches) DrawHatch(ref y, inner.width, hatch, run);
            y += Gap;
        }
        DrawHeat(ref y, inner.width);
        PlantTurnarounds.Draw(ref y, inner.width, comp, ref wholeWorks);
        PlantBooks.Draw(ref y, inner.width, comp, ref bookSpan);
        y += Gap;
        PhobosWidgets.Section(ref y, 0f, inner.width, "PhobosPlant_Parts".Translate());
        DrawMendLevel(ref y, inner.width);
        for (int i = 0; i < def.plant.parts.Count; i++) DrawPart(ref y, inner.width, def.plant.parts[i], (float)run.HealthOf(i));
        // The building's one log (Framework 0.812.0), newest first: a machine's lines too, where the building carries one.
        IReadOnlyList<MachineLine> lines = comp.Log.Lines;
        if (lines.Count > 0)
        {
            y += Gap;
            PhobosWidgets.Section(ref y, 0f, inner.width, "PhobosPlant_Log".Translate());
            for (int i = lines.Count - 1; i >= 0; i--) DrawLogLine(ref y, inner.width, lines[i]);
        }
        sideHeight = y;
        Widgets.EndScrollView();
    }

    /// <summary>
    /// A reading of an empty store that nothing fills as the controls stand (Framework 0.1050.0): a boiler that may burn six fuels lists the one it burns, and any it
    /// still holds.
    /// </summary>
    bool Idle(int i)
    {
        ReadingSpec reading = def.plant.readings[i];
        if (reading.kind is not (PlantReadingKind.Kilograms or PlantReadingKind.Full) || reading.vessel == "" || comp.Reading(i) > 0.05) return false;
        PlantHatch? hatch = null;
        foreach (PlantHatch each in comp.Hatches)
        {
            if (each.vessel != reading.vessel) continue;
            if (comp.InUse(each)) return false;
            hatch = each;
        }
        return hatch != null;
    }

    void DrawReading(ref float y, float width, int i)
    {
        ReadingSpec reading = def.plant.readings[i];
        ReadingStage? stage = comp.Stage(i);
        Color colour = PlantWords.Colour(stage);
        var row = new Rect(0f, y, width, ReadingHeight - 2f);
        if (i == chosen) Widgets.DrawLightHighlight(row);
        Widgets.DrawHighlightIfMouseover(row);
        if (stage is { level: not ReadingLevel.Fine }) KitRows.Edge(row, colour);
        float valueWidth;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperRight, colour))
        {
            valueWidth = Text.CalcSize(values[i]).x + 2f;
            Widgets.Label(new Rect(row.xMax - valueWidth - 6f, row.y + 1f, valueWidth, 22f), values[i]);
        }
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
            Widgets.Label(new Rect(8f, row.y + 1f, width - valueWidth - 20f, 22f), reading.label.CapitalizeFirst().Truncate(width - valueWidth - 20f));
        // A batch's step is its own words already.
        if (stage != null && reading.kind != PlantReadingKind.Step)
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, Faint)) Widgets.Label(new Rect(8f, row.y + 21f, width * 0.5f - 8f, 18f), stage.label.Truncate(width * 0.5f - 8f));
        if (comp.History(i) is { } history) PhobosWidgets.Sparkline(new Rect(width * 0.5f, row.y + 23f, width * 0.5f - 6f, 14f), history, (float)reading.least, (float)reading.most, colour);
        if (Mouse.IsOver(row)) TooltipHandler.TipRegion(row, ReadingTip(i));
        if (Widgets.ButtonInvisible(row)) chosen = i;
        y += ReadingHeight;
    }

    void DrawLogLine(ref float y, float width, MachineLine line)
    {
        if (MachineLogWords.Of(comp.parent, line) is not { } words) return;
        // Seen in play (row 2856): a works' window shows the lines of the machine it shares a building with, one log for both.
        if (line.system != CompPhobosPlant.LogSystem && Seen.Wants("framework.plant-shared-log", comp.parent))
            Seen.Note("framework.plant-shared-log", comp.parent, line.system, comp.parent.def.defName);
        string ago = "PhobosPlant_LogAgo".Translate((Find.TickManager.TicksGame - line.Tick).ToStringTicksToPeriod(allowSeconds: false).Named("TIME")).Resolve();
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft))
        {
            string text = words + " " + ago.Colorize(Faint);
            float height = Text.CalcHeight(text, width - 14f);
            Widgets.Label(new Rect(8f, y, width - 14f, height), text);
            y += height + 3f;
        }
    }

    // ---- What people bring and take ----

    void DrawHatch(ref float y, float width, PlantHatch hatch, PlantRun run)
    {
        int vessel = run.Spec.Vessel(hatch.vessel);
        (double held, double room) = PlantHands.Stock(comp, hatch);
        var row = new Rect(0f, y, width, HatchHeight + (hatch.both ? LevelRows(hatch) * LevelHeight : 0f) - 4f);
        Widgets.DrawHighlightIfMouseover(row);
        string amount = "PhobosPlant_HatchAmount".Translate(held.ToString("F0").Named("HELD"), (held + room).ToString("F0").Named("MOST")).Resolve();
        float amountWidth;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperRight))
        {
            amountWidth = Text.CalcSize(amount).x + 2f;
            Widgets.Label(new Rect(width - amountWidth - 6f, row.y, amountWidth, 22f), amount);
        }
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
            Widgets.Label(new Rect(8f, row.y, width - amountWidth - 20f, 22f), run.Spec.vessels[vessel].label.CapitalizeFirst().Truncate(width - amountWidth - 20f));
        KitRows.ThinBar(new Rect(8f, row.y + 23f, width - 14f, 3f), (float)(held / Math.Max(1e-6, held + room)), PhobosWidgets.Good);
        // What is brought, where there is a choice, and whether haulers see to it at all.
        int buttons = 1 + (hatch.gives || hatch.goods.Count < 2 ? 0 : hatch.goods.Count);
        float each = Mathf.Min(OptionWidth, (width - 14f) / buttons - 4f), x = 8f;
        string keeps = (hatch.both ? "PhobosPlant_HatchKept".Translate() : hatch.gives ? "PhobosPlant_HatchEmptied".Translate() : "PhobosPlant_HatchFilled".Translate()).Resolve();
        string keepsTip = (hatch.both ? "PhobosPlant_HatchKeptTip".Translate() : hatch.gives ? "PhobosPlant_HatchEmptiedTip".Translate() : "PhobosPlant_HatchFilledTip".Translate()).Resolve();
        var keepsAt = new Rect(x, row.y + 30f, each, 20f);
        // A store another choice would use is left alone meanwhile, and says so (a boiler's chemfuel, while it burns wood).
        if (!comp.InUse(hatch)) KitRows.Unusable(keepsAt, keeps, "PhobosPlant_HatchUnused".Translate(def.plant.controls[def.plant.Control(hatch.control)].label.Named("SETTING")).Resolve());
        else if (KitRows.Switch(keepsAt, keeps, comp.Keeps(hatch), keepsTip)) comp.SwitchKeeping(hatch);
        if (buttons > 1)
        {
            foreach (PlantGood good in hatch.goods)
            {
                x += each + 4f;
                string label = good.thing!.LabelCap;
                using (new TextBlock(GameFont.Tiny))
                {
                    if (KitRows.Switch(new Rect(x, row.y + 30f, each, 20f), label.Truncate(each - 4f), comp.Uses(hatch, good),
                            "PhobosPlant_GoodTip".Translate(label.Named("GOOD"), good.Kilograms.ToString("0.##").Named("WEIGHT")).Resolve())) comp.SwitchUse(hatch, good);
                }
            }
        }
        y += HatchHeight;
        if (hatch.both) DrawLevels(ref y, width, hatch);
    }

    /// <summary>A hatch both ways: how full haulers fill its store, how much they leave in it, and how many of its goods they leave about the map.</summary>
    void DrawLevels(ref float y, float width, PlantHatch hatch)
    {
        HatchLevels levels = comp.LevelsOf(hatch);
        float top = y - 4f;
        LevelRow(top, width, "PhobosPlant_FillTo".Translate(), "PhobosPlant_FillToTip".Translate(), HatchLevels.FillSteps.Length, i => HatchLevels.FillSteps[i].ToStringPercent(),
            i => Mathf.Approximately(levels.fillTo, HatchLevels.FillSteps[i]), i => comp.SetFillTo(hatch, HatchLevels.FillSteps[i]));
        LevelRow(top + LevelHeight, width, "PhobosPlant_KeepAtLeast".Translate(), "PhobosPlant_KeepAtLeastTip".Translate(), HatchLevels.KeepSteps.Length,
            i => HatchLevels.KeepSteps[i].ToStringPercent(), i => Mathf.Approximately(levels.keepAtLeast, HatchLevels.KeepSteps[i]), i => comp.SetKeepAtLeast(hatch, HatchLevels.KeepSteps[i]));
        LevelRow(top + 2 * LevelHeight, width, "PhobosPlant_KeepOut".Translate(), "PhobosPlant_KeepOutTip".Translate(), HatchLevels.OutSteps.Length,
            i => HatchLevels.OutSteps[i].ToString(), i => levels.keepOut == HatchLevels.OutSteps[i], i => comp.SetKeepOut(hatch, HatchLevels.OutSteps[i]));
        // Joined both ways to another mod's tanks (Framework 0.745.0, TF6): how it shares with them, the owner's "A switch per tank".
        if (comp.JoinedBothWays(hatch) != null)
        {
            LinkShare[] ways = { LinkShare.Even, LinkShare.Overflow, LinkShare.OnlyGive };
            string[] words = { "PhobosPlant_PipelineEven".Translate(), "PhobosPlant_PipelineOverflow".Translate(), "PhobosPlant_PipelineOnlyGive".Translate() };
            string[] tips = { "PhobosPlant_PipelineEvenTip".Translate(), "PhobosPlant_PipelineOverflowTip".Translate(), "PhobosPlant_PipelineOnlyGiveTip".Translate() };
            LevelRow(top + 3 * LevelHeight, width, "PhobosPlant_Pipeline".Translate(), "PhobosPlant_PipelineTip".Translate(), ways.Length, i => words[i],
                i => levels.pipeline == ways[i], i => comp.SetPipeline(hatch, ways[i]), i => tips[i]);
        }
        y += LevelRows(hatch) * LevelHeight;
    }

    /// <summary>The level rows a hatch both ways shows: three, and a fourth where it is joined both ways to another mod's tanks.</summary>
    int LevelRows(PlantHatch hatch) => comp.JoinedBothWays(hatch) != null ? 4 : 3;

    static void LevelRow(float y, float width, string label, string tip, int steps, Func<int, string> words, Func<int, bool> chosen, Action<int> choose,
        Func<int, string>? tips = null)
    {
        var name = new Rect(8f, y, LevelLabelWidth, 22f);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(name, label.Truncate(LevelLabelWidth));
        TooltipHandler.TipRegion(name, tip);
        float x = name.xMax, each = (width - x - 6f) / steps - 4f;
        for (int i = 0; i < steps; i++, x += each + 4f)
        {
            if (KitRows.Toggle(new Rect(x, y, each, 22f), words(i), chosen(i), tips?.Invoke(i) ?? tip)) choose(i);
        }
    }

    // ---- The heat mains (Framework 0.1027.0) ----

    /// <summary>What it gives each heat main or takes from it, and, for one that takes, who is served before it when heat is short.</summary>
    void DrawHeat(ref float y, float width)
    {
        if (comp.HeatPorts.Count == 0) return;
        PhobosWidgets.Section(ref y, 0f, width, "PhobosHeat_Section".Translate());
        bool takes = comp.HeatPorts.Any(port => port.Port.role != PortRole.Gives);
        PlantHeatWords.DrawPorts(ref y, width, comp.HeatPorts);
        if (takes)
        {
            int[] ranks = PlantHeatWords.Ranks;
            LevelRow(y, width, "PhobosHeat_Served".Translate(), "PhobosHeat_ServedDesc".Translate(), ranks.Length, i => PlantHeatWords.Rank(ranks[i]).CapitalizeFirst(), i => comp.HeatRank == ranks[i],
                i => comp.HeatRank = ranks[i]);
            y += LevelHeight;
        }
        y += Gap;
    }

    // ---- The parts, and their mending ----

    void DrawMendLevel(ref float y, float width)
    {
        var label = new Rect(8f, y, 96f, 22f);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(label, "PhobosPlant_MendBelow".Translate());
        TooltipHandler.TipRegion(label, "PhobosPlant_MendBelowTip".Translate());
        float x = label.xMax, each = (width - x - 6f) / PlantMending.Levels.Length - 4f;
        foreach (float level in PlantMending.Levels)
        {
            string words = level <= 0f ? "PhobosPlant_MendByHand".Translate() : level.ToStringPercent();
            if (KitRows.Toggle(new Rect(x, y, each, 22f), words, Mathf.Approximately(comp.Mending.KeepAbove, level), "PhobosPlant_MendBelowTip".Translate())) comp.Mending.Keep(level);
            x += each + 4f;
        }
        y += 28f;
    }

    void DrawPart(ref float y, float width, PartSpec part, float health)
    {
        bool tended = comp.Tending.Is(part.key);
        string? line = comp.Mending.PartLine(part.key, health);
        var row = new Rect(0f, y, width, (line == null ? PartHeight : PartHeight + 16f) - 2f);
        Widgets.DrawHighlightIfMouseover(row);
        Color colour = PhobosWidgets.HealthColour(health);
        bool wanted = comp.Mending.IsWanted(part.key, health);
        var button = new Rect(width - MendWidth - 6f, row.y, MendWidth, 20f);
        if (tended)
        {
            if (KitRows.Switch(button, comp.Tending.Words(static care => care.keep, "PhobosPlant_CareKept"), comp.Tending.Kept, comp.Tending.Words(static care => care.keepTip, "PhobosPlant_CareKeptTip"))) comp.Tending.SwitchKeeping();
        }
        else if (health < 1f && comp.Run is { Stopped: false } && KitRows.Switch(button, (wanted ? "PhobosPlant_MendLeave" : "PhobosPlant_Mend").Translate(), wanted))
        {
            if (wanted) comp.Mending.Leave(part.key);
            else comp.Mending.Ask(part.key);
        }
        using (new TextBlock(GameFont.Small, TextAnchor.UpperRight, colour)) Widgets.Label(new Rect(button.x - 58f, row.y, 52f, 22f), PhobosWidgets.HealthPercent(health));
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(8f, row.y, button.x - 70f, 22f), part.label.CapitalizeFirst().Truncate(button.x - 70f));
        KitRows.ThinBar(new Rect(8f, row.y + PartHeight - 7f, width - 14f, 3f), health, colour);
        if (line != null)
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Faint)) Widgets.Label(new Rect(8f, row.y + PartHeight - 4f, width - 14f, 18f), line.Truncate(width - 14f));
        if (Mouse.IsOver(row))
        {
            string tip = PartTip(part, health) + "\n\n" + (tended ? comp.Tending.Words(static care => care.tip, "PhobosPlant_CareTip") : comp.Mending.CostLine(part.key, health));
            TooltipHandler.TipRegion(row, line == null ? tip : line + "\n\n" + tip);
        }
        y += row.height + 2f;
        if (!tended || !comp.Tending.ByHand) return;
        comp.Tending.Keeping.Draw(new Rect(8f, y, width - 14f, 24f));
        y += 28f;
    }
}
