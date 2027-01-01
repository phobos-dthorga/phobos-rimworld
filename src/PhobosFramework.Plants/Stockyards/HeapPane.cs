using System;
using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>One bay as the Heap tab shows it. Good null with a name: a good no loaded mod knows. NotNow says why its ready number cannot be set, or is null.</summary>
public sealed record BayFace(ThingDef? Good, string Name, double Tonnes, int Pieces, int Ready, string State, Color StateColour, string? NotNow = null);

/// <summary>A stockyard as the Heap tab shows it: its goods by bay, null for a free bay, and what it says under them.</summary>
public sealed record HeapFace(double Tonnes, double Room, IReadOnlyList<BayFace?> Bays, bool Emptying, string? NoBay, string? BringRefusal);

/// <summary>What the Heap tab draws, from plain figures, so it can be drawn without a map (tools/Previews). It changes nothing itself.</summary>
public static class HeapPane
{
    public const float Width = 540f, RowHeight = 54f;
    const float BarHeight = 8f, ButtonHeight = 30f, ReadyWidth = 42f, Gap = 6f, IconSize = 36f, ClearWidth = 110f;
    /// <summary>A coal that would smoulder in fewer days than this says so in its row.</summary>
    const double SaysDaysUnder = 60;

    public static HeapFace FaceOf(CompPhobosHeap heap)
    {
        var rows = new List<BayFace?>();
        foreach (HeapBay? bay in heap.Rows()) rows.Add(bay == null ? null : FaceOf(heap, bay));
        return new HeapFace(heap.Held / 1000.0, heap.Capacity / 1000.0, rows, heap.Emptying, NoBay(heap), heap.BringRefusal());
    }

    static BayFace FaceOf(CompPhobosHeap heap, HeapBay bay)
    {
        bool leaving = heap.Emptying || !heap.Ticked(bay.good);
        (string state, Color colour) =
            bay.smoulders ? (heap.WarmWords(bay), KitColours.Bad)
            : heap.WantsTurning(bay) ? (heap.WarmWords(bay), KitColours.Caution)
            : leaving ? ("PhobosYard_StatePutOut".Translate().Resolve(), KitColours.Quiet)
            : heap.DaysLeft(bay) is < SaysDaysUnder and var days ? ("PhobosYard_StateCool".Translate(days.ToString("0").Named("DAYS")).Resolve(), KitColours.Quiet)
            : heap.SharesWith(bay) is { } other ? ("PhobosYard_StateShares".Translate(other.Label.Named("GOOD")).Resolve(), KitColours.Quiet)
            : ("PhobosYard_StateTaken".Translate().Resolve(), KitColours.Quiet);
        return new BayFace(bay.good, bay.Label, bay.Tonnes, bay.count, bay.ready, state, colour, leaving ? "PhobosYard_ReadyNotNow".Translate().Resolve() : null);
    }

    /// <summary>The first ticked good that lies about on the map while no bay is free for it, or null.</summary>
    static string? NoBay(CompPhobosHeap heap)
    {
        if (heap.Emptying || !heap.NoBayFree) return null;
        foreach (ThingDef good in HeapGoods.Things)
            if (heap.Ticked(good) && heap.PlaceFor(good) < 0 && heap.parent.Map.listerThings.ThingsOfDef(good).Count > 0)
                return "PhobosYard_NoBay".Translate(good.label.Named("GOOD")).Resolve();
        return null;
    }

    /// <summary>How tall it is, without the tab's margin.</summary>
    public static float Height(HeapFace face, float width) =>
        KitText.TitleHeight + KitText.TitleGap + Text.LineHeightOf(GameFont.Small) + BarHeight + Gap + face.Bays.Count * RowHeight + Gap
        + (face.NoBay is { } none ? Tall(none, width) + Gap : 0f) + Tall(Sum(face), width) + Gap + ButtonHeight + Gap + Tall("PhobosYard_ReadyNote".Translate().Resolve(), width);

    static float Tall(string text, float width)
    {
        using (new TextBlock(GameFont.Small)) return Text.CalcHeight(text, width);
    }

    static string Sum(HeapFace face)
    {
        int free = 0;
        foreach (BayFace? bay in face.Bays)
            if (bay == null) free++;
        return "PhobosYard_Sum".Translate(Math.Max(0, face.Room - face.Tonnes).ToString("0.0").Named("ROOM"), free.Named("BAYS")).Resolve();
    }

