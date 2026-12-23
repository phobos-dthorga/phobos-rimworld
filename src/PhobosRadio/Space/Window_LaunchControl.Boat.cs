using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Launch;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// A boat's page in launch control (slice lc-s7 of docs/development/launch-control.md, LC24 to LC30, Radio 0.541.0): shown while the colony has a boat with
/// launch tubes. Her lamps, her patrol box with the buttons that draw it on either map, that her standing order is sealed, what leaves her next, what
/// a loud noise gave away, and a flat map with her box and how far each kind of missile aboard reaches. Presentation only: <see cref="LaunchBoatPage"/>
/// reads her, and the one thing changed here, her box, is one call to <see cref="PatrolBoxes.Set"/>.
/// </summary>
public sealed partial class Window_LaunchControl
{
    /// <summary>How many of what leaves her next is listed before the rest is counted (authored).</summary>
    const int NextShown = 5;

    readonly LaunchBoatPage boatPage = new();
    /// <summary>Whether her box is being drawn on the flat map, by two clicks.</summary>
    bool boxing;
    /// <summary>The first corner clicked, while her box is drawn on either map.</summary>
    PlanetTile boxFirst = PlanetTile.Invalid;

    /// <summary>The boat whose page is shown on the world map now, or null.</summary>
    public LaunchBoatPage? BoatShown => OnWorld && KitViews.Chosen(ViewStrip, Views) == "boat" && boatPage.Her != null ? boatPage : null;

    /// <summary>The first corner of the box being drawn on the globe, while the second is waited for.</summary>
    public PlanetTile BoxFirst => boxing || BoatShown == null || !Find.WorldTargeter.IsTargeting ? PlanetTile.Invalid : boxFirst;

    /// <summary>Opens launch control at a boat's page, from her tab.</summary>
    public static void OpenFor(Thing boat)
    {
        if (PatrolBoxes.BoatOf(boat) != null) KitViews.Choose(ViewStrip, "boat");
        Open("boat");
        Find.WindowStack.WindowOfType<Window_LaunchControl>()?.boatPage.Read(boat);
    }

    void DrawBoat(Rect rect)
    {
        List<Thing> boats = PageBoats;
        if (boats.Count == 0) return;
        Thing boat = boatPage.Boat is { } shown && boats.Contains(shown) ? shown : boats[0];
        if (!boatPage.Read(boat) || boatPage.Her is not { } her) return;
        float y = rect.y;
        if (boats.Count > 1)
        {
            if (Widgets.ButtonText(new Rect(rect.x, y, 240f, 24f), boat.LabelShortCap.Truncate(230f)))
                Find.WindowStack.Add(new FloatMenu(boats.Select(one => new FloatMenuOption(one.LabelShortCap, () =>
                {
                    StopBoxing();
                    boatPage.Read(one);
                })).ToList()));
        }
        else Widgets.Label(new Rect(rect.x, y + 2f, 240f, 24f), boat.LabelShortCap.Truncate(240f));
        if (Widgets.ButtonText(new Rect(rect.xMax - 120f, y, 120f, 24f), "PhobosLaunchCtl_BoatGoTo".Translate())) CameraJumper.TryJumpAndSelect(boat);
        y += 30f;
        y += KitLamps.Row(new Rect(rect.x, y, rect.width, KitLamps.LineHeight), boatPage.Lamps) + 6f;
        y += Words(new Rect(rect.x, y, rect.width, 0f), boatPage.PlaceText, her.Patrol != null ? Color.white : KitColours.Quiet) + 2f;
        y = DrawBoxButtons(new Rect(rect.x, y, rect.width, 24f), boat, her) + 4f;
        // Her sealed order: that there is one, never what it says (LC26).
        GUI.DrawTexture(new Rect(rect.x, y, 20f, 20f), LaunchIcons.StandingOrder);
        y += Mathf.Max(20f, Words(new Rect(rect.x + 26f, y, rect.width - 26f, 0f), boatPage.SealedText, Color.white)) + 4f;
        y += Words(new Rect(rect.x, y, rect.width, 0f), boatPage.ExposureText, boatPage.Exposed ? KitColours.Caution : KitColours.Quiet) + 4f;
        y = DrawNext(new Rect(rect.x, y, rect.width, 0f)) + 4f;
        if (rect.yMax - y >= 80f) DrawBoatMap(new Rect(rect.x, y, rect.width, Mathf.Min(rect.yMax - y, rect.width / 2f + KitMap.FootHigh)), boat, her);
    }

    /// <summary>A line of words across as many lines as it needs; how tall it was.</summary>
    static float Words(Rect at, string text, Color colour)
    {
        float high = Text.CalcHeight(text, at.width);
        using (new TextBlock(colour)) Widgets.Label(new Rect(at.x, at.y, at.width, high), text);
        return high;
    }

    // ---- Her patrol box (LC28) ----

    float DrawBoxButtons(Rect rect, Thing boat, IPhobosLaunchBoat her)
    {
        float x = rect.x;
        bool Button(string label, string tip, float wide)
        {
            var at = new Rect(x, rect.y, wide, rect.height);
            x += wide + 4f;
            TooltipHandler.TipRegion(at, tip);
            return Widgets.ButtonText(at, label.Truncate(wide - 8f));
        }
        if (Button("PhobosLaunchCtl_BoxOnGlobe".Translate(), "PhobosLaunchCtl_BoxTip".Translate(), 160f)) BoxOnGlobe(boat);
        if (boxing)
        {
            if (Button("PhobosLaunchCtl_BoxStop".Translate(), "PhobosLaunchCtl_BoxStopTip".Translate(), 160f)) StopBoxing();
        }
        else if (Button("PhobosLaunchCtl_BoxOnMap".Translate(), "PhobosLaunchCtl_BoxTip".Translate(), 160f))
        {
            StopBoxing();
            boxing = true;
        }
        if (her.Patrol != null && Button("PhobosLaunchCtl_BoxRemove".Translate(), "PhobosLaunchCtl_BoxRemoveTip".Translate(), 130f))
        {
            StopBoxing();
            her.SetPatrol(null);
            BoxChanged();
        }
        return rect.yMax;
    }

