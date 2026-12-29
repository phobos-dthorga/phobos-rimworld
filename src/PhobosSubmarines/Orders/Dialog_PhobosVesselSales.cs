using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Submarines.Rules;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Submarines;

/// <summary>
/// Buying a missile boat whole, from the comms console (D'thorga Submarines 0.42.0; docs/development/strategic-submarine-order.md, "The order window"): who
/// keeps one and how each stands as a seller, the boat the one picked has, what she costs with the whole sale said in a sentence, and what could go wrong,
/// all before any silver is paid. Presentation only: <see cref="VesselSales"/> answers and acts. What it shows is read as it opens and after each press;
/// the game stands still meanwhile.
/// </summary>
public sealed class Dialog_PhobosVesselSales : KitDialog
{
    const float Gap = 10f, RowHeight = 28f, PickHeight = 30f, PickWidth = 190f, NameShare = 0.34f;

    readonly Map map;
    readonly List<PhobosVesselSaleDef> defs;
    readonly KitScroll scroll = new();
    readonly List<KitOffer> offers = new();
    readonly List<string> waiting = new();
    PhobosVesselSaleDef? shown;
    List<VesselSeller> sellers = new();
    readonly List<string> stands = new();
    Faction? picked;
    VesselSeller? seller;
    bool sealTubes;
    string? nobody, boat, wrong, silver, treaty, sealTip;
    KitLampState treatyLamp;

    public Dialog_PhobosVesselSales(Map map)
    {
        this.map = map;
        defs = VesselSales.Defs.OrderBy(static d => d.Vessel.label).ToList();
        shown = defs.FirstOrDefault();
        Read();
        string seen = sellers.Any(static s => s.Ready) ? "ready" : "nobody ready";
        if (Seen.Wants("submarines.sale-window", null, seen))
            Seen.Note("submarines.sale-window", null, shown?.defName, seen, new List<KeyValuePair<string, double>>
            {
                new("sellers", sellers.Count), new("ready", sellers.Count(static s => s.Ready)), new("waiting", waiting.Count),
            });
    }

    protected override Vector2 WantedSize => new(780f, 700f);

    protected override string Title => "PhobosVesselSale_Title".Translate().Resolve();

    protected override string GuideName => "vessel-sales";

