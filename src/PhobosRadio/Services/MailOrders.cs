using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Something a town is asked for again and again. Saved.</summary>
public sealed class MailOrder : IExposable
{
    public SatelliteMailDef? def;
    public MapParent? home;
    public Settlement? town;
    public string townName = "?";
    public int days;
    /// <summary>When it is sent next, in ticks since the year nought.</summary>
    public long nextAt;
    /// <summary>Why it has not gone though it is time, as last looked at: never saved.</summary>
    internal string? waits;

    public void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving && home is { Destroyed: true }) home = null;
        if (Scribe.mode == LoadSaveMode.Saving && town is { Destroyed: true }) town = null;
        Scribe_Defs.Look(ref def, "PhobosKind");
        Scribe_References.Look(ref home, "PhobosHome");
        Scribe_References.Look(ref town, "PhobosTown");
        Scribe_Values.Look(ref townName, "PhobosTownName", "?");
        Scribe_Values.Look(ref days, "PhobosDays");
        Scribe_Values.Look(ref nextAt, "PhobosNextAt");
    }
}

/// <summary>
/// Standing orders (Radio 0.191.0; docs/development/radio-mail.md, ML22): what a town is asked for every few days with nobody having to think of it. One goes when it is due and
/// something would carry it; until then it waits, and says why. Only what costs no goodwill can be ordered, so an order never spends anything but time on the air.
/// <para>Cost: nothing with none. With some, one of them looked at every <see cref="LookTicks"/> ticks, and only one that is due asks what would carry it.</para>
/// </summary>
public static class MailOrders
{
    /// <summary>The most there may be [authored]: one for each of some towns, and still a list that can be read.</summary>
    public const int Most = 12;
    /// <summary>At <see cref="Most"/>, each is looked at once in a game hour.</summary>
    public const int LookTicks = GenDate.TicksPerHour / Most;

    static List<MailOrder> orders = new();
    static int next;

    public static IReadOnlyList<MailOrder> Orders => orders;

    public static void Clear()
    {
        orders = new List<MailOrder>();
        next = 0;
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref orders, "PhobosRadioMailOrders", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        orders ??= new List<MailOrder>();
        orders.RemoveAll(static order => order?.def == null || order.town == null);
    }

    public static MailOrder? Of(SatelliteMailDef def, MapParent home, MapParent town) => orders.Find(order => order.def == def && order.town == town && order.home == home);

    /// <summary>Has a town asked for something every so many days from now on; none ends it.</summary>
    public static void Set(SatelliteMailDef def, Map home, Settlement town, int days)
    {
        MailOrder? order = Of(def, home.Parent, town);
        if (days <= 0)
        {
            if (order != null) End(order);
            return;
        }
        if (!def.repeatDays.Contains(days)) return;
        if (order == null)
        {
            if (orders.Count >= Most)
            {
                Messages.Message("PhobosRadioAsk_OrdersFull".Translate(Most.Named("MOST")), MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
            long now = Find.TickManager.TicksAbs;
            // Asked for a day ago already: the first goes when that has had its days.
            long first = SatelliteMail.LastSent(def, town) is { } last ? now - Find.TickManager.TicksGame + last + days * GenDate.TicksPerDay : now;
            orders.Add(order = new MailOrder { def = def, home = home.Parent, town = town, townName = town.LabelCap, nextAt = System.Math.Max(now, first) });
        }
        else order.nextAt += (days - order.days) * GenDate.TicksPerDay;
        order.days = days;
        Messages.Message("PhobosRadioAsk_OrderSet".Translate(def.label.Named("KIND"), town.LabelCap.Named("TOWN"), days.Named("DAYS")), MessageTypeDefOf.TaskCompletion, historical: false);
        if (Seen.Wants("radio.mail-order", null, "set")) Seen.Note("radio.mail-order", null, def.label + " from " + town.LabelCap, "set", new[] { new KeyValuePair<string, double>("days", days) });
        Look(order);
    }

    public static void End(MailOrder order)
    {
        if (!orders.Remove(order)) return;
        Messages.Message("PhobosRadioAsk_OrderEnded".Translate((order.def?.label ?? "?").Named("KIND"), order.townName.Named("TOWN")), MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>The next of them in turn.</summary>
    internal static void LookAtNext()
    {
        if (orders.Count == 0) return;
        next = (next + 1) % orders.Count;
        Look(orders[next]);
    }

    static void Look(MailOrder order)
    {
        if (order.def is not { } def || order.town is not { Destroyed: false } town)
        {
            orders.Remove(order);
            Messages.Message("PhobosRadioAsk_OrderTownGone".Translate((order.def?.label ?? "?").Named("KIND"), order.townName.Named("TOWN")), MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        long now = Find.TickManager.TicksAbs;
        order.waits = null;
        if (now < order.nextAt || SatelliteMail.HomeOf(order.home) is not { } home) return;
        // A home that has flown on leaves its orders to whichever takes its mail.
        order.home = home.Parent;
        if (SatelliteMail.Items.Any(item => item.def == def && item.town == town)) order.waits = "PhobosRadioAsk_OrderUnderWay".Translate().Resolve();
        else order.waits = SatelliteMail.Refusal(def, home, town);
        if (order.waits != null) return;
        long late = now - order.nextAt;
        order.nextAt = AskedRule.NextAt(order.nextAt, now, order.days, GenDate.TicksPerDay);
        SatelliteMail.Send(def, home, town, quiet: true);
        if (Seen.Wants("radio.mail-order", null, "sent")) Seen.Note("radio.mail-order", null, def.label + " from " + town.LabelCap, "sent", new[] { new KeyValuePair<string, double>("hoursLate", late / (double)GenDate.TicksPerHour) });
    }

    /// <summary>For testing: every order is due now.</summary>
    internal static int AllDue()
    {
        foreach (MailOrder order in orders.ToList())
        {
            order.nextAt = Find.TickManager.TicksAbs;
            Look(order);
        }
        return orders.Count;
    }
}
