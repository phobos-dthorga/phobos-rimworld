using System.Collections.Generic;
using Phobos.Framework.Machines;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>A transmitter whose sending warms it (Radio 0.559.0; <see cref="CompSendingHeat"/>): the heavy amplifier, the jammers, the ELF and VLF stations.</summary>
public interface ISendingHeat
{
    /// <summary>What it sends now as a share of its own full power, as its heat counts it: 0 while silent; above 1 with more power than it was built for.</summary>
    float SentShare { get; }

    /// <summary>It has come down to its lower power, or back to full: whatever is worked out from its power is worked out again.</summary>
    void SendingPowerChanged();
}

/// <summary>
/// The stage of a transmitter's temperature in which it is too hot to send at full power (Radio 0.559.0; docs/development/machine-systems.md, slice ms-s8.4).
/// It sends at <see cref="powerShare"/> from then until its temperature is below <see cref="backBelow"/>. Read by <see cref="CompSendingHeat"/>. With figures
/// only, it stands down.
/// </summary>
public class Effect_LowerSending : MachineEffect
{
    /// <summary>The share of its full power it sends at while hot [A: a quarter, 6 dB down].</summary>
    public float powerShare = 0.25f;
    /// <summary>It sends at full power again below this, in °C: well under the stage's own start, so it does not flicker.</summary>
    public float backBelow = 75f;
}

/// <summary>What a transmitter sends now, as a share of its full power, as sampled at the last look: what warms it.</summary>
public class Input_SendingPower : MachineInput
{
    protected override float Raw(MachineContext context) => context is BuildingContext building ? building.Comp.parent.GetComp<CompSendingHeat>()?.Sent ?? 0f : 0f;
}

/// <summary>Put after the building's machine comp, whose system says how it warms and cools and where it is too hot.</summary>
public class CompProperties_SendingHeat : CompProperties
{
    public CompProperties_SendingHeat() => compClass = typeof(CompSendingHeat);

    /// <summary>The reading with an <see cref="Effect_LowerSending"/> among a machine's systems, its stage and the effect; null without one.</summary>
    internal static (QuantitySpec Reading, StageSpec Stage, Effect_LowerSending Effect)? Find(CompProperties_PhobosMachine? machine)
    {
        if (machine == null) return null;
        foreach (PhobosBuildingSystemDef system in machine.systems)
            foreach (QuantitySpec reading in system.quantities)
                foreach (StageSpec stage in reading.stages)
                    foreach (MachineEffect effect in stage.effects)
                        if (effect is Effect_LowerSending lower) return (reading, stage, lower);
        return null;
    }

    public override IEnumerable<string> ConfigErrors(ThingDef parentDef)
    {
        foreach (string error in base.ConfigErrors(parentDef)) yield return error;
        if (Find(parentDef.GetCompProperties<CompProperties_PhobosMachine>()) is not var (_, stage, lower))
        {
            yield return "a transmitter's heat needs a machine comp with a system that has a stage with Effect_LowerSending";
            yield break;
        }
        if (lower.powerShare <= 0f || lower.powerShare > 1f) yield return "Effect_LowerSending's powerShare runs from above 0 to 1";
        if (lower.backBelow > stage.from) yield return "Effect_LowerSending's backBelow must not be above its stage's start";
    }
}

/// <summary>
/// The heat of a big transmitter (Radio 0.559.0; docs/development/machine-systems.md, slice ms-s8.4; the owner's card ms-radio-heat, 27 Dec 2026: "Only the big
/// ones"). Its temperature is a reading of the shared machine model, warmed by the power it sends and cooled by the air round it; this comp asks one question of
/// it, whether it is too hot to send at full power, and holds the answer until it has cooled well below (<see cref="CutOutRule"/>), as a line transformer's
/// cut-out does. It never switches anything off.
/// <para>Cost: at its rare tick a dictionary look, two comparisons and its transmitter's own figure. Its transmitter's links are worked out again only when it
/// comes down to its lower power or back, never as it warms.</para>
/// </summary>
public class CompSendingHeat : ThingComp
{
    /// <summary>The least change in what it sends that counts: below it the machine's rest is left alone.</summary>
    const float LeastChange = 0.001f;

