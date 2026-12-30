using System.Linq;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// A vehicle's own radar scope (slice 11 of the 6 Dec 2026 round; RMV7 in docs/development/radar-on-the-move.md): the same plan display as
/// the colony's (<see cref="RadarPlanDisplay"/>), centred on the vehicle, its sector's edges drawn for a nose radar; a line saying whether
/// it transmits and from how high, the rain for a weather radar, and the list of what it sees. A click on a blip or a row goes there on the
/// world map. It only reads the vehicle's picture (<see cref="CarriedRadarPictures"/>).
/// <para>Cost: nothing while closed; open, its picture is worked out at most every 30 ticks.</para>
/// </summary>
public class Dialog_CarriedRadarScope : KitPanel
{
    const float ScopeSize = 420f, SideWidth = 300f, HeaderHeight = 54f, RowHeight = 24f;

    readonly VehiclePawn vehicle;
    Vector2 listScroll;

    public static void Open(VehiclePawn vehicle)
    {
        if (Find.WindowStack.Windows.OfType<Dialog_CarriedRadarScope>().FirstOrDefault(w => w.vehicle == vehicle) is { } open)
        {
            Find.WindowStack.Notify_ClickedInsideWindow(open);
            return;
        }
        Find.WindowStack.Add(new Dialog_CarriedRadarScope(vehicle));
        if (Seen.Wants("radio.carried-radar-scope", vehicle)) Seen.Note("radio.carried-radar-scope", vehicle, CarriedRadars.Shown(vehicle)?.kind.ToString() ?? "Heat");
    }

    Dialog_CarriedRadarScope(VehiclePawn vehicle) => this.vehicle = vehicle;

    protected override Vector2 WantedSize => new(ScopeSize + SideWidth + Margin * 2f + 12f, Margin * 2f + KitText.TitleHeight + KitText.TitleGap + HeaderHeight + ScopeSize);

    protected override string? Title => "PhobosCarriedRadar_ScopeTitle".Translate(vehicle.LabelShort.Named("VEHICLE")).Resolve();

