using System;
using RimWorld;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// A faction is grateful for help the player gave it (Framework 0.415.0; docs/development/radio-help-and-favours.md): goodwill, as the game gives it.
/// A mod that remembers what has no room under the game's limit of 100 (D'thorga Radio Framework's favours) keeps the thanks itself.
/// </summary>
public static class FactionThanks
{
    static Action<Faction, int, HistoryEventDef>? keeper;
    static Action<Faction, int>? restorer;

    /// <summary>From now on this gives the goodwill, and does with the rest what it likes.</summary>
    public static void Register(Action<Faction, int, HistoryEventDef> thanks) => keeper = thanks;

    /// <summary>From now on this remembers again what a favour had paid (Framework 0.453.0).</summary>
    public static void RegisterGiveBack(Action<Faction, int> giveBack) => restorer = giveBack;

    /// <summary>A favour of theirs paid this much for something that never came, so it is owed again; with nobody keeping favours, it is goodwill.</summary>
    public static void GiveBack(Faction faction, int goodwill)
    {
        if (goodwill <= 0) return;
        if (restorer != null) restorer(faction, goodwill);
        else faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: false, canSendHostilityLetter: false);
    }

    /// <summary>Raised for every thanks given (Framework 0.694.0): the trust ledger books the help (DS7).</summary>
    public static event Action<Faction, int>? Given;

    public static void Give(Faction faction, int goodwill, HistoryEventDef reason)
    {
        if (goodwill <= 0) return;
        Given?.Invoke(faction, goodwill);
        if (keeper != null) keeper(faction, goodwill, reason);
        else faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: true, canSendHostilityLetter: true, reason);
    }
}
