using System.Collections.Generic;
using Phobos.Framework.Rules;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>A group of tiles on a board, under its own heading. On trial, as <see cref="KitBoard"/> is.</summary>
public readonly record struct KitBoardGroup(string Label, IReadOnlyList<KitPadTile> Tiles);

/// <summary>A tile's place on a board: its group, and where it is in it, both from 0. On trial, as <see cref="KitBoard"/> is.</summary>
public readonly record struct KitBoardPlace(int Group, int Index);

/// <summary>What the player did on a board. On trial, as <see cref="KitBoard"/> is.</summary>
public enum KitBoardAct
{
    Nothing,
    /// <summary>Chose a tile: with a click, an arrow key or a number key.</summary>
    Selected,
    /// <summary>Asked to go to the tile already selected: with a click on it, or Enter.</summary>
    Jump,
}

/// <summary>What the player did, and on which tile (null for nothing). On trial, as <see cref="KitBoard"/> is.</summary>
public readonly record struct KitBoardEvent(KitBoardAct Act, KitBoardPlace? Place = null);

/// <summary>
/// A board of machines (LC32 in docs/development/launch-control.md, Framework 0.843.0): tiles (<see cref="KitPadTile"/>) in a grid, in groups
/// each under a heading with its count, in a scroll view. Only the tiles in view are drawn. It says what the player did and changes nothing:
/// the caller keeps the selection and does the jumping. The sums are <see cref="BoardRule"/>'s. On trial until launch control uses it.
/// <para>Keys, while the board's window has the keyboard and no text box does: the arrows move the selection, Enter jumps to it, and 1 to 9
/// select the first nine tiles. <b>Set your window's <c>closeOnAccept</c> to false</b>, or the game closes it on Enter before the board sees
/// the key (<see cref="KitEdgePanel"/> does). The game's camera reads the arrow keys for itself, so it moves too unless your window sets
/// <c>preventCameraMotion</c>.</para>
/// </summary>
public static class KitBoard
{
    /// <summary>The narrowest a tile is, on a board wide enough for one.</summary>
    public const float LeastTileWidth = 180f;

    const float GroupGap = 10f, HeadingHeight = KitRows.SectionHeight + 4f, CompanionInset = 14f, LinkThick = 2f;

    /// <summary>How many of the number keys select a tile.</summary>
    const int NumberKeys = 9;

    // Used again for every board drawn: the game draws its interface on one thread, one board at a time.
    static readonly List<int> counts = new();

    /// <summary>
    /// Draws the board in <paramref name="rect"/>, scrolled by <paramref name="scroll"/>, with <paramref name="selected"/> lit.
    /// <paramref name="keys"/> false leaves the keyboard alone.
    /// </summary>
    public static KitBoardEvent Draw(Rect rect, IReadOnlyList<KitBoardGroup> groups, KitScroll scroll, KitBoardPlace? selected, bool keys = true)
    {
        counts.Clear();
        for (int i = 0; i < groups.Count; i++) counts.Add(groups[i].Tiles.Count);

        var did = new KitBoardEvent(KitBoardAct.Nothing);
        Rect view = scroll.Begin(rect);
        int columns = BoardRule.Columns(view.width, LeastTileWidth, KitTiles.Gap);
        if (keys) did = Keys(columns, selected, scroll, rect.height);

        float y = 0f;
        for (int group = 0; group < groups.Count; group++)
        {
            IReadOnlyList<KitPadTile> tiles = groups[group].Tiles;
            if (scroll.InView(y, HeadingHeight)) KitRows.SectionBar(y, view.width, null, groups[group].Label, tiles.Count.ToString());
            y += HeadingHeight;
            var area = new Rect(0f, y, view.width, 0f);
            (int first, int end) = BoardRule.RowsInView(y, KitPadTile.Height + KitTiles.Gap, BoardRule.Rows(tiles.Count, columns),
                scroll.Position.y, scroll.Position.y + rect.height);
            for (int i = first * columns; i < tiles.Count && i < end * columns; i++)
            {
                Rect cell = KitTiles.Cell(area, i, columns, KitPadTile.Height);
                if (tiles[i].Companion) cell = Linked(cell, besideItsTile: i % columns > 0);
                var place = new KitBoardPlace(group, i);
                bool lit = selected == place;
                if (KitPadTile.Draw(cell, tiles[i], lit)) did = new KitBoardEvent(lit ? KitBoardAct.Jump : KitBoardAct.Selected, place);
            }
            y += KitTiles.HeightOf(tiles.Count, columns, KitPadTile.Height) + GroupGap;
        }
        scroll.End(Mathf.Max(0f, y - GroupGap));
        return did;
    }

