using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Phobos.Radio.UI;

/// <summary>The signal that is not natural, the book of finds, and a valley while it is built.</summary>
public partial class Window_Telescope
{
    // ---- The signal ----

    float oddWidth = 24f;
    float fallen;

    void OddPicture(Rect rect)
    {
        switch (OddSignal.Stage)
        {
            case OddStage.None:
                Empty(rect, "PhobosRadioTelescopeUi_OddNone".Translate());
                return;
            case OddStage.Heard or OddStage.Sure:
                Waterfall(rect);
                return;
        }
        OddMessage message = TelescopeSky.Message;
        int width = Mathf.RoundToInt(oddWidth);
        PixelSheet sheet = Sheet("message", 480, 480);
        // Lit, it glows; any other way of laying it out stands still.
        if (moves && (width == message.Width || Changed("message", width)))
        {
            if (width == message.Width) drawn.Remove("message");
            SkyPainter.Message(sheet, message, width, Time.realtimeSinceStartupAsDouble);
            sheet.Show();
        }
        Widgets.DrawBoxSolid(rect, Back);
        float side = Mathf.Min(rect.width, rect.height);
        GUI.DrawTexture(new Rect(rect.center.x - side / 2f, rect.center.y - side / 2f, side, side), sheet.Texture, ScaleMode.StretchToFill);
        Frame(rect);
        Caption(rect, "PhobosRadioTelescopeUi_OddCaption".Translate(message.Pulses.Length.Named("PULSES"), width.Named("WIDTH")).Resolve(), colour: width == message.Width ? Ink : null);
    }

    /// <summary>The thin line that drifts, as it falls down the screen; its pulses lie along it once home is ruled out.</summary>
    void Waterfall(Rect rect)
    {
        const int Wide = 300, High = 240;
        PixelSheet sheet = Sheet("fall", Wide, High);
        if (moves)
        {
            // The newest line is at the top: all the others sink by one.
            Array.Copy(sheet.Points, Wide, sheet.Points, 0, Wide * (High - 1));
            fallen++;
            int line = (int)fallen;
            float at = Mathf.Repeat(Wide * 0.2f + line * 0.21f, Wide);
            OddMessage message = TelescopeSky.Message;
            bool on = OddSignal.Stage == OddStage.Heard || message.Pulses[line / 2 % message.Pulses.Length];
            for (int x = 0; x < Wide; x++)
            {
                float off = Mathf.Abs(x - at);
                float strength = 0.16f + PixelSheet.Grain(x, line, 31) * 0.055f + (on ? Mathf.Exp(-off * off / 1.8f) * 0.75f : 0f);
                sheet.Points[(High - 1) * Wide + x] = PixelSheet.Heat(strength);
            }
            sheet.Show();
        }
        GUI.DrawTexture(rect, sheet.Texture, ScaleMode.StretchToFill);
        Frame(rect);
        Caption(rect, "PhobosRadioTelescopeUi_FallCaption".Translate(), colour: Color.white);
    }

