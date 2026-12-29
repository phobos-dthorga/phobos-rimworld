using System.Collections.Generic;
using Phobos.Framework.Debug;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Machines;

/// <summary>
/// A tab for every machine of ours (Framework 0.631.0, drawn afresh in 0.910.0; docs/development/machine-systems.md, MS11, the owner's answer of
/// 12 Dec 2026: "a tab for every machine, the painted cutaway where bought"). At the top, how it stands: its picture, one sentence, and its most
/// telling readings as dials. Then its parts, those of a kind together, with the button to change them; a card for each system, with each shown
/// reading, its stage in words and its last two days as a graph; and its log. Presentation only: the one button that does something opens the
/// parts window, whose buttons call the comp.
/// </summary>
public class ITab_PhobosMachine : KitTab
{
    // ---- Its measures [A] ----
    const float RowHeight = 26f, GraphWidth = 118f, ValueWidth = 88f, MostStageWidth = 130f, PartHeight = 38f, PartsButtonWidth = 124f;
    const float StageWidth = 112f, HeroHeight = 126f, MostDialWidth = 114f, LogTimeWidth = 104f;
    const int LogShown = 8, MostDials = 4;
    /// <summary>How often the dials are read again, frames [A: twice a second; a machine looks at itself far less often].</summary>
    const int DialFrames = 30;

    readonly KitScroll scroll = new();
    readonly KitEase ease = new();
    readonly List<KitDial> dials = new();
    /// <summary>What each dial is eased under: two systems may have a reading of the same name.</summary>
    readonly List<string> dialKeys = new();
    readonly List<PartKind> kinds = new();
    int shownThing = -1, dialsRead = -9999;
    /// <summary>Whether its kit says the parts in it now will not do: then what it waits for is a refusal, not a wait.</summary>
    bool partsRefuse;
    /// <summary>Fitted parts too worn to give their whole.</summary>
    int partsNotWhole;

    /// <summary>The fitted parts of one kind and role, taken together.</summary>
    struct PartKind
    {
        public ThingDef Def;
        public string Role;
        public int Count, NotWhole;
        public float MostWear, LeastWorking;
    }

    public ITab_PhobosMachine() => labelKey = "PhobosFramework_MachineTab";

    protected override float Width => 580f;
    protected override float WantedHeight => 640f;

    // Framework 0.795.0: not for a machine with nothing to show now (a station with no standby battery fitted).
    public override bool IsVisible => SelThing is ThingWithComps { Faction.IsPlayer: true } thing && thing.GetComp<CompPhobosMachine>() is { AnythingShown: true };

    protected override void DrawTab(Rect area)
    {
        if (SelThing is not ThingWithComps thing || thing.GetComp<CompPhobosMachine>() is not { } machine) return;
        if (Seen.Wants("machines.tab", thing)) Seen.Note("machines.tab", thing, thing.def.defName);
        // The game keeps one tab for every machine: another one starts at the top, with dials of its own.
        if (shownThing != thing.thingIDNumber)
        {
            shownThing = thing.thingIDNumber;
            dialsRead = -9999;
            ease.Clear();
            scroll.ToTop();
        }
        Rect body = KitText.Title(area, thing.LabelCap, KitText.CloseXRoom);
        Rect view = scroll.Begin(body);
        float y = Hero(machine, view.width);
        // Its parts before its readings: the button that changes them is what the tab is most often opened for.
        if (machine.PartKit is { } kit) y = PartsCard(machine, kit, view.width, y);
        IReadOnlyList<MachineSystemState> states = machine.States;
        for (int s = 0; s < states.Count; s++)
        {
            if (machine.Shown(s)) y = SystemCard(machine, states[s], view.width, y);
        }
        y = LogCard(machine, view.width, y);
        scroll.End(y);
    }

    // ---- How it stands ----

    float Hero(CompPhobosMachine machine, float width)
    {
        if (Time.frameCount - dialsRead >= DialFrames) ReadDials(machine);
        (KitLampState state, string words) = Standing(machine);
        float banner = KitBanner.HeightOf(words, width);
        KitBanner.Draw(new Rect(0f, 0f, width, banner), state, words);
        float y = banner + 6f;

        // With no dial to stand beside it, the picture has the whole width.
        int count = dials.Count;
        (Texture picture, Color tint) = MachineDials.PictureOf(machine);
        KitStage.Picture(new Rect(0f, y, count == 0 ? width : StageWidth, HeroHeight), picture, tint, KitLamps.ColourOf(state));
        if (count > 0)
        {
            var board = new Rect(StageWidth + 6f, y, width - StageWidth - 6f, HeroHeight);
            KitStage.Board(board);
            float place = (board.width - 8f) / count, wide = Mathf.Min(MostDialWidth, place - 2f), tall = KitDials.HeightFor(wide);
            for (int i = 0; i < count; i++)
            {
                var at = new Rect(board.x + 4f + place * i + (place - wide) / 2f, board.y + (board.height - tall) / 2f, wide, tall);
                KitDials.Draw(at, dials[i], ease.To(dialKeys[i], dials[i].Share));
            }
        }
        return y + HeroHeight + 10f;
    }

