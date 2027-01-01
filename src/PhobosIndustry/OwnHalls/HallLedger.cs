using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Pits;
using Phobos.Industry.Rules;
using Phobos.Radio.UI;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>A line of the list: what it is, how it does, and whether all is well with it.</summary>
public sealed record HallLedgerRow(int Id, string Name, string Line, bool Well);

/// <summary>An order that can be given from the page.</summary>
public sealed record HallLedgerOrder(string Label, string Tip, string? Refused, Action Act);

/// <summary>What the page shows of the one chosen.</summary>
public sealed record HallLedgerDetail(PitPage Page, IReadOnlyList<HallLedgerOrder> Orders);

/// <summary>
/// The Ledger's page "Your halls" (D'thorga Industry 0.27.0; docs/development/world/world-industry.md, "Where it is set"): every hall and pit of the colony's in a line each, and the one chosen with its figures and
/// every order that can be given from home. Presentation only: the halls decide. The list goes by the arrow keys too. Cost: worked out once a second while it is open.
/// </summary>
[StaticConstructorOnStartup]
public static class HallLedger
{
    const string Key = "ownhalls";
    const float ListWidth = 300f, Row = 46f, Gap = 12f, ButtonHigh = 30f;

    static readonly KitScroll list = new(), detail = new();
    static List<HallLedgerRow> rows = new();
    static HallLedgerDetail? shown;
    static int chosen = -1;
    static float readAt = -1f;

    static HallLedger() => LedgerPages.Register(new LedgerPage(Key, static () => "PhobosHall_LedgerPage".Translate().Resolve(), static () => "PhobosHall_LedgerTip".Translate().Resolve(), Draw,
        static () => Current.Game != null && HallFounding.Costs != null));

    static void Read()
    {
        if (Time.realtimeSinceStartup < readAt + 1f && readAt <= Time.realtimeSinceStartup) return;
        readAt = Time.realtimeSinceStartup;
        List<WorldObject> places = WorldObject_PhobosHall.All.Cast<WorldObject>().Concat(Find.WorldObjects.AllWorldObjects.Where(static each => each is WorldObject_PhobosPit)).ToList();
        rows = places.Select(static place => place is WorldObject_PhobosHall hall
            ? new HallLedgerRow(hall.ID, Named(hall), HallWords.Doing(hall), hall.Known.Stop is HallStop.None or HallStop.Enough)
            : new HallLedgerRow(place.ID, Named(place), PitWords.Lines((WorldObject_PhobosPit)place).FirstOrDefault() ?? "", PitWords.Idle((WorldObject_PhobosPit)place) == null)).ToList();
        if (!rows.Exists(static row => row.Id == chosen)) chosen = rows.FirstOrDefault()?.Id ?? -1;
        shown = places.Find(static place => place.ID == chosen) switch
        {
            WorldObject_PhobosHall hall => new HallLedgerDetail(hall.Page, hall.Orders().Select(static order => new HallLedgerOrder(order.Label, order.Desc, order.Refused, order.Act))
                .Append(Order(hall.People.HireButton())).Concat(hall.InTown ? InTown(hall) : Enumerable.Empty<HallLedgerOrder>()).Append(Show(hall)).ToList()),
            WorldObject_PhobosPit pit => new HallLedgerDetail(PitWords.Page(pit), new[] { Order(pit.People.HireButton()), Show(pit) }),
            _ => null,
        };
    }

    /// <summary>"Foundry, 12 km from Amber Eyrie".</summary>
    static string Named(WorldObject place) => place is WorldObject_PhobosHall { InTown: true } ? place.LabelCap : WorldPlaces.NearestHome(place.Tile, out float tiles) is { } home
        ? "PhobosHall_FarFrom".Translate(place.LabelCap.Named("HALL"), WorldPlaces.DistanceText(tiles).Named("FAR"), home.LabelCap.Named("HOME")).Resolve() : place.LabelCap;

    static HallLedgerOrder Order(Command_Action button) => new(button.defaultLabel, button.defaultDesc, button.Disabled ? button.disabledReason : null, button.action);

    /// <summary>A hall in a town cannot be picked on the map, so the rest of its orders are given here too.</summary>
    static IEnumerable<HallLedgerOrder> InTown(WorldObject_PhobosHall hall) => new[] { hall.People.OutButton(), hall.SaleButton(), hall.DownButton() }.Concat(DebugSettings.ShowDevGizmos ? hall.DevButtons() : Enumerable.Empty<Command_Action>()).Select(Order);