    /// <param name="setReady">A row and the stacks chosen for it.</param>
    public static void Draw(Rect rect, HeapFace face, Action<int, int> setReady, Action<int> clearAway, Action bring, Action<bool> setEmptying)
    {
        Rect body = KitText.Title(rect, "PhobosYard_Heap".Translate());
        float y = body.y, line = Text.LineHeightOf(GameFont.Small);
        KitText.Cut(new Rect(rect.x, y, rect.width, line), "PhobosYard_Total".Translate(face.Tonnes.ToString("0.0").Named("HELD"), face.Room.ToString("0").Named("ROOM")).Resolve());
        y += line;
        KitRows.ThinBar(new Rect(rect.x, y, rect.width, BarHeight), (float)(face.Tonnes / face.Room), KitColours.Planned);
        y += BarHeight + Gap;
        for (int i = 0; i < face.Bays.Count; i++, y += RowHeight)
        {
            var row = new Rect(rect.x, y, rect.width, RowHeight);
            KitRows.Row(row, i);
            DrawBay(row.ContractedBy(4f, 0f), i, face.Bays[i], setReady, clearAway);
        }
        y += Gap;
        if (face.NoBay is { } none)
        {
            float tall = Tall(none, rect.width);
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, KitColours.Caution)) Widgets.Label(new Rect(rect.x, y, rect.width, tall), none);
            y += tall + Gap;
        }
        string sum = Sum(face);
        float sumTall = Tall(sum, rect.width);
        using (new TextBlock(GameFont.Small)) Widgets.Label(new Rect(rect.x, y, rect.width, sumTall), sum);
        y += sumTall + Gap;
        float half = (rect.width - Gap) / 2f;
        if (KitButtons.Act(new Rect(rect.x, y, half, ButtonHeight), "PhobosYard_Bring".Translate(), face.BringRefusal, "PhobosYard_BringDesc".Translate(CompPhobosHeap.MarkedAtOnce.Named("COUNT")).Resolve())) bring();
        if (KitRows.Switch(new Rect(rect.x + half + Gap, y, half, ButtonHeight), "PhobosYard_EmptyOut".Translate(), face.Emptying, "PhobosYard_EmptyOutDesc".Translate())) setEmptying(!face.Emptying);
        y += ButtonHeight + Gap;
        KitText.Quiet(new Rect(rect.x, y, rect.width, rect.yMax - y), "PhobosYard_ReadyNote".Translate());
    }

    static void DrawBay(Rect row, int at, BayFace? bay, Action<int, int> setReady, Action<int> clearAway)
    {
        if (bay == null)
        {
            KitText.Cut(row, "PhobosYard_BayFree".Translate(), colour: KitColours.Dim);
            return;
        }
        if (bay.Good == null)
        {
            var button = new Rect(row.xMax - ClearWidth, row.y + (row.height - ButtonHeight) / 2f, ClearWidth, ButtonHeight);
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, KitColours.Caution))
                Widgets.Label(new Rect(row.x, row.y, button.x - row.x - Gap, row.height), "PhobosYard_BayUnknown".Translate(bay.Name.Named("GOOD"), bay.Pieces.Named("COUNT")).Resolve());
            if (KitButtons.Act(button, "PhobosYard_ClearAway".Translate(), null, "PhobosYard_ClearAwayDesc".Translate())) clearAway(at);
            return;
        }
        Widgets.ThingIcon(new Rect(row.x, row.y + (row.height - IconSize) / 2f, IconSize, IconSize), bay.Good);
        float left = row.x + IconSize + Gap, buttons = row.xMax - HeapRule.ReadyChoices.Count * (ReadyWidth + 2f), first = row.y + 4f;
        var name = new Rect(left, first, buttons - left - 56f, 22f);
        KitText.Cut(name, bay.Name.CapitalizeFirst() + "   " + "PhobosYard_BayAmount".Translate(bay.Tonnes.ToString("0.0").Named("TONNES")).Resolve(), tip: false);
        TooltipHandler.TipRegion(name, bay.Name.CapitalizeFirst() + ": " + "PhobosYard_BayPieces".Translate(bay.Tonnes.ToString("0.0").Named("TONNES"), bay.Pieces.ToString("N0").Named("COUNT")).Resolve());
        KitText.Cut(new Rect(buttons - 52f, first, 48f, 22f), "PhobosYard_Ready".Translate(), GameFont.Tiny, KitColours.Quiet, TextAnchor.MiddleRight);
        KitText.Cut(new Rect(left, first + 23f, row.xMax - left, 20f), bay.State, GameFont.Tiny, bay.StateColour);
        for (int i = 0; i < HeapRule.ReadyChoices.Count; i++)
        {
            int stacks = HeapRule.ReadyChoices[i];
            var button = new Rect(buttons + i * (ReadyWidth + 2f), first, ReadyWidth, 22f);
            string label = stacks == 0 ? "PhobosYard_ReadyNone".Translate().Resolve() : stacks.ToString();
            if (bay.NotNow is { } why) KitRows.Unusable(button, label, why);
            else if (KitRows.Toggle(button, label, bay.Ready == stacks, "PhobosYard_ReadyDesc".Translate(HeapRule.MostReady.Named("MOST")).Resolve())) setReady(at, stacks);
        }
    }
}
