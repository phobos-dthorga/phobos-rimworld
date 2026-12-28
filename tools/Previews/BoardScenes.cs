using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>
/// The towns' notice boards as their tab shows them, and what the colony's paper prints of them, since the window they are in needs a world. The towns are made up, and the notices are typed here as
/// the mod's own rule packs would put them.
/// </summary>
public sealed class BoardScenes : IScenes
{
    static readonly Color Sale = new(.45f, .72f, .45f), Wanted = new(.42f, .63f, .85f), Lost = new(.80f, .66f, .40f), People = new(.74f, .56f, .80f), Warning = new(.88f, .42f, .36f),
        News = new(.55f, .72f, .74f), Small = new(.60f, .60f, .60f);

    static Vector2 scroll, longScroll;

    public void Add(SceneList scenes)
    {
        scenes.Part("board", "The towns' notice boards, three cards wide", new Vector2(1168f, 610f), rect => Draw(rect, Cards(), ref scroll));
        scenes.Part("board-narrow", "The boards with names and notices as long as they come, two cards wide", new Vector2(760f, 310f), rect => Draw(rect, Long(), ref longScroll));
        // The rest of the page needs a world, for its dates.
        scenes.Part("gazette-board", "What the colony's paper prints of the towns' boards", new Vector2(560f, 250f), rect =>
        {
            Widgets.DrawBoxSolid(rect, PaperStock.ToColour(PaperRule.Typing.Paper));
            Widgets.BeginGroup(rect.ContractedBy(14f));
            using (new TextBlock(PaperStock.ToColour(PaperRule.Typing.Ink))) GazettePage.DrawBoard(Issue(), rect.width - 44f, 0f);
            Widgets.EndGroup();
        });
    }

    static void Draw(Rect rect, List<BoardCard> cards, ref Vector2 at) => BoardView.Draw(rect, cards.Count, i => cards[i], "PhobosBoard_Write".Translate(), i => cards[i].Town.Length > 0, ref at);

    static BoardCard Card(string section, Color colour, string town, string faction, int days, bool upTo, string words) =>
        new(section, colour, "PhobosBoard_Poster".Translate(town.Named("TOWN"), faction.Named("FACTION")).Resolve(), TownBoards.AgeText(days, upTo), words);

    static List<BoardCard> Cards() => new()
    {
        Card("For sale", Sale, "Karst", "Union of Low Valleys", 9, true, "For sale: cloth and leather. We have about 1.2 tonnes more a season than we can use, and nobody has asked for it. It goes for less than it is worth, because it has to go."),
        Card("For sale", Sale, "Tarn", "Ryumon Protectorate", 9, true, "We have grain, about 3.5 tonnes a season more than anybody here knows what to do with. Our price is the usual one."),
        Card("Wanted", Wanted, "Holt", "Union of Low Valleys", 9, true, "Wanted: medicine. We are about 40 kg a season short, and no deal we have makes it up. We pay over the usual, having no choice."),
        Card("Wanted", Wanted, "Karst", "Union of Low Valleys", 9, true, "Everything is selling here, even the ugly pots."),
        Card("Lost and found", Lost, "Harrow", "Anlium", 9, true, "Lost on the way, with $1,240 worth of goods in it: a load of ours. If you are offered it cheaply, now you know why it is cheap."),
        Card("Lost and found", Lost, "Tarn", "Ryumon Protectorate", 1, false, "Found by the well: teeth, a full set, not in anybody. Whoever misses them need not explain."),
        Card("People", People, "Holt", "Union of Low Valleys", 9, true, "Living here now, from a town that is no more: 6 or so. If you have kin there and hear nothing, ask us before you give up."),
        Card("Warnings", Warning, "Harrow", "Anlium", 0, false, "The road to Harrow is not safe, and we would not tell you so if we did not need you on it."),
        Card("Warnings", Warning, "Karst", "Union of Low Valleys", 5, false, "Travellers tell us that Mossgate is no more. If you had business there, you have none now, and we are sorry."),
        Card("News of towns", News, "Tarn", "Ryumon Protectorate", 17, false, "We hear that Harrow has fallen on hard times. If you pass, do not haggle."),
        Card("Small notices", Small, "Karst", "Union of Low Valleys", 3, false, "To settle a matter between two of us: is a soup with nothing in it still a soup? Answers to Karst."),
        Card("Small notices", Small, "Harrow", "Anlium", 6, false, "The goat is no longer free. The goat is no longer here. Shut your gates."),
    };

    static List<BoardCard> Long() => new()
    {
        Card("Lost and found", Lost, "Sankt Bartholomaus-under-the-Mountain", "The Union of the Long Salt Flats and Free Harbours", 14, true, "Gone between here and where it was going: goods of ours worth $12,480. Whoever has them, we hope the knots were hard."),
        Card("Warnings", Warning, "Karst", "Union of Low Valleys", 12, false, "There is smoke 120 km to the north-west of Sankt Bartholomaus-under-the-Mountain, and it is The Union of the Long Salt Flats and Free Harbours who made it. We count our goats twice now."),
        Card("News of towns", News, "Tarn", "Ryumon Protectorate", 4, false, "The hall at Sankt Bartholomaus-under-the-Mountain that works steel and components has grown, and now has places for a hundred and twenty, of which some forty are not yet filled by anybody. "
            + "We put this up so that nobody can say they were not told, and so that anybody who can hold a hammer the right way round may think of us."),
        Card("Small notices", Small, "Harrow", "Anlium", 7, false, "This space is free. It has been free for some time."),
    };

    static GazetteIssue Issue()
    {
        GazetteIssue issue = GazetteRule.Write(41, 610, 615, new List<GazetteStory>(), 12, "Twik Amberclaw");
        issue.board.Add(new GazetteNotice("PhobosRadio_SectionSale", "", "Tarn", 606, true, "We have grain, about 3.5 tonnes a season more than anybody here knows what to do with. Our price is the usual one."));
        issue.board.Add(new GazetteNotice("PhobosRadio_SectionWanted", "", "Holt", 606, true, "Wanted: medicine. We are about 40 kg a season short, and no deal we have makes it up. We pay over the usual, having no choice."));
        issue.board.Add(new GazetteNotice("PhobosRadio_SectionWarnings", "", "Karst", 610, false, "Travellers tell us that Mossgate is no more. If you had business there, you have none now, and we are sorry."));
        issue.board.Add(new GazetteNotice("PhobosRadio_SectionLost", "", "Tarn", 614, false, "Found by the well: teeth, a full set, not in anybody. Whoever misses them need not explain."));
        return issue;
    }
}
