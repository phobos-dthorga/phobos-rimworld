using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Debug;
using Phobos.Framework.Sounds;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using Verse;
using Verse.Sound;

namespace Phobos.VehicleSystems;

/// <summary>A player's own preset: how the switches of one kind of vehicle stood when it was saved. Kept in the mod's settings, so it is there in every game.</summary>
public sealed class SavedSwitchPreset : IExposable, IRenameable
{
    public string name = "";
    /// <summary>The kind of vehicle, by Def name.</summary>
    public string kind = "";
    /// <summary>One line a switch, as <see cref="BarRule.Write"/> gives it.</summary>
    public List<string> switches = new();

    public string RenamableLabel { get => name; set => name = value; }
    public string BaseLabel => name;
    public string InspectLabel => name;

    public void ExposeData()
    {
        Scribe_Values.Look(ref name, "PhobosName", "");
        Scribe_Values.Look(ref kind, "PhobosKind", "");
        Scribe_Collections.Look(ref switches, "PhobosSwitches", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        name ??= "";
        kind ??= "";
        switches ??= new List<string>();
    }
}

/// <summary>
/// The presets of a vehicle's switches (the owner's card gb-presets, 31 Dec 2026: "Yes, and I can save my own"): a few of ours, and those the player
/// saves for a kind of vehicle. A preset presses the switches that differ, each by its own order, so a refusal still holds. Jobs asked for are left alone.
/// </summary>
public static class SwitchPresets
{
    static List<SavedSwitchPreset> Saved => VehicleSystemsMod.Settings.barPresets;

    static IEnumerable<SavedSwitchPreset> For(ThingDef? kind) => kind == null ? Enumerable.Empty<SavedSwitchPreset>() : Saved.Where(p => p.kind == kind.defName);

    /// <summary>The presets as a menu: ours, the player's for this kind, then saving, renaming and forgetting.</summary>
    public static List<FloatMenuOption> Options(List<BarEntry> entries, ThingDef? kind)
    {
        var options = new List<FloatMenuOption>();
        foreach (PhobosSwitchPresetDef def in DefDatabase<PhobosSwitchPresetDef>.AllDefsListForReading.OrderBy(static d => d.order))
        {
            options.Add(new FloatMenuOption(def.LabelCap, () => Apply(def.label, def.defName, entries, id => BarRule.Wanted(id, def.on, def.off, def.keep, def.restOff)))
            {
                tooltip = new TipSignal(def.description),
            });
        }
        List<SavedSwitchPreset> own = For(kind).ToList();
        foreach (SavedSwitchPreset preset in own) options.Add(new FloatMenuOption(preset.name, () => Apply(preset, entries)));
        options.Add(kind == null
            ? new FloatMenuOption("PhobosPreset_Save".Translate() + ": " + "PhobosPreset_OneKind".Translate(), null)
            : new FloatMenuOption("PhobosPreset_Save".Translate(), () => Save(entries, kind)));
        if (own.Count == 0) return options;
        options.Add(new FloatMenuOption("PhobosPreset_Rename".Translate(), () => Pick(own, static p => Find.WindowStack.Add(new Dialog_PhobosNamePreset(p, isNew: false)))));
        options.Add(new FloatMenuOption("PhobosPreset_Forget".Translate(), () => Pick(own, AskForget)));
        return options;
    }

    static void Pick(List<SavedSwitchPreset> own, System.Action<SavedSwitchPreset> chosen) =>
        Find.WindowStack.Add(new FloatMenu(own.Select(p => new FloatMenuOption(p.name, () => chosen(p))).ToList()));

    static void Save(List<BarEntry> entries, ThingDef kind)
    {
        var preset = new SavedSwitchPreset { kind = kind.defName, name = "PhobosPreset_NewName".Translate((For(kind).Count() + 1).Named("NUMBER")).Resolve() };
        foreach (BarEntry entry in entries)
        {
            if (!entry.Request && entry.Toggle != null) preset.switches.Add(BarRule.Write(entry.Id, entry.On));
        }
        Find.WindowStack.Add(new Dialog_PhobosNamePreset(preset, isNew: true));
    }

