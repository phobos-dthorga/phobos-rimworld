using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Interface;

/// <summary>
/// Who writes by themself (Framework 0.469.0; docs/development/radio-care-mail.md, CL35): the colony's people in rows, each kind of writing they take up with nobody asking in a column, and
/// what was chosen for each of them. Over each column stands what that kind is doing here, or what keeps it from doing anything. Presentation only: <see cref="Correspondences"/> keeps it.
/// <para>Cost: nothing while shut. Open, its people and words are made again only when a choice changes and once a second.</para>
/// </summary>
public sealed class Window_PhobosWriters : Window
{
    const string Key = "The window of who writes";
    const float RowHeight = 34f, NameWide = 190f, ColumnWide = 250f, HeadHeight = 112f, Gap = 8f;
    const float ReadSeconds = 1f;
    static readonly Color Soft = new(0.74f, 0.77f, 0.79f);

    sealed class Row
    {
        public Pawn Pawn = null!;
        public string Name = "";
        public WritersChoice[] Chosen = Array.Empty<WritersChoice>();
        /// <summary>Whom they write to, by kind; "" for nobody (Framework 0.470.0).</summary>
        public string[] Writes = Array.Empty<string>();
    }

    readonly Map home;
    readonly List<PhobosCorrespondenceDef> kinds;
    readonly List<Row> rows = new();
    string[] doing = Array.Empty<string>();
    int version = -1;
    float readAt = -99f;
    Vector2 scroll;

    Window_PhobosWriters(Map home)
    {
        this.home = home;
        kinds = Correspondences.ByThemselves.ToList();
        doCloseX = true;
        doCloseButton = true;
        draggable = true;
        absorbInputAroundWindow = false;
        optionalTitle = "PhobosWriters_Title".Translate();
    }

    public override Vector2 InitialSize => new(Mathf.Min(Verse.UI.screenWidth - 40f, 60f + NameWide + kinds.Count * (ColumnWide + Gap)), 620f);

    public static void Open(Map home)
    {
        Find.WindowStack.TryRemove(typeof(Window_PhobosWriters), doCloseSound: false);
        Find.WindowStack.Add(new Window_PhobosWriters(home));
    }

    /// <summary>Whether any kind that people take up by themselves has its letters in this folder, so that the button stands beside it.</summary>
    public static bool Concerns(PhobosMailFolderDef? folder)
    {
        if (folder == null) return false;
        foreach (PhobosCorrespondenceDef def in Correspondences.ByThemselves)
            if (def.folder == folder) return true;
        return false;
    }

    /// <summary>A choice in words.</summary>
    public static string Words(WritersChoice choice, bool on) => (choice switch
    {
        WritersChoice.OwnPeople => "PhobosWriters_OwnPeople",
        WritersChoice.Never => "PhobosWriters_Never",
        _ => on ? "PhobosWriters_FollowOn" : "PhobosWriters_FollowOff",
    }).Translate().Resolve();

    void Read()
    {
        if (version == Correspondences.Version && Time.realtimeSinceStartup - readAt < ReadSeconds) return;
        (version, readAt) = (Correspondences.Version, Time.realtimeSinceStartup);
        rows.Clear();
        foreach (Pawn pawn in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists.Where(static pawn => !pawn.DevelopmentalStage.Baby()).OrderBy(static pawn => pawn.LabelShort))
            rows.Add(new Row { Pawn = pawn, Name = pawn.LabelShortCap, Chosen = kinds.ConvertAll(def => Correspondences.ChoiceOf(def, pawn)).ToArray(), Writes = kinds.ConvertAll(def => WritesTo(def, pawn)).ToArray() });
        doing = kinds.ConvertAll(def => def.On ? def.Worker.Doing(home) : "PhobosWriters_SwitchedOff".Translate().Resolve()).ToArray();
    }

