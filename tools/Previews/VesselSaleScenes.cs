using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>
/// The window for buying a missile boat whole (D'thorga Submarines' Dialog_PhobosVesselSales), laid out here from the same kit pieces and the mod's own
/// words: the window itself needs Vehicle Framework and a world of factions, which are not here. The factions, towns and figures are made up. Keep its
/// order of parts as the window's.
/// </summary>
public sealed class VesselSaleScenes : IScenes
{
    const float Edge = 18f, Width = 744f, Gap = 10f, RowHeight = 28f;

    public void Add(SceneList scenes)
    {
        scenes.Part("vessel-sale", "Buying a submarine: a close friend has one, and a treaty counts her tubes", new Vector2(Width + 2f * Edge, 800f), rect => Draw(rect, treaty: true));
        scenes.Part("vessel-sale-nobody", "Buying a submarine: nobody is close enough yet", new Vector2(Width + 2f * Edge, 250f), rect => Nobody(rect));
    }

    static (string Name, string Stand, bool Ready)[] Sellers => new[]
    {
        ("The Union of the Long Salt Flats", "PhobosVesselSale_StandReady".Translate("Fungoberium Stronghold".Named("TOWN")).Resolve(), true),
        ("Hinistia", "PhobosVesselSale_StandNotClose".Translate(12.Named("GOODWILL")).Resolve(), false),
        ("Rattlesnake Hollow", "PhobosVesselSale_StandBuilding".Translate("87".Named("DAYS")).Resolve(), false),
    };

    static float Rows(Rect rect, float y, int picked)
    {
        y = KitRows.SectionBar(new Rect(rect.x, y, rect.width, KitRows.SectionHeight), null, "PhobosVesselSale_PartSellers".Translate().Resolve(), Sellers.Length.ToString()) + 4f;
        for (int i = 0; i < Sellers.Length; i++)
        {
            var row = new Rect(rect.x, y, rect.width, RowHeight);
            KitRows.Row(row, i, i == picked);
            float name = rect.width * 0.34f;
            KitText.Cut(new Rect(rect.x + 8f, y, name - 8f, RowHeight), Sellers[i].Name);
            KitText.Cut(new Rect(rect.x + name + 8f, y, rect.width - name - 16f, RowHeight), Sellers[i].Stand, GameFont.Small, Sellers[i].Ready ? KitColours.Good : KitColours.Quiet);
            y += RowHeight;
        }
        return y;
    }

    static float Banner(Rect rect, float y, KitLampState state, string words)
    {
        float height = KitBanner.HeightOf(words, rect.width);
        KitBanner.Draw(new Rect(rect.x, y, rect.width, height), state, words);
        return y + height + Gap;
    }

    static void Draw(Rect whole, bool treaty)
    {
        var rect = new Rect(whole.x + Edge, whole.y + Edge, Width, whole.height - 2f * Edge);
        NamedArgument vehicle = "strategic submarine".Named("VEHICLE"), who = Sellers[0].Name.Named("SELLER"), place = "Fungoberium Stronghold".Named("TOWN"),
            price = "105,000".Named("SILVER");
        float y = Rows(rect, rect.y, 0) + Gap;
        y = KitRows.SectionBar(new Rect(rect.x, y, rect.width, KitRows.SectionHeight), null, "PhobosVesselSale_PartBoat".Translate().Resolve()) + 4f;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 120f), "PhobosVesselSale_Boat".Translate(vehicle, who, place,
            "PhobosVesselSale_GradeQuieter".Translate().Resolve().Named("GRADE"), "212".Named("DAYS"), "35%".Named("WEAR"), 8.Named("TUBES")).Resolve()) + Gap;
        y = KitRows.SectionBar(new Rect(rect.x, y, rect.width, KitRows.SectionHeight), null, "PhobosVesselSale_PartCost".Translate().Resolve()) + 6f;
        if (treaty)
        {
            y = Banner(rect, y, KitLampState.Bad, "PhobosVesselSale_TreatyOver".Translate("Hinistia".Named("FACTION"), 8.Named("LIMIT"), 8.Named("TUBES"), 4.Named("OVER"),
                4.Named("HELD")).Resolve());
            KitRows.Switch(new Rect(rect.x, y - 4f, 330f, 30f), "PhobosVesselSale_Seal".Translate().Resolve(), false);
            y += 34f;
        }
        var offers = new List<KitOffer>
        {
            new("PhobosVesselSale_HeadTheirs".Translate().Resolve())
            {
                Who = Sellers[0].Name,
                Lines = new KitOfferLine[]
                {
                    new("PhobosVesselSale_LinePrice".Translate().Resolve(), "PhobosVesselSale_SilverOf".Translate(price).Resolve(), Strong: true),
                    new("PhobosVesselSale_LineNow".Translate().Resolve(), "PhobosVesselSale_AllOfIt".Translate().Resolve()),
                    new("PhobosVesselSale_LineHanded".Translate().Resolve(), "PhobosVesselSale_AtOnce".Translate(place).Resolve()),
                },
                Words = "PhobosVesselSale_WordsTheirs".Translate(who, vehicle, price, place).Resolve(),
                Button = "PhobosVesselSale_Buy".Translate(price).Resolve(),
                Refused = "PhobosVesselSale_RefuseSilver".Translate(price).Resolve(),
            },
        };
        float tall = KitOffers.HeightOf(offers, rect.width);
        KitOffers.Draw(new Rect(rect.x, y, rect.width, tall), offers);
        y += tall + 6f;
        y += KitText.Quiet(new Rect(rect.x, y, rect.width, 40f), "PhobosVesselSale_Silver".Translate("41,250".Named("SILVER")).Resolve()) + Gap;
        y = KitRows.SectionBar(new Rect(rect.x, y, rect.width, KitRows.SectionHeight), null, "PhobosVesselSale_PartWrong".Translate().Resolve()) + 4f;
        KitText.Quiet(new Rect(rect.x, y, rect.width, 160f), "PhobosVesselSale_Wrong".Translate(who, place).Resolve());
    }

    static void Nobody(Rect whole)
    {
        var rect = new Rect(whole.x + Edge, whole.y + Edge, Width, whole.height - 2f * Edge);
        float y = KitRows.SectionBar(new Rect(rect.x, rect.y, rect.width, KitRows.SectionHeight), null, "PhobosVesselSale_PartSellers".Translate().Resolve(), "2") + 4f;
        for (int i = 1; i < Sellers.Length; i++)
        {
            var row = new Rect(rect.x, y, rect.width, RowHeight);
            KitRows.Row(row, i - 1, i == 1);
            float name = rect.width * 0.34f;
            KitText.Cut(new Rect(rect.x + 8f, y, name - 8f, RowHeight), Sellers[i].Name);
            KitText.Cut(new Rect(rect.x + name + 8f, y, rect.width - name - 16f, RowHeight), Sellers[i].Stand, GameFont.Small, KitColours.Quiet);
            y += RowHeight;
        }
        Banner(rect, y + 4f, KitLampState.Waiting, "PhobosVesselSale_EmptyNotClose".Translate("strategic submarine".Named("VEHICLE"), "Hinistia".Named("SELLER"),
            12.Named("GOODWILL")).Resolve());
    }
}
