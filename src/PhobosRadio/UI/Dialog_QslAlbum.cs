using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The QSL album (Radio 0.71.0; docs/development/radio-qsl-cards.md, D's rest): every card the colony has, drawn as on the Log tab (a click
/// turns one over). Since Radio 0.219.0 it is searched, ordered and filtered with the bar every list of the station shares
/// (<see cref="PhobosListBar{T}"/>), and its choice is remembered with the game. Presentation only.
/// <para>Cost: while open, the cards in view drawn each frame, each front painted once and kept (part B's). The cards are put in order only when a
/// card comes or the choice changes; before 0.219.0 they were sorted again every frame.</para>
/// </summary>
public class Dialog_QslAlbum : Window
{
    /// <summary>The name of the album's list, as saves and other mods know it (<see cref="PhobosLists"/>). Its rows are <see cref="QslCard"/>.</summary>
    public const string CardsList = "PhobosRadio.Station.QslCards";

    Vector2 scroll;
    PhobosListBar<QslCard>? bar;
    int filtersFor = -1;
    const float Gap = 8f;

    public override Vector2 InitialSize => new(3 * ITab_RadioLog.CardWidth + 4 * Gap + 40f, 720f);

    public Dialog_QslAlbum()
    {
        doCloseX = true;
        closeOnClickedOutside = true;
        absorbInputAroundWindow = true;
    }

    PhobosListBar<QslCard> Bar => bar ??= new PhobosListBar<QslCard>(CardsList, new[]
    {
        new ListOrder<QslCard>("when", "PhobosRadioList_ByDate".Translate(), static (a, b) => a.Tick.CompareTo(b.Tick), reversedFirst: true),
        new("faction", "PhobosRadioList_ByFaction".Translate(), static (a, b) => string.Compare(a.From, b.From, StringComparison.CurrentCultureIgnoreCase)),
        new("distance", "PhobosRadioList_ByDistance".Translate(), static (a, b) => a.Kilometres.CompareTo(b.Kilometres), reversedFirst: true),
        new("call", "PhobosRadioList_ByCall".Translate(), static (a, b) => string.Compare(a.Call, b.Call, StringComparison.OrdinalIgnoreCase)),
    }, static (card, looked) => ListViewRule.Matches(looked, card.Call, card.Place, card.Operator, card.From, card.Grid), static (a, b) => b.Tick.CompareTo(a.Tick),
        () => scroll = Vector2.zero);

    /// <summary>The cards have no count of changes of their own: how many there are and when the last came says as much, as cards are only ever added.</summary>
    static int VersionOf(IReadOnlyList<QslCard> cards) => cards.Count == 0 ? 0 : cards.Count * 397 ^ cards[cards.Count - 1].Tick;

    /// <summary>What can be ticked: the kinds of contact, the factions and the bands the cards hold now.</summary>
    static List<ListFilter<QslCard>> Filters(IReadOnlyList<QslCard> cards)
    {
        var filters = new List<ListFilter<QslCard>>();
        string kinds = "PhobosRadioList_GroupContactKind".Translate(), factions = "PhobosRadioList_GroupFaction".Translate(), bands = "PhobosRadioList_GroupBand".Translate();
        foreach (QslContact kind in cards.Select(static card => card.Kind).Distinct().OrderBy(static kind => (int)kind))
            filters.Add(new ListFilter<QslCard>("kind", kinds, kind.ToString(), KindLabel(kind), card => card.Kind == kind));
        foreach (Faction faction in cards.Select(static card => card.Faction).OfType<Faction>().Distinct().OrderBy(static faction => faction.Name))
            filters.Add(new ListFilter<QslCard>("faction", factions, faction.GetUniqueLoadID(), faction.Name, card => card.Faction == faction));
        foreach (BandDef band in cards.Select(static card => card.Band).OfType<BandDef>().Distinct().OrderBy(static band => band.label))
            filters.Add(new ListFilter<QslCard>("band", bands, band.defName, band.LabelCap, card => card.Band == band));
        return filters;
    }

    static string KindLabel(QslContact kind) => kind switch
    {
        QslContact.FirstContact => "PhobosRadioList_QslFirstContact".Translate(),
        QslContact.Advice => "PhobosRadioList_QslAdvice".Translate(),
        QslContact.FactionCall => "PhobosRadioList_QslFactionCall".Translate(),
        QslContact.Friend => "PhobosRadioList_QslFriend".Translate(),
        QslContact.Neighbour => "PhobosRadioList_QslNeighbour".Translate(),
        QslContact.Rare => "PhobosRadioList_QslRare".Translate(),
        QslContact.Listener => "PhobosRadioList_QslListener".Translate(),
        QslContact.Expedition => "PhobosRadioList_QslExpedition".Translate(),
        QslContact.Bounce => "PhobosRadioList_QslBounce".Translate(),
        _ => "PhobosRadioList_QslShip".Translate(),
    };

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 34f), "PhobosRadioQsl_AlbumTitle".Translate(RadioQsl.Cards.Count.Named("COUNT")));
        Text.Font = GameFont.Small;
        PhobosListBar<QslCard> album = Bar;
        int version = VersionOf(RadioQsl.Cards);
        if (filtersFor != version)
        {
            filtersFor = version;
            album.SetFilters(Filters(RadioQsl.Cards), "kind", "faction", "band");
        }
        album.Refresh(RadioQsl.Cards, version);
        IReadOnlyList<QslCard> cards = album.Shown;
        float top = inRect.y + 38f + album.Draw(new Rect(inRect.x, inRect.y + 38f, Mathf.Min(inRect.width - 16f, 560f), 0f)) + 4f;
        var outer = new Rect(inRect.x, top, inRect.width, inRect.yMax - top);
        if (cards.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, ColoredText.SubtleGrayColor)) Widgets.Label(outer.ContractedBy(6f), "PhobosRadioList_NoneShownRows".Translate());
            return;
        }
        int perRow = Mathf.Max(1, (int)((outer.width - 16f + Gap) / (ITab_RadioLog.CardWidth + Gap)));
        int rows = (cards.Count + perRow - 1) / perRow;
        var view = new Rect(0f, 0f, outer.width - 16f, rows * (ITab_RadioLog.CardHeight + Gap));
        Widgets.BeginScrollView(outer, ref scroll, view);
        for (int i = 0; i < cards.Count; i++)
        {
            var rect = new Rect(i % perRow * (ITab_RadioLog.CardWidth + Gap), i / perRow * (ITab_RadioLog.CardHeight + Gap), ITab_RadioLog.CardWidth,
                ITab_RadioLog.CardHeight);
            // Only the cards in view are drawn (their fronts are painted on first sight).
            if (rect.yMax < scroll.y || rect.y > scroll.y + outer.height) continue;
            ITab_RadioLog.DrawCard(rect, cards[i]);
        }
        Widgets.EndScrollView();
        if (Phobos.Radio.Seen.Wants("radio.qsl-album", null, album.OrderKey)) Phobos.Radio.Seen.Note("radio.qsl-album", null, cards.Count + " cards", album.OrderKey);
    }
}