    protected override void DrawBody(Rect inRect, Rect whole)
    {
        CarriedRadarExtension? radar = CarriedRadars.Shown(vehicle);
        if (vehicle.Destroyed || CarriedRadarPictures.Look(vehicle) is not { } picture)
        {
            Close();
            return;
        }
        string? why = radar == null ? null : CarriedRadars.WhyNot(vehicle);
        string state = why ?? (radar == null ? "" : (EmissionControl.TurnedDown(vehicle) && radar.HasQuietMode ? "PhobosCarriedRadar_TurnedDown" : "PhobosCarriedRadar_Transmitting")
            .Translate(("PhobosCarriedRadar_Kind" + radar.kind).Translate().Named("KIND"), RadioUnits.Distance(picture.Place.heightMetres).Named("HEIGHT")).Resolve());
        // Radio 0.568.0 (JS10): what it sees by heat, which sends nothing.
        if (picture.HeatMetres > 0.0) state += (state.Length > 0 ? "\n" : "") + "PhobosCarriedRadar_HeatSees".Translate(RadioUnits.Distance(picture.HeatMetres).Named("DISTANCE")).Resolve();
        // Radio 0.570.0 (JS14): who tells it what they see, and then it is not blind though nothing of its own looks.
        if (DataLinks.Inspect(vehicle) is { } links) state += (state.Length > 0 ? "\n" : "") + links;
        bool blind = !picture.ByRadar && picture.HeatMetres <= 0.0 && DataLinks.Tellers(vehicle).Count == 0;
        if (radar is { showsRain: true })
            state += "\n" + (picture.RainMmPerHour is not { } rain ? "PhobosCarriedRadar_RainUnknown".Translate().Resolve()
                : rain > 0.05f ? "PhobosCarriedRadar_Rain".Translate(rain.ToString("0.#").Named("MM")).Resolve() : "PhobosCarriedRadar_NoRain".Translate().Resolve());
        // UA27: a hostile jammer on its map leaves it only what is near.
        if (why == null && !double.IsPositiveInfinity(picture.ThroughMetres))
            state += "\n" + "PhobosCarriedRadar_Jammed".Translate(RadioUnits.Distance(picture.ThroughMetres).Named("DISTANCE")).Resolve();
        // As high as its lines need (Radio 0.568.0): the scope under it gives up the room.
        Rect header = new(inRect.x, inRect.y, inRect.width, Mathf.Max(HeaderHeight, Text.CalcHeight(state, inRect.width) + 4f));
        using (new TextBlock(blind ? KitColours.Quiet : Color.white)) Widgets.Label(header, state);

        float size = Mathf.Min(ScopeSize, inRect.height - header.height);
        Rect scope = new(inRect.x, header.yMax, size, size);
        float maxKm = RadarPlanDisplay.ScaleKm(Mathf.Max((float)(System.Math.Max(picture.FighterMetres, picture.HeatMetres) / 1000.0),
            picture.Contacts.Count == 0 ? 0f : (float)(picture.Contacts.Max(c => c.RangeMetres) / 1000.0)) * 1.1f);
        RadarContact? clicked = RadarPlanDisplay.Draw(scope, picture.Contacts, maxKm, blind, null, picture.HeadingDegrees, radar == null || !picture.ByRadar ? 360f : CarriedRadars.Sector(vehicle, radar));

        Rect side = new(scope.xMax + 12f, header.yMax, inRect.xMax - scope.xMax - 12f, size);
        if (picture.Contacts.Count == 0 && picture.Lost.Count == 0)
        {
            using (new TextBlock(KitColours.Quiet)) Widgets.Label(side, blind ? "PhobosCarriedRadar_NothingStandby".Translate() : "PhobosCarriedRadar_Nothing".Translate());
        }
        else
        {
            Rect view = new(0f, 0f, side.width - 16f, (picture.Contacts.Count + picture.Lost.Count) * RowHeight);
            Widgets.BeginScrollView(side, ref listScroll, view);
            float y = 0f;
            foreach (RadarContact contact in picture.Contacts.OrderBy(static c => c.RangeMetres))
            {
                Rect row = new(0f, y, view.width, RowHeight);
                GUI.color = RadarSymbols.ColourOf(contact.Identity);
                string line = contact.Title + ", " + RadioUnits.Distance(contact.RangeMetres) + ", " + RadioUnits.Distance(contact.HeightMetres);
                if (contact.Motion is { } motion)
                    line += ", " + "PhobosCarriedRadar_Moving".Translate(motion.Kmh.ToString("0").Named("SPEED"), RadarWarning.CompassOf(motion.Heading).Named("HEADING")).Resolve();
                if (contact.Found == ContactSense.Heat) line += ", " + "PhobosCarriedRadar_ByHeat".Translate().Resolve();
                if (contact.Found == ContactSense.Link && contact.By is { } teller) line += ", " + "PhobosCarriedRadar_ByLink".Translate(teller.Named("VEHICLE")).Resolve();
                Widgets.Label(row, line.Truncate(row.width));
                GUI.color = Color.white;
                Widgets.DrawHighlightIfMouseover(row);
                TooltipHandler.TipRegion(row, line + "\n\n" + "PhobosRadarMark_ScopeClickTip".Translate());
                if (Widgets.ButtonInvisible(row)) clicked = contact;
                y += RowHeight;
            }
            foreach (RadarContact contact in picture.Lost.OrderBy(static c => c.AgeTicks))
            {
                Rect row = new(0f, y, view.width, RowHeight);
                using (new TextBlock(KitColours.Quiet))
                    Widgets.Label(row, "PhobosCarriedRadar_Lost".Translate(contact.Title.Named("NAME"), RadioUnits.Distance(contact.RangeMetres).Named("RANGE"),
                        contact.AgeTicks.ToStringTicksToPeriod().Named("AGO")));
                Widgets.DrawHighlightIfMouseover(row);
                TooltipHandler.TipRegion(row, "PhobosCarriedRadar_LostTip".Translate());
                if (Widgets.ButtonInvisible(row)) clicked = contact;
                y += RowHeight;
            }
            Widgets.EndScrollView();
        }
        if (clicked != null) GoTo(clicked);
    }

    /// <summary>To the contact on the world map: a real object is selected, so its own buttons work; anything else, the camera goes to its tile.</summary>
    void GoTo(RadarContact contact)
    {
        Close();
        if (contact.Key is WorldObject { Destroyed: false } thing) CameraJumper.TryJumpAndSelect(new GlobalTargetInfo(thing));
        else if (contact.Tile.Valid) CameraJumper.TryJump(new GlobalTargetInfo(contact.Tile));
        if (Seen.Wants("radio.carried-radar-goto", vehicle)) Seen.Note("radio.carried-radar-goto", vehicle, contact.Title);
    }
}
