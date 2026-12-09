using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Leaving a place with goods left in a vehicle (Framework 0.568.0; the owner's report of 10 Dec 2026: forming a caravan at a camp to move goods
/// from a HEMTT to an Osprey lost the HEMTT's whole load). When a caravan forms again to leave a place, the game sets down on the ground every
/// good a member carries that is not ticked to go, and the place, with what lies on its ground, is often gone once everyone has left. Goods in a
/// vehicle are easily missed in that list, and the game gives no warning; nor does forming a caravan choose which vehicle carries what (it fills
/// the one with the most room). So the player is asked first, with the goods named, and told how to move goods between vehicles instead.
/// </summary>
public static class ReformCargo
{
    /// <summary>Each vehicle going with the caravan, and what of its cargo would be set down and left: by the game's own matching of goods to rows.</summary>
    public static List<(VehiclePawn vehicle, Thing thing, int count)> LeftBehind(List<TransferableOneWay> rows)
    {
        var left = new List<(VehiclePawn, Thing, int)>();
        // How many of each row are still to go, as the game counts them down over the carriers' goods.
        var toGo = new Dictionary<TransferableOneWay, int>();
        // Every member's goods take from the rows, people's too, as the game's own counting does; only vehicles' are reported.
        List<Pawn> members = TransferableUtility.GetPawnsFromTransferables(rows);
        foreach (Pawn member in members.Where(m => m is not VehiclePawn).Concat(members.Where(m => m is VehiclePawn)))
        {
            if (!Dialog_FormCaravan.CanListInventorySeparately(member) || member.inventory?.innerContainer is not { } held) continue;
            for (int i = held.Count - 1; i >= 0; i--)
            {
                Thing thing = held[i];
                if (thing is Pawn) continue;
                TransferableOneWay? row = TransferableUtility.TransferableMatchingDesperate(thing, rows, TransferAsOneMode.PodsOrCaravanPacking);
                int remaining = row == null ? 0 : toGo.TryGetValue(row, out int counted) ? counted : row.CountToTransfer;
                int going = System.Math.Min(remaining, thing.stackCount);
                if (row != null) toGo[row] = remaining - going;
                if (member is VehiclePawn vehicle && thing.stackCount > going) left.Add((vehicle, thing, thing.stackCount - going));
            }
        }
        return left;
    }

    /// <summary>The question, or null when nothing in a vehicle would be left.</summary>
    public static string? Question(List<TransferableOneWay> rows, out VehiclePawn? first)
    {
        List<(VehiclePawn vehicle, Thing thing, int count)> left = LeftBehind(rows);
        first = left.Count > 0 ? left[0].vehicle : null;
        if (left.Count == 0) return null;
        string list = left.Select(l => "PhobosReformCargo_Line".Translate(l.thing.LabelNoCount.Named("GOODS"), l.count.Named("COUNT"), l.vehicle.LabelShort.Named("VEHICLE")).Resolve())
            .ToLineList("  - ");
        return "PhobosReformCargo_Question".Translate(list.Named("GOODS")).Resolve();
    }
}

/// <summary>
/// Asks before a caravan forms again and leaves vehicle cargo behind (<see cref="ReformCargo"/>). A prefix on the window's Send, first in line so it
/// asks before Vehicle Framework's own prefix takes the send over; it skips the original only to ask, and the player's yes sends it on through
/// the same method with the question answered. A forming caravan (not a reform) and a reform with no vehicle cargo left pass untouched.
/// </summary>
[HarmonyPatch(typeof(Dialog_FormCaravan), "TrySend")]
[HarmonyPriority(Priority.First)]
public static class ReformCargoAsks
{
    static bool answered;

    public static bool Prefix(Dialog_FormCaravan __instance, bool ___reform)
    {
        if (!___reform || answered) return true;
        string? question = ReformCargo.Question(__instance.transferables, out VehiclePawn? first);
        if (question == null) return true;
        // Seen in play (row 2177): the player was asked before vehicle cargo was left behind.
        if (Seen.Wants("vehicles.reform-cargo-asked", first)) Seen.Note("vehicles.reform-cargo-asked", first, first?.LabelShort);
        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(question, () =>
        {
            answered = true;
            try { AccessTools.Method(typeof(Dialog_FormCaravan), "TrySend").Invoke(__instance, null); }
            finally { answered = false; }
        }, destructive: true));
        return false;
    }
}