    /// <summary>Too hot at the last look, and not yet cool again (saved).</summary>
    bool hot;
    /// <summary>What it has been sending since the last look; not saved: nought until the first look after a load or being set down, so time packed away never heats it.</summary>
    float sent;

    // Caches of its own building's comps and Def, found at spawn, not saved.
    CompPhobosMachine? machine;
    ISendingHeat? transmitter;
    string reading = "";
    float hotFrom;
    Effect_LowerSending? lower;

    /// <summary>Whether it is too hot to send at full power.</summary>
    public bool Hot => hot;

    /// <summary>The share of its full power it may send at now: 1 unless it is too hot.</summary>
    public float PowerShare => hot && lower != null ? lower.powerShare : 1f;

    /// <summary>What it has been sending since the last look, as a share of its full power (<see cref="Input_SendingPower"/>).</summary>
    public float Sent => sent;

    /// <summary>Its temperature in °C, or null without its machine.</summary>
    public float? Degrees => machine != null && machine.TryGetQuantity(reading, out float degrees) ? degrees : null;

    /// <summary>How hot it is, from 0 (as the air round it) to 1 (too hot to send at full power).</summary>
    public float Share => Degrees is { } degrees && machine!.Ambient < hotFrom ? Mathf.Clamp01((degrees - machine.Ambient) / (hotFrom - machine.Ambient)) : hot ? 1f : 0f;

    /// <summary>The power share of a building's transmitter: 1 for one with no heat of its own.</summary>
    public static float PowerShareOf(CompSendingHeat? heat) => heat?.PowerShare ?? 1f;

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        Settle();
    }

    void Settle()
    {
        if (lower != null) return;
        machine = parent.GetComp<CompPhobosMachine>();
        foreach (ThingComp comp in parent.AllComps)
            if (comp is ISendingHeat found) transmitter = found;
        if (CompProperties_SendingHeat.Find(machine?.Props) is not var (quantity, stage, effect)) return;
        (reading, hotFrom, lower) = (quantity.name, (float)stage.from, effect);
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        base.PostDeSpawn(map, mode);
        sent = 0f;
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref hot, "PhobosSendingHeat_Hot");
    }

    /// <summary>A transmitter that kept a heat of its own before this comp did (a jammer from before Radio 0.559.0) hands it over once: a share of its limit, and whether it was resting.</summary>
    internal void TakeOver(float share, bool wasResting)
    {
        Settle();
        if (machine == null || lower == null) return;
        machine.SetQuantity(reading, Mathf.Lerp(Mathf.Min(machine.Ambient, hotFrom), hotFrom, share));
        hot = wasResting;
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        if (!parent.Spawned || machine == null || transmitter == null || lower == null || !machine.TryGetQuantity(reading, out float degrees)) return;
        bool now = !machine.FiguresOnly && CutOutRule.CutOff(hot, degrees >= hotFrom, degrees, lower.backBelow);
        if (now != hot)
        {
            hot = now;
            transmitter.SendingPowerChanged();
            string which = machine.Props.costKind + (hot ? " hot" : " back");
            if (Seen.Wants("radio.sending-heat", parent, which))
                Seen.Note("radio.sending-heat", parent, parent.LabelShort + ", " + degrees.ToString("0") + " C", which,
                    new[] { new KeyValuePair<string, double>("degrees", degrees), new KeyValuePair<string, double>("powerShare", PowerShare) });
        }
        float share = Mathf.Max(0f, transmitter.SentShare);
        if (Mathf.Abs(share - sent) < LeastChange) return;
        // The time up to now goes by what it sent until now, even where its machine rested through the last looks.
        machine.UpdateNow();
        sent = share;
        machine.Wake();
    }

    /// <summary>What it says while it is held to its lower power; null otherwise.</summary>
    public string? Line() => hot && lower != null
        ? "PhobosSendingHeat_Low".Translate(lower.powerShare.ToStringPercent().Named("SHARE"), lower.backBelow.ToStringTemperature("F0").Named("DEGREES")).Resolve()
        : null;

    public override string CompInspectStringExtra() => Line() ?? string.Empty;
}
