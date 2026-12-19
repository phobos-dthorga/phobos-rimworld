using System.Collections.Generic;
using Phobos.Framework.Debug;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// A tab for every machine of ours (Framework 0.631.0; docs/development/machine-systems.md, MS11, the owner's answer of 12 Dec 2026: "a tab for
/// every machine, the painted cutaway where bought"): a card for each system, with each shown reading, its stage in words and its last two
/// days as a graph; the one thing it waits for; its parts, with the button to change them; and its log. Presentation only: the one button that
/// does something opens the parts window, whose buttons call the comp.
/// </summary>
public class ITab_PhobosMachine : KitTab
{
    const float RowHeight = 26f, GraphWidth = 120f, ValueWidth = 90f, StageWidth = 110f;
    const int LogShown = 8;

    Vector2 scroll;
    float lastHeight = 400f;

    public ITab_PhobosMachine() => labelKey = "PhobosFramework_MachineTab";

    protected override float Width => 520f;
    protected override float WantedHeight => 520f;

    // Framework 0.795.0: not for a machine with nothing to show now (a station with no standby battery fitted).
    public override bool IsVisible => SelThing is ThingWithComps { Faction.IsPlayer: true } thing && thing.GetComp<CompPhobosMachine>() is { AnythingShown: true };

    protected override void DrawTab(Rect area)
    {
        if (SelThing is not ThingWithComps thing || thing.GetComp<CompPhobosMachine>() is not { } machine) return;
        if (Seen.Wants("machines.tab", thing)) Seen.Note("machines.tab", thing, thing.def.defName);
        Rect body = KitText.Title(area, thing.LabelCap, KitText.CloseXRoom);
        var view = new Rect(0f, 0f, body.width - 16f, lastHeight);
        Widgets.BeginScrollView(body, ref scroll, view);
        float y = 0f;
        if (machine.WaitsFor() is { } line)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, KitColours.Caution))
            {
                float h = Text.CalcHeight(line, view.width);
                Widgets.Label(new Rect(0f, y, view.width, h), line);
                y += h + 6f;
            }
        }
        IReadOnlyList<MachineSystemState> states = machine.States;
        for (int s = 0; s < states.Count; s++)
        {
            if (machine.Shown(s)) y = SystemCard(machine, states[s], view.width, y);
        }
        if (machine.PartKit is { } kit) y = PartsCard(machine, kit, view.width, y);
        y = LogCard(machine, view.width, y);
        Widgets.EndScrollView();
        lastHeight = Mathf.Max(y, 40f);
    }

    static float SystemCard(CompPhobosMachine machine, MachineSystemState state, float width, float y)
    {
        y = KitRows.SectionBar(y, width, null, state.Spec.LabelCap);
        int row = 0;
        for (int q = 0; q < state.values.Length; q++)
        {
            QuantitySpec quantity = state.Spec.quantities[q];
            if (quantity.hidden) continue;
            var rect = new Rect(0f, y, width, RowHeight);
            KitRows.Row(rect, row++);
            float x = rect.x + 6f;
            float labelWidth = width - ValueWidth - StageWidth - GraphWidth - 24f;
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            {
                Widgets.Label(new Rect(x, y, labelWidth, RowHeight), (quantity.detailLabel ?? quantity.label).CapitalizeFirst().Truncate(labelWidth));
                x += labelWidth + 4f;
                Widgets.Label(new Rect(x, y, ValueWidth, RowHeight), MachineWords.Reading(quantity, state.values[q]));
                x += ValueWidth + 4f;
            }
            if (state.CurrentStage(q) is { label.Length: > 0 } stage)
                KitRows.Pill(new Rect(x, y + 4f, StageWidth - 4f, RowHeight - 8f), stage.label, stage.Severe ? KitColours.Bad : stage.notable ? KitColours.Caution : KitColours.Dim);
            x += StageWidth;
            if (machine.HistoryOf(state, q) is { Count: > 1 } ring)
                PhobosWidgets.Sparkline(new Rect(x, y + 3f, GraphWidth, RowHeight - 6f), ring, quantity.min, Mathf.Max(quantity.max, quantity.min + 1e-3f), KitColours.Quiet);
            if (quantity.description is { Length: > 0 } words) TooltipHandler.TipRegion(rect, words);
            y += RowHeight;
        }
        if (row == 0) y += KitText.Quiet(new Rect(0f, y, width, RowHeight), "PhobosFramework_MachineNothingShown".Translate());
        // What its fitted upgrades move in this system (Framework 0.795.0): the readings above already follow them; this says why.
        if (machine.Upgrades is { } upgrades)
        {
            foreach ((string label, float factor) in upgrades.MovedParameters(state.Spec.defName))
            {
                string words = "PhobosFramework_MachineUpgradeMoves".Translate(label.CapitalizeFirst().Named("WHAT"), factor.ToStringPercent().Named("SHARE")).Resolve();
                y += KitText.Quiet(new Rect(6f, y, width - 6f, RowHeight), words);
            }
        }
        return y + 8f;
    }

    static float PartsCard(CompPhobosMachine machine, IMachinePartKit kit, float width, float y)
    {
        y = KitRows.SectionBar(y, width, null, "PhobosFramework_MachineParts".Translate(), machine.Parts.Count.ToString(), 130f);
        if (Widgets.ButtonText(new Rect(width - 128f, y - KitRows.SectionHeight - 2f, 124f, KitRows.SectionHeight - 4f), "PhobosFramework_MachinePartsOpen".Translate()))
            KitWindow.Open(new Dialog_PhobosMachineParts(machine));
        IReadOnlyList<MachinePart> parts = machine.Parts;
        for (int i = 0; i < parts.Count; i++)
        {
            MachinePart part = parts[i];
            var rect = new Rect(0f, y, width, RowHeight);
            KitRows.Row(rect, i);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft))
            {
                Widgets.Label(new Rect(6f, y, width * 0.45f, RowHeight), part.Label.CapitalizeFirst());
                Widgets.Label(new Rect(width * 0.45f, y, width * 0.25f, RowHeight), kit.RoleLabel(part.role));
                Widgets.Label(new Rect(width * 0.7f, y, width * 0.3f - 6f, RowHeight),
                    "PhobosFramework_MachinePartWear".Translate(part.wear.ToStringPercent().Named("WEAR"), part.working.ToStringPercent().Named("WORKING")));
            }
            y += RowHeight;
        }
        if (parts.Count == 0) y += KitText.Quiet(new Rect(0f, y, width, RowHeight), "PhobosFramework_MachinePartsEmpty".Translate());
        foreach (MachinePartOrder order in machine.PartOrders)
        {
            string words = order.fit != null
                ? "PhobosFramework_MachineOrderFit".Translate(order.fit.label.Named("PART")).Resolve()
                : "PhobosFramework_MachineOrderTakeOut".Translate((order.takeOut?.label ?? "").Named("PART")).Resolve();
            y += KitText.Quiet(new Rect(6f, y, width - 6f, RowHeight), words);
        }
        return y + 8f;
    }

    static float LogCard(CompPhobosMachine machine, float width, float y)
    {
        List<MachineLine> lines = machine.Log.lines;
        if (lines.Count == 0) return y;
        y = KitRows.SectionBar(y, width, null, "PhobosPlant_Log".Translate());
        int now = Find.TickManager.TicksGame;
        int shown = 0;
        for (int i = lines.Count - 1; i >= 0 && shown < LogShown; i--, shown++)
        {
            MachineLine line = lines[i];
            string ago = "PhobosPlant_LogAgo".Translate((now - line.Tick).ToStringTicksToPeriod().Named("TIME")).Resolve();
            string words = MachineLogWords.Of(machine, line) + " " + ago;
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
            {
                float h = Text.CalcHeight(words, width - 6f);
                Widgets.Label(new Rect(6f, y, width - 6f, h), words);
                y += h;
            }
        }
        return y + 8f;
    }
}

