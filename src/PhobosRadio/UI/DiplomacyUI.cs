using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The Diplomacy page on the Ledger (Radio 0.480.0; docs/development/client-states-wars-diplomacy.md, slice 7 step 1, DS14; the owner's card 13 of 14 Dec
/// 2026: "A diplomacy page, a radio desk opens it"). Shown from the start, with no research. Left, every faction the colony could treat with: goodwill,
/// their trust in the colony, the colony's in them, and its treaties. Right, the one chosen: its treaties and their terms, each to end early; a Propose
/// button for each kind of treaty, whose menu gives each term by each way (a radio desk that reaches them, an envoy in a caravan at their town, a
/// courier), with what would be short before it is sent; and the ledger entries that make each trust. Presentation only: every action is one call to
/// <see cref="Treaties"/>.
/// </summary>
[StaticConstructorOnStartup]
static class DiplomacyPage
{
    const string Key = "diplomacy";
    const float ListWidth = 300f, Row = 34f, Gap = 10f, Line = 24f;

    static readonly Texture2D Propose = KitIcons.Get("UI/Commands/OfferGifts");
    static readonly Texture2D EndIcon = KitIcons.Get("UI/Commands/Halt");

    static Faction? chosen;
    static Vector2 listScroll, detailScroll;
    static float detailHeight = 900f;

    // The list's rows, cached (step 1's cost): made again only when the ledger or the treaties change, or every few game hours for goodwill and
    // fading, never each frame.
    static List<(Faction Faction, string Figures)> rows = new();
    static (object? Store, int Hours, int Entries, int Pacts) rowsKey = (null, -1, -1, -1);
    const int RowsHours = 4;

    static List<(Faction Faction, string Figures)> Rows()
    {
        GameComponent_PhobosWars? store = GameComponent_PhobosWars.Current;
        var key = ((object?)store, Find.TickManager.TicksGame / (GenDate.TicksPerHour * RowsHours), store?.TrustLedger.Count ?? 0,
            store?.Pacts.Count(static pact => pact.InForce) ?? 0);
        if (key == rowsKey) return rows;
        rowsKey = key;
        rows = Treaties.Factions.Select(faction => (faction, "PhobosRadioDiplomacy_RowFigures".Translate(
            faction.GoodwillWith(Faction.OfPlayer).Named("GOODWILL"), Trust.Of(faction, TrustSide.Theirs).ToString("0").Named("THEIRS"),
            (store?.InForceWith(faction).Count() ?? 0).Named("TREATIES")).Resolve())).ToList();
        return rows;
    }

    static DiplomacyPage() => LedgerPages.Register(new LedgerPage(Key, static () => "PhobosRadioDiplomacy_PageLabel".Translate().Resolve(),
        static () => "PhobosRadioDiplomacy_PageTip".Translate().Resolve(), Draw, static () => Verse.Current.Game != null));

    static string Signed(float value) => (value >= 0f ? "+" : "") + value.ToString("0.#");

    static void Draw(Rect area)
    {
        List<(Faction Faction, string Figures)> listed = Rows();
        List<Faction> factions = listed.Select(static each => each.Faction).ToList();
        if (chosen != null && !factions.Contains(chosen)) chosen = null;
        chosen ??= factions.FirstOrDefault();
        var list = new Rect(area.x, area.y, ListWidth, area.height);
        // The world's tensions and the colony's own wars (Radio 0.626.0): here too, since the Client states page goes with its setting and peace is
        // asked for in the second.
        list.yMin = ClientsPage.WarButtons(list, list.y);
        if (factions.Count == 0)
            using (new TextBlock(GameFont.Small, KitColours.Quiet)) Widgets.Label(list, "PhobosRadioDiplomacy_NoFactions".Translate());
        else
        {
            var view = new Rect(0f, 0f, list.width - 16f, factions.Count * Row);
            Widgets.BeginScrollView(list, ref listScroll, view);
            for (int i = 0; i < factions.Count; i++)
            {
                Faction faction = factions[i];
                var row = new Rect(0f, i * Row, view.width, Row - 2f);
                if (faction == chosen) Widgets.DrawHighlightSelected(row);
                else if (Mouse.IsOver(row)) Widgets.DrawHighlight(row);
                using (new TextBlock(TextAnchor.MiddleLeft))
                {
                    Widgets.Label(new Rect(row.x + 4f, row.y, 160f, row.height), faction.Name.Truncate(156f));
                    using (new TextBlock(GameFont.Tiny, KitColours.Quiet))
                        Widgets.Label(new Rect(row.x + 166f, row.y, row.width - 170f, row.height), listed[i].Figures);
                }
                if (Widgets.ButtonInvisible(row)) chosen = faction;
            }
            Widgets.EndScrollView();
        }
        if (chosen != null) DrawDetail(new Rect(list.xMax + Gap, area.y, area.width - list.width - Gap, area.height), chosen);
    }

    static void DrawDetail(Rect area, Faction faction)
    {
        var view = new Rect(0f, 0f, area.width - 16f, detailHeight);
        Widgets.BeginScrollView(area, ref detailScroll, view);
        float y = 0f, w = view.width;
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(0f, y, w, 32f), faction.Name);
        y += 32f;
        float theirs = Trust.Of(faction, TrustSide.Theirs), ours = Trust.Of(faction, TrustSide.Ours);
        using (new TextBlock(GameFont.Small))
            Widgets.Label(new Rect(0f, y, w, Line), "PhobosRadioDiplomacy_Figures".Translate(faction.GoodwillWith(Faction.OfPlayer).Named("GOODWILL"),
                theirs.ToString("0").Named("THEIRS"), ours.ToString("0").Named("OURS"), TreatyRule.Most.ToString("0").Named("MOST")));
        y += Line + 6f;

        // Its treaties in force (DS12), each to end early.
        using (new TextBlock(GameFont.Small)) Widgets.Label(new Rect(0f, y, w, Line), "PhobosRadioDiplomacy_InForceHeading".Translate());
        y += Line;
        List<PhobosTreaty> pacts = GameComponent_PhobosWars.Current?.InForceWith(faction).ToList() ?? new List<PhobosTreaty>();
        if (pacts.Count == 0)
        {
            using (new TextBlock(GameFont.Tiny, KitColours.Quiet)) Widgets.Label(new Rect(8f, y, w - 8f, Line), "PhobosRadioDiplomacy_NoneInForce".Translate());
            y += Line;
        }
        foreach (PhobosTreaty pact in pacts)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft))
                Widgets.Label(new Rect(8f, y, w - 170f, 28f), "PhobosRadioDiplomacy_InForceRow".Translate((pact.kind?.LabelCap.Resolve() ?? "?").Named("KIND"),
                    Treaties.EndsText(pact).Named("ENDS")).Resolve() + (LauncherTreaties.RowText(pact) is { } counted ? ". " + counted : ""));
            if (ClientsPage.Button(new Rect(w - 160f, y + 1f, 160f, 26f), "PhobosRadioDiplomacy_EndEarly".Translate().Resolve(), EndIcon, null,
                    "PhobosRadioDiplomacy_EndEarlyTip".Translate(Trust.F.treatyBroken.ToString("0").Named("COST")).Resolve()))
            {
                PhobosTreaty ending = pact;
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation("PhobosRadioDiplomacy_EndEarlyConfirm".Translate(faction.Name.Named("FACTION"),
                    (pact.kind?.label ?? "?").Named("KIND"), Trust.F.treatyBroken.ToString("0").Named("COST")), () => Treaties.EndEarly(ending), destructive: true));
            }
            y += 30f;
        }
        y += 6f;

        // Propose (DS10): each kind, its menu giving each term by each way, with the answer it would bring now.
        using (new TextBlock(GameFont.Small)) Widgets.Label(new Rect(0f, y, w, Line), "PhobosRadioDiplomacy_ProposeHeading".Translate());
        y += Line;
        foreach (PhobosTreatyKindDef kind in Treaties.Kinds)
        {
            string? refused = kind.terms.Any(years => Treaties.Refusal(faction, kind, years) == null) ? null : Treaties.Refusal(faction, kind, kind.terms.FirstOrDefault());
            Texture2D icon = kind.iconPath.NullOrEmpty() ? Propose : KitIcons.Get(kind.iconPath, "UI/Commands/OfferGifts");
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Quiet))
                Widgets.Label(new Rect(8f, y, w - 230f, 28f), "PhobosRadioDiplomacy_Lines".Translate(
                    (kind.goodwillLine < -100 ? "PhobosRadioDiplomacy_AnyGoodwill".Translate().Resolve() : kind.goodwillLine.ToString()).Named("GOODWILL"),
                    kind.trustLine.ToString("0").Named("TRUST"), kind.description.Named("DOES")));
            if (ClientsPage.Button(new Rect(w - 220f, y + 1f, 220f, 26f), kind.LabelCap.Resolve(), icon, refused, kind.description))
                Find.WindowStack.Add(new FloatMenu(LauncherTreaties.Counts(kind) ? Numbers(faction, kind) : Options(faction, kind)));
            y += 30f;
        }
        y += 6f;

        // The ledger, both ways (DS6).
        y = DrawLedger(y, w, faction, TrustSide.Theirs, "PhobosRadioDiplomacy_TheirsHeading".Translate(faction.Name.Named("FACTION"), theirs.ToString("0").Named("TRUST")).Resolve());
        y = DrawLedger(y, w, faction, TrustSide.Ours, "PhobosRadioDiplomacy_OursHeading".Translate(faction.Name.Named("FACTION"), ours.ToString("0").Named("TRUST")).Resolve());

        // Offers to come (step 3), said plainly; and RimPacts' old treaties (MV4).
        using (new TextBlock(GameFont.Small)) Widgets.Label(new Rect(0f, y, w, Line), "PhobosRadioDiplomacy_OffersHeading".Translate());
        y += Line;
        using (new TextBlock(GameFont.Tiny, KitColours.Quiet)) Widgets.Label(new Rect(8f, y, w - 8f, Line), "PhobosRadioDiplomacy_NoOffers".Translate());
        y += Line + 6f;
        if (GameComponent_PhobosWars.Current is { Treaties.Count: > 0 })
        {
            if (ClientsPage.Button(new Rect(0f, y, 260f, 30f), "PhobosRadioTreaties_Command".Translate().Resolve(), ClientIcons.Treaties, null,
                    "PhobosRadioTreaties_CommandTip".Translate().Resolve()))
                Find.WindowStack.Add(new Dialog_PhobosTreatyRecord());
            y += 36f;
        }
        detailHeight = y + 20f;
        Widgets.EndScrollView();
    }

    /// <summary>One side's ledger: each entry newest first, with its deed, what it was about, its weight now and when.</summary>
    static float DrawLedger(float y, float w, Faction faction, TrustSide side, string heading)
    {
        using (new TextBlock(GameFont.Small)) Widgets.Label(new Rect(0f, y, w, Line), heading);
        y += Line;
        List<PhobosTrustEntry> entries = Trust.EntriesOf(faction, side).ToList();
        if (entries.Count == 0)
        {
            using (new TextBlock(GameFont.Tiny, KitColours.Quiet)) Widgets.Label(new Rect(8f, y, w - 8f, Line), "PhobosRadioDiplomacy_Stranger".Translate());
            return y + Line + 6f;
        }
        foreach (PhobosTrustEntry entry in entries)
        {
            float now = Trust.FadedOf(entry);
            string when = GenDate.DateShortStringAt(GenDate.TickGameToAbs(entry.tick), Find.WorldGrid.LongLatOf(Find.AnyPlayerHomeMap?.Tile ?? RimWorld.Planet.PlanetTile.Invalid));
            using (new TextBlock(GameFont.Tiny, now >= 0f ? KitColours.Good : KitColours.Bad))
                Widgets.Label(new Rect(8f, y, w - 8f, 20f), "PhobosRadioDiplomacy_EntryRow".Translate(Signed(now).Named("WEIGHT"), DeedText(entry.deed).Named("DEED"),
                    when.Named("WHEN"), Signed(entry.weight).Named("BOOKED")));
            y += 20f;
        }
        return y + 6f;
    }

    static string DeedText(TrustDeed deed) => (deed switch
    {
        TrustDeed.TreatyKept => "PhobosRadioDiplomacy_DeedTreatyKept".Translate(),
        TrustDeed.TreatyBroken => "PhobosRadioDiplomacy_DeedTreatyBroken".Translate(),
        TrustDeed.PromiseKept => "PhobosRadioDiplomacy_DeedPromiseKept".Translate(),
        TrustDeed.PromiseBroken => "PhobosRadioDiplomacy_DeedPromiseBroken".Translate(),
        TrustDeed.CallAnswered => "PhobosRadioDiplomacy_DeedCallAnswered".Translate(),
        TrustDeed.CallIgnored => "PhobosRadioDiplomacy_DeedCallIgnored".Translate(),
        TrustDeed.Help => "PhobosRadioDiplomacy_DeedHelp".Translate(),
        TrustDeed.WarDeclared => "PhobosRadioDiplomacy_DeedWarDeclared".Translate(),
        TrustDeed.Raid => "PhobosRadioDiplomacy_DeedRaid".Translate(),
        TrustDeed.Attack => "PhobosRadioDiplomacy_DeedAttack".Translate(),
        TrustDeed.Struck => "PhobosRadioDiplomacy_DeedStruck".Translate(),
        TrustDeed.StruckNuclear => "PhobosRadioDiplomacy_DeedStruckNuclear".Translate(),
        TrustDeed.HeardStrike => "PhobosRadioDiplomacy_DeedHeardStrike".Translate(),
        TrustDeed.HeardNuclear => "PhobosRadioDiplomacy_DeedHeardNuclear".Translate(),
        TrustDeed.FirstNuclear => "PhobosRadioDiplomacy_DeedFirstNuclear".Translate(),
        TrustDeed.CaughtInWater => "PhobosRadioDiplomacy_DeedCaughtInWater".Translate(),
        TrustDeed.HeldInWater => "PhobosRadioDiplomacy_DeedHeldInWater".Translate(),
        TrustDeed.HeardHeld => "PhobosRadioDiplomacy_DeedHeardHeld".Translate(),
        TrustDeed.ContractKept => "PhobosRadioDiplomacy_DeedContractKept".Translate(),
        TrustDeed.Desecrated => "PhobosRadioDiplomacy_DeedDesecrated".Translate(),
        TrustDeed.HeardDesecrated => "PhobosRadioDiplomacy_DeedHeardDesecrated".Translate(),
        _ => "PhobosRadioDiplomacy_DeedHeardBreak".Translate(),
    }).Resolve();

    static string TermText(int years) => years <= 0 ? "PhobosRadioDiplomacy_TermUntilEnded".Translate().Resolve() : "PhobosRadioDiplomacy_TermYears".Translate(years.Named("YEARS")).Resolve();

    static string WayText(TreatyWay way) => (way switch
    {
        TreatyWay.Desk => "PhobosRadioDiplomacy_WayDesk".Translate(),
        TreatyWay.Envoy => "PhobosRadioDiplomacy_WayEnvoy".Translate(),
        _ => "PhobosRadioDiplomacy_WayCourier".Translate(),
    }).Resolve();

    /// <summary>For a treaty that limits launchers, the number first: each opens the terms and ways for it.</summary>
    static List<FloatMenuOption> Numbers(Faction faction, PhobosTreatyKindDef kind) => LauncherTreaties.Offers
        .Select(limit => new FloatMenuOption(LauncherTreaties.OfferText(limit), () => Find.WindowStack.Add(new FloatMenu(Options(faction, kind, limit))))).ToList();

    /// <summary>Each term by each way, greyed with its reason where it cannot go, and each with the answer it would bring now.</summary>
    static List<FloatMenuOption> Options(Faction faction, PhobosTreatyKindDef kind, int limit = -1)
    {
        var options = new List<FloatMenuOption>();
        foreach (int years in kind.terms)
        foreach (TreatyWay way in new[] { TreatyWay.Desk, TreatyWay.Envoy, TreatyWay.Courier })
        {
            string label = "PhobosRadioDiplomacy_Option".Translate(TermText(years).Named("TERM"), WayText(way).Named("WAY")).Resolve();
            string? no = Treaties.Refusal(faction, kind, years) ?? Treaties.WayRefusal(faction, way);
            if (no != null)
            {
                options.Add(new FloatMenuOption(label + " (" + no + ")", null));
                continue;
            }
            TreatyAnswer answer = Treaties.Preview(faction, kind, years, way, limit);
            string preview = answer.Signs
                ? "PhobosRadioDiplomacy_PreviewSigns".Translate(answer.TrustNeeded.ToString("0.#").Named("NEEDED")).Resolve()
                : "PhobosRadioDiplomacy_PreviewShort".Translate(answer.GoodwillShort.Named("GOODWILL"), answer.TrustShort.ToString("0.#").Named("TRUST")).Resolve();
            int term = years;
            TreatyWay how = way;
            options.Add(new FloatMenuOption(label + " (" + preview + ")", () =>
            {
                if (Treaties.Propose(faction, kind, term, how, limit) is { } refused) Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            }));
        }
        return options;
    }
}
