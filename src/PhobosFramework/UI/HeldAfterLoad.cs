using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Interface;

/// <summary>
/// The quiet hour after a load (Framework 0.585.0; the owner's choice by card, 10 Dec 2026, after a screenshot of nine of our messages
/// at once on loading a save). For the first in-game hour after a save loads (<see cref="HeldAfterLoadRule.SettleTicks"/>), a message
/// any of our mods posts unasked is held: kept in History under Messages as usual, but not shown. Once the hour has passed, one held
/// message is shown as it was; more are summed up in one line, which points to the Fleet tab when vehicles are among them.
///
/// <para>A prefix on the game's one message method that may skip the original. Recorded reason (AGENTS.md: a skipping prefix needs one):
/// the game offers no hook for holding messages, and our code posts them from over eight hundred places, which separate guards had
/// failed to cover one by one. It runs last, after every other mod's prefix, and stands aside if one of them has already skipped the
/// message; it touches only messages our own assemblies post, never another mod's, never a threat, and never anything a click asked for.
/// Outside the hour it returns at the first test.</para>
/// </summary>
[HarmonyPatch(typeof(Messages), nameof(Messages.Message), new[] { typeof(Message), typeof(bool) })]
[HarmonyPriority(Priority.Last)]
static class HeldAfterLoad
{
    /// <summary>Every assembly of ours starts so.</summary>
    const string OurAssemblies = "Phobos";
    /// <summary>The vehicle assemblies (PhobosFramework.Vehicles and its tie-ins), whose messages the Fleet tab answers.</summary>
    const string VehicleAssemblies = "PhobosFramework.Vehicles";

    static bool Prefix(Message msg, bool historical, bool __runOriginal)
    {
        if (!__runOriginal) return false;
        if (msg?.def == null || !GameComponent_PhobosHeldAfterLoad.Settling || HeldAfterLoadRule.Urgent(msg.def.defName)) return true;
        bool ours = MessageOrigin.PostedBy(OurAssemblies, typeof(HeldAfterLoad), out Assembly? caller, out bool askedFor);
        if (!HeldAfterLoadRule.Holds(settling: true, ours, askedFor, msg.def.defName)) return true;
        GameComponent_PhobosHeldAfterLoad.Hold(msg, historical, caller != null && MessageOrigin.NameStarts(caller, VehicleAssemblies));
        return false;
    }
}

/// <summary>
/// Keeps the hour's clock and what it held (Framework 0.585.0). Nothing is saved: the hour starts afresh at every load, and a new game
/// has none.
/// </summary>
public sealed class GameComponent_PhobosHeldAfterLoad : GameComponent
{
    /// <summary>The tick the hour ends; -1 when no hour is running (a new game, or the hour passed).</summary>
    static int settleUntil = -1;
    static readonly List<Message> held = new();
    static readonly HashSet<string> heldTexts = new();
    static int aboutVehicles;

    public GameComponent_PhobosHeldAfterLoad(Game game) { }

    /// <summary>Whether the hour after a load is running now.</summary>
    public static bool Settling => settleUntil >= 0 && Current.Game != null && Find.TickManager.TicksGame < settleUntil;

    public override void LoadedGame()
    {
        Clear();
        settleUntil = Find.TickManager.TicksGame + HeldAfterLoadRule.SettleTicks;
    }

    public override void StartedNewGame() => Clear();

    /// <summary>Holds one message: kept in History if it was meant to be, counted once by its words, and its places remembered.
    /// A passing word kept out of History (<paramref name="historical"/> false) is let go: there is nowhere to read it later.</summary>
    internal static void Hold(Message msg, bool historical, bool aboutVehicle)
    {
        if (!historical) return;
        Find.Archive?.Add(msg);
        if (!heldTexts.Add(msg.text)) return;
        held.Add(msg);
        if (aboutVehicle) aboutVehicles++;
    }

    public override void GameComponentTick()
    {
        if (settleUntil < 0 || Find.TickManager.TicksGame < settleUntil) return;
        settleUntil = -1;
        Release();
    }

    static void Release()
    {
        switch (HeldAfterLoadRule.After(held.Count))
        {
            case HeldRelease.AsItWas:
                // Already in History: shown now, with its clock started afresh so it does not fade the moment it appears.
                Message one = held[0];
                one.ResetTimer();
                Messages.Message(one, historical: false);
                break;
            case HeldRelease.Summary:
                var places = new List<GlobalTargetInfo>();
                foreach (Message msg in held)
                {
                    if (msg.lookTargets?.targets == null) continue;
                    foreach (GlobalTargetInfo target in msg.lookTargets.targets)
                    {
                        if (target.IsValid && !places.Contains(target)) places.Add(target);
                    }
                }
                string text = aboutVehicles > 0
                    ? "PhobosFramework_HeldAfterLoadVehicles".Translate(held.Count.Named("COUNT"), aboutVehicles.Named("VEHICLES")).Resolve()
                    : "PhobosFramework_HeldAfterLoad".Translate(held.Count.Named("COUNT")).Resolve();
                Messages.Message(new Message(text, MessageTypeDefOf.NeutralEvent, new LookTargets(places)), historical: false);
                break;
        }
        if (held.Count > 0 && Seen.Wants("framework.held-after-load"))
        {
            Seen.Note("framework.held-after-load", null, held.Count + " held, " + aboutVehicles + " about vehicles",
                aboutVehicles > 0 ? "vehicles" : "other", new[] { new KeyValuePair<string, double>("held", held.Count) });
        }
        Clear();
    }

    static void Clear()
    {
        settleUntil = -1;
        held.Clear();
        heldTexts.Clear();
        aboutVehicles = 0;
    }
}