/// <summary>What a line of a building machine's log says (Framework 0.631.0): words only, from its Defs and the language files.</summary>
public static class MachineLogWords
{
    public static string Of(CompPhobosMachine machine, MachineLine line)
    {
        switch (line.stage)
        {
            case MachineLine.FittedStage:
                return "PhobosFramework_MachineLogFitted".Translate(PartLabel(line.system).Named("PART")).Resolve();
            case MachineLine.TakenOutStage:
                return "PhobosFramework_MachineLogTakenOut".Translate(PartLabel(line.system).Named("PART")).Resolve();
            case MachineLine.ShedStage:
                return "PhobosFramework_MachineLogShed".Translate().Resolve();
            case MachineLine.BackStage:
                return "PhobosFramework_MachineLogBack".Translate().Resolve();
        }
        QuantitySpec? quantity = null;
        foreach (MachineSystemState state in machine.States)
        {
            if (state.Spec.defName != line.system) continue;
            int index = state.Spec.QuantityIndex(line.quantity);
            if (index >= 0) quantity = state.Spec.quantities[index];
        }
        string reading = quantity == null ? line.quantity : (quantity.detailLabel ?? quantity.label).CapitalizeFirst();
        if (line.stage == MachineLine.ServicedStage) return "PhobosFramework_MachineLogServiced".Translate(reading.Named("READING")).Resolve();
        if (quantity != null && line.stage >= 0 && line.stage < quantity.stages.Count)
            return "PhobosFramework_MachineLogStage".Translate(reading.Named("READING"), quantity.stages[line.stage].label.Named("STAGE")).Resolve();
        return "PhobosFramework_MachineLogNormal".Translate(reading.Named("READING")).Resolve();
    }

    static string PartLabel(string defName) => DefDatabase<ThingDef>.GetNamedSilentFail(defName)?.label ?? defName;
}

/// <summary>Gives every building of ours on the machine model its tab (MS11), so no Def has to list it (Framework 0.631.0).</summary>
[StaticConstructorOnStartup]
public static class MachineTabs
{
    static MachineTabs()
    {
        int added = 0;
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.GetCompProperties<CompProperties_PhobosMachine>() == null) continue;
            def.inspectorTabs ??= new List<System.Type>();
            if (def.inspectorTabs.Contains(typeof(ITab_PhobosMachine))) continue;
            def.inspectorTabs.Add(typeof(ITab_PhobosMachine));
            def.inspectorTabsResolved ??= new List<InspectTabBase>();
            def.inspectorTabsResolved.Add(InspectTabManager.GetSharedInstance(typeof(ITab_PhobosMachine)));
            added++;
        }
        if (added > 0) FrameworkMod.Logger.Debug("machine tab given to " + added + " kinds of building");
    }
}
