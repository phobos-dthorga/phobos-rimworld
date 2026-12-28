using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The towns' notice boards (Radio 0.590.0; docs/development/research-letters-and-payback.md, RW29): what the towns this home's mail reaches have pinned up. It is read when the tab is opened and once a
/// game hour while it stays open; nothing of it is saved, and nothing of it ever alerts. What is done about a notice is a letter to its town, like any other.
/// </summary>
public sealed partial class Window_RadioMail
{
    /// <summary>The boards' name, as saves and other mods know the list (<see cref="PhobosLists"/>); its rows are <see cref="BoardRow"/>.</summary>
    public const string BoardList = "PhobosRadio.Mail.Board";

    /// <summary>One notice, with how many days old it is and how far away its town lies.</summary>
    public sealed record BoardRow(BoardNotice Notice, int Days, double Tiles);

    readonly List<BoardRow> board = new();
    PhobosListBar<BoardRow>? boardBar;
    int boardVersion, boardTick = -99999;
    Map? boardHome;
    Vector2 boardScroll;

    PhobosListBar<BoardRow> BoardBar
    {
        get
        {
            if (boardBar != null) return boardBar;
            boardBar = new PhobosListBar<BoardRow>(BoardList, new[]
            {
                // As the board stands: section by section, the newest first in each.
                ListOrder<BoardRow>.Given("usual", "PhobosRadioList_BySection".Translate()),
                new("newest", "PhobosRadioList_ByNewest".Translate(), static (a, b) => a.Days.CompareTo(b.Days)),
                new("nearest", "PhobosRadioList_ByNearest".Translate(), static (a, b) => a.Tiles.CompareTo(b.Tiles)),
                new("town", "PhobosRadioList_ByTown".Translate(), static (a, b) => string.Compare(a.Notice.Poster.Label, b.Notice.Poster.Label, StringComparison.CurrentCultureIgnoreCase)),
            }, static (row, looked) => ListViewRule.Matches(looked, row.Notice.Facts.Values.Prepend(row.Notice.Poster.Faction?.Name ?? "").Prepend(row.Notice.Def.section!.label)
                .Prepend(row.Notice.Poster.Label).ToArray()), changed: () => boardScroll = Vector2.zero);
            string group = "PhobosBoard_GroupSection".Translate();
            boardBar.SetFilters(DefDatabase<BoardSectionDef>.AllDefsListForReading.OrderBy(static section => section.order).Select(section =>
                new ListFilter<BoardRow>("section", group, section.defName, section.LabelCap, row => row.Notice.Def.section == section)));
            return boardBar;
        }
    }

    void ReadBoard()
    {
        int now = Find.TickManager.TicksGame;
        if (boardHome == home && now >= boardTick && now - boardTick < TownsTicks && boardTick >= townsTick) return;
        (boardHome, boardTick) = (home, now);
        boardVersion++;
        board.Clear();
        int today = Gazette.Today;
        List<Settlement> towns = places.Skip(homes).OfType<Settlement>().ToList();
        board.AddRange(TownBoards.Read(towns).Select(notice => new BoardRow(notice, Mathf.Max(0, today - notice.Day), WorldPlaces.TilesApart(home.Tile, notice.Poster.Tile))));
        if (board.Count == 0) return;
        bool held = board.All(row => row.Days <= row.Notice.Def.keepDays && towns.Contains(row.Notice.Poster));
        if (Seen.WantsResult("radio.board", held))
            Seen.Result("radio.board", held, null, home.Parent.LabelCap, null, new[]
            {
                new KeyValuePair<string, double>("notices", board.Count), new KeyValuePair<string, double>("towns", board.Select(static row => row.Notice.Poster).Distinct().Count()),
                new KeyValuePair<string, double>("small", board.Count(static row => row.Notice.Def.Worker is BoardSmallNotice)), new KeyValuePair<string, double>("oldest", board.Max(static row => row.Days)),
            });
    }

    void Board(Rect rect)
    {
        float y = rect.y;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, Soft))
        {
            string about = (board.Count > 0 ? "PhobosBoard_About" : places.Count > homes ? "PhobosBoard_Empty" : "PhobosBoard_NoTowns").Translate().Resolve();
            float high = Text.CalcHeight(about, rect.width - 10f);
            Widgets.Label(new Rect(rect.x + 4f, y, rect.width - 10f, high), about);
            y += high + 6f;
        }
        if (board.Count == 0) return;
        PhobosListBar<BoardRow> bar = BoardBar;
        bar.Refresh(board, boardVersion);
        IReadOnlyList<BoardRow> shown = bar.Shown;
        y += bar.Draw(new Rect(rect.x, y, Mathf.Min(rect.width, 620f), 0f)) + 4f;
        var outer = new Rect(rect.x, y, rect.width, rect.yMax - y);
        if (shown.Count == 0)
        {
            using (new TextBlock(GameFont.Tiny, TextAnchor.UpperLeft, Soft)) Widgets.Label(outer.ContractedBy(6f), "PhobosRadioList_NoneShownRows".Translate());
            return;
        }
        int pressed = BoardView.Draw(outer, shown.Count, i => CardOf(shown[i]), "PhobosBoard_Write".Translate(), static _ => true, ref boardScroll, "PhobosBoard_WriteTip".Translate());
        if (pressed >= 0) WriteTo(shown[pressed].Notice.Poster, MailGrade.Routine);
    }

    static BoardCard CardOf(BoardRow row)
    {
        BoardSectionDef section = row.Notice.Def.section!;
        Settlement town = row.Notice.Poster;
        return new BoardCard(section.LabelCap, section.colour, "PhobosBoard_Poster".Translate(town.LabelCap.Named("TOWN"), (town.Faction?.Name ?? "").Named("FACTION")).Resolve(),
            TownBoards.AgeText(row.Days, row.Notice.UpTo), row.Notice.Words, section.description);
    }
}