    /// <summary>Whether another preset of the same kind of vehicle has this name.</summary>
    internal static bool Taken(SavedSwitchPreset preset, string name) => Saved.Any(p => p != preset && p.kind == preset.kind && p.name.EqualsIgnoreCase(name));

    internal static void Keep(SavedSwitchPreset preset, bool isNew)
    {
        if (isNew) Saved.Add(preset);
        CommandBar.Save();
        if (!isNew) return;
        Messages.Message("PhobosPreset_Saved".Translate(preset.name.Named("PRESET"), preset.switches.Count.Named("COUNT")), MessageTypeDefOf.SilentInput, historical: false);
        Seen.Note("vehicles.bar.preset-saved", null, preset.name, null, new Dictionary<string, double> { ["switches"] = preset.switches.Count }.ToList());
    }

    static void AskForget(SavedSwitchPreset preset) => Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
        "PhobosPreset_ForgetConfirm".Translate(preset.name.Named("PRESET")), () =>
        {
            Saved.Remove(preset);
            CommandBar.Save();
        }, destructive: true));

    static void Apply(SavedSwitchPreset preset, List<BarEntry> entries)
    {
        var wanted = new Dictionary<string, bool>();
        foreach (string line in preset.switches)
        {
            if (BarRule.TryRead(line, out string id, out bool on)) wanted[id] = on;
        }
        Apply(preset.name, "own", entries, id => wanted.TryGetValue(id, out bool on) ? on : null);
    }

    /// <summary>Presses every switch that is not as the preset wants it, on every vehicle, and says how many it changed and how many it could not.</summary>
    static void Apply(string label, string variant, List<BarEntry> entries, System.Func<string, bool?> wants)
    {
        int changed = 0, refused = 0;
        foreach (BarEntry entry in entries)
        {
            if (entry.Request || wants(entry.Id) is not { } on) continue;
            foreach (Gizmo gizmo in entry.Gizmos)
            {
                if (gizmo is not Command_Toggle toggle || toggle.isActive() == on) continue;
                if (toggle.Disabled) refused++;
                else
                {
                    toggle.toggleAction();
                    changed++;
                }
            }
        }
        if (changed > 0) PhobosSoundDefOf.PhobosFramework_SwitchOn.PlayOneShotOnCamera();
        NamedArgument preset = label.CapitalizeFirst().Named("PRESET");
        string text = changed == 0 && refused == 0 ? "PhobosPreset_Nothing".Translate(preset).Resolve() : "PhobosPreset_Applied".Translate(preset, changed.Named("COUNT")).Resolve();
        if (refused > 0) text += " " + "PhobosPreset_Refused".Translate(refused.Named("COUNT")).Resolve();
        Messages.Message(text, refused > 0 ? MessageTypeDefOf.CautionInput : MessageTypeDefOf.SilentInput, historical: false);
        VehicleSwitches.Changed();
        if (Seen.On) Seen.Note("vehicles.bar.preset-applied", Find.Selector?.SingleSelectedThing, label, variant,
            new Dictionary<string, double> { ["changed"] = changed, ["refused"] = refused }.ToList());
    }
}

/// <summary>The game's own naming window, for a preset. A new one is kept only once it has a name.</summary>
public sealed class Dialog_PhobosNamePreset : Dialog_Rename<SavedSwitchPreset>
{
    readonly bool isNew;

    public Dialog_PhobosNamePreset(SavedSwitchPreset preset, bool isNew) : base(preset) => this.isNew = isNew;

    protected override AcceptanceReport NameIsValid(string name)
    {
        AcceptanceReport basic = base.NameIsValid(name);
        if (!basic.Accepted) return basic;
        return SwitchPresets.Taken(renaming, name) ? "PhobosPreset_NameTaken".Translate() : AcceptanceReport.WasAccepted;
    }

    protected override void OnRenamed(string name) => SwitchPresets.Keep(renaming, isNew);
}
