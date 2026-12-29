using System;
using RimWorld;
using Verse;

namespace Phobos.Submarines;

/// <summary>
/// A part of a boat's price that falls due soon, or fell due and was not there (D'thorga Submarines 0.43.0; docs/development/strategic-submarine-order.md,
/// SO10): the alert counts down from the days her kind names, and says what is due, what the colony's trade beacons reach and what missing it costs.
/// Presentation only: <see cref="VesselOrders.PaymentToWatch"/> answers.
/// <para>Cost: with no boat bought, one look at an empty list when the game asks; with one, the sums of one order, at most once every 250 ticks.</para>
/// </summary>
public class Alert_PhobosVesselPayment : Alert
{
    const int LookEvery = 250;

    // What was found at the last look, and when. Not saved: looked for again.
    OrderPayment? watch;
    int looked = -LookEvery;

    public Alert_PhobosVesselPayment() => defaultPriority = AlertPriority.High;

    OrderPayment? Watch()
    {
        if (GameComponent_PhobosVesselSales.Current is not { Orders.Count: > 0 }) return watch = null;
        int now = Find.TickManager.TicksGame;
        if (Math.Abs(now - looked) < LookEvery) return watch;
        looked = now;
        return watch = VesselOrders.PaymentToWatch();
    }

    public override AlertReport GetReport() => Watch() != null;

    public override string GetLabel() => Watch() is not { } due ? ""
        : due.Due ? "PhobosVesselOrder_AlertDue".Translate().Resolve()
        : due.Days <= 1 ? "PhobosVesselOrder_AlertSoonDay".Translate().Resolve()
        : "PhobosVesselOrder_AlertSoon".Translate(Math.Ceiling(due.Days).ToString("0").Named("DAYS")).Resolve();

    public override TaggedString GetExplanation()
    {
        if (Watch() is not { } due) return "";
        VesselOrder order = due.Order;
        NamedArgument vehicle = order.def.Vessel.label.Named("VEHICLE"), seller = order.seller.Name.Named("SELLER"), town = order.townName.Named("TOWN"),
            silver = due.Lacking.ToString("N0").Named("SILVER"), have = (VesselOrders.Purse()?.Silver ?? 0).ToString("N0").Named("HAVE"),
            paid = order.paid.ToString("N0").Named("PAID");
        return due.Due
            ? "PhobosVesselOrder_AlertDueDesc".Translate(vehicle, seller, town, silver, have, paid, due.WaitLeft.Named("DAYS"))
            : "PhobosVesselOrder_AlertSoonDesc".Translate(vehicle, seller, town, silver, have, paid, Math.Ceiling(due.Days).ToString("0").Named("DAYS"),
                ((int)order.def.waitDays).Named("WAIT"));
    }
}
