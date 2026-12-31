using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Industry.Pits;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>A pit's page on the world map, drawn from made-up figures, since a real pit needs a world. The words are the mod's own.</summary>
public sealed class PitScenes : IScenes
{
    const float Width = WITab_PhobosPit.PageWidth;

    public void Add(SceneList scenes)
    {
        scenes.Part("pit-page", "A brown coal pit at work, with a briquette works, a power station, people living there and hired hands", new Vector2(Width, 440f), static rect => WITab_PhobosPit.Draw(rect.ContractedBy(KitTab.Margin), Working()));
        scenes.Part("pit-page-gas", "A pit with a gas works beside it, run for town gas, and one run for char with no power", new Vector2(Width, 440f), static rect => WITab_PhobosPit.Draw(rect.ContractedBy(KitTab.Margin), GasWorks()));
        scenes.Part("pit-page-dredger", "A pit with a dredger at work, and one whose teeth are gone", new Vector2(Width, 440f), static rect => WITab_PhobosPit.Draw(rect.ContractedBy(KitTab.Margin), Dredger()));
        scenes.Part("pit-page-fire", "A pit on fire, with bare coal and people fighting it", new Vector2(Width, 440f), static rect => WITab_PhobosPit.Draw(rect.ContractedBy(KitTab.Margin), Burning()));
        scenes.Part("pit-page-silent", "A pit with no radio, still being built", new Vector2(Width, 440f), static rect => WITab_PhobosPit.Draw(rect.ContractedBy(KitTab.Margin), Silent()));
    }

    static string Say(string key, params NamedArgument[] with) => ("PhobosPit_" + key).Translate(with).Resolve();

    static string T(string tonnes) => Say("Tonnes", tonnes.Named("COUNT"));

    static PitPagePart Part(string key, params string[] lines) => new(Say("Part" + key), lines.ToList());

    static PitPage Working() => new("Brown coal pit", new List<PitPagePart>
    {
        Part("Digging", Say("PageNow", T("3.8").Named("TONNES")), Say("PageLately", T("3.6").Named("TONNES"))),
        Part("Store", Say("LineStore", T("22.4").Named("TONNES"), "brown coal".Named("WHAT"), T("40").Named("MOST"))),
        Part("Beside", Say("LinePress", T("6.2").Named("TONNES"), "coal briquettes".Named("MADE"), T("20").Named("MOST")), Say("LinePower", "24,000 W".Named("WATTS"), "9,600 W".Named("SENT"))),
        Part("Hands", Say("PageHired", 8.Named("COUNT"), 8.Named("WANTED"), 12.Named("MOST")), Say("PagePurse", 1480.Named("SILVER"), "12 days".Named("TIME")),
            Say("PageLives", 3.Named("COUNT"), "Twik, Agnesh and Beep".Named("PEOPLE")), Say("PageLarder", "26.5".Named("DAYS"))),
        Part("Left", Say("LineLeft", T("1,120").Named("TONNES"), "5.2 years".Named("TIME")) + " " + Say("Presses")),
    });

    static PitPage GasWorks() => new("Brown coal pit", new List<PitPagePart>
    {
        Part("Digging", Say("PageNow", T("3.8").Named("TONNES")), Say("PageLately", T("3.6").Named("TONNES"))),
        Part("Store", Say("LineStore", T("22.4").Named("TONNES"), "brown coal".Named("WHAT"), T("40").Named("MOST"))),
        Part("Beside", Say("LinePress", T("6.2").Named("TONNES"), "coal briquettes".Named("MADE"), T("20").Named("MOST")), Say("LineChar", T("1.4").Named("TONNES"), "coal char".Named("CHAR"), T("20").Named("MOST")), Say("LineGas", "100%".Named("POWER")),
            Say("LineGasIdle", Say("GasNoPower", "4,000 W".Named("WATTS")).Named("WHY")), Say("LineGasHeld", "64".Named("HELD"), "120".Named("MOST"), "202".Named("SENT")),
            Say("LinePowerOwn", "24,000 W".Named("WATTS"), "9,600 W".Named("SENT"), "4,000 W".Named("OWN"))),
        Part("Left", Say("LineLeft", T("1,120").Named("TONNES"), "5.2 years".Named("TIME")) + " " + Say("Presses")),
    });

    static PitPage Dredger() => new("Brown coal pit", new List<PitPagePart>
    {
        Part("Digging", Say("PageNow", T("6.0").Named("TONNES")), Say("PageLately", T("5.7").Named("TONNES"))),
        Part("Store", Say("LineStore", T("31.5").Named("TONNES"), "brown coal".Named("WHAT"), T("40").Named("MOST"))),
        Part("Beside", Say("LinePress", T("14.2").Named("TONNES"), "coal briquettes".Named("MADE"), T("20").Named("MOST")), Say("LineDredger", "6".Named("CREW"), "10".Named("TIMES"), "100%".Named("POWER"), "64%".Named("TEETH")),
            Say("LineDredgerIdle", Say("DredgerNoTeeth").Named("WHY")), Say("LinePowerOwn", "24,000 W".Named("WATTS"), "0 W".Named("SENT"), "20,000 W".Named("OWN"))),
        Part("Left", Say("LineLeft", T("3,240").Named("TONNES"), "9.4 years".Named("TIME")) + " " + Say("Presses")),
    });

    static PitPage Burning() => new("Brown coal pit", new List<PitPagePart>
    {
        Part("Digging", Say("IdleBurning"), Say("PageLately", T("2.9").Named("TONNES"))),
        Part("Store", Say("LineStore", T("31.0").Named("TONNES"), "brown coal".Named("WHAT"), T("40").Named("MOST"))),
        Part("Bare", Say("LineBurning", 12.Named("DAY"), "24 days".Named("TIME")), Say("LineBare", "72%".Named("BARE")), Say("LineOrder", Say("CoverWhenDry").Named("ORDER"))),
        Part("Hands", Say("PageHiredNone", 4.Named("MOST")), Say("PageLives", 3.Named("COUNT"), "Twik, Agnesh and Beep".Named("PEOPLE")), Say("PageLarder", "26.5".Named("DAYS"))),
        Part("Left", Say("LineLeftOnly", T("1,060").Named("TONNES")) + " " + Say("Presses")),
    });

    static PitPage Silent() => new("Brown coal pit", new List<PitPagePart>
    {
        Part("Digging", Say("Silent", "2 component and 40 steel".Named("COST")), "PhobosSite_Lacks".Translate("the loading place".Named("STAGE"), 4.Named("NUMBER"), 4.Named("ALL"), "0%".Named("DONE"), "150 steel, 2 component".Named("MISSING")).Resolve()),
        Part("Store", Say("LineStore", T("2.1").Named("TONNES"), "brown coal".Named("WHAT"), T("4").Named("MOST")) + " " + Say("AsOf", "9 days".Named("AGO"))),
        Part("Hands", Say("PageHiredNone", 4.Named("MOST")), Say("PageNobodyLives")),
        Part("Left", Say("LineLeftOnly", T("860").Named("TONNES")) + " " + Say("PressesNot")),
    });
}
