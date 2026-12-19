using Phobos.Framework.Effects;
using Phobos.Medical.Rules;
using Phobos.Medical.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Medical.Comps;

/// <summary>A carbon monoxide and smoke alarm. Other mods can add alarms with this in XML.</summary>
public class CompProperties_PhobosGasAlarm : CompProperties
{
    /// <summary>Plays once when it starts to warn (owner, 11 Nov 2026: a soft tone); null for silence.</summary>
    public SoundDef? sound;

    public CompProperties_PhobosGasAlarm() => compClass = typeof(CompPhobosGasAlarm);
}

public class CompPhobosGasAlarm : ThingComp
{
    /// <summary>What it sounds for. Derived from the air, so never saved: after a load it warns again if the air is still bad.</summary>
    AlarmGases sounding;

    public CompProperties_PhobosGasAlarm Props => (CompProperties_PhobosGasAlarm)props;

    public override void CompTickRare()
    {
        base.CompTickRare();
        sounding = GasAlarmService.Sense(this, sounding);
        Strobe();
    }

    static readonly object StrobeKey = new();

    /// <summary>
    /// Its strobe (Medical 0.54.0, FX1 of docs/development/more-effects.md): it flashes while it sounds, twice a second, red for carbon monoxide
    /// and white for smoke (red when both), so a bad room is seen without the message. Looks only, renewed at each rare tick.
    /// </summary>
    void Strobe()
    {
        if (sounding == AlarmGases.None)
        {
            BuildingFx.DropLamp(parent, StrobeKey);
            return;
        }
        PhobosBuildingFxRulesDef fx = PhobosBuildingFxRulesDef.Rules;
        Color colour = (sounding & AlarmGases.CarbonMonoxide) != 0 ? fx.alarmCarbonMonoxide : fx.alarmSmoke;
        BuildingFx.Lamp(parent, StrobeKey, FxLamp.Flashing(colour, fx.alarmSize, fx.alarmPeriodTicks, fx.alarmLitShare));
        if (Seen.Wants("medical.alarm-strobe", parent)) Seen.Note("medical.alarm-strobe", parent, null, sounding.ToString());
    }

    public override string CompInspectStringExtra()
    {
        if (!GasAlarmService.Working(this))
        {
            CompPowerTrader? power = parent.TryGetComp<CompPowerTrader>();
            return (!FlickUtility.WantsToBeOn(parent) ? "PhobosMedical_AlarmSwitchedOff" : power != null && !power.PowerOn ? "PhobosMedical_StatusNoPower" : "PhobosMedical_AlarmSwitchedOff").Translate().Resolve();
        }
        return (sounding switch
        {
            AlarmGases.None => "PhobosMedical_AlarmQuiet",
            AlarmGases.CarbonMonoxide => "PhobosMedical_AlarmSoundingCarbonMonoxide",
            AlarmGases.Smoke => "PhobosMedical_AlarmSoundingSmoke",
            _ => "PhobosMedical_AlarmSoundingBoth",
        }).Translate().Resolve();
    }
}
