using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// What the two windows for moving goods between vehicles share (Framework 0.568.0, taken out of the townsfolk's cargo window when the parked
/// one joined it): one way's goods with All and None, a vehicle's load after the move, and the moves chosen, stack by stack. Drawing only.
/// </summary>
public static class CargoWindowParts
{
    /// <summary>One way's goods, with buttons for all of them and none; returns where what is below starts.</summary>
    public static float Side(float y, float width, List<TransferableOneWay> items, string from, string to)
    {
        float below = TransferRows.Section(y, width, "PhobosTownHelp_CargoWay".Translate(from.Named("FROM"), to.Named("TO")));
        if (items.Count > 0)
        {
            if (Widgets.ButtonText(new Rect(width - 170f, y + 1f, 80f, TransferRows.HeaderHeight - 4f), "PhobosTownHelp_All".Translate())) foreach (TransferableOneWay item in items) item.AdjustTo(item.MaxCount);
            if (Widgets.ButtonText(new Rect(width - 84f, y + 1f, 80f, TransferRows.HeaderHeight - 4f), "PhobosTownHelp_None".Translate())) foreach (TransferableOneWay item in items) item.AdjustTo(0);
        }
        return TransferRows.Draw(below, width, items, "PhobosTownHelp_CargoEmpty".Translate(from.Named("FROM")));
    }

    /// <summary>The vehicle's load after the move, in the caution colour when over what it can carry.</summary>
    public static void LoadLine(Rect rect, VehiclePawn vehicle, float change)
    {
        float capacity = vehicle.GetStatValue(VehicleStatDefOf.CargoCapacity);
        float after = capacity - TownTrade.RoomIn(vehicle) + change;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, after > capacity + TownHelpRule.Slack ? PhobosWidgets.Caution : Color.white))
            Widgets.Label(rect, "PhobosTownHelp_CargoLoad".Translate(vehicle.LabelShortCap.Named("VEHICLE"), after.ToStringMass().Named("LOAD"), capacity.ToStringMass().Named("CAPACITY")));
    }

    /// <summary>What is chosen, stack by stack, as the game's transfers take from a row: <paramref name="there"/> first to second, <paramref name="back"/> the other way.</summary>
    public static List<TownCargoMove> Moves(List<TransferableOneWay> there, List<TransferableOneWay> back)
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
}
