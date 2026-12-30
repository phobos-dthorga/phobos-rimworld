using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>A parked vehicle's Move cargo button, and Stop moving cargo while goods wait to go. Presentation: the window and <see cref="CargoMoves.Cancel"/> act.</summary>
public static class CargoMoveButtons
{
    static readonly Texture2D MoveIcon = SystemIcons.For("UI/Commands/LoadTransporter");
    static readonly Texture2D StopIcon = SystemIcons.For("UI/Designators/Cancel");

    public static IEnumerable<Gizmo> For(VehiclePawn vehicle)
    {
        VehiclePawn? nearest = Dialog_PhobosMoveCargo.Partners(vehicle).FirstOrDefault();
        var move = new Command_Action
        {
            defaultLabel = "PhobosCargoMove_Button".Translate(),
            defaultDesc = "PhobosCargoMove_ButtonDesc".Translate(vehicle.LabelShort.Named("VEHICLE")),
            icon = MoveIcon,
            action = () =>
            {
                if (Dialog_PhobosMoveCargo.Partners(vehicle).FirstOrDefault() is { } other) Find.WindowStack.Add(new Dialog_PhobosMoveCargo(vehicle, other));
            },
        };
        if (nearest == null) move.Disable("PhobosCargoMove_NoPartner".Translate());
        yield return move.In(BarFamilyDefOf.PhobosBar_Cargo, "cargo.move");
        if (CargoMoves.Pending(vehicle))
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosCargoMove_Stop".Translate(),
                defaultDesc = "PhobosCargoMove_StopDesc".Translate(vehicle.LabelShort.Named("VEHICLE")),
                icon = StopIcon,
                action = () => CargoMoves.Cancel(vehicle),
            };
        }
    }
}

/// <summary>
/// Moving goods between two of the player's parked vehicles on a map (Framework 0.568.0; the owner's card of 10 Dec 2026). Laid out as the
/// townsfolk's cargo window (<see cref="Dialog_PhobosTownCargo"/>): the two vehicles, what each carries with the game's own count box and
/// arrows, both ways in one order, and each vehicle's load after it. Presentation only: <see cref="CargoMoves"/> orders it and haulers carry it.
/// </summary>
public class Dialog_PhobosMoveCargo : KitDialog
{
    const float PickHeight = 32f;
    const float LineHeight = 24f;

    VehiclePawn first;
    VehiclePawn second;
    readonly List<TransferableOneWay> there = new();
    readonly List<TransferableOneWay> back = new();
    Vector2 scroll;
    float viewHeight = 400f;

    protected override Vector2 WantedSize => new(760f, 760f);

    protected override string Title => "PhobosCargoMove_Title".Translate();

    public Dialog_PhobosMoveCargo(VehiclePawn first, VehiclePawn second)
    {
        this.first = first;
        this.second = second;
        Fill();
    }

    /// <summary>The player's other parked vehicles on this vehicle's map, nearest first: the ones goods can be moved to.</summary>
    public static List<VehiclePawn> Partners(VehiclePawn vehicle) =>
        MapVehicles.Players(vehicle.Map).Where(v => v != vehicle && v.Spawned && v.inventory != null && !v.Drafted)
            .OrderBy(v => v.Position.DistanceToSquared(vehicle.Position)).ToList();

    void Fill()
    {
        there.Clear();
        back.Clear();
        foreach (Thing thing in TownHelp.CargoOf(first)) TransferRows.Add(there, thing);
        foreach (Thing thing in TownHelp.CargoOf(second)) TransferRows.Add(back, thing);
    }

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        float top = inRect.y;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, KitColours.Quiet))
        {
            string hint = "PhobosCargoMove_Hint".Translate().Resolve();
            float h = Text.CalcHeight(hint, inRect.width);
            Widgets.Label(new Rect(inRect.x, top, inRect.width, h), hint);
            top += h + 6f;
        }
        float half = (inRect.width - 10f) / 2f;
        if (Widgets.ButtonText(new Rect(inRect.x, top, half, PickHeight), first.LabelShortCap)) Pick(isFirst: true);
        if (Widgets.ButtonText(new Rect(inRect.x + half + 10f, top, half, PickHeight), second.LabelShortCap)) Pick(isFirst: false);
        top += PickHeight + 6f;

        List<TownCargoMove> moves = CargoWindowParts.Moves(there, back);
        float footer = 36f + 6f + LineHeight * 2f;
        var outer = new Rect(inRect.x, top, inRect.width, inRect.yMax - footer - top);
        var view = new Rect(0f, 0f, outer.width - 16f, viewHeight);
        Widgets.BeginScrollView(outer, ref scroll, view);
        float y = CargoWindowParts.Side(0f, view.width, there, first.LabelShortCap, second.LabelShortCap) + 6f;
        y = CargoWindowParts.Side(y, view.width, back, second.LabelShortCap, first.LabelShortCap);
        Widgets.EndScrollView();
        viewHeight = y + 8f;

        float line = inRect.yMax - footer + 2f;
        float given = moves.Where(m => !m.back).Sum(m => m.Kilograms), gained = moves.Where(m => m.back).Sum(m => m.Kilograms);
        CargoWindowParts.LoadLine(new Rect(inRect.x, line, inRect.width, LineHeight), first, gained - given);
        CargoWindowParts.LoadLine(new Rect(inRect.x, line + LineHeight, inRect.width, LineHeight), second, given - gained);

        string? refusal = Refusal(moves, given, gained);
        var bottom = new Rect(inRect.x, inRect.yMax - 36f, inRect.width, 36f);
        if (refusal != null)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleLeft, PhobosWidgets.Caution)) Widgets.Label(new Rect(bottom.x, bottom.y, bottom.width - 230f, bottom.height), refusal);
        }
        if (Widgets.ButtonText(new Rect(bottom.xMax - 220f, bottom.y, 220f, bottom.height), "PhobosCargoMove_Confirm".Translate(), active: refusal == null) && refusal == null)
        {
            CargoMoves.Order(first, second, moves);
            Close();
        }
    }

    string? Refusal(List<TownCargoMove> moves, float given, float gained)
    {
        if (moves.Count == 0) return "PhobosTownHelp_NothingChosen".Translate().Resolve();
        if (TownHelpRule.Overloads(TownTrade.RoomIn(first), gained, given)) return "PhobosTownHelp_Overloads".Translate(first.LabelShort.Named("VEHICLE")).Resolve();
        if (TownHelpRule.Overloads(TownTrade.RoomIn(second), given, gained)) return "PhobosTownHelp_Overloads".Translate(second.LabelShort.Named("VEHICLE")).Resolve();
        return null;
    }

    void Pick(bool isFirst)
    {
        var options = new List<FloatMenuOption>();
        foreach (VehiclePawn vehicle in MapVehicles.Players(first.Map).Where(v => v.Spawned && v.inventory != null && !v.Drafted))
        {
            VehiclePawn picked = vehicle;
            options.Add(new FloatMenuOption(picked.LabelShortCap, () => Choose(isFirst, picked)));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    /// <summary>Picking the one already on the other side swaps the two.</summary>
    void Choose(bool isFirst, VehiclePawn picked)
    {
        if (isFirst)
        {
            if (picked == second) second = first;
            first = picked;
        }
        else
        {
            if (picked == first) first = second;
            second = picked;
        }
        Fill();
    }
}
