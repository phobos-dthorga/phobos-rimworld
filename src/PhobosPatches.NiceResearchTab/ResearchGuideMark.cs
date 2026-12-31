using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Guide;
using UnityEngine;
using Verse;

namespace Phobos.NiceResearchTabPatches;

/// <summary>
/// The D'thorga Guide's "?" on the project chosen in Nice Research Tab, for one the guide has a page for (Patches 0.73.0): that window stands in
/// for the game's own, where D'thorga Framework draws the same mark. It is drawn at the right of the row that names the project's mod, whose words
/// the window cuts short of the edge. Every part of the mod is found by name; where one has changed, no mark is drawn and the load line says so.
/// </summary>
[HarmonyPatch]
public static class ResearchGuideMark
{
    public const string Feature = "the guide's mark on a chosen research project";

    /// <summary>The height of the header's last row, which names the project's mod, and its margin (ProjectHeader.Draw).</summary>
    const float RowHeight = 26f;
    const float Margin = 4f;

    static readonly MethodInfo? Draw = AccessTools.Method("NiceResearchTab.ProjectHeader:Draw");
    static readonly MethodInfo? Inside = AccessTools.PropertyGetter("NiceResearchTab.ProjectHeader:InnerRect");
    static readonly FieldInfo? Project = AccessTools.Field("NiceResearchTab.ResearchNode:Project");

    /// <summary>Whether every part of the mod it needs was found.</summary>
    public static bool Found => Draw != null && Inside != null && Project != null;

    static bool Prepare() => Found;

    static MethodBase? TargetMethod() => AccessTools.Method("NiceResearchTab.ProjectHeader:Draw");

    static void Postfix(object __instance, object? ___Node)
    {
        if (___Node == null || Project!.GetValue(___Node) is not ResearchProjectDef { IsHidden: false } project) return;
        if (ModGuide.PlaceOf(project) == null) return;
        var inside = (Rect)Inside!.Invoke(__instance, null)!;
        GuideMark.ForDef(project, new Rect(inside.x, inside.yMax - RowHeight - Margin + (RowHeight - GuideMark.Size) / 2f, inside.width - Margin,
            GuideMark.Size), "nice-research-tab");
    }
}
