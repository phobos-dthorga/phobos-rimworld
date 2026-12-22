using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Launch;
using Phobos.Framework.Space;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// Launch control's short tab on the world's info pane (LC16 in docs/development/launch-control.md, Radio 0.538.0): on a home with launch points, its pads
/// by number, each with what it holds and its worst lamp, and its next mission with a countdown; on a satellite of ours, its kind, battery and worn-by day;
/// and <b>Open launch control</b>. Since Radio 0.541.0 (LC31) a caravan with a boat that has launch tubes has it too: her tubes, and the way to her page.
/// Nothing patched: it is put on the world objects' Defs at start-up, as the place tabs are.
/// <para>Cost: nothing while it is not shown. Shown, it reads its home's or boat's board every 250 ticks.</para>
/// </summary>
public sealed class WITab_PhobosLaunchControl : KitWorldTab
{
    const float RowHeight = 22f;

    readonly LaunchBoard board = new();

    public WITab_PhobosLaunchControl() => labelKey = "PhobosLaunchCtl_Tab";

    protected override float Width => 420f;

    protected override float WantedHeight => 140f + Mathf.Max(1, board.All.Count()) * RowHeight;

    public override bool IsVisible => SelObject switch
    {
        MapParent { HasMap: true } home => home.Faction == Faction.OfPlayer && LaunchPoints.On(home.Map).Count > 0,
        WorldObject_PhobosSatellite satellite => satellite.Ours,
        Caravan caravan => BoatIn(caravan) != null,
        _ => false,
    };

    /// <summary>The first boat with launch tubes in a caravan of ours, or null.</summary>
    static Thing? BoatIn(Caravan caravan)
    {
        if (!caravan.IsPlayerControlled) return null;
        foreach (Pawn pawn in caravan.PawnsListForReading)
            if (LaunchPoints.HullOf(pawn) != null) return pawn;
        return null;
    }

    protected override void DrawTab(Rect rect)
    {
        float y = rect.y;
        Thing? boat = SelObject is Caravan caravan ? BoatIn(caravan) : null;
        if (SelObject is WorldObject_PhobosSatellite satellite)
        {
            Widgets.Label(new Rect(rect.x, y, rect.width, RowHeight), satellite.LabelCap);
            y += RowHeight;
            KitRows.ThinBar(new Rect(rect.x, y + 8f, 160f, 6f), satellite.Battery, satellite.Worn ? KitColours.Caution : KitColours.Good);
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(new Rect(rect.x + 170f, y, rect.width - 170f, RowHeight), satellite.LifeText());
            y += RowHeight;
            if (satellite.Ages && !satellite.Dead)
                using (new TextBlock(KitColours.Quiet))
                    Widgets.Label(new Rect(rect.x, y, rect.width, RowHeight), "PhobosLaunchCtl_TabWornIn".Translate(((float)satellite.WornInDays).ToString("0").Named("DAYS")));
            y += RowHeight + 6f;
        }
        else if (boat != null || SelObject is MapParent { HasMap: true })
        {
            if (boat != null) board.ReadBoat(boat);
            else board.Read(((MapParent)SelObject).Map);
            foreach (LaunchBoardPad pad in board.All)
            {
                var row = new Rect(rect.x, y, rect.width, RowHeight);
                KitRows.Row(row, (int)((y - rect.y) / RowHeight));
                var lamps = pad.Point.Checks().Select(static check => new KitLamp(check.Shown, check.Passed ? KitLampState.Good : KitLampState.Bad, check.Why)).ToList();
                KitLamps.Mark(new Rect(row.x + 4f, row.y + 6f, KitLamps.MarkSize, KitLamps.MarkSize), KitLamps.Worst(lamps));
                string holds = pad.Point.Held is { } held ? SiloLines.Package(held, pad.Point.HeldParts) : "PhobosLaunchCtl_Empty".Translate().Resolve();
                Widgets.Label(new Rect(row.x + 20f, row.y + 1f, row.width * 0.5f, RowHeight), (pad.Point.PadName.CapitalizeFirst() + ": " + holds).Truncate(row.width * 0.5f));
                if (pad.Next is { } next)
                {
                    var countdown = new KitCountdown((int)(next.tick + Find.TickManager.TicksGame - Find.TickManager.TicksAbs));
                    KitCountdown.Draw(new Rect(row.x + row.width * 0.55f, row.y + 2f, row.width * 0.45f, RowHeight), countdown);
                }
                TooltipHandler.TipRegion(row, KitLamps.Words(lamps));
                y += RowHeight;
            }
            y += 6f;
            if (boat != null)
            {
                if (Seen.Wants("radio.launch-control-tab-boat", boat)) Seen.Note("radio.launch-control-tab-boat", boat, board.All.Count() + " tubes");
            }
            else if (Seen.Wants("radio.launch-control-tab")) Seen.Note("radio.launch-control-tab", null, board.All.Count() + " pads");
        }
        if (Widgets.ButtonText(new Rect(rect.x, y, 200f, 28f), "PhobosLaunchCtl_TabOpen".Translate()))
        {
            if (boat != null) Window_LaunchControl.OpenFor(boat);
            else Window_LaunchControl.Open("tab");
        }
    }
}

/// <summary>Puts launch control's tab on homes, satellites and caravans, its button among the world map's own, and the one a boat shows (LC15, LC16, LC31). Once, at start-up.</summary>
[StaticConstructorOnStartup]
public static class LaunchControlStartup
{
    static LaunchControlStartup()
    {
        InspectTabBase tab = InspectTabManager.GetSharedInstance(typeof(WITab_PhobosLaunchControl));
        foreach (WorldObjectDef def in DefDatabase<WorldObjectDef>.AllDefsListForReading)
        {
            if (def.worldObjectClass == null) continue;
            if (!typeof(MapParent).IsAssignableFrom(def.worldObjectClass) && !typeof(WorldObject_PhobosSatellite).IsAssignableFrom(def.worldObjectClass) && !typeof(Caravan).IsAssignableFrom(def.worldObjectClass)) continue;
            if (!(def.inspectorTabsResolved ??= new List<InspectTabBase>()).Contains(tab)) def.inspectorTabsResolved.Add(tab);
        }
        LaunchPoints.ControlButton = static () => Window_LaunchControl.Button();
        // Among the world map's own small buttons at its foot (the owner's card lc-s5-world-button), once there is something to launch from.
        KitWorldButtons.Add(new KitWorldButton("PhobosRadio_LaunchControl", SatelliteTextures.Planner, static () => "PhobosLaunchCtl_WorldButtonTip".Translate().Resolve(),
            static () =>
            {
                if (Window_LaunchControl.Showing) Find.WindowStack.TryRemove(typeof(Window_LaunchControl));
                else Window_LaunchControl.Open("world");
            },
            static () => Shown(), static () => Window_LaunchControl.Showing));
    }

    static int shownFrame = -1;
    static bool shown;

    /// <summary>Whether the button shows: a home or a boat has launch points, or something of ours is in orbit. Worked out once a frame; the boats once an hour.</summary>
    static bool Shown()
    {
        if (shownFrame == Time.frameCount) return shown;
        shownFrame = Time.frameCount;
        shown = Window_LaunchControl.Showing || Satellites.InOrbit().Any() || LaunchBoard.Boats().Count > 0;
        if (!shown)
            foreach (Map map in Find.Maps)
                if (map.IsPlayerHome && LaunchPoints.On(map).Count > 0)
                {
                    shown = true;
                    break;
                }
        return shown;
    }
}
