using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Chemistry between the stars: every molecule has its own notes, always the same ones. The comb is the molecule's notes, moved together as the cloud's going moves them; where they all meet
/// the lines of the cloud, the molecule is there.
/// </summary>
public partial class Window_Telescope
{
    int cloudAt = -1, moleculeAt, combFor = -1;
    float comb;
    bool otherHand;
    Vector2 cloudScroll, moleculeScroll;
    readonly List<int> cloudList = new();
    float turned;

    static List<SkyMoleculeDef> Molecules => DefDatabase<SkyMoleculeDef>.AllDefsListForReading;

    (MoleculeCloud Cloud, SkyMoleculeDef Molecule)? ChemistryNow()
    {
        cloudList.Clear();
        for (int i = 0; i < TelescopeSky.Clouds.Count; i++)
            if (TelescopeSky.CloudKnown(i)) cloudList.Add(i);
        if (!cloudList.Contains(cloudAt)) cloudAt = cloudList.Count > 0 ? cloudList[0] : -1;
        if (cloudAt < 0 || Molecules.Count == 0) return null;
        moleculeAt = Mathf.Clamp(moleculeAt, 0, Molecules.Count - 1);
        MoleculeCloud cloud = TelescopeSky.Clouds[cloudAt];
        int now = cloudAt * 1000 + moleculeAt;
        if (combFor == now) return (cloud, Molecules[moleculeAt]);
        combFor = now;
        comb = cloud.SpeedKms > 0 ? -70f : 70f;
        return (cloud, Molecules[moleculeAt]);
    }

    static bool Found(MoleculeCloud cloud, SkyMoleculeDef molecule) => TelescopeFinds.Tried(cloud.Number, molecule) == ChemistryTried.Found;
    bool Matched(MoleculeCloud cloud, SkyMoleculeDef molecule) => Found(cloud, molecule) && Math.Abs(comb - cloud.SpeedKms) <= 1.5;

    void ChemistryPicture(Rect rect)
    {
        if (ChemistryNow() is not var (cloud, molecule) || molecule == null)
        {
            Empty(rect, "PhobosRadioTelescopeUi_CloudNone".Translate());
            return;
        }
        float listHigh = (rect.height - PictureGap) * 0.5f;
        Pick(new Rect(0f, 0f, ListWide, listHigh), cloudList, one => one == cloudAt, CloudRow, one => cloudAt = one, ref cloudScroll);
        Pick(new Rect(0f, listHigh + PictureGap, ListWide, rect.height - listHigh - PictureGap), Molecules, one => one == molecule, one => MoleculeRow(cloud, one),
            one => moleculeAt = Molecules.IndexOf(one), ref moleculeScroll);
        float x = ListWide + PictureGap, wide = rect.width - x;
        var model = new Rect(x, 0f, wide, Mathf.Min(rect.height * 0.46f, 320f));
        var notes = new Rect(x, model.yMax + PictureGap, wide, rect.height - model.yMax - PictureGap);
        Model(model, cloud, molecule);
        Notes(notes, cloud, molecule);
    }

    static (string, string, Color) CloudRow(int cloud)
    {
        bool any = TelescopeFinds.Book.Any(find => find.kind == TelescopeFindKind.Molecule && find.number == cloud);
        return (TelescopeSky.CloudText(cloud).CapitalizeFirst(), any ? "●" : "○", InkOf(TelescopeSubject.Chemistry));
    }

    static (string, string, Color) MoleculeRow(MoleculeCloud cloud, SkyMoleculeDef molecule) => TelescopeFinds.Tried(cloud.Number, molecule) switch
    {
        ChemistryTried.Found => (molecule.LabelCap, "●", PhobosWidgets.Good),
        ChemistryTried.Absent => (molecule.LabelCap, "×", PhobosWidgets.Off),
        ChemistryTried.TooFaint => (molecule.LabelCap, "◌", PhobosWidgets.Caution),
        _ => (molecule.LabelCap, "○", Soft),
    };

