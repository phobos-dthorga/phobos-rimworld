using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// Buying an aircraft whole, from the comms console (D'thorga Framework; docs/development/vehicle-f35b.md, JK19 and JK23): the close ally's terms and
/// the arms dealer's side by side, where it would land and the silver at hand said before any is paid, and what is on order. Presentation only:
/// <see cref="AircraftSales"/> answers and acts. What it shows is read as it opens and after each press; the game stands still meanwhile.
/// </summary>
public sealed class Dialog_PhobosAircraftSales : KitDialog
{
    const float PickHeight = 30f, PickWidth = 190f, Gap = 10f;

    readonly Map map;
    readonly List<PhobosAircraftSaleDef> known;
    PhobosAircraftSaleDef? shown;
    string? about, landing, silver, ordered;
    bool lands;
    AircraftOffer?[] offers = new AircraftOffer?[2];
    readonly List<KitOffer> drawn = new();

    public Dialog_PhobosAircraftSales(Map map)
    {
        this.map = map;
        known = AircraftSales.Known.Concat(GameComponent_PhobosAircraftSales.Current?.Orders.Select(static o => o.def) ?? Enumerable.Empty<PhobosAircraftSaleDef>())
            .Distinct().OrderBy(static d => d.aircraft.label).ToList();
        shown = known.FirstOrDefault();
        Read();
    }

    protected override Vector2 WantedSize => new(760f, 620f);

    protected override string Title => "PhobosSale_Title".Translate().Resolve();

    protected override string GuideName => "aircraft-sales";

    /// <summary>Everything it shows, for the aircraft picked.</summary>
    void Read()
    {
        drawn.Clear();
        if (shown is not { } def) return;
        NamedArgument who = def.aircraft.LabelCap.Named("VEHICLE");
        about = def.description.NullOrEmpty() ? null : def.description;
        silver = "PhobosSale_Silver".Translate(TradeUtility.AllLaunchableThingsForTrade(map).Where(static t => t.def == ThingDefOf.Silver).Sum(static t => t.stackCount)
            .ToString("N0").Named("SILVER")).Resolve();
        ordered = AircraftSales.OnOrder(def) is { } order ? AircraftSales.Standing(order) : null;
        if (ordered != null) return;
        (DeliverySpot? spot, string? refused) = DeliveryGround.Look(def, map);
        lands = refused == null;
        landing = refused ?? (spot!.Value.OnStand ? "PhobosSale_LandsStand" : "PhobosSale_LandsStrip").Translate(who).Resolve();
        offers = new[] { AircraftSales.Ally(def), AircraftSales.Dealer(def, map) };
        // The banner says why at length; under each button a few words do.
        string? nowhere = lands ? null : "PhobosSale_RefuseNowhere".Translate().Resolve();
        drawn.Add(Shown(def, offers[0], "PhobosSale_HeadAlly", "PhobosSale_NoAlly", "PhobosSale_WordsAlly", nowhere));
        drawn.Add(Shown(def, offers[1], "PhobosSale_HeadDealer", "PhobosSale_NoDealer", "PhobosSale_WordsDealer", nowhere));
    }

    KitOffer Shown(PhobosAircraftSaleDef def, AircraftOffer? offer, string head, string none, string words, string? ground)
    {
        var column = new KitOffer(head.Translate().Resolve());
        if (offer == null) return column with { Words = none.Translate(def.allyGoodwill.Named("GOODWILL")).Resolve() };
        return column with
        {
            Who = offer.Seller,
            Lines = new KitOfferLine[]
            {
                new("PhobosSale_LinePrice".Translate().Resolve(), Silver(offer.Price), Strong: true),
                new("PhobosSale_LineNow".Translate().Resolve(), Silver(offer.Deposit)),
                new("PhobosSale_LineThen".Translate().Resolve(), Silver(offer.Balance)),
                new("PhobosSale_LineHours".Translate().Resolve(), "PhobosSale_Hours".Translate(offer.Hours.ToString("0").Named("HOURS")).Resolve(),
                    Tip: "PhobosSale_LineHoursTip".Translate().Resolve()),
                new("PhobosSale_LineDays".Translate().Resolve(), offer.DeliveryTicks.ToStringTicksToPeriod()),
            },
            Words = words.Translate().Resolve(),
            Button = "PhobosSale_Buy".Translate(offer.Deposit.ToString("N0").Named("SILVER")).Resolve(),
            Refused = AircraftSales.Refusal(offer, map, ground),
        };
    }

    static string Silver(int silver) => "PhobosSale_SilverOf".Translate(silver.ToString("N0").Named("SILVER")).Resolve();

    protected override void DrawBody(Rect body, Rect whole)
    {
        if (shown == null)
        {
            KitText.Empty(body, "PhobosSale_Empty".Translate().Resolve());
            return;
        }
        float y = body.y;
        if (known.Count > 1) y = Picks(body, y);
        if (about != null) y += KitText.Quiet(new Rect(body.x, y, body.width, 80f), about) + Gap;
        if (ordered != null)
        {
            y = Banner(body, y, KitLampState.Waiting, ordered);
        }
        else
        {
            y = Banner(body, y, lands ? KitLampState.Good : KitLampState.Bad, landing!);
            int pressed = KitOffers.Draw(new Rect(body.x, y, body.width, body.yMax - y), drawn);
            y += KitOffers.HeightOf(drawn, body.width) + Gap;
            if (pressed >= 0 && offers[pressed] is { } offer)
            {
                AircraftSales.Buy(offer, map);
                Read();
                return;
            }
        }
        y += KitText.Quiet(new Rect(body.x, y, body.width, 40f), silver!) + 4f;
        KitText.Quiet(new Rect(body.x, y, body.width, 80f), "PhobosSale_Terms".Translate().Resolve());
    }

    float Picks(Rect body, float y)
    {
        float x = body.x;
        foreach (PhobosAircraftSaleDef def in known)
        {
            if (x > body.x && x + PickWidth > body.xMax)
            {
                x = body.x;
                y += PickHeight + 4f;
            }
            if (KitRows.Toggle(new Rect(x, y, PickWidth, PickHeight), def.aircraft.LabelCap, def == shown) && def != shown)
            {
                shown = def;
                Read();
            }
            x += PickWidth + 6f;
        }
        return y + PickHeight + Gap;
    }

    static float Banner(Rect body, float y, KitLampState state, string words)
    {
        float height = KitBanner.HeightOf(words, body.width);
        KitBanner.Draw(new Rect(body.x, y, body.width, height), state, words);
        return y + height + Gap;
    }
}