    /// <summary>
    /// A companion's cell, narrower from its left, with a short link in the room that leaves: across to the tile before it, or, where that
    /// tile ended the row above, up towards it.
    /// </summary>
    static Rect Linked(Rect cell, bool besideItsTile)
    {
        float middle = cell.center.y;
        if (besideItsTile)
            Widgets.DrawBoxSolid(new Rect(cell.x - KitTiles.Gap, middle - LinkThick / 2f, CompanionInset + KitTiles.Gap, LinkThick), KitColours.Quiet);
        else
        {
            float x = cell.x + CompanionInset / 2f;
            Widgets.DrawBoxSolid(new Rect(x, cell.y - KitTiles.Gap, LinkThick, middle - cell.y + KitTiles.Gap), KitColours.Quiet);
            Widgets.DrawBoxSolid(new Rect(x, middle - LinkThick / 2f, CompanionInset / 2f, LinkThick), KitColours.Quiet);
        }
        return new Rect(cell.x + CompanionInset, cell.y, cell.width - CompanionInset, cell.height);
    }

    static KitBoardEvent Keys(int columns, KitBoardPlace? selected, KitScroll scroll, float viewHeight)
    {
        Event e = Event.current;
        // The game hands a key only to the window that has the keyboard; a text box in it keeps its own keys.
        if (e.type != EventType.KeyDown || GUIUtility.keyboardControl != 0 || e.control || e.alt || e.command) return default;
        BoardPlace at = selected is { } place ? new BoardPlace(place.Group, place.Index) : BoardPlace.None;
        BoardPlace to;
        switch (e.keyCode)
        {
            case KeyCode.LeftArrow: to = BoardRule.Move(counts, columns, at, BoardStep.Left); break;
            case KeyCode.RightArrow: to = BoardRule.Move(counts, columns, at, BoardStep.Right); break;
            case KeyCode.UpArrow: to = BoardRule.Move(counts, columns, at, BoardStep.Up); break;
            case KeyCode.DownArrow: to = BoardRule.Move(counts, columns, at, BoardStep.Down); break;
            case KeyCode.Return:
            case KeyCode.KeypadEnter:
                if (!BoardRule.Has(counts, at)) return default;
                e.Use();
                return new KitBoardEvent(KitBoardAct.Jump, selected);
            default:
                int number = e.keyCode - KeyCode.Alpha1;
                if (number < 0 || number >= NumberKeys) return default;
                to = BoardRule.Numbered(counts, number);
                break;
        }
        if (!to.Any) return default;
        e.Use();
        scroll.Position.y = BoardRule.ScrollTo(TopOf(to, columns), KitPadTile.Height, scroll.Position.y, viewHeight);
        return to == at ? default : new KitBoardEvent(KitBoardAct.Selected, new KitBoardPlace(to.Group, to.Index));
    }

    static float TopOf(BoardPlace place, int columns)
    {
        float y = HeadingHeight;
        for (int i = 0; i < place.Group; i++) y += KitTiles.HeightOf(counts[i], columns, KitPadTile.Height) + GroupGap + HeadingHeight;
        return y + place.Index / columns * (KitPadTile.Height + KitTiles.Gap);
    }
}
