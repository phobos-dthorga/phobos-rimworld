using System;
using System.Collections.Generic;
using Phobos.Framework.Rules;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// Crossing another faction's land (the passage treaty; docs/development/territories.md, PA1 to PA12; the owner's card passage-treaty, "Build it
/// now"): a caravan, convoy or boat of the colony's on land or coastal water another faction holds (<see cref="Territory"/>), with no passage from
/// it, takes each step a share longer and waits at the border each time it enters (<see cref="CrossingRule"/>). A passage treaty or an alliance
/// with the holder lifts both (<see cref="TreatyBinds.Passage"/>), and so does land a part says is free to the colony (Signals and Society: its
/// client states'). The cost is put on the step itself, through way-finding's patches, so the game's arrival estimates count it too.
/// <para>Only the colony's travellers pay [A]: treaties are the colony's alone so far (slice 7's card 2), so no other faction's caravan has one to
/// show. Aircraft fly over it: the game's flights take no steps.</para>
/// <para>Cost: each step, one array read for the land's holder; on another's land, one dictionary read for whether it grants passage, worked out
/// again only when a treaty is signed or ends, or once a game hour. No allocation.</para>
/// </summary>
public static class Crossing
{
    static readonly List<Func<Faction, bool>> freeLands = new();

    // Whether each holder grants the colony passage, by its load ID: a cache, never saved, emptied when a treaty is signed or ends, each game hour
    // (a client state founded or lost), and in each new game.
    static readonly Dictionary<int, bool> grants = new();
    // Held weakly, as the territory's baked world is (the fault-read of 16 Dec 2026, D5): a strong one would keep the last game in memory.
    static readonly System.WeakReference<GameComponent_PhobosWars?> grantsStore = new(null);
    static int grantsPacts = -1, grantsHour = -1;

    /// <summary>Whether crossing costs anything: territory is on, and so is the setting "Crossing others' land is slower".</summary>
    public static bool On => FrameworkMod.Settings.crossingSlowed && Territory.On;

    /// <summary>
    /// Adds a test that a faction's land is free for the colony to cross without a treaty (Signals and Society: a client state of the colony's).
    /// Asked at most once a game hour for each holder. Added once, at start-up.
    /// </summary>
    public static void AddFreeLand(Func<Faction, bool> free)
    {
        if (free != null && !freeLands.Contains(free)) freeLands.Add(free);
    }

    /// <summary>Whether a faction grants the colony passage over its land: a treaty binding passage, or land a part says is free.</summary>
    public static bool Grants(Faction faction)
    {
        if (faction.IsPlayer) return true;
        if (GameComponent_PhobosWars.Current?.Binds(faction, TreatyBinds.Passage) == true) return true;
        foreach (Func<Faction, bool> free in freeLands)
        {
            try
            {
                if (free(faction)) return true;
            }
            catch (Exception e)
            {
                FrameworkMod.Logger.Warn("A free-land test failed for " + faction.Name + ": " + e.Message);
            }
        }
        return false;
    }

    static bool GrantsHolder(int holder)
    {
        if (Territory.FactionOfHolder(holder) is not { } faction) return true;
        if (!UnityData.IsInMainThread) return Grants(faction);
        GameComponent_PhobosWars? store = GameComponent_PhobosWars.Current;
        int pacts = store?.PactsVersion ?? -1, hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
        if (!grantsStore.TryGetTarget(out GameComponent_PhobosWars? kept) || kept != store || grantsPacts != pacts || grantsHour != hour)
        {
            grants.Clear();
            grantsStore.SetTarget(store);
            grantsPacts = pacts;
            grantsHour = hour;
        }
        if (!grants.TryGetValue(holder, out bool granted)) grants[holder] = granted = Grants(faction);
        return granted;
    }

    /// <summary>What the land a step ends on is to a traveller of this faction, and its holder's load ID (or <see cref="TerritoryMap.Nobody"/>).</summary>
    static CrossingRule.Land LandFor(Faction? traveller, PlanetTile end, out int holder)
    {
        holder = TerritoryMap.Nobody;
        if (traveller is not { IsPlayer: true } || !On) return CrossingRule.Land.Free;
        holder = Territory.HolderIdAt(end);
        return holder < 0 ? CrossingRule.Land.Free : CrossingRule.Of(traveller.loadID, holder, GrantsHolder(holder));
    }

    /// <summary>A step's ticks with the crossing put on; the same ticks off charged land, for anyone but the colony, or with the setting off.</summary>
    public static int Ticks(int ticks, Faction? traveller, PlanetTile start, PlanetTile end)
    {
        if (ticks <= 0 || LandFor(traveller, end, out int holder) != CrossingRule.Land.Charged) return ticks;
        TerritoryFigures f = Territory.F;
        bool entering = CrossingRule.Entering(start.Valid ? Territory.HolderIdAt(start) : TerritoryMap.Nobody, holder);
        return CrossingRule.Ticks(ticks, CrossingRule.Land.Charged, entering, f.crossingSlower, (int)Math.Round(f.borderWaitHours * GenDate.TicksPerHour));
    }

    /// <summary>The inspect line for a moving caravan or convoy of the colony's on land that charges its crossing; null elsewhere.</summary>
    public static string? InspectLine(Caravan caravan, PlanetTile next)
    {
        if (!next.Valid || LandFor(caravan.Faction, next, out int holder) != CrossingRule.Land.Charged || Territory.FactionOfHolder(holder) is not { } faction) return null;
        TerritoryFigures f = Territory.F;
        bool entering = CrossingRule.Entering(Territory.HolderIdAt(caravan.Tile), holder);
        return (entering ? "PhobosFramework_CrossingBorderLine" : "PhobosFramework_CrossingLine").Translate(faction.Name.Named("FACTION"),
            f.crossingSlower.ToStringPercent().Named("SHARE"), f.borderWaitHours.ToString("0.#").Named("HOURS")).Resolve();
    }
}
