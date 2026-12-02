using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The townsfolk's cargo window (Framework 0.404.0; docs/development/town-help-by-radio.md, TH3): two of the player's vehicles at a friendly town,
/// of one convoy or several, or one and the depot there, with what each carries and the game's own count box and arrows; goods go both ways in one
/// order. It shows each vehicle's load after it and how long it takes. Presentation only: TownHelp decides.
/// </summary>
public class Dialog_PhobosTownCargo : Window
{
    const float PickHeight = 32f;
    const float LineHeight = 24f;

    readonly Settlement town;
    VehiclePawn first;
    VehiclePawn? second;
    readonly List<TransferableOneWay> there = new();
    readonly List<TransferableOneWay> back = new();
    Vector2 scroll;
    float viewHeight = 400f;

    public override Vector2 InitialSize => new(Mathf.Min(760f, UI.screenWidth - 40f), Mathf.Min(760f, UI.screenHeight - 40f));

    public Dialog_PhobosTownCargo(VehicleCaravan convoy, Settlement town)
    {
        this.town = town;
        doCloseX = true;
        forcePause = true;
        absorbInputAroundWindow = true;
        first = convoy.VehiclesListForReading.First();
        second = TownHelp.VehiclesAt(town).FirstOrDefault(v => v != first);
        Fill();
    }

    PhobosSlingWreck? Depot => second == null ? Depots.At(town.Tile) : null;

    string OtherLabel => second?.LabelShortCap ?? "PhobosTownHelp_Depot".Translate().Resolve();

    void Fill()
    {
        there.Clear();
        back.Clear();
        if (second != null) foreach (Thing thing in TownHelp.CargoOf(first)) TransferRows.Add(there, thing);
        foreach (Thing thing in second != null ? TownHelp.CargoOf(second) : Depot?.Items ?? Enumerable.Empty<Thing>()) TransferRows.Add(back, thing);
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (UiGuard.Resting(GuardKey)) { UiGuard.Fallback(inRect); return; }
        try { Contents(inRect); }
        catch (System.Exception e) { UiGuard.Report(GuardKey, e); }
    }

    const string GuardKey = "The townsfolk's cargo window";

