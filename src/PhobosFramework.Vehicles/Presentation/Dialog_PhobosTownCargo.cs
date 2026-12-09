using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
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
public class Dialog_PhobosTownCargo : KitDialog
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

    protected override Vector2 WantedSize => new(760f, 760f);

    protected override string Title => "PhobosTownHelp_CargoTitle".Translate(town.LabelCap.Named("PLACE"));

    public Dialog_PhobosTownCargo(VehicleCaravan convoy, Settlement town)
    {
        this.town = town;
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

    protected override void DrawBody(Rect inRect, Rect whole) => Contents(inRect);


    void Contents(Rect inRect)
    {
        float top = inRect.y;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, KitColours.Quiet))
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

        List<TownCargoMove> moves = CargoWindowParts.Moves(there, back);
        float footer = 36f + 6f + LineHeight * 3f;
        var outer = new Rect(inRect.x, top, inRect.width, inRect.yMax - footer - top);
        var view = new Rect(0f, 0f, outer.width - 16f, viewHeight);
        Widgets.BeginScrollView(outer, ref scroll, view);
        float y = 0f;
        if (second != null) y = CargoWindowParts.Side(y, view.width, there, first.LabelShortCap, OtherLabel) + 6f;
        y = CargoWindowParts.Side(y, view.width, back, OtherLabel, first.LabelShortCap);
        Widgets.EndScrollView();
        viewHeight = y + 8f;

        float line = inRect.yMax - footer + 2f;
        float given = moves.Where(m => !m.back).Sum(m => m.Kilograms), gained = moves.Where(m => m.back).Sum(m => m.Kilograms);
        CargoWindowParts.LoadLine(new Rect(inRect.x, line, inRect.width, LineHeight), first, gained - given);
        if (second != null) CargoWindowParts.LoadLine(new Rect(inRect.x, line + LineHeight, inRect.width, LineHeight), second, given - gained);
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