    void OddSide(Rect rect)
    {
        float y = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioTelescopeUi_TabOdd".Translate());
        TelescopeRulesDef rules = TelescopeRulesDef.Current;
        OddMessage message = TelescopeSky.Message;
        switch (OddSignal.Stage)
        {
            case OddStage.None:
                Say(ref y, rect.width, "PhobosRadioTelescopeUi_OddNoneSide".Translate(), Soft);
                return;
            case OddStage.Heard or OddStage.Sure:
                bool sure = OddSignal.Stage == OddStage.Sure;
                int all = sure ? rules.oddReadTapes : rules.oddSureTapes;
                Say(ref y, rect.width, (sure ? "PhobosRadioTelescopeUi_OddSure" : "PhobosRadioTelescopeUi_OddHeard").Translate());
                KitRows.ThinBar(new Rect(4f, y, rect.width - 8f, 6f), OddSignal.Tapes / (float)Mathf.Max(1, all), Ink);
                y += 12f;
                Say(ref y, rect.width, "PhobosRadioTelescopeUi_OddTapes".Translate(OddSignal.Tapes.Named("DONE"), all.Named("ALL")).Resolve(), Soft, GameFont.Tiny);
                if (telescope is { } one) UpFacts(ref y, rect.width, one, new SkyJob(TelescopeSubject.Odd));
                ListenButtons(ref y, rect.width, new SkyJob(TelescopeSubject.Odd));
                return;
        }
        bool right = Mathf.RoundToInt(oddWidth) == message.Width;
        oddWidth = Dial(ref y, rect.width, "PhobosRadioTelescopeUi_DialWidth".Translate(), Mathf.RoundToInt(oddWidth).ToString(), oddWidth, 12f, 64f, 1f, "PhobosRadioTelescopeUi_DialWidthTip".Translate(message.Pulses.Length.Named("PULSES")));
        if (!right && Button(ref y, rect.width, "PhobosRadioTelescopeUi_Astronomer".Translate(), "PhobosRadioTelescopeUi_AstronomerTip".Translate())) oddWidth = message.Width;
        Say(ref y, rect.width, right ? "PhobosRadioTelescopeUi_OddRead".Translate(message.Width.Named("WIDTH"), message.Height.Named("HEIGHT"), message.Planets.Named("PLANETS"), (message.TheirPlanet + 1).Named("THEIRS"),
            message.Legs.Named("LEGS")).Resolve() : "PhobosRadioTelescopeUi_OddScrambled".Translate().Resolve(), right ? Color.white : Soft);
        if (OddSignal.Stage is OddStage.Read or OddStage.Silent)
        {
            Say(ref y, rect.width, (RadioMod.Settings.oddSignalDanger ? "PhobosRadioOdd_Warning" : "PhobosRadioOdd_NoWarning").Translate(), RadioMod.Settings.oddSignalDanger ? PhobosWidgets.Caution : Soft, GameFont.Tiny);
            if (Button(ref y, rect.width, "PhobosRadioOdd_YesAnswer".Translate()))
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosRadioTelescopeUi_OddConfirm".Translate((RadioMod.Settings.oddSignalDanger ? "PhobosRadioOdd_Warning" : "PhobosRadioOdd_NoWarning").Translate().Named("WARNING")), OddSignal.Answer));
            if (OddSignal.Stage == OddStage.Read && Button(ref y, rect.width, "PhobosRadioOdd_NoAnswer".Translate())) OddSignal.StaySilent();
        }
        else Say(ref y, rect.width, "PhobosRadioTelescopeUi_OddAnswered".Translate(), Soft);
    }

    // ---- The book ----

    TelescopeFind? open;
    Vector2 bookScroll;

    TelescopeFind? PageNow()
    {
        if (open == null || !TelescopeFinds.Book.Contains(open)) open = TelescopeFinds.Book.LastOrDefault();
        return open;
    }

