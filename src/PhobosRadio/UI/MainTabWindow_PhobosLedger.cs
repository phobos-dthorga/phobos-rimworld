using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>The bottom-bar button; its setting hides it without a restart.</summary>
public class MainButtonWorker_PhobosLedger : MainButtonWorker_ToggleTab
{
    public override bool Visible => base.Visible && RadioMod.Settings.creditUnions;
}

/// <summary>The button's picture: the game's own silver, which always exists, until art of our own is picked.</summary>
[StaticConstructorOnStartup]
static class LedgerButtonIcon
{
    static LedgerButtonIcon()
    {
        if (DefDatabase<MainButtonDef>.GetNamedSilentFail("PhobosLedger") is { } def && ThingDefOf.Silver.uiIcon is { } icon)
            AccessTools.Field(typeof(MainButtonDef), "icon")?.SetValue(def, icon);
    }
}

/// <summary>
/// The Ledger (Radio 0.342.0; MD18, the owner's card: "its own bottom-bar page", built from the kit): the colony's accounts at towns' credit
/// unions. Tiles for the totals, a strip of views, a row per account with the balance as last heard (faint and dated when something changed
/// since) and its last 60 days on a time strip, and a view of where the silver came from as bands. Presentation only, from saved figures:
/// the rows are rebuilt only when the books change.
/// </summary>
public sealed class MainTabWindow_PhobosLedger : KitMainTab
{
    const float RowHeight = 58f, Gap = 8f, NameWidth = 220f, BalanceWidth = 200f, StripDays = 60f;
    const string Strip = "PhobosLedger";
    const string ViewAccounts = "accounts", ViewFlow = "flow";

    static readonly Color PaidIn = KitColours.Good, TakenOut = KitColours.Caution, Dividend = new(0.45f, 0.70f, 0.95f), Honoured = KitColours.Bad,
        Unknown = new(1f, 1f, 1f, 0.12f);

    Vector2 scroll;
    int builtFor = -1;
    readonly List<KitTile> tiles = new();

    protected override Vector2 WantedSize => new(1100f, 600f);

    static List<KitView> Views => new()
    {
        new(ViewAccounts, "PhobosLedger_ViewAccounts".Translate().Resolve()),
        new(ViewFlow, "PhobosLedger_ViewFlow".Translate().Resolve(), "PhobosLedger_ViewFlowTip".Translate().Resolve()),
    };

