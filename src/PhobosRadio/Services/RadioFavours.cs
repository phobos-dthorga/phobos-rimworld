using System.Collections.Generic;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Favours other factions owe the colony (Radio 0.159.0; docs/development/radio-help-and-favours.md, the owner's choice of 3 Dec 2026: "with the
/// free trader caravan please"). Helping a faction gives goodwill through <see cref="Thank"/>; what has no room under the game's limit of 100 is
/// remembered, and enough of it is a trader caravan for nothing, asked for by radio or of a visiting trader, or part of the price of something they send (0.204.0).
/// <para>Cost: nothing until a faction is helped or asked; a number a faction, saved.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class RadioFavours
{
    /// <summary>Radio 0.166.0: what other parts of D'thorga's mods earn (a contract met for a settlement) counts towards a favour too.</summary>
    static RadioFavours()
    {
        FactionThanks.Register(Thank);
        FactionThanks.RegisterGiveBack(Restore);
    }

    private static Dictionary<Faction, int> remembered = new();
    private static List<Faction>? keys;
    private static List<int>? values;

    public static void Clear() => remembered = new Dictionary<Faction, int>();

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref remembered, "PhobosRadioFavours", LookMode.Reference, LookMode.Value, ref keys, ref values);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        remembered ??= new Dictionary<Faction, int>();
        remembered.RemoveAll(pair => pair.Key == null);
    }

    /// <summary>The goodwill of ours this faction remembers, towards a favour.</summary>
    public static int Remembered(Faction faction) => remembered.TryGetValue(faction, out int held) ? held : 0;

    /// <summary>How many favours this faction owes.</summary>
    public static int Owed(Faction faction) => FavourRule.Owed(Remembered(faction));

    /// <summary>
    /// A faction is grateful for help: its goodwill rises as far as there is room, and the rest is remembered. The player is told when it is, as the
    /// game says nothing of goodwill that cannot rise.
    /// </summary>
    public static void Thank(Faction faction, int goodwill, HistoryEventDef reason)
    {
        if (!faction.CanChangeGoodwillFor(Faction.OfPlayer, goodwill)) return;
        int over = OverFor(faction, goodwill);
        // Radio 0.196.0 (ML29): now and then they write to say so; not about a letter, or there would be no end to it.
        if (reason != WorldDefOf.PhobosRadio_WorldMail && Rand.Chance(RadioRulesDef.Current.worldThanksChance)) WorldPost.Happened(WorldDefOf.PhobosRadio_TownThanks, null, faction, "");
        // Radio 0.166.0: with the game's letter when it makes them an ally, as its own trade requests have.
        faction.TryAffectGoodwillWith(Faction.OfPlayer, goodwill, canSendMessage: true, canSendHostilityLetter: true, reason: reason);
        if (over <= 0) return;
        int before = Remembered(faction);
        int now = FavourRule.Add(before, over);
        if (now == before) return;
        remembered[faction] = now;
        bool owesMore = FavourRule.Owed(now) > FavourRule.Owed(before);
        string text = (owesMore
            ? "PhobosRadioFavour_Owed".Translate(faction.Name.Named("FACTION"))
            : "PhobosRadioFavour_Towards".Translate(faction.Name.Named("FACTION"), (now % FavourRule.Worth).Named("HELD"), FavourRule.Worth.Named("WORTH"))).Resolve();
        Messages.Message(text, MessageTypeDefOf.PositiveEvent, historical: false);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        string variant = owesMore ? "owed" : "towards";
        if (Seen.Wants("radio.favour", null, variant)) Seen.Note("radio.favour", null, faction.Name + ", " + now, variant);
    }

    /// <summary>What a favour paid for never came (Radio 0.204.0): that much is remembered again.</summary>
    public static void Restore(Faction faction, int goodwill)
    {
        remembered[faction] = FavourRule.Add(Remembered(faction), goodwill);
        if (Seen.Wants("radio.favour", null, "restored")) Seen.Note("radio.favour", null, faction.Name + ", " + Remembered(faction), "restored");
    }

    /// <summary>Something is asked for as a favour, a trader caravan or a dispatch: one fewer is owed.</summary>
    public static void Spend(Faction faction)
    {
        int left = FavourRule.Spend(Remembered(faction));
        if (left > 0) remembered[faction] = left;
        else remembered.Remove(faction);
        if (Seen.Wants("radio.favour", null, "spent")) Seen.Note("radio.favour", null, faction.Name + ", " + left + " left", "spent");
    }

    /// <summary>What a request's letter adds when the goodwill it offers would not all fit: that the rest is a favour; or nothing.</summary>
    public static string LetterNote(Faction faction, int goodwill) => OverFor(faction, goodwill) <= 0 ? ""
        : "\n\n" + "PhobosRadioFavour_LetterNote".Translate(faction.Name.Named("FACTION"), FavourRule.Worth.Named("WORTH")).Resolve();

    internal static int OverFor(Faction faction, int goodwill) =>
        FavourRule.Over(faction.BaseGoodwillWith(Faction.OfPlayer), faction.CalculateAdjustedGoodwillChange(Faction.OfPlayer, goodwill));
}
