using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using RimWorld;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The Hold tab (Framework 0.584.0; the owner's ask of 10 Dec 2026, "a whole new Tab for this kind of purpose, because the Gizmos are
/// becoming quite crowded"; docs/development/vehicle-hold-tab.md): every vehicle in a carrier's holds, ours or another mod's such as the
/// C-17's, with its picture, weight, fuel, condition and crew, an Unload button on each, and Unload all. Our own hold's Load and Unload
/// orders moved here from the bar. Presentation only: <see cref="VehicleHolds"/> and <see cref="CompPhobosHold"/> decide.
/// </summary>
public class ITab_PhobosHold : KitTab
{
    const float RowHeight = 56f;
    const float PictureSize = 48f;
    const float ButtonWidth = 110f;
    const float BarButtonWidth = 150f;
    const float BarHeight = 30f;

    readonly KitScroll scroll = new();

    public ITab_PhobosHold() => labelKey = "PhobosHold_Tab";

    protected override float Width => 520f;
    protected override float WantedHeight => 420f;

    static VehiclePawn? Carrier(Thing? thing) => thing as VehiclePawn;

    public override bool IsVisible => Carrier(SelThing) is { } v && v.Faction == Faction.OfPlayer;

    protected override void DrawTab(Rect inner)
    {
        if (Carrier(SelThing) is not { } carrier) return;
        List<VehiclePawn> held = VehicleHolds.Held(carrier).ToList();
        CompPhobosHold? ours = VehicleHolds.Ours(carrier);
        bool deck = carrier.GetComp<CompPhobosDeck>() != null;
        float kg = VehicleHolds.Kilograms(carrier);

        string weight = ours != null
            ? "PhobosHold_TabWeightOf".Translate(kg.ToString("N0").Named("KILOGRAMS"), ours.Props.maxKg.ToString("N0").Named("LIMIT")).Resolve()
            : "PhobosHold_TabWeight".Translate(kg.ToString("N0").Named("KILOGRAMS")).Resolve();
        Rect body = KitText.Title(inner, (deck ? "PhobosDeck_TabTitle" : "PhobosHold_TabTitle").Translate(carrier.LabelShort.Named("VEHICLE")).Resolve());
        float y = body.y;
        y += KitText.Quiet(new Rect(body.x, y, body.width, 60f), weight + " " + (deck ? "PhobosDeck_TabCounts" : "PhobosHold_TabCounts").Translate().Resolve()) + 6f;

        // The orders across the top: ours loads and empties; another mod's hold is loaded by its own order, so only Unload all shows.
        var bar = new Rect(body.x, y, body.width, BarHeight);
        float x = bar.x;
        if (ours != null)
        {
            if (KitButtons.Act(new Rect(x, bar.y, BarButtonWidth, BarHeight), "PhobosHold_TabLoad".Translate(), ours.ChooseRefusal(),
                    (deck ? "PhobosDeck_LoadDesc" : "PhobosHold_LoadDesc").Translate(carrier.LabelShort.Named("VEHICLE"), ours.Props.maxSize.x.Named("WIDTH"), ours.Props.maxSize.z.Named("LENGTH"),
                        ours.Props.maxKg.ToString("0").Named("KILOGRAMS")).Resolve()))
                ours.ChooseLoad();
            x += BarButtonWidth + 8f;
        }
        string? unloadRefused = VehicleHolds.UnloadRefusal(carrier);
        if (KitButtons.ActInRow(new Rect(x, bar.y, bar.xMax - x, BarHeight), BarButtonWidth, "PhobosHold_TabUnloadAll".Translate(), unloadRefused,
                (deck ? "PhobosDeck_UnloadDesc" : "PhobosHold_UnloadDesc").Translate(carrier.LabelShort.Named("VEHICLE")).Resolve()))
            VehicleHolds.PutOutAll(carrier);
        y = bar.yMax + 8f;
        if (ours == null) y += KitText.Quiet(new Rect(body.x, y, body.width, 40f), "PhobosHold_TabOwnLoading".Translate().Resolve(), GameFont.Tiny) + 6f;

        var listRect = new Rect(body.x, y, body.width, body.yMax - y);
        if (held.Count == 0)
        {
            KitText.Empty(listRect, "PhobosHold_TabEmpty".Translate(carrier.LabelShort.Named("VEHICLE")).Resolve());
            return;
        }
        Rect view = scroll.Begin(listRect);
        float rowY = 0f;
        // Unload on a row only where the whole hold may be emptied now: in the air or empty, the bar's reason above says why.
        bool mayUnload = unloadRefused == null;
        for (int i = 0; i < held.Count; i++)
        {
            if (scroll.InView(rowY, RowHeight) && DrawRow(new Rect(0f, rowY, view.width, RowHeight), i, held[i], mayUnload, deck))
                VehicleHolds.PutOut(carrier, held[i]);
            rowY += RowHeight;
        }
        scroll.End(rowY);
        // Test row 2976: in the air with a vehicle aboard, whether the reason that greys every Unload stands, against the flight's own reading.
        if (Seen.On && OnMapFlight.Airborne(carrier) && Seen.WantsResult("vehicle.hold-shut-in-air", unloadRefused != null, carrier))
            Seen.Result("vehicle.hold-shut-in-air", unloadRefused != null, carrier, carrier.def.defName);
        if (Seen.Wants("vehicle.hold-tab", carrier)) Seen.Note("vehicle.hold-tab", carrier, carrier.def.defName, ours != null ? "ours" : "other");
    }

    /// <summary>One held vehicle: its picture, name, figures and crew, and its Unload button. True when Unload was pressed.</summary>
    static bool DrawRow(Rect row, int index, VehiclePawn load, bool mayUnload, bool deck)
    {
        KitRows.Row(row, index);
        VehiclePicture.Draw(new Rect(row.x + 4f, row.y + (RowHeight - PictureSize) / 2f, PictureSize, PictureSize), load.VehicleDef, facingNorth: false);
        float textX = row.x + PictureSize + 12f;
        float textWidth = row.width - (textX - row.x) - ButtonWidth - 12f;
        using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft))
            Widgets.Label(new Rect(textX, row.y + 4f, textWidth, 24f), load.LabelShortCap.Truncate(textWidth));
        string fuel = load.CompFueledTravel is { } tank && tank.FuelCapacity > 0
            ? (tank.Fuel / tank.FuelCapacity).ToStringPercent()
            : "PhobosHold_TabNoFuel".Translate().Resolve();
        string figures = "PhobosHold_TabRow".Translate(Airdrop.VehicleKg(load).ToString("N0").Named("KILOGRAMS"), fuel.Named("FUEL"),
            load.statHandler.HealthPercent.ToStringPercent().Named("CONDITION"), load.AllPawnsAboard.Count.Named("CREW")).Resolve();
        KitText.Quiet(new Rect(textX, row.y + 28f, textWidth, 24f), figures, GameFont.Tiny);
        var button = new Rect(row.xMax - ButtonWidth - 4f, row.y + (RowHeight - 30f) / 2f, ButtonWidth, 30f);
        return KitButtons.Act(button, "PhobosHold_TabUnloadOne".Translate(), mayUnload ? null : "PhobosHold_TabRowWaits".Translate().Resolve(),
            (deck ? "PhobosDeck_TabUnloadOneDesc" : "PhobosHold_TabUnloadOneDesc").Translate(load.LabelShort.Named("LOAD")).Resolve());
    }
}
