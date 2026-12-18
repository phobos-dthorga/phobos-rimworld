using System.Collections.Generic;
using Phobos.Framework.Sounds;
using Phobos.VehicleSystems;
using Verse;
using Verse.Sound;

namespace Phobos.Framework.Machines;

/// <summary>
/// A building machine's sounds and visible signs (Framework 0.784.0; docs/development/machine-systems.md, the finishing plan's step 1): it
/// answers <see cref="IMachineSignals"/> as a vehicle does, so a stage's <see cref="Effect_Sound"/>, <see cref="Effect_SoundLoop"/> and
/// <see cref="Effect_Fleck"/> play and show on a building too. Presentation only, and nothing of it is saved.
/// </summary>
public partial class CompPhobosMachine : IMachineSignals, IMachineDrive
{
    /// <summary>After a building spawns or a save loads its stages are entered again (they are not saved), so one-shot sounds wait this long,
    /// or a save with a burst hose would replay the burst. Loops resume at once. The vehicles' figure.</summary>
    const int QuietAfterSpawnTicks = 600;

    int quietUntil; // not saved: set again at every spawn, so a loaded machine is quiet for its first moments as a new one is
    Dictionary<object, SustainedSound>? loops; // not saved: the sounds playing now, started again by the next look

    /// <summary>Called as it spawns: one-shots wait a moment while its stages are entered again.</summary>
    void SettleSignals() => quietUntil = Find.TickManager.TicksGame + QuietAfterSpawnTicks;

    /// <summary>Called as it leaves the map: every loop of its ends.</summary>
    void EndSignals()
    {
        if (loops == null) return;
        foreach (SustainedSound loop in loops.Values) loop.End();
    }

    /// <summary>A building has one take of each sound.</summary>
    SoundDef? IMachineSignals.SoundFor(SoundDef? sound, SoundDef? petrol) => sound ?? petrol;

    /// <summary>Its drive runs while it is switched on, has its power, and no stage or shedding has stopped it.</summary>
    public bool DriveRunning => Running && !Stopped;

    /// <summary>The share of the last look it was worked at (Framework 0.784.0): a dock gate pumping, a chipper chipping.</summary>
    float IMachineDrive.WorkShare => workedShare;

    void IMachineSignals.PlayOnce(SoundDef? sound)
    {
        if (sound == null || !parent.Spawned || Find.TickManager.TicksGame < quietUntil) return;
        sound.PlayOneShot(new TargetInfo(parent.Position, parent.Map));
    }

    void IMachineSignals.Loop(object key, SoundDef? sound, bool on)
    {
        loops ??= new Dictionary<object, SustainedSound>();
        if (!loops.TryGetValue(key, out SustainedSound? loop)) loops[key] = loop = new SustainedSound();
        loop.Set(sound, on, parent);
    }

    void IMachineSignals.BurstSign(FxSign sign, int count)
    {
        (float l, float w) = MachineFx.Half(parent);
        MachineFx.Burst(parent, MachineFx.Emission(sign, l, w, 0f), count);
    }

    void IMachineSignals.HoldSign(object key, FxSign sign, float perHour)
    {
        (float l, float w) = MachineFx.Half(parent);
        MachineFx.Hold(parent, key, MachineFx.Emission(sign, l, w, perHour));
    }
}