    void ReadDials(CompPhobosMachine machine)
    {
        dialsRead = Time.frameCount;
        dials.Clear();
        for (int s = 0; s < machine.States.Count && dials.Count < MostDials; s++)
        {
            if (machine.Shown(s)) machine.States[s].Spec.Worker.Dials(machine.ContextOf(s), dials);
        }
        if (dials.Count > MostDials) dials.RemoveRange(MostDials, dials.Count - MostDials);
        dialKeys.Clear();
        for (int i = 0; i < dials.Count; i++) dialKeys.Add(i + dials[i].Label);
        partsRefuse = false;
        partsNotWhole = 0;
        if (machine.PartKit is not { } kit) return;
        var fitted = new List<ThingDef>();
        foreach (MachinePart part in machine.Parts)
        {
            if (part.def == null) continue;
            if (part.working > 0f) fitted.Add(part.def);
            if (part.working < 1f) partsNotWhole++;
        }
        partsRefuse = kit.Verdict(machine, fitted) is { State: KitLampState.Bad };
    }

    /// <summary>How the machine stands, in one sentence: what it waits for, else what holds it back, else that nothing is wrong.</summary>
    (KitLampState State, string Words) Standing(CompPhobosMachine machine)
    {
        if (machine.WaitsFor() is { } line) return (machine.Running && !machine.Stopped && !partsRefuse ? KitLampState.Waiting : KitLampState.Bad, line);
        if (!machine.SwitchedOn) return (KitLampState.NotModelled, "PhobosFramework_MachineSwitchedOff".Translate().Resolve());
        if (!machine.Running) return (KitLampState.Bad, "PhobosFramework_MachineNoPower".Translate().Resolve());
        float speed = machine.WorkSpeedFactor;
        if (speed < 0.9999f) return (KitLampState.Waiting, "PhobosFramework_MachineSlowed".Translate(speed.ToStringPercent().Named("SPEED")).Resolve());
        return partsNotWhole > 0
            ? (KitLampState.Waiting, "PhobosFramework_MachineWornParts".Translate(partsNotWhole.Named("COUNT")).Resolve())
            : (KitLampState.Good, "PhobosFramework_MachineInOrder".Translate().Resolve());
    }

    // ---- Its readings ----