    void BookPicture(Rect rect)
    {
        if (PageNow() is not { } find)
        {
            Empty(rect, "PhobosRadioTelescopeUi_BookNone".Translate());
            return;
        }
        const float Wide = 270f;
        List<TelescopeFind> pages = Enumerable.Reverse(TelescopeFinds.Book).ToList();
        Pick(new Rect(0f, 0f, Wide, rect.height), pages, one => one == open, static one => (one.Label, one.great ? "★" : "●", one.great ? Ink : Soft), one => open = one, ref bookScroll);
        var page = new Rect(Wide + PictureGap, 0f, rect.width - Wide - PictureGap, rect.height);
        Widgets.DrawBoxSolid(page, Back);
        Frame(page);
        float wide = page.width - 40f, high = wide * SstvArt.Height / SstvArt.Width;
        var picture = new Rect(page.x + 20f, page.y + 20f, wide, high);
        PixelSheet sheet = Sheet("page", SstvArt.Width, SstvArt.Height);
        if (Event.current.type == EventType.Repaint && Changed("page", Gen.HashCombineInt((int)find.kind * 100003 + find.number, find.what.GetHashCode())))
        {
            SkyPainter.Print(find.kind, find.number, find.what, sheet.Width, sheet.Height).CopyTo(sheet.Points, 0);
            sheet.Show();
        }
        Widgets.DrawBoxSolid(picture.ExpandedBy(5f), new Color(0.72f, 0.6f, 0.36f));
        Widgets.DrawBoxSolid(picture.ExpandedBy(3f), Back);
        GUI.DrawTexture(picture, sheet.Texture, ScaleMode.StretchToFill);
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperCenter, Ink)) Widgets.Label(new Rect(page.x + 10f, picture.yMax + 14f, page.width - 20f, 60f), find.Label);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperCenter, Soft))
            Widgets.Label(new Rect(page.x + 10f, picture.yMax + 76f, page.width - 20f, 60f), "PhobosRadioTelescopeUi_FoundBy".Translate(find.finder.Named("PAWN"), find.telescope.Named("TELESCOPE"), DateText(find.tick).Named("DATE")));
    }

    void BookSide(Rect rect)
    {
        float y = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioTelescopeUi_TabBook".Translate(), TelescopeFinds.Book.Count == 0 ? null : TelescopeFinds.Book.Count.ToString());
        Row(ref y, rect.width, "PhobosRadioTelescopeUi_BookTapes".Translate(), TelescopeFinds.Read.ToString());
        Row(ref y, rect.width, "PhobosRadioTelescopeUi_BookGreat".Translate(), TelescopeFinds.Book.Count(static find => find.great).ToString(), tip: "PhobosRadioTelescopeUi_BookGreatTip".Translate());
        y += 6f;
        if (PageNow() is { } find) Page(ref y, rect.width, find);
    }

    /// <summary>What may be done with a page: another name, and a picture for the wall.</summary>
    static void Page(ref float y, float width, TelescopeFind find)
    {
        Say(ref y, width, find.Label, Ink);
        Say(ref y, width, "PhobosRadioTelescopeUi_FoundBy".Translate(find.finder.Named("PAWN"), find.telescope.Named("TELESCOPE"), DateText(find.tick).Named("DATE")).Resolve(), Soft, GameFont.Tiny);
        if (find.Molecule is { } molecule && find.kind == TelescopeFindKind.Molecule) Say(ref y, width, molecule.words, Soft);
        if (find.Named && Button(ref y, width, "PhobosRadioSky_Rename".Translate())) Find.WindowStack.Add(new Dialog_RenameTelescopeFind(find));
        if (!Button(ref y, width, "PhobosRadioSstv_Print".Translate(), "PhobosRadioTelescopeUi_PrintTip".Translate())) return;
        string call = Find.AnyPlayerHomeMap is { } home ? QslCalls.Home(home.Tile) : "";
        if (RadioSstv.PrintFind(find, call)) SoundDefOf.Tick_High.PlayOneShotOnCamera();
        Messages.Message("PhobosRadioTelescopeUi_PrintAsked".Translate(), MessageTypeDefOf.SilentInput, historical: false);
    }

    // ---- The valley ----

    void ValleyPicture(Rect rect)
    {
        if (telescope is not Outpost_PhobosValley valley) return;
        Widgets.DrawBoxSolid(rect, Back);
        string path = valley.Stage?.picture ?? valley.Valley.finishedPicture;
        if (!path.NullOrEmpty() && ContentFinder<Texture2D>.Get(path, reportFailure: false) is { } picture) GUI.DrawTexture(rect, picture, ScaleMode.ScaleAndCrop);
        Frame(rect);
        var band = new Rect(rect.x, rect.yMax - 46f, rect.width, 46f);
        Widgets.DrawBoxSolid(band, new Color(0f, 0f, 0f, 0.62f));
        using (new TextBlock(GameFont.Medium, TextAnchor.MiddleCenter, Ink)) Widgets.Label(band, (valley.Stage?.label ?? "PhobosRadioTelescopeUi_ValleyStands".Translate().Resolve()).CapitalizeFirst());
    }

    void ValleySide(Rect rect)
    {
        if (telescope is not Outpost_PhobosValley valley) return;
        float y = KitRows.SectionBar(0f, rect.width, null, "PhobosRadioTelescopeUi_TabValley".Translate());
        for (int i = 0; i < valley.Valley.stages.Count; i++)
        {
            ValleyStage stage = valley.Valley.stages[i];
            bool done = i < valley.Works.done, now = i == valley.Works.done;
            Row(ref y, rect.width, (i + 1) + ". " + stage.label.CapitalizeFirst(), done ? "✓" : now && valley.Works.paid ? valley.Works.worked.ToStringPercent() : "", done ? PhobosWidgets.Good : now ? Ink : Soft);
            if (!now) continue;
            KitRows.ThinBar(new Rect(6f, y, rect.width - 12f, 5f), valley.Works.paid ? valley.Works.worked : 0f, Ink);
            y += 9f;
            Say(ref y, rect.width, valley.Works.paid ? "PhobosRadioTelescopeUi_ValleyWorks".Translate().Resolve()
                : valley.Lacks is { } lacks ? "PhobosRadioTelescopeUi_ValleyLacks".Translate(lacks.Named("MISSING")).Resolve()
                : "PhobosRadioTelescopeUi_ValleyTakes".Translate(Outpost_PhobosValley.CostText(stage).Named("COST")).Resolve(), Soft, GameFont.Tiny);
        }
        y += 6f;
        Say(ref y, rect.width, (valley.Finished ? "PhobosRadioTelescopeUi_ValleyFinished" : "PhobosRadioTelescopeUi_ValleyHow").Translate(), Soft);
    }
}

/// <summary>Another name for something a telescope found. An empty one gives it back the name its finder chose.</summary>
public class Dialog_RenameTelescopeFind : Dialog_Rename<TelescopeFind>
{
    public Dialog_RenameTelescopeFind(TelescopeFind find) : base(find) { }

    protected override int MaxNameLength => 40;
    protected override AcceptanceReport NameIsValid(string name) => true;
}
