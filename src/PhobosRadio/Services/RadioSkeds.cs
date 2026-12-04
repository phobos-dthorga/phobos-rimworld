using System.Collections.Generic;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A regular call agreed with a faction (Radio 0.138.0): with whom, from which colony, when next, and how it has gone. Saved.</summary>
public sealed class RadioSked : IExposable
{
    public Faction? faction;
    public Map? map;
    /// <summary>When the next call is due, in game ticks: the hour it was agreed at.</summary>
    public int due;
    /// <summary>How many hours past the due one have been tried with no band open.</summary>
    public int tried;
    public int kept;
    /// <summary>Calls in a row nobody was listening for.</summary>
    public int missed;

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "faction");
        Scribe_References.Look(ref map, "map");
        Scribe_Values.Look(ref due, "due");
        Scribe_Values.Look(ref tried, "tried");
        Scribe_Values.Look(ref kept, "kept");
        Scribe_Values.Look(ref missed, "missed");
    }
}

/// <summary>
/// Regular calls (Radio 0.138.0; docs/development/radio-hf-planet.md, HP2, the owner's card of 2 Dec 2026, "Scheduled calls"): on a call to a
/// faction the colony agrees to talk again every few days at that hour. When it comes, whoever is listening takes it by themselves, if a band
/// is open to them then; a band shut at the hour is tried for a few hours more, and is nobody's fault. A call kept earns a little goodwill, up
/// to the check-in's cap; several in a row with nobody listening and they stop calling.
/// <para>Cost: once a game hour, one comparison for each agreed call (a handful at most); for one that is due, one reach look (kept) and the
/// listening look.</para>
/// </summary>
public static class RadioSkeds
{
    static List<RadioSked> skeds = new();

    public static IReadOnlyList<RadioSked> All => skeds;

