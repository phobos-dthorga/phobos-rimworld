using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Phobos.Framework.Trade;

/// <summary>
/// Which kind of caravan a faction sends (Framework 0.689.0; the owner's card of 15 Dec 2026, "Weigh by commonality"): drawn from its
/// caravan kinds by each kind's commonality, as the game's own caravan arrivals draw them, so a call by radio, a road party or a town's
/// order meets each kind as often as the game does. Five radio paths drew evenly before, which would have brought our merchants (at half
/// the game's commonality) about twice as often. The one place this is chosen; config/code-guards.json holds it so.
/// </summary>
public static class CaravanKinds
{
    /// <summary>
    /// A kind this faction sends, among those <paramref name="also"/> allows, by commonality; evenly where every allowed kind's is 0;
    /// null where the faction sends none it allows.
    /// </summary>
    public static TraderKindDef? Pick(Faction? faction, Func<TraderKindDef, bool>? also = null)
    {
        List<TraderKindDef>? kinds = faction?.def?.caravanTraderKinds;
        if (kinds.NullOrEmpty()) return null;
        List<TraderKindDef> allowed = kinds!.Where(kind => kind != null && (also == null || also(kind))).ToList();
        if (allowed.Count == 0) return null;
        return allowed.TryRandomElementByWeight(static kind => kind.CalculatedCommonality, out TraderKindDef picked) ? picked : allowed.RandomElement();
    }
}