    /// <summary>Everything it shows, for the kind and the seller picked.</summary>
    void Read()
    {
        offers.Clear();
        waiting.Clear();
        stands.Clear();
        nobody = boat = wrong = treaty = null;
        seller = null;
        if (shown is not { } def) return;
        NamedArgument vehicle = def.Vessel.label.Named("VEHICLE");
        foreach (VesselOrder order in GameComponent_PhobosVesselSales.Current?.Orders ?? (IReadOnlyList<VesselOrder>)new List<VesselOrder>())
            if (order.def == def) waiting.Add(VesselSales.Standing(order));
        sellers = VesselSales.Sellers(def);
        foreach (VesselSeller each in sellers) stands.Add(VesselSales.StandingWords(each));
        silver = "PhobosVesselSale_Silver".Translate(VesselSales.SilverAt(map).ToString("N0").Named("SILVER")).Resolve();
        if (sellers.Count == 0)
        {
            nobody = "PhobosVesselSale_EmptyNobody".Translate(vehicle).Resolve();
            return;
        }
        if (!sellers.Any(static s => s.Ready))
        {
            // The one thing nearest to a sale: whoever lacks the least goodwill, where goodwill is all that is lacking.
            VesselSeller? nearest = sellers.Where(static s => s.Standing == SellerStanding.NotClose).OrderByDescending(static s => s.Faction.PlayerGoodwill).FirstOrDefault();
            nobody = nearest == null ? "PhobosVesselSale_EmptyNotNow".Translate(vehicle).Resolve()
                : "PhobosVesselSale_EmptyNotClose".Translate(vehicle, nearest.Faction.Name.Named("SELLER"),
                    VesselSaleRule.GoodwillLacking(false, nearest.Faction.PlayerGoodwill, def.closeGoodwill).Named("GOODWILL")).Resolve();
        }
        seller = sellers.FirstOrDefault(s => s.Faction == picked) ?? sellers[0];
        picked = seller.Faction;
        NamedArgument who = seller.Faction.Name.Named("SELLER"), price = def.price.ToString("N0").Named("SILVER");
        var column = new KitOffer("PhobosVesselSale_HeadTheirs".Translate().Resolve()) { Who = seller.Faction.Name };
        if (seller.Vessel.state != FactionVesselState.Home || seller.Town is not { } town)
        {
            boat = VesselSales.StandingWords(seller);
            offers.Add(column with
            {
                Lines = new KitOfferLine[] { new("PhobosVesselSale_LinePrice".Translate().Resolve(), "PhobosVesselSale_SilverOf".Translate(price).Resolve(), Strong: true) },
                Button = "PhobosVesselSale_Buy".Translate(price).Resolve(),
                Refused = VesselSales.Refusal(seller, map),
            });
            return;
        }
        NamedArgument place = town.Label.Named("TOWN");
        (double age, double wear) = VesselSales.Kept(def, seller.Vessel.built);
        boat = "PhobosVesselSale_Boat".Translate(vehicle, who, place, VesselSales.GradeWords(seller.Vessel.quietDecibels).Named("GRADE"), age.ToString("0").Named("DAYS"),
            ((float)wear).ToStringPercent().Named("WEAR"), def.Launchers.Named("TUBES")).Resolve();
        offers.Add(column with
        {
            Lines = new KitOfferLine[]
            {
                new("PhobosVesselSale_LinePrice".Translate().Resolve(), "PhobosVesselSale_SilverOf".Translate(price).Resolve(), Strong: true),
                new("PhobosVesselSale_LineNow".Translate().Resolve(), "PhobosVesselSale_AllOfIt".Translate().Resolve()),
                new("PhobosVesselSale_LineHanded".Translate().Resolve(), "PhobosVesselSale_AtOnce".Translate(place).Resolve()),
            },
            Words = "PhobosVesselSale_WordsTheirs".Translate(who, vehicle, price, place).Resolve(),
            Button = "PhobosVesselSale_Buy".Translate(price).Resolve(),
            Refused = VesselSales.Refusal(seller, map),
        });
        wrong = "PhobosVesselSale_Wrong".Translate(who, place).Resolve();
        if (VesselSales.Treaty(def, sealTubes) is not { } pact) return;
        NamedArgument with = pact.With.Name.Named("FACTION"), limit = pact.Limit.Named("LIMIT"), tubes = def.Launchers.Named("TUBES"), over = pact.Over.Named("OVER"),
            held = pact.Held.Named("HELD");
        treatyLamp = pact.Over > 0 ? KitLampState.Bad : KitLampState.Good;
        treaty = (sealTubes ? pact.Over > 0 ? "PhobosVesselSale_TreatySealedOver" : "PhobosVesselSale_TreatySealed"
            : pact.Over > 0 ? "PhobosVesselSale_TreatyOver" : "PhobosVesselSale_TreatyKept").Translate(with, limit, tubes, over, held).Resolve();
        sealTip = "PhobosVesselSale_SealTip".Translate().Resolve();
    }

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (shown == null)
        {
            KitText.Empty(body, "PhobosVesselSale_EmptyNone".Translate().Resolve());
            return;
        }
        Rect view = scroll.Begin(body);
        float y = 0f, width = view.width;
        if (defs.Count > 1) y = Picks(width, y);
        foreach (string line in waiting) y = Banner(width, y, KitLampState.Waiting, line);

        y = KitRows.SectionBar(y, width, null, "PhobosVesselSale_PartSellers".Translate().Resolve(), sellers.Count == 0 ? null : sellers.Count.ToString()) + 4f;
        for (int i = 0; i < sellers.Count; i++)
        {
            var row = new Rect(0f, y, width, RowHeight);
            KitRows.Row(row, i, sellers[i].Faction == picked);
            float name = width * NameShare;
            KitText.Cut(new Rect(8f, y, name - 8f, RowHeight), sellers[i].Faction.Name);
            KitText.Cut(new Rect(name + 8f, y, width - name - 16f, RowHeight), stands[i], GameFont.Small, sellers[i].Ready ? KitColours.Good : KitColours.Quiet);
            if (Widgets.ButtonInvisible(row) && sellers[i].Faction != picked)
            {
                picked = sellers[i].Faction;
                Read();
                scroll.End(y);
                return;
            }
            y += RowHeight;
        }
        if (nobody != null) y = Banner(width, y + 4f, KitLampState.Waiting, nobody);
        y += Gap;