    static string WritesTo(PhobosCorrespondenceDef def, Pawn pawn)
    {
        var words = new System.Text.StringBuilder();
        foreach (PhobosCorrespondence pair in Correspondences.All)
        {
            if (pair.def != def || pair.ours != pawn && !(def.mutual && pair.other == pawn)) continue;
            if (words.Length == 0) words.Append("PhobosWriters_WritesTo".Translate(pawn.LabelShortCap.Named("PAWN")).Resolve());
            string other = pair.ours == pawn ? pair.otherName : pair.ours?.LabelShortCap ?? "?";
            words.Append("\n  - ").Append("PhobosWriters_WritesToLine".Translate(other.Named("OTHER"), pair.StageLabel.Named("STAGE"), pair.exchanges.Named("COUNT")).Resolve());
        }
        return words.ToString();
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (!Find.Maps.Contains(home)) { Close(); return; }
        if (UiGuard.Resting(Key)) { UiGuard.Fallback(inRect); return; }
        try { Draw(inRect); } catch (Exception e) { UiGuard.Report(Key, e); }
    }

    void Draw(Rect inRect)
    {
        Read();
        var body = new Rect(inRect.x, inRect.y, inRect.width, inRect.height - CloseButSize.y - Gap);
        for (int i = 0; i < kinds.Count; i++) Head(new Rect(body.x + NameWide + i * (ColumnWide + Gap), body.y, ColumnWide, HeadHeight), i);
        var outer = new Rect(body.x, body.y + HeadHeight + Gap, body.width, body.height - HeadHeight - Gap);
        var inner = new Rect(0f, 0f, outer.width - 16f, rows.Count * RowHeight);
        Widgets.BeginScrollView(outer, ref scroll, inner);
        int first = Mathf.Max(0, (int)(scroll.y / RowHeight)), last = Mathf.Min(rows.Count - 1, (int)((scroll.y + outer.height) / RowHeight));
        for (int i = first; i <= last; i++) Line(new Rect(0f, i * RowHeight, inner.width, RowHeight), rows[i], i);
        Widgets.EndScrollView();
    }

    void Head(Rect rect, int index)
    {
        PhobosCorrespondenceDef def = kinds[index];
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft)) Widgets.Label(new Rect(rect.x, rect.y, rect.width, 24f), def.LabelCap);
        using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(new Rect(rect.x, rect.y + 22f, rect.width, rect.height - 22f - 30f), doing[index]);
        TooltipHandler.TipRegion(new Rect(rect.x, rect.y, rect.width, rect.height - 30f), () => def.switchTip + "\n\n" + doing[index], 88214 + index);
        if (Widgets.ButtonText(new Rect(rect.x, rect.yMax - 28f, rect.width, 28f), "PhobosWriters_Everybody".Translate())) Offer(def, rows.ConvertAll(static row => row.Pawn));
    }

    void Line(Rect rect, Row row, int at)
    {
        if (at % 2 == 1) Widgets.DrawLightHighlight(rect);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft)) Widgets.Label(new Rect(rect.x + 4f, rect.y, NameWide - 8f, rect.height), row.Name);
        for (int i = 0; i < kinds.Count; i++)
        {
            PhobosCorrespondenceDef def = kinds[i];
            var cell = new Rect(rect.x + NameWide + i * (ColumnWide + Gap), rect.y + 2f, ColumnWide, rect.height - 4f);
            if (row.Writes[i].Length > 0) TooltipHandler.TipRegion(cell, row.Writes[i]);
            if (Widgets.ButtonText(cell, Words(row.Chosen[i], def.On))) Offer(def, new List<Pawn> { row.Pawn });
        }
    }

    static void Offer(PhobosCorrespondenceDef def, List<Pawn> people)
    {
        var options = new List<FloatMenuOption>();
        foreach (WritersChoice each in new[] { WritersChoice.Follow, WritersChoice.OwnPeople, WritersChoice.Never })
        {
            if (each == WritersChoice.OwnPeople && !def.ownPeopleToo) continue;
            WritersChoice choice = each;
            options.Add(new FloatMenuOption(Words(choice, def.On), () => people.ForEach(pawn => Correspondences.Choose(def, pawn, choice))));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }
}
