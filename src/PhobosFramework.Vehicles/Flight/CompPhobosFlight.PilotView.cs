using System.Collections.Generic;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The pilot's view all round (Framework 0.942.0; JS16 in docs/development/vehicle-f35b-signature-sensors.md): while <see cref="PilotView"/> says it is shown,
/// open ground round her loses the game's own fog, by day, in the dark and under cloud. Nothing under a roof, or under smoke, is shown.
/// <para>Cost: a look every <see cref="ViewEveryTicks"/> ticks while she is in the air and has moved, one read of the fog for each of some 6,000 cells;
/// circling or flying, that is two looks a second, and hanging in one place one every four seconds.</para>
/// </summary>
public partial class CompPhobosFlight
{
    const int ViewEveryTicks = 30, ViewStillTicks = 240;

    // Not saved: only spares a look at the same ground.
    IntVec3 viewedFrom = IntVec3.Invalid;
    int viewedAt;

    void ViewStep(int now)
    {
        // Half a step away from the camera's look, so the two never fall in one tick.
        if ((now + Vehicle.thingIDNumber + CameraEveryTicks / 2) % ViewEveryTicks != 0 || Vehicle.Faction is not { IsPlayer: true }) return;
        IntVec3 at = GunLineLanding.CellAt(x, z);
        if (at == viewedFrom && now - viewedAt < ViewStillTicks) return;
        (viewedFrom, viewedAt) = (at, now);
        Map map = Vehicle.Map;
        double reach = at.InBounds(map) ? PilotView.ReachCells(Vehicle) : 0;
        if (reach <= 0) return;
        FogGrid fog = map.fogGrid;
        int shown = 0;
        foreach (IntVec3 cell in GenRadial.RadialCellsAround(at, (float)reach, useCenter: true))
        {
            if (!cell.InBounds(map) || !fog.IsFogged(cell) || cell.Roofed(map) || StrikeSight.Smoky(map, cell)) continue;
            fog.Unfog(cell);
            shown++;
        }
        if (shown == 0) return;
        string light = PilotView.Dark(map) ? "dark" : "light";
        if (Seen.Wants("aircraft.pilot-view-revealed", Vehicle, light))
            Seen.Note("aircraft.pilot-view-revealed", Vehicle, map.weatherManager.curWeather.defName, light,
                new[] { new KeyValuePair<string, double>("cells", shown), new KeyValuePair<string, double>("reach", reach) });
    }
}