    /// <summary>Opens the Ledger with this hall chosen.</summary>
    public static void Open(WorldObject_PhobosHall hall)
    {
        (chosen, readAt) = (hall.ID, -1f);
        MainTabWindow_PhobosLedger.OpenPage(Key);
    }

    static HallLedgerOrder Show(WorldObject place) => new("PhobosHall_Show".Translate().Resolve(), "PhobosHall_ShowTip".Translate().Resolve(), null, () =>
    {
        Find.MainTabsRoot.EscapeCurrentTab(playSound: false);
        CameraJumper.TryJumpAndSelect(place is WorldObject_PhobosHall hall ? hall.Look : place);
    });

    static void Draw(Rect area)
    {
        Read();
        if (rows.Count > 0 && Seen.Wants("industry.hall-ledger")) Seen.Note("industry.hall-ledger", null, rows.Count.ToString(), null, new[] { new KeyValuePair<string, double>("rows", rows.Count) });
        int next = Draw(area, rows, chosen, shown, rows.Count > 0 ? "" : Nothing());
        if (next == chosen) return;
        chosen = next;
        readAt = -1f;
        detail.ToTop();
    }

    /// <summary>What an empty page says: how one is begun, and with what.</summary>
    static string Nothing() => HallFounding.Costs is not { } costs ? "" : "PhobosHall_LedgerNone".Translate(costs.stages[0].CostText.Named("COST"), costs.MostPlaces.Named("PLACES")).Resolve();

    /// <summary>The page from what it shows: no game is asked, so it can be drawn without one. Returns the line chosen.</summary>
    public static int Draw(Rect area, IReadOnlyList<HallLedgerRow> rows, int chosen, HallLedgerDetail? shown, string nothing)
    {
        if (rows.Count == 0)
        {
            KitText.Quiet(new Rect(area.x, area.y, Mathf.Min(area.width, 640f), 0f), nothing);
            return chosen;
        }
        int at = Mathf.Max(0, rows.FirstIndexOf(row => row.Id == chosen));
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode is KeyCode.UpArrow or KeyCode.DownArrow)
        {
            at = Mathf.Clamp(at + (Event.current.keyCode == KeyCode.DownArrow ? 1 : -1), 0, rows.Count - 1);
            chosen = rows[at].Id;
            Event.current.Use();
        }
        Rect view = list.Begin(new Rect(area.x, area.y, ListWidth, area.height));
        for (int i = 0; i < rows.Count; i++)
        {
            var row = new Rect(0f, i * Row, view.width, Row);
            if (!list.InView(row.y, Row)) continue;
            KitRows.Row(row, i, rows[i].Id == chosen);
            KitRows.Edge(row, rows[i].Well ? KitColours.Good : KitColours.Caution);
            KitText.Cut(new Rect(row.x + 10f, row.y + 2f, row.width - 14f, 22f), rows[i].Name);
            KitText.Cut(new Rect(row.x + 10f, row.y + 24f, row.width - 14f, 18f), rows[i].Line, GameFont.Tiny, KitColours.Quiet);
            if (Widgets.ButtonInvisible(row)) chosen = rows[i].Id;
        }
        list.End(rows.Count * Row);
        if (shown == null) return chosen;

        var right = new Rect(area.x + ListWidth + Gap, area.y, area.width - ListWidth - Gap, area.height);
        // At most four abreast, so that every name has room.
        int across = Mathf.Clamp(shown.Orders.Count, 1, 4), down = (shown.Orders.Count + across - 1) / across;
        float wide = (right.width - Gap * (across - 1) / 2f) / across, high = down * (ButtonHigh + Gap / 2f);
        for (int i = 0; i < shown.Orders.Count; i++)
        {
            HallLedgerOrder order = shown.Orders[i];
            if (KitButtons.Act(new Rect(right.x + i % across * (wide + Gap / 2f), right.y + i / across * (ButtonHigh + Gap / 2f), wide, ButtonHigh), order.Label, order.Refused, order.Tip))
            {
                order.Act();
                readAt = -1f;
            }
        }
        Rect inner = detail.Begin(new Rect(right.x, right.y + high + Gap / 2f, right.width, right.height - high - Gap / 2f));
        WITab_PhobosPit.Draw(new Rect(0f, 0f, inner.width, 9999f), shown.Page);
        detail.End(WITab_PhobosPit.HeightOf(shown.Page, inner.width));
        return chosen;
    }
}
