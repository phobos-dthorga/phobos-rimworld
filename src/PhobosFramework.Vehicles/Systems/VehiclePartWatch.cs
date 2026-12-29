using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Phobos.Framework;
using Phobos.Framework.Debug;
using Phobos.Framework.Defs;
using Phobos.Framework.Items;
using Phobos.Framework.Rules;
using Phobos.Framework.Sounds;
using Phobos.Framework.Vehicles.Rules;
using RimWorld;
using RimWorld.Planet;
using SmashTools;
using UnityEngine;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The part-health memory: the health each bound part had when the systems last looked, so a hit counts only what it took, and the
/// part-hit rules that loss sets off. Split out of <see cref="CompPhobosVehicleSystems"/> by concern (Framework 0.804.1, the owner's
/// card rv-systems-file); the comp holds one and forwards what other code reads.
/// </summary>
internal sealed class VehiclePartWatch
{
    readonly CompPhobosVehicleSystems comp;

    internal VehiclePartWatch(CompPhobosVehicleSystems comp) => this.comp = comp;

    /// <summary>The health of each bound part when the systems last looked, by part key; derived, never saved.</summary>
    readonly Dictionary<string, float> lastPartHealth = new();

    /// <summary>
    /// Called by the reactor when a bound part is hit, and by each update for every bound part: the health the part has lost since
    /// the systems last saw it is what the part-hit rules count (a holed radiator loses coolant for the hole, not for the shot).
    /// A rise (a repair) only resets the memory; wear and breakdowns the systems cause store the health themselves, so they never count.
    /// </summary>
    public void Notify_PartSeen(string role, VehicleComponent part, DamageDef? damage = null, ThingDef? weapon = null)
    {
        using PhobosTiming.Scope timing = PhobosTiming.Measure("vehicle hit");
        if (!comp.Usable || part?.props?.key == null) return;
        string key = part.props.key;
        if (damage != null)
        {
            comp.recentDamage[key] = damage;
            comp.lastBlowExplosive = damage.isExplosive;
            comp.lastBlowTick = Phobos.Framework.GameNow.Ticks();
            // A blow may wreck it, and Vehicle Framework drops the cargo before the wreck: what it carries is read now, while it still holds it (G9).
            comp.CarriedGenerators.BeforeWreck();
        }
        float health = part.Health;
        if (!lastPartHealth.TryGetValue(key, out float last))
        {
            lastPartHealth[key] = health;
            return;
        }
        lastPartHealth[key] = health;
        float lost = last - health;
        if (lost < 0f)
        {
            // A repair: conditions that clear on repair go once the part is full again.
            comp.recentDamage.Remove(key);
            comp.FuelTanks.NoteRepair(part);
            if (comp.conditions != null && comp.conditions.Count > 0)
            {
                comp.conditions.OnHealthRose(part, last, health);
                comp.AfterConditionsChanged();
            }
            return;
        }
        if (lost == 0f) return;
        comp.recentDamage.TryGetValue(key, out DamageDef? kind);
        comp.recentDamage.Remove(key);
        Notify_PartHit(part, lost, kind, weapon);
    }

    /// <summary>Remembers a part's health after the systems changed it themselves, so the change is not counted as a hit.</summary>
    /// <summary>Keeps every part's health as it is now for the next load (Framework 0.200.0: a depot's weather wears parts off any map).</summary>
    public void RememberAllPartHealths()
    {
        if (comp.Vehicle?.statHandler == null) return;
        foreach (VehicleComponent part in comp.Vehicle.statHandler.components) RememberPartHealth(part);
    }

    internal void RememberPartHealth(VehicleComponent part)
    {
        if (part?.props?.key != null) lastPartHealth[part.props.key] = part.Health;
    }

    /// <summary>Looks at every bound part for health lost since the last look (a hit the reactor saw before the health was written).</summary>
    internal void SweepPartHealth()
    {
        foreach (KeyValuePair<string, List<string>> pair in comp.Props.roleKeys)
        {
            foreach (VehicleComponent part in comp.PartsOf(pair.Key)) Notify_PartSeen(pair.Key, part);
        }
        comp.fittings?.Sweep();
    }

    /// <summary>The part-health memory beside each part's health now, for the dev action.</summary>
    public string DebugPartMemory()
    {
        var text = new System.Text.StringBuilder();
        foreach (KeyValuePair<string, List<string>> pair in comp.Props.roleKeys)
        {
            foreach (VehicleComponent part in comp.PartsOf(pair.Key))
            {
                string key = part.props.key;
                text.Append(pair.Key).Append('/').Append(key).Append(": health ").Append(part.Health.ToString("0.#"))
                    .Append(", last seen ").Append(lastPartHealth.TryGetValue(key, out float last) ? last.ToString("0.#") : "never").Append('\n');
            }
        }
        return text.ToString();
    }

    /// <summary>
    /// Health a bound part lost to a hit, and the kind of damage when the reactor saw it: each part-hit rule of the role that the
    /// damage matches moves its quantity by that much, or gives the part its condition.
    /// </summary>
    void Notify_PartHit(VehicleComponent part, float healthLost, DamageDef? damage, ThingDef? weapon)
    {
        if (!comp.Usable || healthLost <= 0f) return;
        // Framework 0.929.0 (JW16): what hangs from that part takes its share.
        comp.Vehicle.GetComp<CompPhobosStores>()?.PartHit(part, healthLost);
        // The cause of a fire that catches soon after: its zone (Framework 0.241.0, FR10).
        FireFighting.NoteHit(comp, part);
        // Framework 0.977.0 (GP12, GP13): whether a holed fuel tank bursts, and whether its liner closed the hole.
        bool holeClosed = comp.FuelTanks.NoteHit(part, healthLost, damage, weapon);
        // Another faction's vehicle counts its hits but does not evolve (the light tier).
        if (comp.Tier == DetailTier.Full) comp.UpdateNow();
        else comp.EnsureStates();
        if (comp.states == null) return;
        bool conditionGiven = false;
        foreach (SystemState state in comp.states)
        {
            if (!comp.Enabled(state)) continue;
            foreach (PartHitRule rule in state.Def.onPartHit)
            {
                // Every role the part plays: the health lost is counted once, whichever role's reactor saw it first.
                if (!comp.PartPlays(part, rule.role) || !rule.Matches(damage) || !rule.AppliesTo(part) || (holeClosed && rule.unlessSealed)) continue;
                float amount = rule.Amount(healthLost, part.MaxHealth);
                if (!string.IsNullOrEmpty(rule.quantity)) comp.AddToQuantity(rule.quantity, amount);
                if (rule.condition != null)
                {
                    comp.Conditions.Add(rule.condition, part, rule.role, state.Def.defName, (float)FittingRule.FaultSeverity(System.Math.Max(0f, amount), comp.Fittings.FaultFactor(part.props.key)),
                        Phobos.Framework.Persistence.CauseNote.Hit(damage, comp.Vehicle.Tile));
                    conditionGiven = true;
                }
            }
        }
        if (conditionGiven) comp.AfterConditionsChanged();
        // Framework 0.360.0: a hit on an aircraft engine or its oil pump drains that engine's own sump.
        comp.EngineFeeds.NoteHit(part, healthLost);
        VehicleStory.Hit(comp);
    }
}