    static float SystemCard(CompPhobosMachine machine, MachineSystemState state, float width, float y)
    {
        y = KitRows.SectionBar(y, width, null, state.Spec.LabelCap);
        // Seen in play (row 2902, Framework 0.831.0): a system's card, by its Def, so a Chemistry works' readings card is told from a chipper's blades.
        if (Seen.Wants("machines.tab-system", machine.parent, state.Spec.defName)) Seen.Note("machines.tab-system", machine.parent, state.Spec.defName, state.Spec.defName);
        int row = 0;
        for (int q = 0; q < state.values.Length; q++)
        {
            QuantitySpec quantity = state.Spec.quantities[q];
            if (quantity.hidden) continue;
            var rect = new Rect(0f, y, width, RowHeight);
            KitRows.Row(rect, row++);
            StageSpec? stage = state.CurrentStage(q) is { label.Length: > 0 } named ? named : null;
            Color colour = stage == null ? KitColours.Quiet : stage.Severe ? KitColours.Bad : stage.notable ? KitColours.Caution : KitColours.Quiet;

            // From the right: the graph, the stage where it has one, the figure; the name has all that is left.
            float right = width - GraphWidth - 4f;
            if (machine.HistoryOf(state, q) is { Count: > 1 } ring)
            {
                // A share or a switch is read against its whole; any other figure against its own last two days, or a kilowatt would lie flat.
                (float min, float max) = quantity.unit is QuantityUnit.Fraction or QuantityUnit.OnOff
                    ? (quantity.min, Mathf.Max(quantity.max, quantity.min + 1e-3f)) : TraceRule.SpanOf(ring);
                KitTrace.Draw(new Rect(right, y + 3f, GraphWidth, RowHeight - 6f), ring, min, max, colour);
            }
            right -= 8f;
            if (stage != null)
            {
                float pill;
                using (new TextBlock(GameFont.Tiny)) pill = Mathf.Min(MostStageWidth, Text.CalcSize(stage.label).x + 12f);
                right -= pill;
                KitRows.Pill(new Rect(right, y + 4f, pill, RowHeight - 8f), stage.label, stage.Severe || stage.notable ? colour : KitColours.Dim);
                right -= 6f;
            }
            string words = machine.ReadingWords(state, q);
            float value;
            using (new TextBlock(GameFont.Small)) value = Mathf.Max(stage != null ? 0f : ValueWidth, Text.CalcSize("<b>" + words + "</b>").x + 2f);
            KitText.Cut(new Rect(right - value, y, value, RowHeight), words, GameFont.Small, stage is { Severe: true } or { notable: true } ? colour : Color.white, TextAnchor.MiddleRight, bold: true);
            KitText.Cut(new Rect(8f, y, right - value - 14f, RowHeight), (quantity.detailLabel ?? quantity.label).CapitalizeFirst(), GameFont.Small, KitColours.Quiet);
            if (quantity.description is { Length: > 0 } tip) TooltipHandler.TipRegion(rect, tip);
            y += RowHeight;
        }
        if (row == 0) y += KitText.Quiet(new Rect(0f, y, width, RowHeight), "PhobosFramework_MachineNothingShown".Translate());
        // What its fitted upgrades move in this system (Framework 0.795.0): the readings above already follow them; this says why.
        if (machine.Upgrades is { } upgrades)
        {
            foreach ((string label, float factor) in upgrades.MovedParameters(state.Spec.defName))
            {
                string words = "PhobosFramework_MachineUpgradeMoves".Translate(label.CapitalizeFirst().Named("WHAT"), factor.ToStringPercent().Named("SHARE")).Resolve();
                y += KitText.Quiet(new Rect(8f, y, width - 8f, RowHeight), words);
            }
        }
        return y + 8f;
    }

    // ---- Its parts ----

    float PartsCard(CompPhobosMachine machine, IMachinePartKit kit, float width, float y)
    {
        IReadOnlyList<MachinePart> parts = machine.Parts;
        y = KitRows.SectionBar(new Rect(0f, y, width - PartsButtonWidth - 6f, 0f), null, "PhobosFramework_MachineParts".Translate(), parts.Count + " / " + machine.SlotCount);
        if (Widgets.ButtonText(new Rect(width - PartsButtonWidth, y - KitRows.SectionHeight - 4f, PartsButtonWidth, KitRows.SectionHeight), "PhobosFramework_MachinePartsOpen".Translate()))
            KitWindow.Open(new Dialog_PhobosMachineParts(machine));
        Gather(parts);
        for (int i = 0; i < kinds.Count; i++)
        {
            PartKind kind = kinds[i];
            var rect = new Rect(0f, y, width, PartHeight);
            KitRows.Row(rect, i);
            GUI.color = kind.Def.uiIconColor;
            GUI.DrawTexture(new Rect(6f, y + 2f, PartHeight - 4f, PartHeight - 4f), KitIcons.Or(kind.Def.uiIcon), ScaleMode.ScaleToFit);
            GUI.color = Color.white;
            const float wearWidth = 180f;
            float x = PartHeight + 12f, wide = width - x - wearWidth - 14f;
            string name = kind.Count > 1 ? kind.Def.LabelCap.Resolve() + " x" + kind.Count : kind.Def.LabelCap.Resolve();
            KitText.Cut(new Rect(x, y + 1f, wide, 20f), name, tip: false);
            KitText.Cut(new Rect(x, y + 19f, wide, 17f), kit.RoleLabel(kind.Role).CapitalizeFirst(), GameFont.Tiny, KitColours.Quiet, tip: false);

            // How worn the most worn of them is, and any that no longer gives its whole, in words over a bar of the life it has left.
            Color colour = kind.LeastWorking <= 0f ? KitColours.Bad : kind.NotWhole > 0 ? KitColours.Caution : KitColours.Good;
            string wear = kind.NotWhole > 0
                ? "PhobosFramework_MachinePartsNotWhole".Translate(kind.NotWhole.Named("COUNT"), kind.LeastWorking.ToStringPercent().Named("WORKING")).Resolve()
                : (kind.Count > 1 ? "PhobosFramework_MachinePartsMostWorn".Translate(kind.MostWear.ToStringPercent().Named("WEAR"))
                    : "PhobosFramework_MachinePartWorn".Translate(kind.MostWear.ToStringPercent().Named("WEAR"))).Resolve();
            var at = new Rect(width - wearWidth - 6f, y + 5f, wearWidth, 18f);
            KitText.Cut(at, wear, GameFont.Tiny, kind.NotWhole > 0 ? colour : KitColours.Quiet, TextAnchor.MiddleRight);
            KitRows.ThinBar(new Rect(at.x, y + PartHeight - 11f, wearWidth, 4f), 1f - Mathf.Clamp01(kind.MostWear), colour);
            if (Mouse.IsOver(rect)) TooltipHandler.TipRegion(rect, "<b>" + name + "</b>\n" + kit.Adds(kind.Def) + "\n\n" + kind.Def.description);
            y += PartHeight;
        }
        if (parts.Count == 0) y += KitText.Quiet(new Rect(8f, y, width - 8f, RowHeight), "PhobosFramework_MachinePartsEmpty".Translate());
        foreach (MachinePartOrder order in machine.PartOrders)
        {
            string words = order.fit != null
                ? "PhobosFramework_MachineOrderFit".Translate(order.fit.label.Named("PART")).Resolve()
                : "PhobosFramework_MachineOrderTakeOut".Translate((order.takeOut?.label ?? "").Named("PART")).Resolve();
            KitText.Cut(new Rect(8f, y, width - 8f, 22f), words, GameFont.Small, KitColours.Planned);
            y += 22f;
        }
        return y + 8f;
    }

