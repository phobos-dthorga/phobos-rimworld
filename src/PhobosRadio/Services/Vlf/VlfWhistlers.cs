using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.Sound;

namespace Phobos.Radio.Services;

/// <summary>
/// Lightning's whistlers on a VLF receiver (Radio 0.498.0; the owner's card vl-whistlers, 16 Dec 2026: "Both a sound at the receiver and a line in the
/// radio log"; docs/development/submarine-signals.md, VL12). A lightning stroke's VLF burst runs out along the Earth's magnetic field and back, its
/// high notes first, so a receiver hears a falling whistle [S]. They are heard best at night [S]. Here: while a thunderstorm is on any map the game
/// keeps (honest data: the weather it has; the real ones come from storms anywhere), each home or caravan of the colony's that listens on VLF, at night
/// where it is, hears them once a storm: a line in the radio log, and at a home the sound at its receiver, once the sound is picked and shipped
/// (<c>PhobosRadio_VlfWhistlers</c>; until then the line alone).
/// <para>Cost: once a game hour, one look at each map's weather; only during a storm, one look at the listeners.</para>
/// </summary>
public static class VlfWhistlers
{
    /// <summary>The places that heard this storm's whistlers: worked out again after a load, not saved (a load during a storm may hear them once more).</summary>
    static readonly HashSet<int> HeardThisStorm = new();
    static bool looked;
    static SoundDef? sound;

    /// <summary>The night hours at a place, when whistlers are heard best [A: 20:00 to 05:00 local].</summary>
    public static bool Night(int hour) => hour >= 20 || hour < 5;

    /// <summary>Once a game hour.</summary>
    public static void Hourly()
    {
        if (!Find.Maps.Any(Stormy))
        {
            HeardThisStorm.Clear();
            return;
        }
        foreach (VlfListener listener in VlfListeners.All())
        {
            if (!listener.Listening || HeardThisStorm.Contains(listener.Id) || !Night(GenLocalDate.HourOfDay(listener.Tile))) continue;
            HeardThisStorm.Add(listener.Id);
            RadioLog.Add(RadioLogKind.World, "PhobosVlf_LogWhistlers".Translate(listener.Label.Named("PLACE")).Resolve());
            if (listener.Map is { } map && Sound() is { } play && ReceiverAt(map) is { } receiver) play.PlayOneShot(new TargetInfo(receiver.Position, map));
            if (Seen.Wants("radio.vlf-whistlers", null, listener.Caravan != null ? "caravan" : "home"))
                Seen.Note("radio.vlf-whistlers", null, listener.Label, listener.Caravan != null ? "caravan" : "home");
        }
    }

    /// <summary>Whether a map's weather now makes lightning: its events include the game's flash or strike.</summary>
    static bool Stormy(Map map) => map.weatherManager.curWeather?.eventMakers?.Any(static maker =>
        maker.eventClass != null && (typeof(WeatherEvent_LightningFlash).IsAssignableFrom(maker.eventClass))) == true;

    static Thing? ReceiverAt(Map map) => RadioNet.For(map).Stations.FirstOrDefault(VlfListeners.Hears)?.parent;

    /// <summary>The whistlers' sound, once it is shipped; null until then.</summary>
    static SoundDef? Sound()
    {
        if (!looked)
        {
            looked = true;
            sound = DefDatabase<SoundDef>.GetNamedSilentFail("PhobosRadio_VlfWhistlers");
        }
        return sound;
    }
}
