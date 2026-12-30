using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using Phobos.Radio.UI;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>The inside of the intercept desk's window, since the window needs a world and a station. The nets and their figures are made up; the words are the mods' own.</summary>
public sealed class ListeningScenes : IScenes
{
    static readonly Vector2 Size = new(924f, 560f);

    readonly InterceptDeskView view = new();

    public void Add(SceneList scenes)
    {
        scenes.Part("intercept-desk", "The intercept desk, with six nets heard", Size, rect => view.Draw(rect, Desk()));
        scenes.Part("intercept-desk-empty", "The intercept desk before anybody was heard", Size, rect => view.Draw(rect, new DeskPicture
        {
            Now = Say("NowNobody"), NowColour = KitColours.Caution, On = true, Bands = Bands(), Kinds = Kinds(), Hours = Hours(), Band = 0, Kind = 0, Hour = 0,
            Sum = "PhobosRadioDesk_SumScan".Translate(10.Named("MINUTES"), 5.Named("BANDS"), Say("EveryKind").Named("KIND"), Say("HoursAll").Named("HOURS")).Resolve(), Foot = Say("Told"),
            Papers = Paper("Desk"), PapersRefused = Paper("None"),
        }));
        scenes.Part("intercept-desk-none", "A station with no intercept desk fitted", Size, rect => view.Draw(rect, new DeskPicture
        {
            Now = Say("NoDesk"), NowColour = KitColours.Quiet, Refused = Say("NoDesk"), Nets = Nets(Say("NoDesk")), Foot = Say("Told"),
            Papers = Paper("Desk"), PapersRefused = Paper("None"),
        }));
    }

    static string Say(string key) => ("PhobosRadioDesk_" + key).Translate().Resolve();

    static string Paper(string key) => ("PhobosPaper_" + key).Translate().Resolve();

    static List<string> Bands() => new() { Say("EveryBand"), "80 m", "40 m", "20 m", "15 m", "10 m" };

    static List<string> Kinds() => new() { Say("EveryKind"), Net("Command"), Net("Supply"), Net("Sea"), Net("Trade"), Net("Distress"), Net("Numbers"), Net("News") };

    static string Net(string word) => ("PhobosRadioNet_" + word).Translate().Resolve();

    static List<string> Hours() => new() { Say("HoursAll"), Say("HoursDay"), Say("HoursNight"), Say("HoursEvening") };

    static DeskPicture Desk() => new()
    {
        Now = "PhobosRadioDesk_NowPawn".Translate("Yevheniya".Named("PAWN")).Resolve(), NowColour = KitColours.Good, On = true, Bands = Bands(), Kinds = Kinds(), Hours = Hours(), Hour = 2,
        Sum = "PhobosRadioDesk_SumFollow".Translate("PhobosRadioNet_One".Translate("Harrow".Named("FACTION"), Net("Command").Named("NET")).Named("NET"), Say("HoursNight").Named("HOURS")).Resolve(),
        Nets = Nets(null), Foot = Say("Told") + " " + "PhobosRadioIntercept_Waiting".Translate(3.Named("COUNT")).Resolve(),
        Papers = "PhobosPaper_DeskNew".Translate(4.Named("COUNT")).Resolve(),
    };

    static List<DeskNetRow> Nets(string refused) => new()
    {
        Placed(Row(One("Harrow", "Command"), "Busy", KitColours.Caution, 14, 4, "2 hours", refused, night: 3, followed: true), "60 km north-west of Hollow Creek", "75", 0),
        Row("PhobosRadioNet_Two".Translate("The Union of the Long Salt Flats".Named("FACTION"), "Ryumon Protectorate".Named("OTHER"), Net("Trade").Named("NET")).Resolve().CapitalizeFirst(), "Usual", KitColours.Good, 3, 3, "5 hours", refused, night: 1),
        Placed(Row(One("Anlium", "Numbers"), "Silent", KitColours.Caution, 0, 4, "1.3 days", refused, night: 2), "at Saltmarsh Landing", "42", 3),
        Row(One("Hinistia", "Sea"), "Quiet", KitColours.Planned, 1, 5, "12 hours", refused, night: 0),
        Row(One("The Cannibal Lineup", "Air"), "New", KitColours.Caution, 4, 0, "1 hour", "PhobosRadioDesk_FollowAir".Translate().Resolve(), night: -1),
        Row("PhobosRadioNet_UnknownOn".Translate("7.1".Named("MHZ")).Resolve().CapitalizeFirst(), "TooEarly", KitColours.Quiet, 2, 0, "3 hours", refused, night: -2),
    };

    static DeskNetRow Placed(DeskNetRow row, string place, string km, int more)
    {
        string where = "PhobosRadioPlaced_Where".Translate(place.Named("PLACE"), km.Named("KM")).Resolve();
        row.Place = more == 0 ? "PhobosRadioDesk_WhereOne".Translate(where.Named("WHERE")).Resolve() : "PhobosRadioDesk_WhereMore".Translate(where.Named("WHERE"), more.Named("MORE")).Resolve();
        row.PlaceRefused = null;
        return row;
    }

    static string One(string faction, string word) => "PhobosRadioNet_One".Translate(faction.Named("FACTION"), Net(word).Named("NET")).Resolve().CapitalizeFirst();

    static DeskNetRow Row(string name, string reading, Color colour, int calls, int usual, string ago, string refused, int night, bool followed = false)
    {
        NamedArgument last = "PhobosRadioDesk_Ago".Translate(ago.Named("TIME")).Resolve().Named("AGO");
        var row = new DeskNetRow
        {
            Name = name, Reading = Say("Reading" + reading), Colour = colour, Followed = followed, FollowRefused = refused, PlaceRefused = Say("WhereUnknown"),
            Detail = (reading == "TooEarly" ? "PhobosRadioDesk_DetailEarly".Translate(calls.Named("CALLS"), 7.Named("HOURS"), last)
                : "PhobosRadioDesk_Detail".Translate(calls.Named("CALLS"), usual.Named("USUAL"), last)).Resolve(),
        };
        if (night == -1) row.NoHours = Say("HoursNone");
        else if (night == -2) row.NoHours = "PhobosRadioDesk_HoursUnnamed".Translate(5.Named("CALLS")).Resolve();
        else
        {
            var hours = new List<HearingHour>();
            for (int i = 0; i < 24; i++) hours.Add(i is > 5 and < 16 ? (HearingHour)night : i is 5 or 16 or 17 ? HearingHour.Faint : HearingHour.No);
            row.Hours = hours;
        }
        return row;
    }
}