    /// <summary>The molecule itself, turning. It lights up when the comb has met it.</summary>
    void Model(Rect rect, MoleculeCloud cloud, SkyMoleculeDef molecule)
    {
        bool matched = Matched(cloud, molecule);
        PixelSheet sheet = Sheet("model", 360, 180);
        if (moves)
        {
            turned += 0.07f;
            sheet.Clear(SkyPainter.Night);
            if (matched) sheet.Glow(180f, 90f, 150f, SkyPainter.Gold, 0.36f + 0.08f * Mathf.Sin(Time.realtimeSinceStartup * 2.2f));
            float share = matched ? 1f : TelescopeFinds.Known(molecule) ? 0.62f : 0.4f;
            if (otherHand && molecule.hands)
            {
                SkyPainter.Molecule(sheet, molecule, 100f, 90f, 78f, turned, share);
                SkyPainter.Molecule(sheet, molecule, 260f, 90f, 78f, -turned, share, mirrored: true);
                for (int y = 10; y < 170; y += 6) sheet.Box(180, y, 1, 3, SkyPainter.Dim);
            }
            else SkyPainter.Molecule(sheet, molecule, 180f, 90f, 82f, turned, share);
            sheet.Show();
        }
        GUI.DrawTexture(rect, sheet.Texture, ScaleMode.ScaleAndCrop);
        Frame(rect);
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperLeft, matched ? Ink : Color.white)) Widgets.Label(rect.ContractedBy(10f, 6f), molecule.LabelCap);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperRight, Soft)) Widgets.Label(rect.ContractedBy(10f, 8f), molecule.formula);
        if (matched) using (new TextBlock(GameFont.Small, TextAnchor.LowerCenter, Ink)) Widgets.Label(rect.ContractedBy(10f, 8f), "PhobosRadioTelescopeUi_CombMet".Translate(TelescopeSky.CloudText(cloud.Number).Named("CLOUD")));
    }

    /// <summary>One window for each of its notes a telescope can hear, with the comb across all of them.</summary>
    void Notes(Rect rect, MoleculeCloud cloud, SkyMoleculeDef molecule)
    {
        ChemistryTried tried = TelescopeFinds.Tried(cloud.Number, molecule);
        if (tried == ChemistryTried.Not)
        {
            Empty(rect, "PhobosRadioTelescopeUi_NotListened".Translate(molecule.label.Named("MOLECULE"), TelescopeSky.CloudText(cloud.Number).Named("CLOUD")));
            return;
        }
        int count = molecule.notes.Count, across = count > 3 ? 2 : 1, down = (count + across - 1) / across;
        float wide = (rect.width - (across - 1) * PictureGap) / across, high = (rect.height - 18f - (down - 1) * 5f) / down;
        bool matched = Matched(cloud, molecule);
        float hours = TelescopeRulesDef.Current.tapeHours;
        for (int i = 0; i < count; i++)
        {
            var box = new Rect(rect.x + i % across * (wide + PictureGap), rect.y + i / across * (high + 5f), wide, high);
            PixelSheet sheet = Sheet("note" + i, 420 / across, 64);
            double systemK = telescope is { } one && one.Figures.topMHz >= molecule.notes[i].mhz ? Telescopes.SystemK(one, molecule.notes[i].mhz) : TelescopeRule.ReceiverK;
            // The noise to the nearest tenth of its size, so a picture is not drawn again for every machine that starts.
            double noise = Math.Pow(1.1, Math.Round(Math.Log(SkyChemistryRule.NoiseK(molecule.notes[i].mhz, systemK, hours)) / Math.Log(1.1)));
            int of = Gen.HashCombineInt(Gen.HashCombineInt(combFor, comb.GetHashCode()), Gen.HashCombineInt(noise.GetHashCode(), (int)tried * 2 + (matched ? 1 : 0)));
            if (Event.current.type == EventType.Repaint && Changed("note" + i, of))
            {
                SkyPainter.Note(sheet, cloud, molecule, i, noise, tried == ChemistryTried.Found, comb, matched);
                sheet.Show();
            }
            GUI.DrawTexture(box, sheet.Texture, ScaleMode.StretchToFill);
            Frame(box);
            Caption(box, "PhobosRadioTelescopeUi_NoteAt".Translate(molecule.notes[i].mhz.ToString("N0").Named("MHZ")).Resolve(), colour: matched ? Ink : Soft);
        }
        using (new TextBlock(GameFont.Tiny, TextAnchor.LowerCenter, Soft)) Widgets.Label(rect, "PhobosRadioTelescopeUi_NotesAxis".Translate(SkyPainter.MostKms.ToString("0").Named("MOST")));
    }

    void ChemistrySide(Rect rect)
    {
        if (ChemistryNow() is not var (cloud, molecule) || molecule == null)
        {
            float top = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioTelescopeUi_TabChemistry".Translate());
            Say(ref top, rect.width, "PhobosRadioTelescopeUi_CloudNoneSide".Translate(), Soft);
            return;
        }
        float y = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioTelescopeUi_InCloud".Translate(molecule.LabelCap.Named("MOLECULE"), TelescopeSky.CloudText(cloud.Number).Named("CLOUD")));
        ChemistryTried tried = TelescopeFinds.Tried(cloud.Number, molecule);
        Say(ref y, rect.width, tried switch
        {
            ChemistryTried.Found => Matched(cloud, molecule) ? molecule.words : "PhobosRadioTelescopeUi_ItIsThere".Translate().Resolve(),
            ChemistryTried.Absent => "PhobosRadioTelescopeUi_ItIsNotThere".Translate().Resolve(),
            ChemistryTried.TooFaint => "PhobosRadioTelescopeUi_ItMayBeThere".Translate().Resolve(),
            _ => "PhobosRadioTelescopeUi_NobodyKnows".Translate().Resolve(),
        }, tried == ChemistryTried.Found ? Color.white : Soft);
        if (tried != ChemistryTried.Not)
        {
            comb = Dial(ref y, rect.width, "PhobosRadioTelescopeUi_DialComb".Translate(), SpeedText(comb), comb, -(float)SkyPainter.MostKms, (float)SkyPainter.MostKms, 1f, "PhobosRadioTelescopeUi_DialCombTip".Translate());
            if (tried == ChemistryTried.Found && Button(ref y, rect.width, "PhobosRadioTelescopeUi_Astronomer".Translate(), "PhobosRadioTelescopeUi_AstronomerTip".Translate())) comb = (float)cloud.SpeedKms;
        }
        if (molecule.hands && Button(ref y, rect.width, (otherHand ? "PhobosRadioTelescopeUi_OneHand" : "PhobosRadioTelescopeUi_OtherHand").Translate(), "PhobosRadioTelescopeUi_OtherHandTip".Translate())) otherHand = !otherHand;
        if (TelescopeFinds.Of(TelescopeFindKind.Warmth, cloud.Number) is { } warm) Say(ref y, rect.width, warm.Label, Ink);
        ListenButtons(ref y, rect.width, new SkyJob(TelescopeSubject.Chemistry, cloud.Number, molecule.defName));
    }

    /// <summary>A speed in words: towards us or away.</summary>
    static string SpeedText(double kms) => (kms < -0.5 ? "PhobosRadioTelescopeUi_Coming" : kms > 0.5 ? "PhobosRadioTelescopeUi_Going" : "PhobosRadioTelescopeUi_Standing").Translate(Math.Abs(kms).ToString("0").Named("SPEED")).Resolve();
}
