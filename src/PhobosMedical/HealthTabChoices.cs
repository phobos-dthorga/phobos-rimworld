using System.Collections.Generic;
using HarmonyLib;
using Phobos.Framework.Health;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Medical;

/// <summary>
/// The per-person care choices (D'thorga Framework's PatientPreferences) on the health tab, right beside the game's medicine setting
/// (owner, 7 Nov 2026): one small button that lists them, each line opening the same menu as the pawn's own button (Medical 0.60.0; a
/// button for each choice before, and four of them lay over the words "Allow medicine").
/// The game draws the medicine row inside the private HealthCardUtility.DrawOverviewTab, with no room for a row of our own short of a
/// transpiler, so a postfix on MedicalCareUtility.MedicalCareSelectButton draws the button just left of the medicine button, only while
/// the health tab is drawing (a flag set around DrawOverviewTab, since other windows call the same button). Presentation only: picking a
/// choice goes through the framework's menu, which saves it on the pawn's patient comp.
/// </summary>
public static class HealthTabChoices
{
    const float Gap = 4f;

    [System.ThreadStatic]
    static bool drawingHealthTab;

    [HarmonyPatch(typeof(HealthCardUtility), "DrawOverviewTab")]
    public static class Patch_DrawOverviewTab
    {
        public static void Prefix() => drawingHealthTab = true;

        public static void Finalizer() => drawingHealthTab = false;
    }

    [HarmonyPatch(typeof(MedicalCareUtility), nameof(MedicalCareUtility.MedicalCareSelectButton))]
    public static class Patch_MedicalCareSelectButton
    {
        public static void Postfix(Rect rect, Pawn pawn)
        {
            if (!drawingHealthTab || pawn == null || pawn.TryGetComp<CompPhobosPatient>() == null || Patients.GroupOf(pawn) == null) return;
            List<PatientPreference> offered = PatientPreferences.OfferedTo(pawn);
            if (offered.Count == 0) return;
            float size = rect.height;
            var button = new Rect(rect.x - Gap - size, rect.y, size, size);
            if (Mouse.IsOver(button)) TooltipHandler.TipRegion(button, Tip(pawn, offered));
            if (!Widgets.ButtonImage(button.ContractedBy(1f), PatientPreferences.IconFor(offered[0]))) return;
            var lines = new List<FloatMenuOption>();
            for (int i = 0; i < offered.Count; i++)
            {
                PatientPreference preference = offered[i];
                var line = new FloatMenuOption(PatientPreferences.LabelFor(pawn, preference), () => Open(pawn, preference), PatientPreferences.IconFor(preference), Color.white);
                line.tooltip = new TipSignal(preference.DescKey.Translate());
                lines.Add(line);
            }
            // The whole colony's, for whoever came here to set somebody else as well (Medical 0.64.0).
            lines.Add(new FloatMenuOption("PhobosCare_Open".Translate(), () => Care.Window_PhobosCare.Open("health tab")));
            Find.WindowStack.Add(new FloatMenu(lines));
        }

        static void Open(Pawn pawn, PatientPreference preference) =>
            Find.WindowStack.Add(PatientPreferences.MenuWindow(new[] { pawn }, preference));

        /// <summary>What each choice stands at; with only one, what it is for as well.</summary>
        static string Tip(Pawn pawn, List<PatientPreference> offered)
        {
            if (offered.Count == 1) return PatientPreferences.LabelFor(pawn, offered[0]) + "\n\n" + offered[0].DescKey.Translate();
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < offered.Count; i++)
            {
                if (i > 0) text.Append('\n');
                text.Append(PatientPreferences.LabelFor(pawn, offered[i]));
            }
            return text.ToString();
        }
    }
}
