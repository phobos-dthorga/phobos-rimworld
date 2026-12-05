using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using Phobos.Radio.UI;
using RimWorld;
using Verse;

namespace DthorgaMailExample;

/// <summary>An order and a filter for the list of towns, added once at start-up, before any window is opened.</summary>
[StaticConstructorOnStartup]
public static class MyMailLists
{
    static MyMailLists()
    {
        // An order: the label is what the order button shows. "reversedFirst" starts it with the largest first.
        PhobosLists.AddOrder(Window_RadioMail.TownsList, new ListOrder<MailTownRow>(
            "DthorgaMailExample.farthest", "DthorgaMailExample_Farthest".Translate(), static (a, b) => a.Tiles.CompareTo(b.Tiles), reversedFirst: true));

        // Something to tick: the group and its heading, then the tick and its label. Ticks in one group widen what is shown; groups narrow each other.
        PhobosLists.AddFilter(Window_RadioMail.TownsList, new ListFilter<MailTownRow>(
            "DthorgaMailExample.tech", "DthorgaMailExample_TechHeading".Translate(), "industrial", "DthorgaMailExample_Industrial".Translate(),
            static row => row.Town.Faction?.def.techLevel >= TechLevel.Industrial));
    }
}
