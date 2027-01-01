using System.Collections.Generic;
using Phobos.Framework.Machines;
using Phobos.Framework.Sounds;
using Verse;

namespace Phobos.Radio;

/// <summary>A machine heard quietly while it runs (Radio 0.637.0; slice sfx-s2): switched on, with its power and the parts it needs.</summary>
public class CompProperties_PhobosRunningHum : CompProperties
{
    public SoundDef? sound;

    public CompProperties_PhobosRunningHum() => compClass = typeof(CompPhobosRunningHum);

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (sound is not { sustain: true }) yield return "a running hum needs a sound that is sustained";
        if (parentDef.tickerType != TickerType.Rare) yield return "a running hum is looked at on the rare tick";
    }
}

/// <summary>
/// Keeps the sound going while the machine model says its drive runs, so an empty or switched-off cabinet is silent, as its Machine tab says. Nothing saved.
/// <para>Cost: one reading every 250 ticks for each such machine.</para>
/// </summary>
public class CompPhobosRunningHum : ThingComp
{
    readonly SustainedSound hum = new();
    CompPhobosMachine? machine;

    public CompProperties_PhobosRunningHum Props => (CompProperties_PhobosRunningHum)props;

    public override void CompTickRare()
    {
        base.CompTickRare();
        // A rack packed in a crate goes on ticking, with no map to be heard on.
        if (!parent.Spawned) return;
        bool runs = (machine ??= parent.GetComp<CompPhobosMachine>()) is { DriveRunning: true, Shed: false };
        hum.Set(Props.sound, runs, parent);
        if (runs && hum.Playing && Seen.Wants("radio.running-hum", parent)) Seen.Note("radio.running-hum", parent, Props.sound!.defName);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        hum.End();
        base.PostDeSpawn(map, mode);
    }
}
