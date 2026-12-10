using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>The bottom-bar button; its setting hides it without a restart.</summary>
public class MainButtonWorker_PhobosLedger : MainButtonWorker_ToggleTab
{
    // Radio 0.384.0: or a page another part added has something to show (the harbourmaster's ledger, WB59).
    public override bool Visible => base.Visible && (RadioMod.Settings.creditUnions || RadioMod.Settings.livingEconomy || LedgerPages.AnyShown);
}

/// <summary>The crop insurance button's picture (CI): the game's own rice, which every game has, else its silver.</summary>
[StaticConstructorOnStartup]
static class InsureIcon
{
    public static readonly Texture2D? Icon = DefDatabase<ThingDef>.GetNamedSilentFail("RawRice")?.uiIcon ?? ThingDefOf.Silver.uiIcon;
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
public sealed partial class MainTabWindow_PhobosLedger : KitMainTab
{
    const float RowHeight = 58f, Gap = 8f, NameWidth = 220f, BalanceWidth = 200f, StripDays = 60f;
    const string Strip = "PhobosLedger";
    const string ViewAccounts = "accounts", ViewTransfers = "transfers", ViewFlow = "flow", ViewLoans = "loans";
    const float TransferButton = 96f, LoanButton = 86f, InsureButton = 104f;

    static readonly Color PaidIn = KitColours.Good, TakenOut = KitColours.Caution, Dividend = new(0.45f, 0.70f, 0.95f), Honoured = KitColours.Bad,
        Transfer = new(0.70f, 0.55f, 0.95f), Unknown = new(1f, 1f, 1f, 0.12f), VteColour = new(0.85f, 0.75f, 0.45f);

    Vector2 scroll;
    int builtFor = -1;
    readonly List<KitTile> tiles = new();

    protected override Vector2 WantedSize => new(1100f, 600f);

    // With the credit unions and the economy both off, only the pages other parts added are offered (Radio 0.384.0).
    static List<KitView> Views => PagesAdded(RadioMod.Settings.creditUnions || RadioMod.Settings.livingEconomy ? OwnViews : new());

    static List<KitView> OwnViews => new()
    {
        new(ViewAccounts, "PhobosLedger_ViewAccounts".Translate().Resolve()),
        new(ViewTransfers, "PhobosLedger_ViewTransfers".Translate().Resolve(), "PhobosLedger_ViewTransfersTip".Translate().Resolve()),
        new(ViewFlow, "PhobosLedger_ViewFlow".Translate().Resolve(), "PhobosLedger_ViewFlowTip".Translate().Resolve()),
        new(ViewLoans, "PhobosLedger_ViewLoans".Translate().Resolve(), "PhobosLedger_ViewLoansTip".Translate().Resolve()),
        // Radio 0.367.0 (EC6): the living economy.
        new(ViewEconomy, "PhobosLedger_ViewEconomy".Translate().Resolve(), "PhobosLedger_ViewEconomyTip".Translate().Resolve()),
        // The almanac (AL3): the economy's years, each named and told.
        new(ViewAlmanac, "PhobosLedger_ViewAlmanac".Translate().Resolve(), "PhobosLedger_ViewAlmanacTip".Translate().Resolve()),
    };