    protected override void DrawBody(Rect inRect)
    {
        Rebuild();
        float y = inRect.y;
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(inRect.x, y, inRect.width, 34f), "PhobosLedger_Title".Translate());
        y += 36f;
        y += KitTiles.Grid(new Rect(inRect.x, y, inRect.width, 0f), tiles, tiles.Count) + Gap;
        string view = KitViews.Strip(new Rect(inRect.x, y, inRect.width, KitViews.Height), Strip, Views);
        y += KitViews.Height + Gap;
        var rest = new Rect(inRect.x, y, inRect.width, inRect.yMax - y);
        IReadOnlyList<CreditUnionAccount> accounts = CreditUnion.Accounts;
        if (accounts.Count == 0)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(rest, "PhobosLedger_None".Translate());
            return;
        }
        if (view == ViewFlow) DrawFlow(rest, accounts);
        else DrawAccounts(rest, accounts);
    }

    /// <summary>The tiles, rebuilt only when the books change.</summary>
    void Rebuild()
    {
        int version = GameComponent_PhobosCreditUnion.Current?.Version ?? 0;
        if (version == builtFor) return;
        builtFor = version;
        IReadOnlyList<CreditUnionAccount> accounts = CreditUnion.Accounts;
        int known = accounts.Sum(account => account.known), onWay = accounts.Sum(account => account.onWay.Count);
        int nextDividend = accounts.Count == 0 ? 0
            : accounts.Min(account => account.lastDividendDay + LedgerRule.DaysPerQuarter) - GenDate.DaysPassed;
        tiles.Clear();
        tiles.Add(new("PhobosLedger_TileKnown".Translate().Resolve(), known.ToString(), KitColours.Good, "PhobosLedger_TileKnownTip".Translate().Resolve()));
        tiles.Add(new("PhobosLedger_TileAccounts".Translate().Resolve(), accounts.Count.ToString(), Color.white));
        tiles.Add(new("PhobosLedger_TileOnWay".Translate().Resolve(), onWay.ToString(), onWay > 0 ? KitColours.Caution : KitColours.Quiet,
            "PhobosLedger_TileOnWayTip".Translate().Resolve()));
        tiles.Add(new("PhobosLedger_TileDividend".Translate().Resolve(), accounts.Count == 0 ? "-" : "PhobosLedger_Days".Translate(Mathf.Max(0, nextDividend).Named("DAYS")).Resolve(),
            Dividend, "PhobosLedger_TileDividendTip".Translate((RadioRulesDef.Current.creditUnionDividendYearly * 100f).ToString("0.#").Named("RATE")).Resolve()));
    }

    void DrawAccounts(Rect area, IReadOnlyList<CreditUnionAccount> accounts)
    {
        var view = new Rect(0f, 0f, area.width - 16f, accounts.Count * RowHeight);
        Widgets.BeginScrollView(area, ref scroll, view);
        for (int i = 0; i < accounts.Count; i++)
        {
            float top = i * RowHeight;
            if (!KitRows.InView(top, RowHeight, scroll, area.height)) continue;
            DrawAccount(new Rect(0f, top, view.width, RowHeight - 2f), i, accounts[i]);
        }
        Widgets.EndScrollView();
    }

    void DrawAccount(Rect row, int index, CreditUnionAccount account)
    {
        KitRows.Row(row, index);
        KitRows.Edge(row, account.trusted ? KitColours.Good : KitColours.Quiet);
        var inner = row.ContractedBy(6f);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
        {
            Widgets.Label(new Rect(inner.x + 4f, inner.y, NameWidth, 24f), account.townName);
            KitRows.Pill(inner.x + 4f, inner.y + 24f, account.trusted ? "PhobosLedger_Trusted".Translate().Resolve() : "PhobosLedger_Member".Translate().Resolve(),
                account.trusted ? KitColours.Good : KitColours.Quiet);
            var balance = new Rect(inner.x + NameWidth, inner.y, BalanceWidth, inner.height);
            using (new TextBlock(account.Behind ? KitColours.Quiet : Color.white))
                Widgets.Label(new Rect(balance.x, balance.y, balance.width, 24f), account.knownAt < 0 ? "-" : account.known.ToString());
            using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
                Widgets.Label(new Rect(balance.x, balance.y + 24f, balance.width, 20f), account.Behind
                    ? "PhobosLedger_AsOf".Translate(account.KnownDate.Named("DATE")).Resolve() + " " + "PhobosLedger_Behind".Translate().Resolve()
                    : "PhobosLedger_AsOf".Translate(account.KnownDate.Named("DATE")).Resolve());
            TooltipHandler.TipRegion(balance, "PhobosLedger_BalanceTip".Translate(account.balance.ToString().Named("BOOKS"), account.share.Named("SHARE")).Resolve());
        }
        var strip = new Rect(inner.x + NameWidth + BalanceWidth, inner.y + (inner.height - KitTimeStrip.Height) / 2f, inner.xMax - inner.x - NameWidth - BalanceWidth - 4f, KitTimeStrip.Height);
        KitTimeStrip.Draw(strip, Spans(account), now: 1f, divisions: 4);
        TooltipHandler.TipRegion(strip, "PhobosLedger_StripTip".Translate(((int)StripDays).Named("DAYS")).Resolve());
        if (Widgets.ButtonInvisible(row) && account.town is { Destroyed: false } town)
        {
            CameraJumper.TryJumpAndSelect(town);
            Find.MainTabsRoot.EscapeCurrentTab();
        }
    }

    /// <summary>The last 60 days: each change a short mark in its colour, the stretch since the last statement that came faint (not known).</summary>
    static List<KitSpan> Spans(CreditUnionAccount account)
    {
        float now = Find.TickManager.TicksGame, from = now - StripDays * GenDate.TicksPerDay;
        float At(int tick) => Mathf.Clamp01((tick - from) / (now - from));
        var spans = new List<KitSpan>();
        if (account.Behind) spans.Add(new KitSpan(At(Mathf.Max(account.knownAt, 0)), 1f, Unknown));
        foreach (CreditUnionEntry entry in account.entries)
        {
            if (entry.tick < from) continue;
            float at = At(entry.tick);
            spans.Add(new KitSpan(Mathf.Max(0f, at - 0.004f), Mathf.Min(1f, at + 0.004f), ColourOf(entry.kind)));
        }
        return spans;
    }

    static Color ColourOf(int kind) => kind switch
    {
        CreditUnionEntry.TakenOut => TakenOut,
        CreditUnionEntry.Dividend => Dividend,
        CreditUnionEntry.Honoured => Honoured,
        _ => PaidIn,
    };

    /// <summary>Where the silver in each account came from, as bands: paid in, dividends, honoured after a fall.</summary>
    static void DrawFlow(Rect area, IReadOnlyList<CreditUnionAccount> accounts)
    {
        int[] kinds = { CreditUnionEntry.PaidIn, CreditUnionEntry.Dividend, CreditUnionEntry.Honoured };
        var left = new List<KitBandBox>();
        for (int k = 0; k < kinds.Length; k++)
        {
            int sum = accounts.Sum(account => Sum(account, kinds[k]));
            string label = k switch { 0 => "PhobosLedger_FlowPaidIn".Translate().Resolve(), 1 => "PhobosLedger_FlowDividend".Translate().Resolve(), _ => "PhobosLedger_FlowHonoured".Translate().Resolve() };
            left.Add(new KitBandBox(label, sum.ToString(), ColourOf(kinds[k]), label + ": " + sum.ToString()));
        }
        var right = accounts.Select(account => new KitBandBox(account.townName, account.balance.ToString(), account.trusted ? KitColours.Good : KitColours.Quiet,
            "PhobosLedger_BalanceTip".Translate(account.balance.ToString().Named("BOOKS"), account.share.Named("SHARE")).Resolve())).ToList();
        var bands = new List<KitBand>();
        for (int k = 0; k < kinds.Length; k++)
            for (int a = 0; a < accounts.Count; a++)
            {
                int sum = Sum(accounts[a], kinds[k]);
                if (sum > 0) bands.Add(new KitBand(k, a, sum, left[k].Label + " → " + accounts[a].townName + ": " + sum.ToString()));
            }
        if (bands.Count == 0)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(area, "PhobosLedger_NoFlow".Translate());
            return;
        }
        KitBands.Draw(area, left, right, bands);
    }

    /// <summary>What came in of one kind, among the entries the account keeps.</summary>
    static int Sum(CreditUnionAccount account, int kind) => account.entries.Where(entry => (entry.kind == kind || kind == CreditUnionEntry.PaidIn && entry.kind == CreditUnionEntry.Joined) && entry.amount > 0).Sum(entry => entry.amount);
}