        if (boat != null)
        {
            y = KitRows.SectionBar(y, width, null, "PhobosVesselSale_PartBoat".Translate().Resolve()) + 4f;
            y += KitText.Quiet(new Rect(0f, y, width, 120f), boat) + Gap;
        }
        if (offers.Count > 0)
        {
            y = KitRows.SectionBar(y, width, null, "PhobosVesselSale_PartCost".Translate().Resolve()) + 6f;
            if (treaty != null)
            {
                y = Banner(width, y, treatyLamp, treaty);
                if (KitRows.Switch(new Rect(0f, y - 4f, 330f, PickHeight), "PhobosVesselSale_Seal".Translate().Resolve(), sealTubes, sealTip))
                {
                    sealTubes = !sealTubes;
                    Read();
                    scroll.End(y);
                    return;
                }
                y += PickHeight + 4f;
            }
            float tall = KitOffers.HeightOf(offers, width);
            int pressed = KitOffers.Draw(new Rect(0f, y, width, tall), offers);
            y += tall + 6f;
            if (pressed >= 0 && seller != null)
            {
                VesselSales.Buy(seller, map, sealTubes && treaty != null);
                Read();
                scroll.End(y);
                return;
            }
            y += KitText.Quiet(new Rect(0f, y, width, 40f), silver!) + Gap;
        }
        if (wrong != null)
        {
            y = KitRows.SectionBar(y, width, null, "PhobosVesselSale_PartWrong".Translate().Resolve()) + 4f;
            y += KitText.Quiet(new Rect(0f, y, width, 160f), wrong) + Gap;
        }
        scroll.End(y);
    }

    float Picks(float width, float y)
    {
        float x = 0f;
        foreach (PhobosVesselSaleDef def in defs)
        {
            if (x > 0f && x + PickWidth > width)
            {
                x = 0f;
                y += PickHeight + 4f;
            }
            if (KitRows.Toggle(new Rect(x, y, PickWidth, PickHeight), def.Vessel.LabelCap, def == shown) && def != shown)
            {
                shown = def;
                picked = null;
                Read();
            }
            x += PickWidth + 6f;
        }
        return y + PickHeight + Gap;
    }

    static float Banner(float width, float y, KitLampState state, string words)
    {
        float height = KitBanner.HeightOf(words, width);
        KitBanner.Draw(new Rect(0f, y, width, height), state, words);
        return y + height + Gap;
    }
}

/// <summary>
/// Who goes aboard a bought boat at her seller's town (SO15): the caravan's people, each ticked or not, and whoever cannot go greyed with the reason. Presentation
/// only: <see cref="VesselSales.TakeOver"/> acts, and refuses for itself.
/// </summary>
public sealed class Dialog_PhobosVesselTakeOver : KitDialog
{
    const float RowHeight = 28f, FootHeight = 36f, ButtonWidth = 200f, Gap = 10f;

    readonly VesselOrder order;
    readonly Caravan caravan;
    readonly List<Pawn> people;
    readonly List<string?> whyNot = new();
    readonly HashSet<Pawn> chosen = new();
    readonly KitScroll scroll = new();
    readonly string intro;
    string? refused;

    public Dialog_PhobosVesselTakeOver(VesselOrder order, Caravan caravan)
    {
        this.order = order;
        this.caravan = caravan;
        people = VesselSales.People(caravan).OrderBy(static p => p.LabelShort).ToList();
        foreach (Pawn pawn in people) whyNot.Add(VesselSales.Choosable(caravan, pawn));
        intro = "PhobosVesselSale_TakeIntro".Translate(order.def.Vessel.label.Named("VEHICLE"), VesselSales.ToOperate(order.def).Named("COUNT"),
            VesselSales.Seats(order.def).Named("SEATS")).Resolve();
        Read();
    }

    protected override Vector2 WantedSize => new(560f, 560f);

    protected override string Title => "PhobosVesselSale_TakeTitle".Translate(order.def.Vessel.label.Named("VEHICLE")).Resolve();

    protected override string GuideName => "vessel-sales";

    void Read() => refused = VesselSales.TakeOverRefusal(order, caravan) ?? VesselSales.CrewRefusal(order, caravan, chosen);

    protected override void DrawBody(Rect body, Rect whole)
    {
        float y = body.y + KitText.Quiet(new Rect(body.x, body.y, body.width, 90f), intro) + Gap;
        var list = new Rect(body.x, y, body.width, body.yMax - y - FootHeight - Gap);
        Rect view = scroll.Begin(list);
        float at = 0f;
        for (int i = 0; i < people.Count; i++)
        {
            Pawn pawn = people[i];
            var row = new Rect(0f, at, view.width, RowHeight);
            KitRows.Row(row, i, chosen.Contains(pawn));
            if (whyNot[i] is { } why)
            {
                KitText.Cut(new Rect(34f, at, view.width * 0.4f - 34f, RowHeight), pawn.LabelShortCap, GameFont.Small, KitColours.Dim);
                KitButtons.Reason(new Rect(view.width * 0.4f + 6f, at, view.width * 0.6f - 12f, RowHeight), why);
            }
            else
            {
                bool on = chosen.Contains(pawn), was = on;
                Widgets.Checkbox(new Vector2(6f, at + 2f), ref on);
                KitText.Cut(new Rect(34f, at, view.width - 40f, RowHeight), pawn.LabelShortCap);
                if (Widgets.ButtonInvisible(row)) on = !was;
                if (on != was)
                {
                    if (on) chosen.Add(pawn);
                    else chosen.Remove(pawn);
                    Read();
                }
            }
            at += RowHeight;
        }
        scroll.End(at);
        var foot = new Rect(body.x, body.yMax - FootHeight, body.width, FootHeight);
        if (!KitButtons.ActInRow(foot, ButtonWidth, "PhobosVesselSale_TakeButton".Translate(order.def.Vessel.label.Named("VEHICLE")).Resolve(), refused)) return;
        if (VesselSales.TakeOver(order, caravan, chosen.ToList())) Close();
        else Read();
    }
}