    /// <summary>Radio 0.384.0: the pages other parts added (<see cref="LedgerPages"/>), each once it has something to show.</summary>
    static List<KitView> PagesAdded(List<KitView> views)
    {
        foreach (LedgerPage page in LedgerPages.All)
            if (page.Shown()) views.Add(new KitView(page.Key, page.Label(), page.Tip()));
        return views;
    }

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
        // A page another part added draws itself from its own records (Radio 0.384.0).
        if (LedgerPages.Find(view) is { } added)
        {
            added.Draw(rest);
            if (Seen.Wants("radio.ledger.page", null, added.Key)) Seen.Note("radio.ledger.page", null, added.Key, added.Key);
            return;
        }
        // The economy's page needs no account, and is the only page with the credit unions switched off.
        if (view == ViewAlmanac)
        {
            DrawAlmanac(rest);
            return;
        }
        if (view == ViewEconomy || !RadioMod.Settings.creditUnions)
        {
            DrawEconomy(rest);
            return;
        }
        if (accounts.Count == 0 && !VteBanks.Ready)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(rest, "PhobosLedger_None".Translate());
            return;
        }
        if (view == ViewFlow) DrawFlow(rest, accounts);
        else if (view == ViewTransfers) DrawTransfers(rest);
        else if (view == ViewLoans) DrawLoans(rest);
        else DrawAccounts(rest, accounts);
    }

    /// <summary>The tiles, rebuilt only when the books change.</summary>
    void Rebuild()
    {
        int version = GameComponent_PhobosCreditUnion.Current?.Version ?? 0;
        if (version == builtFor) return;
        builtFor = version;
        IReadOnlyList<CreditUnionAccount> accounts = CreditUnion.Accounts;
        int known = accounts.Sum(account => account.known), onWay = accounts.Sum(account => account.onWay.Count + CreditUnion.InMail(account));
        int nextDividend = accounts.Count == 0 ? 0
            : accounts.Min(account => account.lastDividendDay + LedgerRule.DaysPerQuarter) - GenDate.DaysPassed;
        tiles.Clear();
        tiles.Add(new("PhobosLedger_TileKnown".Translate().Resolve(), known.ToString(), KitColours.Good, "PhobosLedger_TileKnownTip".Translate().Resolve()));
        tiles.Add(new("PhobosLedger_TileAccounts".Translate().Resolve(), accounts.Count.ToString(), Color.white));
        int moving = GameComponent_PhobosCreditUnion.Current?.Transfers.Count ?? 0;
        tiles.Add(new("PhobosLedger_TileTransfers".Translate().Resolve(), moving.ToString(), moving > 0 ? Transfer : KitColours.Quiet,
            "PhobosLedger_TileTransfersTip".Translate().Resolve()));
        tiles.Add(new("PhobosLedger_TileOnWay".Translate().Resolve(), onWay.ToString(), onWay > 0 ? KitColours.Caution : KitColours.Quiet,
            "PhobosLedger_TileOnWayTip".Translate().Resolve()));
        tiles.Add(new("PhobosLedger_TileDividend".Translate().Resolve(), accounts.Count == 0 ? "-" : "PhobosLedger_Days".Translate(Mathf.Max(0, nextDividend).Named("DAYS")).Resolve(),
            Dividend, "PhobosLedger_TileDividendTip".Translate((RadioRulesDef.Current.creditUnionDividendYearly * 100f).ToString("0.#").Named("RATE")).Resolve()));
    }

    void DrawAccounts(Rect area, IReadOnlyList<CreditUnionAccount> accounts)
    {
        // Slice E: Vanilla Trading Expanded's banks, when it is active, below ours; read when the books change, and once a second while open.
        if (vteFor != builtFor || Find.TickManager.TicksGame - vteAt > 60)
        {
            vte = VteBanks.All();
            (vteFor, vteAt) = (builtFor, Find.TickManager.TicksGame);
        }
        var view = new Rect(0f, 0f, area.width - 16f, (accounts.Count + vte.Count) * RowHeight);
        Widgets.BeginScrollView(area, ref scroll, view);
        for (int i = 0; i < accounts.Count + vte.Count; i++)
        {
            float top = i * RowHeight;
            if (!KitRows.InView(top, RowHeight, scroll, area.height)) continue;
            var row = new Rect(0f, top, view.width, RowHeight - 2f);
            if (i < accounts.Count) DrawAccount(row, i, accounts[i]);
            else DrawVteBank(row, i, vte[i - accounts.Count]);
        }
        Widgets.EndScrollView();
    }

    List<(Faction Faction, string Name, int Balance)> vte = new();
    int vteFor = -2, vteAt = -9999;

    /// <summary>A VTE faction bank's row: its name, its balance as VTE holds it now, and Send to one of our accounts.</summary>
    static void DrawVteBank(Rect row, int index, (Faction Faction, string Name, int Balance) bank)
    {
        KitRows.Row(row, index);
        KitRows.Edge(row, VteColour);
        var inner = row.ContractedBy(6f);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
        {
            Widgets.Label(new Rect(inner.x + 4f, inner.y, NameWidth + BalanceWidth, 24f), bank.Name);
            KitRows.Pill(inner.x + 4f, inner.y + 24f, "PhobosLedger_Vte".Translate().Resolve(), VteColour);
            Widgets.Label(new Rect(inner.x + NameWidth, inner.y, BalanceWidth, 24f), bank.Balance.ToString());
        }
        var send = new Rect(inner.xMax - TransferButton, inner.y + (inner.height - 28f) / 2f, TransferButton, 28f);
        IReadOnlyList<CreditUnionAccount> ours = CreditUnion.Accounts;
        string? refused = ours.Count == 0 ? "PhobosRadioBank_NoAccountYet".Translate().Resolve() : bank.Balance <= 0 ? "PhobosRadioVte_Short".Translate(0.Named("BALANCE")).Resolve() : null;
        TooltipHandler.TipRegion(send, refused ?? "PhobosLedger_VteSendTip".Translate(bank.Name.Named("BANK"), (VteBanks.Fee(bank.Faction) * 100f).ToString("0").Named("FEE")).Resolve());
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            if (!Widgets.ButtonText(send, "PhobosLedger_Transfer".Translate().Resolve())) return;
        if (refused != null)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Find.WindowStack.Add(new FloatMenu(ours.Select(to => new FloatMenuOption(to.townName, () =>
            Find.WindowStack.Add(new Dialog_Slider(amount => "PhobosLedger_VteFromAmount".Translate(amount.Named("AMOUNT"), to.townName.Named("TO"),
                    CreditUnion.VteTheirFee(bank.Faction, amount).Named("THEIRS"), CreditUnion.VteOurFee(to, bank.Faction, amount).Named("FEE")).Resolve(), 1, bank.Balance,
                amount => Messages.Message(CreditUnion.FromVte(bank.Faction, to, amount), MessageTypeDefOf.NeutralEvent, historical: false))))).ToList()));
    }

    void DrawAccount(Rect row, int index, CreditUnionAccount account)
    {
        KitRows.Row(row, index);
        // Slice C: a frozen account shows it, its reason on hover (CreditUnion.Frozen is cached every 250 ticks, so cheap to ask each frame).
        string? frozen = CreditUnion.Frozen(account);
        KitRows.Edge(row, frozen != null ? KitColours.Caution : account.trusted ? KitColours.Good : KitColours.Quiet);
        var inner = row.ContractedBy(6f);
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
        {
            Widgets.Label(new Rect(inner.x + 4f, inner.y, NameWidth, 24f), account.townName);
            float after = inner.x + 4f + KitRows.Pill(inner.x + 4f, inner.y + 24f, account.trusted ? "PhobosLedger_Trusted".Translate().Resolve() : "PhobosLedger_Member".Translate().Resolve(),
                account.trusted ? KitColours.Good : KitColours.Quiet);
            if (frozen != null)
            {
                float width = KitRows.Pill(after + 4f, inner.y + 24f, "PhobosLedger_Frozen".Translate().Resolve(), KitColours.Caution);
                TooltipHandler.TipRegion(new Rect(after + 4f, inner.y + 24f, width, KitRows.PillHeight), frozen);
            }
            var balance = new Rect(inner.x + NameWidth, inner.y, BalanceWidth, inner.height);
            using (new TextBlock(account.Behind ? KitColours.Quiet : Color.white))
                Widgets.Label(new Rect(balance.x, balance.y, balance.width, 24f), account.knownAt < 0 ? "-" : account.known.ToString());
            using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
                Widgets.Label(new Rect(balance.x, balance.y + 24f, balance.width, 20f), account.Behind
                    ? "PhobosLedger_AsOf".Translate(account.KnownDate.Named("DATE")).Resolve() + " " + "PhobosLedger_Behind".Translate().Resolve()
                    : "PhobosLedger_AsOf".Translate(account.KnownDate.Named("DATE")).Resolve());
            TooltipHandler.TipRegion(balance, "PhobosLedger_BalanceTip".Translate(account.balance.ToString().Named("BOOKS"), account.share.Named("SHARE")).Resolve());
        }
        var strip = new Rect(inner.x + NameWidth + BalanceWidth, inner.y + (inner.height - KitTimeStrip.Height) / 2f, inner.xMax - inner.x - NameWidth - BalanceWidth - TransferButton - LoanButton - InsureButton - 24f, KitTimeStrip.Height);
        DrawTransferButton(new Rect(inner.xMax - TransferButton, inner.y + (inner.height - 28f) / 2f, TransferButton, 28f), account);
        DrawLoanButton(new Rect(inner.xMax - TransferButton - LoanButton - 6f, inner.y + (inner.height - 28f) / 2f, LoanButton, 28f), account);
        DrawInsureButton(new Rect(inner.xMax - TransferButton - LoanButton - InsureButton - 12f, inner.y + (inner.height - 28f) / 2f, InsureButton, 28f), account);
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
        CreditUnionEntry.TakenOut or CreditUnionEntry.Paid or CreditUnionEntry.LoanRepaid or CreditUnionEntry.Premium => TakenOut,
        CreditUnionEntry.CoverPaid or CreditUnionEntry.Supplied => Dividend,
        CreditUnionEntry.Loan => KitColours.Caution,
        CreditUnionEntry.TransferOut or CreditUnionEntry.TransferIn or CreditUnionEntry.Refund => Transfer,
        CreditUnionEntry.Dividend => Dividend,
        CreditUnionEntry.Honoured => Honoured,
        _ => PaidIn,
    };

    /// <summary>
    /// Sends silver to another of the colony's accounts: a menu of the others, then the game's own slider for the amount, its fee shown as it
    /// moves. One call to <see cref="CreditUnion.Transfer"/>; refused, it says why.
    /// </summary>
    static void DrawTransferButton(Rect rect, CreditUnionAccount from)
    {
        var others = CreditUnion.Accounts.Where(each => each != from).ToList();
        string? refused = others.Count == 0 ? "PhobosLedger_NoOther".Translate().Resolve() : null;
        TooltipHandler.TipRegion(rect, refused ?? "PhobosLedger_TransferTip".Translate(from.townName.Named("TOWN")).Resolve());
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            if (!Widgets.ButtonText(rect, "PhobosLedger_Transfer".Translate().Resolve())) return;
        if (refused != null)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        var options = others.Select(to => new FloatMenuOption(to.townName, () => AskAmount(from, to))).ToList();
        // Slice E: Vanilla Trading Expanded's banks, when it is active.
        foreach ((Faction faction, string name, int _) in VteBanks.All())
            options.Add(new FloatMenuOption(name, () => AskVteAmount(from, faction, name)));
        Find.WindowStack.Add(new FloatMenu(options));
    }

    static void AskVteAmount(CreditUnionAccount from, Faction faction, string bank)
    {
        int most = LedgerRule.Free(from.balance, from.share);
        if (most <= 0)
        {
            Messages.Message("PhobosRadioBank_TransferShort".Translate(0.Named("AMOUNT"), 0.Named("FEE"), most.Named("FREE")).Resolve(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Find.WindowStack.Add(new Dialog_Slider(amount => "PhobosLedger_VteToAmount".Translate(amount.Named("AMOUNT"), bank.Named("BANK"),
                CreditUnion.VteOurFee(from, faction, amount).Named("FEE"), CreditUnion.VteTheirFee(faction, amount).Named("THEIRS")).Resolve(), 1, most,
            amount => Messages.Message(CreditUnion.ToVte(from, faction, amount), MessageTypeDefOf.NeutralEvent, historical: false)));
    }

    /// <summary>MD18 slice D: borrow from this account's town, a term from a menu, then the game's own slider, the total due shown as it moves.</summary>
    static void DrawLoanButton(Rect rect, CreditUnionAccount account)
    {
        string? refused = CreditUnion.LoanRefusal(account);
        TooltipHandler.TipRegion(rect, refused ?? "PhobosLedger_BorrowTip".Translate(account.townName.Named("TOWN"), CreditUnion.LoanLimit(account).Named("MOST"),
            (RadioRulesDef.Current.creditUnionLoanYearly * CreditUnion.Mood(account.town) * 100f).ToString("0.#").Named("RATE")).Resolve());
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            if (!Widgets.ButtonText(rect, "PhobosLedger_Borrow".Translate().Resolve())) return;
        if (refused != null)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        int most = CreditUnion.LoanLimit(account);
        float rate = RadioRulesDef.Current.creditUnionLoanYearly, mood = CreditUnion.Mood(account.town);
        Find.WindowStack.Add(new FloatMenu(LoanRule.Terms.Select(days => new FloatMenuOption("PhobosLedger_LoanTerm".Translate(days.Named("DAYS")).Resolve(), () =>
            Find.WindowStack.Add(new Dialog_Slider(amount => "PhobosLedger_LoanAmount".Translate(amount.Named("AMOUNT"), days.Named("DAYS"),
                    LoanRule.OwedOnDueDay(amount, rate, mood, days).Named("DUE")).Resolve(), 1, most,
                amount => Messages.Message(CreditUnion.TakeLoan(account, amount, days), MessageTypeDefOf.NeutralEvent, historical: false))))).ToList()));
    }

    /// <summary>
    /// Crop insurance (Radio 0.391.0, CI1 to CI4): with no policy, the game's own slider for the cover, its terms shown as it moves (the premium a
    /// quadrum, the line, how often the colony's tile fell below it and by how much, and that a strained union may pay in part); with one, its terms on
    /// hover and a menu to drop it. One call to <see cref="CreditUnion.TakeCover"/> or <see cref="CreditUnion.DropCover"/>; refused, it says why.
    /// </summary>
    static void DrawInsureButton(Rect rect, CreditUnionAccount account)
    {
        bool insured = account.cover > 0;
        string? refused = insured ? null : CreditUnion.CoverRefusal(account);
        TooltipHandler.TipRegion(rect, insured
            ? "PhobosLedger_InsuredTip".Translate(CreditUnion.CoverTerms(account, account.cover).Named("TERMS"), account.coverIn.Named("IN"), account.coverOut.Named("OUT")).Resolve()
            : refused ?? "PhobosLedger_InsureTip".Translate(account.townName.Named("TOWN")).Resolve());
        bool pressed;
        using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
            pressed = Widgets.ButtonText(rect, "");
        // Its own picture, the game's rice, which every game has; the game's silver if it were ever missing.
        if (InsureIcon.Icon is { } icon) GUI.DrawTexture(new Rect(rect.x + 6f, rect.y + 4f, 20f, 20f), icon);
        using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, refused == null ? Color.white : KitColours.Quiet))
            Widgets.Label(new Rect(rect.x + 24f, rect.y, rect.width - 26f, rect.height),
                insured ? "PhobosLedger_Insured".Translate().Resolve() : "PhobosLedger_Insure".Translate().Resolve());
        if (!pressed) return;
        if (refused != null)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (insured)
        {
            Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
            {
                new("PhobosLedger_InsureDrop".Translate().Resolve(), () => Messages.Message(CreditUnion.DropCover(account), MessageTypeDefOf.NeutralEvent, historical: false)),
            }));
            return;
        }
        Find.WindowStack.Add(new Dialog_Slider(cover => CreditUnion.CoverTerms(account, cover), CreditUnion.CoverLeast, CreditUnion.CoverMost(account),
            cover => Messages.Message(CreditUnion.TakeCover(account, cover), MessageTypeDefOf.NeutralEvent, historical: false)));
    }

    /// <summary>MD18 slice D: open loans, what each owes, its daily interest and due day, a strip of its term (overdue in the caution colour), and Repay.</summary>
    void DrawLoans(Rect area)
    {
        IReadOnlyList<CreditUnionLoan> loans = CreditUnion.Loans;
        if (loans.Count == 0)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(area, "PhobosLedger_NoLoans".Translate());
            return;
        }
        var view = new Rect(0f, 0f, area.width - 16f, loans.Count * RowHeight);
        Widgets.BeginScrollView(area, ref scroll, view);
        for (int i = 0; i < loans.Count; i++)
        {
            CreditUnionLoan loan = loans[i];
            Color colour = loan.Overdue ? KitColours.Bad : KitColours.Caution;
            var row = new Rect(0f, i * RowHeight, view.width, RowHeight - 2f);
            KitRows.Row(row, i);
            KitRows.Edge(row, colour);
            var inner = row.ContractedBy(6f);
            float daily = LoanRule.DailyInterest(loan.owed, loan.yearly, CreditUnion.Mood(loan.town));
            using (new TextBlock(GameFont.Small))
                Widgets.Label(new Rect(inner.x + 4f, inner.y, NameWidth + BalanceWidth, 24f),
                    "PhobosLedger_LoanRow".Translate(loan.townName.Named("TOWN"), loan.owed.Named("OWED"), loan.principal.Named("PRINCIPAL")).Resolve());
            using (new TextBlock(GameFont.Tiny, loan.Overdue ? KitColours.Bad : KitColours.Quiet))
                Widgets.Label(new Rect(inner.x + 4f, inner.y + 24f, NameWidth + BalanceWidth, 20f), loan.Overdue
                    ? "PhobosLedger_LoanLate".Translate(loan.DaysLate.Named("DAYS"), daily.ToString("0.0").Named("DAILY")).Resolve()
                    : "PhobosLedger_LoanDue".Translate((loan.DueDay - GenDate.DaysPassed).Named("DAYS"), daily.ToString("0.0").Named("DAILY")).Resolve());
            float done = Mathf.Clamp01((GenDate.DaysPassed - loan.takenDay) / (float)Mathf.Max(1, loan.term));
            var strip = new Rect(inner.x + NameWidth + BalanceWidth, inner.y + (inner.height - KitTimeStrip.Height) / 2f,
                inner.xMax - inner.x - NameWidth - BalanceWidth - TransferButton - 12f, KitTimeStrip.Height);
            KitTimeStrip.Draw(strip, new List<KitSpan> { new(0f, done, colour) }, now: done, divisions: 4);
            var repay = new Rect(inner.xMax - TransferButton, inner.y + (inner.height - 28f) / 2f, TransferButton, 28f);
            string? refused = CreditUnion.RepayRefusal(loan);
            TooltipHandler.TipRegion(repay, refused ?? "PhobosLedger_RepayTip".Translate(loan.townName.Named("TOWN")).Resolve());
            using (new TextBlock(refused == null ? Color.white : KitColours.Quiet))
                if (Widgets.ButtonText(repay, "PhobosLedger_Repay".Translate().Resolve()))
                    Messages.Message(refused ?? CreditUnion.RepayNow(loan), refused == null ? MessageTypeDefOf.NeutralEvent : MessageTypeDefOf.RejectInput, historical: false);
        }
        Widgets.EndScrollView();
    }

    static void AskAmount(CreditUnionAccount from, CreditUnionAccount to)
    {
        int most = LedgerRule.Free(from.balance, from.share);
        if (most <= 0)
        {
            Messages.Message("PhobosRadioBank_TransferShort".Translate(0.Named("AMOUNT"), 0.Named("FEE"), most.Named("FREE")).Resolve(), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Find.WindowStack.Add(new Dialog_Slider(amount => "PhobosLedger_TransferAmount".Translate(amount.Named("AMOUNT"), to.townName.Named("TO"),
                CreditUnion.FeeFor(from, to, amount).Named("FEE")).Resolve(), 1, most,
            amount => Messages.Message(CreditUnion.Transfer(from, to, amount), MessageTypeDefOf.NeutralEvent, historical: false)));
    }

    /// <summary>Transfers on their way: from, to, the amount and its fee, and when each comes, as a bar of how far it has gone.</summary>
    void DrawTransfers(Rect area)
    {
        IReadOnlyList<CreditUnionTransfer> transfers = GameComponent_PhobosCreditUnion.Current?.Transfers ?? (IReadOnlyList<CreditUnionTransfer>)System.Array.Empty<CreditUnionTransfer>();
        if (transfers.Count == 0)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(area, "PhobosLedger_NoTransfers".Translate());
            return;
        }
        var view = new Rect(0f, 0f, area.width - 16f, transfers.Count * RowHeight);
        Widgets.BeginScrollView(area, ref scroll, view);
        for (int i = 0; i < transfers.Count; i++)
        {
            CreditUnionTransfer transfer = transfers[i];
            var row = new Rect(0f, i * RowHeight, view.width, RowHeight - 2f);
            KitRows.Row(row, i);
            KitRows.Edge(row, Transfer);
            var inner = row.ContractedBy(6f);
            using (new TextBlock(GameFont.Small))
                Widgets.Label(new Rect(inner.x + 4f, inner.y, NameWidth + BalanceWidth, 24f),
                    "PhobosLedger_TransferRow".Translate(transfer.fromName.Named("FROM"), transfer.toName.Named("TO"), transfer.amount.Named("AMOUNT"), transfer.fee.Named("FEE")).Resolve());
            using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
                Widgets.Label(new Rect(inner.x + 4f, inner.y + 24f, NameWidth + BalanceWidth, 20f),
                    "PhobosLedger_TransferComes".Translate(Mathf.Max(0, transfer.arrive - Find.TickManager.TicksGame).ToStringTicksToPeriod().Named("TIME")).Resolve());
            var strip = new Rect(inner.x + NameWidth + BalanceWidth, inner.y + (inner.height - KitTimeStrip.Height) / 2f, inner.xMax - inner.x - NameWidth - BalanceWidth - 4f, KitTimeStrip.Height);
            KitTimeStrip.Draw(strip, new List<KitSpan> { new(0f, transfer.Done, Transfer) }, now: transfer.Done, divisions: 4);
        }
        Widgets.EndScrollView();
    }

    /// <summary>Where the silver in each account came from, as bands: paid in, dividends, transfers and refunds, honoured after a fall.</summary>
    static void DrawFlow(Rect area, IReadOnlyList<CreditUnionAccount> accounts)
    {
        int[] kinds = { CreditUnionEntry.PaidIn, CreditUnionEntry.Dividend, CreditUnionEntry.TransferIn, CreditUnionEntry.Honoured };
        var left = new List<KitBandBox>();
        for (int k = 0; k < kinds.Length; k++)
        {
            int sum = accounts.Sum(account => Sum(account, kinds[k]));
            string label = k switch
            {
                0 => "PhobosLedger_FlowPaidIn".Translate().Resolve(),
                1 => "PhobosLedger_FlowDividend".Translate().Resolve(),
                2 => "PhobosLedger_FlowTransfers".Translate().Resolve(),
                _ => "PhobosLedger_FlowHonoured".Translate().Resolve(),
            };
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

    /// <summary>What came in under one heading, among the entries the account keeps: joining counts as paid in, a refund as a transfer.</summary>
    static int Sum(CreditUnionAccount account, int kind) => account.entries.Where(entry => entry.amount > 0 && (entry.kind == kind
        || kind == CreditUnionEntry.PaidIn && entry.kind == CreditUnionEntry.Joined || kind == CreditUnionEntry.TransferIn && entry.kind == CreditUnionEntry.Refund)).Sum(entry => entry.amount);
}

/// <summary>
/// Transfers on their way, as arcs on the globe from one town to the other (MD18, the design's "transfers on
/// the globe"). Drawn only while the Ledger is open over the world and a transfer is on its way: otherwise this costs one check a frame.
/// </summary>
public sealed class WorldComponent_PhobosLedgerArcs : WorldComponent
{
    const float Width = 0.5f;
    static readonly Color Colour = new(0.70f, 0.55f, 0.95f, 0.9f);

    public WorldComponent_PhobosLedgerArcs(World world) : base(world) { }

    public override void WorldComponentUpdate()
    {
        if (GameComponent_PhobosCreditUnion.Current is not { Transfers.Count: > 0 } store || !WorldRendererUtility.WorldSelected) return;
        if (Find.MainTabsRoot.OpenTab?.defName != "PhobosLedger") return;
        Material material = KitGlobe.LineMaterial(Colour);
        foreach (CreditUnionTransfer transfer in store.Transfers)
        {
            if (!WorldPlaces.SameLayer(transfer.fromTile, transfer.toTile)) continue;
            Vector3 from = Find.WorldGrid.GetTileCenter(transfer.fromTile), to = Find.WorldGrid.GetTileCenter(transfer.toTile);
            KitGlobe.Arc(from, to, material, Width);
        }
    }
}