    void Contents(Rect inRect)
    {
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 30f, 34f), "PhobosTownHelp_CargoTitle".Translate(town.LabelCap.Named("PLACE")));
        float top = inRect.y + 38f;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor))
        {
            string hint = "PhobosTownHelp_CargoHint".Translate().Resolve();
            float h = Text.CalcHeight(hint, inRect.width);
            Widgets.Label(new Rect(inRect.x, top, inRect.width, h), hint);
            top += h + 6f;
        }
        // The two, each a button that opens the list of what stands there.
        float half = (inRect.width - 10f) / 2f;
        if (Widgets.ButtonText(new Rect(inRect.x, top, half, PickHeight), first.LabelShortCap)) Pick(isFirst: true);
        if (Widgets.ButtonText(new Rect(inRect.x + half + 10f, top, half, PickHeight), OtherLabel)) Pick(isFirst: false);
        top += PickHeight + 6f;

        List<TownCargoMove> moves = Moves();
        float footer = 36f + 6f + LineHeight * 3f;
        var outer = new Rect(inRect.x, top, inRect.width, inRect.yMax - footer - top);
        var view = new Rect(0f, 0f, outer.width - 16f, viewHeight);
        Widgets.BeginScrollView(outer, ref scroll, view);
        float y = 0f;
        if (second != null) y = Side(y, view.width, there, first.LabelShortCap, OtherLabel) + 6f;
        y = Side(y, view.width, back, OtherLabel, first.LabelShortCap);
        Widgets.EndScrollView();
        viewHeight = y + 8f;

        float line = inRect.yMax - footer + 2f;
        float given = moves.Where(m => !m.back).Sum(m => m.Kilograms), gained = moves.Where(m => m.back).Sum(m => m.Kilograms);
        LoadLine(new Rect(inRect.x, line, inRect.width, LineHeight), first, gained - given);
        if (second != null) LoadLine(new Rect(inRect.x, line + LineHeight, inRect.width, LineHeight), second, given - gained);
        if (moves.Count > 0)
            Widgets.Label(new Rect(inRect.x, line + LineHeight * 2f, inRect.width, LineHeight),
                "PhobosTownHelp_CargoTime".Translate(TownHelp.HoursText(TownHelpRule.CargoHours(given + gained)).Named("TIME")));

        string? refusal = TownHelp.CargoOrderRefusal(town, first, second, Depot, moves);
        var bottom = new Rect(inRect.x, inRect.yMax - 36f, inRect.width, 36f);
        if (refusal != null)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, PhobosWidgets.Caution)) Widgets.Label(new Rect(bottom.x, bottom.y, bottom.width - 230f, bottom.height), refusal);
        }
        if (Widgets.ButtonText(new Rect(bottom.xMax - 220f, bottom.y, 220f, bottom.height), "PhobosTownHelp_CargoConfirm".Translate(), active: refusal == null) && refusal == null)
        {
            TownHelp.OrderCargo(town, first, second, Depot, moves);
            Close();
        }
    }

    /// <summary>One way's goods, with buttons for all of them and none.</summary>
    static float Side(float y, float width, List<TransferableOneWay> items, string from, string to)
    {
        float below = TransferRows.Section(y, width, "PhobosTownHelp_CargoWay".Translate(from.Named("FROM"), to.Named("TO")));
        if (items.Count > 0)
        {
            if (Widgets.ButtonText(new Rect(width - 170f, y + 1f, 80f, TransferRows.HeaderHeight - 4f), "PhobosTownHelp_All".Translate())) foreach (TransferableOneWay item in items) item.AdjustTo(item.MaxCount);
            if (Widgets.ButtonText(new Rect(width - 84f, y + 1f, 80f, TransferRows.HeaderHeight - 4f), "PhobosTownHelp_None".Translate())) foreach (TransferableOneWay item in items) item.AdjustTo(0);
        }
        return TransferRows.Draw(below, width, items, "PhobosTownHelp_CargoEmpty".Translate(from.Named("FROM")));
    }

    static void LoadLine(Rect rect, VehiclePawn vehicle, float change)
    {
        float capacity = vehicle.GetStatValue(VehicleStatDefOf.CargoCapacity);
        float after = capacity - TownTrade.RoomIn(vehicle) + change;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, after > capacity + TownHelpRule.Slack ? PhobosWidgets.Caution : Color.white))
            Widgets.Label(rect, "PhobosTownHelp_CargoLoad".Translate(vehicle.LabelShortCap.Named("VEHICLE"), after.ToStringMass().Named("LOAD"), capacity.ToStringMass().Named("CAPACITY")));
    }

    /// <summary>What is chosen, stack by stack, as the game's transfers take from a row.</summary>
    List<TownCargoMove> Moves()
    {
        var moves = new List<TownCargoMove>();
        Collect(there, isBack: false);
        Collect(back, isBack: true);
        return moves;

        void Collect(List<TransferableOneWay> items, bool isBack)
        {
            foreach (TransferableOneWay item in items)
            {
                int left = item.CountToTransfer;
                foreach (Thing thing in item.things)
                {
                    if (left <= 0) break;
                    int count = Mathf.Min(left, thing.stackCount);
                    moves.Add(new TownCargoMove { thing = thing, count = count, back = isBack });
                    left -= count;
                }
            }
        }
    }

    void Pick(bool isFirst)
    {
        var options = new List<FloatMenuOption>();
        foreach (VehicleCaravan convoy in TownHelp.ConvoysAt(town))
        {
            foreach (VehiclePawn vehicle in Hitches.AllVehicles(convoy))
            {
                VehiclePawn picked = vehicle;
                string label = "PhobosTownHelp_PickVehicle".Translate(picked.LabelShortCap.Named("VEHICLE"), convoy.LabelCap.Named("CARAVAN")).Resolve();
                options.Add(new FloatMenuOption(label, () => Choose(isFirst, picked)));
            }
        }
        if (!isFirst && Depots.At(town.Tile) != null) options.Add(new FloatMenuOption("PhobosTownHelp_Depot".Translate(), () => Choose(isFirst: false, null)));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    /// <summary>Picking the one already on the other side swaps the two.</summary>
    void Choose(bool isFirst, VehiclePawn? picked)
    {
        if (isFirst && picked != null)
        {
            if (picked == second) second = first;
            first = picked;
        }
        else if (!isFirst)
        {
            if (picked == first)
            {
                if (second == null) return;
                first = second;
            }
            second = picked;
        }
        Fill();
    }
}