    public static void Clear() => skeds = new List<RadioSked>();

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref skeds, "PhobosRadio_Skeds", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        skeds ??= new List<RadioSked>();
        skeds.RemoveAll(sked => sked?.faction == null || sked.map == null);
    }

    /// <summary>The regular call agreed with this faction, or null.</summary>
    public static RadioSked? With(Faction faction)
    {
        foreach (RadioSked sked in skeds) if (sked.faction == faction) return sked;
        return null;
    }

    /// <summary>The hour of the colony's day a call is due at.</summary>
    public static int HourOf(RadioSked sked) => sked.map == null ? 0
        : GenDate.HourOfDay(sked.due - Find.TickManager.TicksGame + Find.TickManager.TicksAbs, Find.WorldGrid.LongLatOf(sked.map.Tile).x);

    /// <summary>Agrees a regular call at this hour, from this colony. Returns what they say back.</summary>
    public static string Agree(Pawn caller, Map map, Faction faction, FactionDoctorLink link)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        var sked = new RadioSked { faction = faction, map = map, due = Find.TickManager.TicksGame + Mathf.RoundToInt(rules.skedEveryDays * GenDate.TicksPerDay) };
        skeds.RemoveAll(old => old.faction == faction);
        skeds.Add(sked);
        RadioDiplomacy.Called(caller, faction, link, "sked");
        if (Seen.Wants("radio.sked", caller, "agreed")) Seen.Note("radio.sked", caller, faction.Name + " at " + HourOf(sked) + " h", "agreed");
        return "PhobosRadioSked_Agreed".Translate(faction.Name.Named("FACTION"), rules.skedEveryDays.ToString("0.#").Named("DAYS"), HourOf(sked).Named("HOUR"),
            rules.skedGoodwill.Named("GOODWILL")).Resolve();
    }

    /// <summary>Ends the regular call with a faction, by our own word: no goodwill is lost.</summary>
    public static string Stop(Faction faction)
    {
        skeds.RemoveAll(sked => sked.faction == faction);
        return "PhobosRadioSked_Stopped".Translate(faction.Name.Named("FACTION")).Resolve();
    }

    /// <summary>Once a game hour: every call that is due.</summary>
    public static void Hourly()
    {
        int now = Find.TickManager.TicksGame;
        for (int i = skeds.Count - 1; i >= 0; i--)
        {
            // Due within this hour: it was agreed part-way through one, and this runs on the hour.
            if (skeds[i].due + skeds[i].tried * GenDate.TicksPerHour > now + GenDate.TicksPerHour / 2) continue;
            Take(skeds[i]);
        }
    }

    /// <summary>Takes a call that is due, or finds why not: for the hour, and for testing.</summary>
    public static void Take(RadioSked sked)
    {
        if (sked.faction is not { } faction || sked.map is not { } map || !Find.Maps.Contains(map) || !FactionDoctors.Talks(faction))
        {
            skeds.Remove(sked);
            return;
        }
        RadioRulesDef rules = RadioRulesDef.Current;
        // Who would take it first, as a practised one may work it by Morse; then whether anything carries it now.
        if (RadioDiplomacy.RequestReach(map, faction, RadioWatch.Reaches(map)) is not { } link)
        {
            if (++sked.tried <= rules.skedTryHours) return;
            RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioSked_Shut".Translate(faction.Name.Named("FACTION")).Resolve());
            if (Seen.Wants("radio.sked", null, "shut")) Seen.Note("radio.sked", null, faction.Name, "shut");
            Next(sked, rules);
            return;
        }
        if (RadioWatch.Hear(map, faction.Name, "PhobosRadioSked_What".Translate().Resolve(), "sked") is not { } listener)
        {
            Miss(sked, faction, rules);
            return;
        }
        int gain = Mathf.Min(rules.skedGoodwill, Mathf.Max(0, rules.radioCheckInGoodwillCap - faction.PlayerGoodwill));
        if (gain > 0)
            Faction.OfPlayer.TryAffectGoodwillWith(faction, gain, canSendMessage: false, canSendHostilityLetter: false, RadioDiplomacyDefOf.PhobosRadio_CheckedInByRadio);
        // Where the station answered by itself, whoever it leaves word for learns nothing in their sleep (Radio 0.194.0).
        if (listener.Awake()) listener.skills?.Learn(SkillDefOf.Social, rules.radioCheckInSocialXp);
        sked.kept++;
        sked.missed = 0;
        RadioCallSetup.Answer(listener, link, rules.callBeamTicks);
        RadioDiplomacy.Called(listener, faction, link, "sked");
        Messages.Message("PhobosRadioSked_Kept".Translate(listener.LabelShort.Named("LISTENER"), faction.Name.Named("FACTION"), gain.Named("GOODWILL")).Resolve(),
            new LookTargets(listener), MessageTypeDefOf.SilentInput, historical: false);
        if (Seen.Wants("radio.sked", listener, "kept")) Seen.Note("radio.sked", listener, faction.Name + " on " + link.Band?.label, "kept");
        Next(sked, rules);
    }

    static void Miss(RadioSked sked, Faction faction, RadioRulesDef rules)
    {
        sked.missed++;
        if (Seen.Wants("radio.sked", null, "missed")) Seen.Note("radio.sked", null, faction.Name, "missed");
        if (sked.missed < rules.skedMissesToEnd)
        {
            Next(sked, rules);
            return;
        }
        skeds.Remove(sked);
        string text = "PhobosRadioSked_Ended".Translate(faction.Name.Named("FACTION"), sked.missed.Named("COUNT")).Resolve();
        Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
    }

    /// <summary>The next one is the same hour some days on, counted from the hour agreed, never from a late try.</summary>
    static void Next(RadioSked sked, RadioRulesDef rules)
    {
        sked.tried = 0;
        int step = Mathf.Max(GenDate.TicksPerDay, Mathf.RoundToInt(rules.skedEveryDays * GenDate.TicksPerDay));
        do sked.due += step;
        while (sked.due <= Find.TickManager.TicksGame);
    }
}
