using System.Collections.Generic;
using System.Text;
using HarmonyLib;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// Drawings worked up from a masterwork (Radio 0.153.0; docs/development/radio-data-links.md): every measure of one fine piece, for a crafter at another of the
/// colony's homes. Whoever next makes such a piece there works from them, and they are worn out by it.
/// </summary>
public class WorkedDrawings : ThingWithComps
{
    ThingDef? piece;
    string drawnBy = "?", pieceLabel = "";
    int drawnOnMap = -1;

    /// <summary>What they are drawings of.</summary>
    public ThingDef? Piece => piece;
    /// <summary>The home they were drawn at: a crafter there has the piece itself to look at, so they help only elsewhere.</summary>
    public int DrawnOnMap => drawnOnMap;

    public static WorkedDrawings Of(Thing masterwork, Pawn drawer)
    {
        var drawings = (WorkedDrawings)ThingMaker.MakeThing(HomeDataDefOf.PhobosRadio_WorkedDrawings);
        drawings.piece = masterwork.def;
        drawings.pieceLabel = masterwork.LabelCapNoCount;
        drawings.drawnBy = drawer.LabelShort;
        drawings.drawnOnMap = drawer.Map.uniqueID;
        return drawings;
    }

    public override string LabelNoCount => piece == null ? base.LabelNoCount : "PhobosRadioHomes_DrawingsLabel".Translate(piece.label.Named("PIECE")).Resolve();

    public override string DescriptionFlavor => base.DescriptionFlavor + (piece == null ? ""
        : "\n\n" + "PhobosRadioHomes_DrawingsWords".Translate(pieceLabel.Named("PIECE"), drawnBy.Named("DRAWER")).Resolve());

    public override string GetInspectString()
    {
        var text = new StringBuilder(base.GetInspectString());
        if (piece == null || MapHeld is not { } map) return text.ToString();
        if (text.Length > 0) text.AppendLine();
        text.Append((map.uniqueID == drawnOnMap ? "PhobosRadioHomes_DrawingsHere" : "PhobosRadioHomes_DrawingsReady").Translate(piece.label.Named("PIECE")).Resolve());
        return text.ToString();
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Defs.Look(ref piece, "PhobosDrawnPiece");
        Scribe_Values.Look(ref pieceLabel, "PhobosDrawnPieceLabel", "");
        Scribe_Values.Look(ref drawnBy, "PhobosDrawnBy", "?");
        Scribe_Values.Look(ref drawnOnMap, "PhobosDrawnOnMap", -1);
    }
}

/// <summary>
/// The help worked drawings give: while a piece they show is being finished, the game's roll for its quality is made twice and the better one kept. The roll
/// itself does not say what it is for, so the two places the game makes pieces (a recipe, a building) say it first.
/// <para>Cost: a lookup of one Def's list when a piece is finished; nothing else while the colony has no drawings.</para>
/// </summary>
static class DrawingsAtWork
{
    static WorkedDrawings? drawings;
    static Pawn? maker;

    /// <summary>The drawings on a map that would help with a piece: not those drawn there.</summary>
    public static WorkedDrawings? For(Map? map, ThingDef? piece)
    {
        if (map == null || piece == null) return null;
        foreach (Thing thing in map.listerThings.ThingsOfDef(HomeDataDefOf.PhobosRadio_WorkedDrawings))
            if (thing is WorkedDrawings found && found.Piece == piece && found.DrawnOnMap != map.uniqueID && !found.IsForbidden(Faction.OfPlayer)) return found;
        return null;
    }

    public static void Begin(ThingDef? piece, Pawn? worker)
    {
        drawings = worker is { IsColonist: true, Spawned: true } ? For(worker.Map, piece) : null;
        maker = worker;
    }

    public static void End()
    {
        drawings = null;
        maker = null;
    }

    public static void Roll(Pawn pawn, SkillDef skill, ref QualityCategory quality)
    {
        if (drawings is not { Destroyed: false } used || pawn != maker || pawn.skills == null) return;
        drawings = null;
        QualityCategory second = QualityUtility.GenerateQualityCreatedByPawn(pawn.skills.GetSkill(skill).Level, inspired: false), was = quality;
        if (second > quality) quality = second;
        Messages.Message((quality > was ? "PhobosRadioHomes_DrawingsHelped" : "PhobosRadioHomes_DrawingsUsed")
            .Translate(pawn.LabelShort.Named("PAWN"), used.LabelNoCount.Named("DRAWINGS"), quality.GetLabel().Named("QUALITY"), was.GetLabel().Named("WAS")), pawn,
            quality > was ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.NeutralEvent, historical: false);
        string how = quality > was ? "better" : "no better";
        if (Seen.Wants("radio.drawings-used", pawn, how)) Seen.Note("radio.drawings-used", pawn, used.LabelNoCount, how, new[]
        {
            new KeyValuePair<string, double>("quality", (int)quality), new KeyValuePair<string, double>("without", (int)was),
        });
        used.Destroy();
    }
}

[HarmonyPatch(typeof(GenRecipe), "PostProcessProduct")]
static class DrawingsRecipePatch
{
    static void Prefix(Thing product, Pawn worker) => DrawingsAtWork.Begin(product?.def, worker);

    static void Finalizer() => DrawingsAtWork.End();
}

[HarmonyPatch(typeof(Frame), nameof(Frame.CompleteConstruction))]
static class DrawingsBuildingPatch
{
    static void Prefix(Frame __instance, Pawn worker) => DrawingsAtWork.Begin(__instance.def.entityDefToBuild as ThingDef, worker);

    static void Finalizer() => DrawingsAtWork.End();
}

[HarmonyPatch(typeof(QualityUtility), nameof(QualityUtility.GenerateQualityCreatedByPawn), new[] { typeof(Pawn), typeof(SkillDef), typeof(bool) })]
static class DrawingsQualityPatch
{
    static void Postfix(Pawn pawn, SkillDef relevantSkill, ref QualityCategory __result) => DrawingsAtWork.Roll(pawn, relevantSkill, ref __result);
}