    /// <summary>Two clicks on the globe, each a corner; a right click or Escape ends it, as any targeter.</summary>
    void BoxOnGlobe(Thing boat)
    {
        StopBoxing();
        CameraJumper.TryShowWorld();
        Find.WorldTargeter.BeginTargeting(target => target.Tile.Valid && Corner(boat, target.Tile), canTargetTiles: true, mouseAttachment: SatelliteTextures.Planner,
            closeWorldTabWhenFinished: false, onUpdate: null, extraLabelGetter: _ => CornerWords(), canSelectTarget: null, originForClosest: null, showCancelButton: true);
    }

    string CornerWords() => (boxFirst.Valid ? "PhobosLaunchCtl_BoxSecond" : "PhobosLaunchCtl_BoxFirst").Translate().Resolve();

    /// <summary>A corner clicked on either map: the first is kept, the second makes the box. True once there is one; a box that will not do says why, and
    /// waits for another second corner.</summary>
    bool Corner(Thing boat, PlanetTile tile)
    {
        if (!boxFirst.Valid)
        {
            boxFirst = tile;
            return false;
        }
        if (PatrolBoxes.BoatOf(boat) is not { } her) return true;
        if (PatrolBoxes.Set(her, new PatrolBox(boxFirst, tile)) is { } why)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        Messages.Message("PhobosLaunchCtl_BoxDrawn".Translate(boat.LabelShortCap.Named("BOAT")), MessageTypeDefOf.TaskCompletion, historical: false);
        StopBoxing();
        BoxChanged();
        return true;
    }

    void StopBoxing() => (boxing, boxFirst) = (false, PlanetTile.Invalid);

    void BoxChanged()
    {
        boatPage.Stale();
        board.Stale();
        timeline.Stale();
    }

    // ---- What leaves her next (LC29) ----

    float DrawNext(Rect rect)
    {
        float y = rect.y;
        if (boatPage.Next.Count == 0) return y + Words(new Rect(rect.x, y, rect.width, 0f), "PhobosLaunchCtl_NextNone".Translate(), KitColours.Quiet);
        Widgets.Label(new Rect(rect.x, y, rect.width, LineHeight), "PhobosLaunchCtl_NextTitle".Translate());
        y += LineHeight;
        long now = Find.TickManager.TicksAbs;
        for (int i = 0; i < boatPage.Next.Count && i < NextShown; i++)
        {
            PhobosMission mission = boatPage.Next[i];
            NamedArgument what = SiloLines.Goes(mission).Named("LOAD"), number = (i + 1).Named("NUMBER");
            string line = (boatPage.WithLast(i) ? "PhobosLaunchCtl_NextWith".Translate(number, what)
                : mission.heldSince >= 0 ? "PhobosLaunchCtl_NextHeld".Translate(number, what)
                : "PhobosLaunchCtl_NextLine".Translate(number, what, (Mathf.Max(0f, mission.tick - now) / GenDate.TicksPerHour).ToString("0.#").Named("HOURS"))).Resolve();
            // As many lines as it needs: a time at its end is never cut (LC70).
            var row = new Rect(rect.x, y, rect.width, Mathf.Max(LineHeight, Text.CalcHeight(line, rect.width - 12f)));
            KitRows.Row(row, i, selected: mission == chosen);
            Widgets.Label(new Rect(row.x + 6f, row.y + 1f, row.width - 12f, row.height), line);
            if (Widgets.ButtonInvisible(row)) chosen = mission;
            y += row.height;
        }
        if (boatPage.Next.Count > NextShown)
        {
            using (new TextBlock(KitColours.Quiet))
                Widgets.Label(new Rect(rect.x + 6f, y, rect.width - 6f, LineHeight), "PhobosLaunchCtl_NextMore".Translate((boatPage.Next.Count - NextShown).Named("COUNT")));
            y += LineHeight;
        }
        return y;
    }

    // ---- Her box and her reach on the flat map ----

    void DrawBoatMap(Rect whole, Thing boat, IPhobosLaunchBoat her)
    {
        KitMap map = FlatMap;
        if (PatrolBoxes.PlaceOf(boat) is { Valid: true } from) map.Show(new[] { from });
        (IReadOnlyList<KitGlobeLine> lines, IReadOnlyList<KitGlobeMark> marks) = LaunchControlMarks.ForBoat(boatPage, boat, her, boxing ? boxFirst : PlanetTile.Invalid);
        map.Draw(whole, (inside, click) =>
        {
            map.Lines(lines, inside);
            KitGlobeMark? mark = map.Marks(marks, inside, boxing ? null : click);
            if (boxing)
            {
                if (click is { } at && map.TileAt(at, inside) is { Valid: true } tile) Corner(boat, tile);
                return true;
            }
            if (mark == null) return false;
            KitGlobe.Select(mark);
            return true;
        }, legend: foot =>
        {
            if (!boxing)
            {
                MapKey(foot, boatKey);
                return;
            }
            using (new TextBlock(GameFont.Tiny, TextAnchor.MiddleLeft, KitColours.Caution)) Widgets.Label(new Rect(foot.x + 6f, foot.y, foot.width - 180f, foot.height), CornerWords());
        });
        if (Seen.Wants("radio.launch-control-boat-map", boat)) Seen.Note("radio.launch-control-boat-map", boat, lines.Count + " lines, " + marks.Count + " marks");
    }
}