    /// <summary>The parts by kind and role, in the order the first of each went in.</summary>
    void Gather(IReadOnlyList<MachinePart> parts)
    {
        kinds.Clear();
        for (int i = 0; i < parts.Count; i++)
        {
            MachinePart part = parts[i];
            if (part.def == null) continue;
            int at = kinds.FindIndex(kind => kind.Def == part.def && kind.Role == part.role);
            PartKind had = at >= 0 ? kinds[at] : new PartKind { Def = part.def, Role = part.role, LeastWorking = 1f };
            had.Count++;
            if (part.working < 1f) had.NotWhole++;
            had.MostWear = Mathf.Max(had.MostWear, part.wear);
            had.LeastWorking = Mathf.Min(had.LeastWorking, part.working);
            if (at >= 0) kinds[at] = had;
            else kinds.Add(had);
        }
    }

    // ---- What has happened to it ----

    static float LogCard(CompPhobosMachine machine, float width, float y)
    {
        List<MachineLine> lines = machine.Log.lines;
        if (lines.Count == 0) return y;
        y = KitRows.SectionBar(y, width, null, "PhobosPlant_Log".Translate());
        int now = Find.TickManager.TicksGame;
        int shown = 0;
        for (int i = lines.Count - 1; i >= 0 && shown < LogShown; i--)
        {
            MachineLine line = lines[i];
            // Framework 0.812.0 (slice 4): the building's one log, a works' lines in it too, each said by the machine that wrote it.
            if (MachineLogWords.Of(machine.parent, line) is not { } said) continue;
            float wide = width - LogTimeWidth - 22f, tall;
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
            {
                tall = Mathf.Max(22f, Text.CalcHeight(said, wide));
                KitRows.Row(new Rect(0f, y, width, tall + 2f), shown);
                Widgets.Label(new Rect(8f, y + 1f, wide, tall), said);
            }
            string ago = "PhobosFramework_MachineLogAgo".Translate((now - line.Tick).ToStringTicksToPeriod().Named("TIME")).Resolve();
            KitText.Cut(new Rect(width - LogTimeWidth - 6f, y + 1f, LogTimeWidth, 20f), ago, GameFont.Tiny, KitColours.Quiet, TextAnchor.MiddleRight);
            y += tall + 2f;
            shown++;
        }
        return y + 8f;
    }
}

/// <summary>Gives every building of ours on the machine model its tab (MS11), so no Def has to list it (Framework 0.631.0).</summary>
[StaticConstructorOnStartup]
public static class MachineTabs
{
    static MachineTabs()
    {
        // Framework 0.831.0: a Chemistry works' readings join the model first, so each works gets its machine comp, and with it this tab. The works are the
        // plants part's (0.958.0), which is asked through the core's own interface and is not there without a mod that makes plants.
        int works = Plants.PlantNetworks.Part?.JoinMachines() ?? 0;
        if (works > 0) FrameworkMod.Logger.Debug("readings of " + works + " kinds of works joined the machine model");
        // Framework 0.994.0 (SA11): what may trip on a hard hit aboard a ship.
        int trip = MachineTrips.Join();
        if (trip > 0) FrameworkMod.Logger.Debug(trip + " kinds of works and generator may trip aboard a ship");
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
