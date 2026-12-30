using System.Collections.Generic;
using System.Linq;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using Phobos.Radio.UI;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>The inside of the towns' papers' window (Radio 0.617.0), since the window needs a world. The towns and what befell them are made up; the words round them are the mod's own.</summary>
public sealed class TownPaperScenes : IScenes
{
    static readonly Vector2 Size = new(884f, 620f);

    readonly TownPapersView view = new();

    public void Add(SceneList scenes)
    {
        scenes.Part("town-paper", "A town's paper that came whole, with what it leaves out", Size, rect => view.Draw(rect, Whole()));
        scenes.Part("town-paper-front", "A front page read out on the air by an enemy's town", Size, rect => view.Draw(rect, Front()));
        scenes.Part("town-paper-long", "A city's paper with nine stories and names as long as they come", Size, rect => view.Draw(rect, Long()));
        scenes.Part("town-paper-none", "Before any paper has come", Size, rect => view.Draw(rect, new TownPapersPicture()));
    }

    static string Said(string key, params NamedArgument[] with) => ("PhobosPaper_" + key).Translate(with).Resolve();

    static string Story(string words, string age) => Said("Story", words.Named("WORDS"), age.Named("AGE"));

    static TownPaperRow Row(string name, string town, string age, bool fresh = false, bool front = false, bool enemy = false) => new()
    {
        Name = name, Detail = Said("RowDetail", town.Named("TOWN"), age.Named("AGE")), New = fresh, Enemy = enemy, Mark = front ? Said("MarkFront") : fresh ? Said("MarkNew") : "",
    };

    static List<TownPaperRow> Rows() => new()
    {
        Row("The Saltmarsh Landing Courier", "Saltmarsh Landing", "today", fresh: true),
        Row("The Harrow Bugle", "Harrow", "yesterday", fresh: true, front: true, enemy: true),
        Row("The Great Eastern Terraces Observer", "Great Eastern Terraces", "2 days ago"),
        Row("The Kestrel Post", "Kestrel", "6 days ago"),
    };

    static string DateLine(int number, string town, string faction) => Said("DateLine", number.Named("NUMBER"), "4th of Jugust, 5504".Named("DATE"), town.Named("TOWN"), faction.Named("FACTION"));

    static TownPapersPicture Whole() => new()
    {
        Rows = Rows(), Chosen = 0,
        Sheet = new TownPaperSheet
        {
            Paper = "The Saltmarsh Landing Courier", DateLine = DateLine(1204, "Saltmarsh Landing", "Anlium"), Small = 4,
            Stories = new[]
            {
                Story("Amber Eyrie has beaten off an attack on Ryuketsu. The Cannibal Lineup lost 7.", "3 days ago"),
                Story("Kestrel has been struck from the air. We looked up too, when we heard.", "4 days ago"),
                Story("The fields of Saltmarsh Landing are doing better than usual this summer. We try not to say it too loudly.", "today"),
                Story("Saltmarsh Landing is short of medicine, by about 40 kg a season. We pay more than the usual, and do not enjoy it.", "in the last 9 days"),
                "We have thirty-one chessmen. If you have one, write to us.",
            },
            Note = Said("Note", (Said("Missing_lost", 6.Named("COUNT")) + " " + Said("Missing_robbed", 0.Named("COUNT"))).Named("NOTE")), Thinks = Said("ThinksBetter", "Anlium and Hinistia".Named("FACTIONS")),
            Came = Said("CameSwapped", "Saltmarsh Landing".Named("TOWN"), "today".Named("AGE")),
        },
    };

    static TownPapersPicture Front() => new()
    {
        Rows = Rows(), Chosen = 1,
        Sheet = new TownPaperSheet
        {
            Paper = "The Harrow Bugle", DateLine = DateLine(311, "Harrow", "The Union of the Long Salt Flats"),
            Stories = new[] { Story("Our people attacked Ryuketsu, a home of Amber Eyrie, and were beaten off. 7 of them did not come home.", "3 days ago") },
            Only = Said("OnlyFront", "Harrow".Named("TOWN")), Came = Said("CameAir", "Harrow".Named("TOWN"), "yesterday".Named("AGE")),
        },
    };

    static TownPapersPicture Long() => new()
    {
        Rows = Rows().Concat(Enumerable.Range(1, 16).Select(static n => Row("The Great Western Salt Terraces Messenger", "Great Western Salt Terraces of the North", n + 6 + " days ago", enemy: n % 3 == 0))).ToList(), Chosen = 2,
        Sheet = new TownPaperSheet
        {
            Paper = "The Great Eastern Terraces Observer", DateLine = DateLine(2391, "Great Eastern Terraces", "Ryumon Protectorate"), Small = 9,
            Stories = Enumerable.Range(1, 9).Select(static n => Story("Our people attacked the Lower Granary at Ryuketsu, a home of The Free Settlers of the Amber Eyrie, and were beaten off. " + n * 3 + " of them did not come home.", n + " days ago"))
                .Append("Does anybody know the end of the song that begins with the river? We have been singing the middle twice.").ToList(),
            Note = Said("Note", Said("Missing_hard", 0.Named("COUNT")).Named("NOTE")),
            Thinks = Said("ThinksWorse", "Ryumon Protectorate, The Union of the Long Salt Flats, Anlium, Hinistia and The Brotherhood of the Seventh Lantern".Named("FACTIONS")),
            Came = Said("CameBought", "Great Eastern Terraces".Named("TOWN"), "2 days ago".Named("AGE")),
        },
    };
}
