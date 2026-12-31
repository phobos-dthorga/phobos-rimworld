using Phobos.Framework.Kit;
using UnityEngine;
using RimWorld;
using System;
using System.Collections.Generic;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// One per-pawn choice a Phobos mod offers the player, drawn by <see cref="CompPhobosPatient"/> as a gizmo with a menu. The
/// key is saved on the pawn and never changes; the labels are translation keys. The default comes from the mod's settings,
/// usually by the pawn's group, so a pawn with no saved choice follows the settings as they stand.
/// </summary>
public sealed class PatientPreference
{
    /// <summary>The saved key, prefixed with the mod's, stable for ever.</summary>
    public readonly string Key;
    /// <summary>The gizmo's label, with the current choice's label as {CHOICE}.</summary>
    public readonly string LabelKey;
    /// <summary>The gizmo's description.</summary>
    public readonly string DescKey;
    /// <summary>One label key per choice, in menu order; the saved value is the index.</summary>
    public readonly IReadOnlyList<string> OptionKeys;
    /// <summary>The choice a pawn with none saved follows.</summary>
    public readonly Func<Pawn, int> DefaultFor;
    /// <summary>Whether the gizmo shows for this pawn at all; null for every patient the doctors look after.</summary>
    public readonly Func<Pawn, bool>? Applies;
    /// <summary>
    /// Whether the menu begins with "as their group", which clears the person's own answer (Framework 0.1030.0), so a press can be taken
    /// back. Switch it off for a choice whose first option already says so.
    /// </summary>
    public bool OffersGroupAnswer { get; init; } = true;
    /// <summary>A texture path for the gizmo; null or missing gives the game's industrial medicine icon.</summary>
    public readonly string? IconPath;

    public PatientPreference(string key, string labelKey, string descKey, IReadOnlyList<string> optionKeys, Func<Pawn, int> defaultFor,
        Func<Pawn, bool>? applies = null, string? iconPath = null)
    {
        IconPath = iconPath;
        Key = key;
        LabelKey = labelKey;
        DescKey = descKey;
        OptionKeys = optionKeys;
        DefaultFor = defaultFor;
        Applies = applies;
    }
}

/// <summary>
/// The registry: mods add their preferences and inspect lines at startup, the comp draws them. The icon and menu of a choice live here
/// so every place that offers it (the pawn's button, D'thorga Medical's health-tab button) draws the same thing.
/// </summary>
public static class PatientPreferences
{
    static Texture2D? defaultIcon;
    /// <summary>The game's industrial medicine icon, as on its medical care menu. The game has no texture of its own for "normal care".</summary>
    static Texture2D DefaultIcon => defaultIcon ??= KitIcons.Or(ThingDefOf.MedicineIndustrial?.uiIcon);
    static readonly Dictionary<string, Texture2D> icons = new();

    /// <summary>A preference's own icon when it names one that exists, else the default.</summary>
    public static Texture2D IconFor(PatientPreference preference)
    {
        if (string.IsNullOrEmpty(preference.IconPath)) return DefaultIcon;
        if (!icons.TryGetValue(preference.IconPath!, out Texture2D? icon))
        {
            icon = ContentFinder<Texture2D>.Get(preference.IconPath, false) ?? DefaultIcon;
            icons[preference.IconPath!] = icon;
        }
        return icon;
    }

    /// <summary>The choices as a menu; picking one saves it on the pawn's patient comp.</summary>
    public static List<FloatMenuOption> MenuFor(Pawn pawn, PatientPreference preference) => MenuFor(new[] { pawn }, preference);

    /// <summary>The choices as a menu that sets everybody named (Framework 0.1030.0). It opens with "as their group", which takes back a
    /// person's own answer: without it, one press left them out of their group's setting for good.</summary>
    public static List<FloatMenuOption> MenuFor(IReadOnlyList<Pawn> people, PatientPreference preference)
    {
        var options = new List<FloatMenuOption>();
        if (preference.OffersGroupAnswer)
        {
            int first = DefaultChoice(people[0], preference);
            bool same = true;
            for (int i = 1; i < people.Count && same; i++) same = DefaultChoice(people[i], preference) == first;
            options.Add(new FloatMenuOption(same
                ? "PhobosFramework_CareChoiceAsGroupNow".Translate(preference.OptionKeys[first].Translate().Named("CHOICE"))
                : "PhobosFramework_CareChoiceAsGroup".Translate(), () => SetAll(people, preference, null)));
        }
        for (int i = 0; i < preference.OptionKeys.Count; i++)
        {
            int index = i;
            options.Add(new FloatMenuOption(preference.OptionKeys[i].Translate(), () => SetAll(people, preference, index)));
        }
        return options;
    }

    static readonly List<PatientPreference> offered = new();

    /// <summary>The choices this person has now, in the order they were registered. The list is used again by the next call.</summary>
    public static List<PatientPreference> OfferedTo(Pawn pawn)
    {
        offered.Clear();
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Applies == null || all[i].Applies!(pawn)) offered.Add(all[i]);
        }
        return offered;
    }

    /// <summary>The menu as a window, with how many people it sets as its title when there are several.</summary>
    public static FloatMenu MenuWindow(IReadOnlyList<Pawn> people, PatientPreference preference) => people.Count > 1
        ? new FloatMenu(MenuFor(people, preference), "PhobosFramework_CareChoiceSetsAll".Translate(people.Count.Named("COUNT")))
        : new FloatMenu(MenuFor(people, preference));

    static void SetAll(IReadOnlyList<Pawn> people, PatientPreference preference, int? choice)
    {
        for (int i = 0; i < people.Count; i++) people[i].TryGetComp<CompPhobosPatient>()?.SetChoice(preference.Key, choice);
    }

    /// <summary>The choice's label with the pawn's current option, as on the pawn's button.</summary>
    public static string LabelFor(Pawn pawn, PatientPreference preference) =>
        preference.LabelKey.Translate(preference.OptionKeys[Choice(pawn, preference)].Translate().Named("CHOICE"));

    static readonly List<PatientPreference> all = new();
    static readonly List<Func<Pawn, string?>> inspectLines = new();

    public static IReadOnlyList<PatientPreference> All => all;
    public static IReadOnlyList<Func<Pawn, string?>> InspectLines => inspectLines;

    public static void Register(PatientPreference preference)
    {
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Key == preference.Key)
            {
                all[i] = preference;
                return;
            }
        }
        all.Add(preference);
    }

    /// <summary>A line for the pawn's inspect pane, or null for nothing; keep it short and in the game's words.</summary>
    public static void RegisterInspectLine(Func<Pawn, string?> provider) => inspectLines.Add(provider);

    public static PatientPreference? Find(string key)
    {
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Key == key) return all[i];
        }
        return null;
    }

    /// <summary>The pawn's choice for a preference: saved on the pawn, else the preference's default for them. A saved number the preference does not know
    /// (another version's answer) counts as none, never as the last answer (Framework 0.1042.0).</summary>
    public static int Choice(Pawn pawn, PatientPreference preference) =>
        pawn.TryGetComp<CompPhobosPatient>()?.SavedChoice(preference.Key) is { } saved && saved >= 0 && saved < preference.OptionKeys.Count
            ? saved : DefaultChoice(pawn, preference);

    /// <summary>What the pawn would follow with no answer of their own: their group's.</summary>
    static int DefaultChoice(Pawn pawn, PatientPreference preference) => Within(preference.DefaultFor(pawn), preference);

    static int Within(int choice, PatientPreference preference) =>
        choice < 0 ? 0 : choice >= preference.OptionKeys.Count ? preference.OptionKeys.Count - 1 : choice;
}
