using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Towns that change hands (Radio 0.208.0; docs/development/living-region.md, LR30; the owner, 4 Dec 2026: "they should be able to change hands by default"). Nothing here hands a town over: that is
/// another mod's war, or the game's. We see that a town has another owner, and what that does on the air: the set and the people stay, new owners may take the best set home, and the voice the colony
/// knew is as open as before, careful, or gone. A careful one under the colony's enemies whispers at night.
/// <para>Seen by comparing a number once a day, not by a patch on the game's change of owner: a mod may lend a town to another owner for a moment while it makes the map.</para>
/// <para>Cost: once a day, one look at each town held here. Once an hour, one check of each for a careful voice.</para>
/// </summary>
public static class TownOwners
{
    /// <summary>Whether the places of the towns were looked at since the game was loaded.</summary>
    static bool placed;

    internal static void Clear() => (placed, holdersRead) = (false, false);

    static void Place(Dictionary<int, TownRadio> towns)
    {
        placed = true;
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (towns.TryGetValue(town.ID, out TownRadio? held)) (held.tile, held.name) = (town.Tile, town.Label);
    }

    internal static void Daily(Dictionary<int, TownRadio> towns)
    {
        var standing = new Dictionary<int, Settlement>();
        foreach (Settlement town in Find.WorldObjects.Settlements) standing[town.ID] = town;
        foreach (TownRadio gone in towns.Values.Where(held => !standing.ContainsKey(held.id)).ToList())
        {
            towns.Remove(gone.id);
            // Another mod may take a town away and put a new one in its place: it is the same town where it stands on the same ground by the same name.
            if (!gone.tile.Valid || standing.Values.FirstOrDefault(town => town.Tile == gone.tile && town.Label == gone.name) is not { Faction.IsPlayer: false } again) continue;
            gone.id = again.ID;
            towns[again.ID] = gone;
            RadioMod.Logger.Info(again.Label + " was put up anew in its old place: its radios and what is known of it are kept.");
        }
        Place(towns);
        // Radio 0.422.0 (WW2): a town's hands are its holder's, the occupier where another faction holds it. A save from before counted owners only, so the
        // first day takes each town's holder as it is, quietly, rather than telling of every town occupied long ago at once.
        bool quietly = !holdersRead;
        holdersRead = true;
        int adopted = 0;
        foreach (TownRadio held in towns.Values.ToList())
        {
            if (standing[held.id] is not { } town || TownHolders.Of(town) is not { } faction || faction.loadID == held.owner) continue;
            int before = held.owner;
            held.owner = faction.loadID;
            if (quietly && before >= 0)
            {
                adopted++;
                continue;
            }
            // Radio 0.367.0 (EC1): a change of owner is damage to the town's economy, whatever the setting on its radios.
            if (before >= 0) LivingEconomy.NewOwner(town);
            if (before >= 0 && TownHolders.Occupied(town) && Seen.Wants("radio.town-holder", null))
                Seen.Note("radio.town-holder", null, town.LabelCap + " held by " + faction.Name);
            if (before < 0 || faction.IsPlayer || !RadioMod.Settings.followTownOwners || TownKinds.Of(town) == null) continue;
            NewOwners(town, held, Find.FactionManager.AllFactions.FirstOrDefault(each => each.loadID == before), faction);
        }
        if (quietly && adopted > 0 && Seen.Wants("radio.town-holders-read", null))
            Seen.Note("radio.town-holders-read", null, adopted + " towns", values: new[] { new KeyValuePair<string, double>("towns", adopted) });
    }

    /// <summary>Whether the towns' hands were read as their holders' yet (Radio 0.422.0); saved with the towns' radios.</summary>
    internal static bool holdersRead;

    /// <summary>A town is another's now: <paramref name="now"/> holds it, as its new owner or as its occupier.</summary>
    internal static void NewOwners(Settlement town, TownRadio held, Faction? before, Faction now)
    {
        bool conquered = before == null || before.defeated || before.HostileTo(now);
        bool known = held.told || held.heard.Count > 0 || TownPast.FirstTalk(town) != null;
        // One that had its faction's whole set, as a main station or the Empire's towns do, keeps all that was in it.
        if (!held.given && (held.whole || !held.drawn) && before != null && SettlementRadios.KitOf(before.def) is { radio: { } set })
            (held.parts, held.whole, held.drawn, held.full) = (TownRadios.AmountsTo(set), false, true, true);
        // New owners who keep no radio find one there, with somebody who can work it.
        if (!SettlementRadios.KeepsRadio(now) && held.drawn && held.parts.Exists(static part => part.bands.Count > 0)) held.given = true;
        TownRadios.Changed(held);
        TownPast.Add(town, held, TownHappeningDefOf.PhobosRadio_PastPlayNewOwners, now.Name, told: known);
        TownYears.Note(held, TownDid.Owners, now.Name, known);
        var said = new List<string>
        {
            "PhobosRadioTown_NewOwners".Translate(town.LabelCap.Named("TOWN"), now.Name.Named("FACTION")).Resolve(),
        };
        if (SettlementRadios.Talks(town)) said.Add((now.HostileTo(Faction.OfPlayer) ? "PhobosRadioTown_NewOwnersHostile".Translate() : "PhobosRadioTown_NewOwnersTalk".Translate()).Resolve());
        if (conquered && TakeSet(town) is { } taken) said.Add(TownPast.Add(town, held, TownHappeningDefOf.PhobosRadio_PastPlaySetTaken, taken.defName, told: known).Words(town));
        // Only where somebody here had talked with them is there a voice to miss.
        if (TownPast.FirstTalk(town) != null)
            held.voice = new TownVoice
            {
                fate = TownChangeRule.Voice(conquered, Rand.Value), day = TownRadios.Today,
                name = held.voice is { fate: not TownVoiceFate.Gone } still ? still.name : TownPast.NameOf(before ?? now, TownKinds.SeedOf(town)),
            };
        if (known) TownRadios.Say(string.Join(" ", said), town, MessageTypeDefOf.NeutralEvent);
        string how = held.voice?.fate.ToString() ?? "no voice known";
        if (Seen.Wants("radio.town-owners", null, how)) Seen.Note("radio.town-owners", null, town.LabelCap + ", " + (before?.Name ?? "?") + " to " + now.Name, how);
    }

    /// <summary>By chance, conquerors take the dearest set home, and never the last one.</summary>
    static PhobosTownRadioPartDef? TakeSet(Settlement town)
    {
        if (!TownRadios.MayChange(town) || !Rand.Chance((float)TownChangeRule.TakesSetChance)) return null;
        TownRadio held = TownRadios.ToChange(town);
        List<PhobosTownRadioPartDef> sends = held.parts.Where(static part => part.bands.Count > 0).ToList();
        if (sends.Count < 2) return null;
        PhobosTownRadioPartDef best = sends.MaxBy(static part => part.price)!;
        held.parts = held.parts.Where(part => part != best).ToList();
        TownYears.Over(held, held.down.Where(each => each.part == best));
        TownYears.Note(held, TownDid.Taken, best.defName, held.told || held.heard.Count > 0);
        held.down.RemoveAll(each => each.part == best);
        held.heard.Remove(best);
        TownRadios.Changed(held);
        return best;
    }

    /// <summary>The first call with a town since it changed hands: who answers.</summary>
    internal static void Answered(Settlement? town, Pawn colonist)
    {
        if (town == null || TownRadios.HeldOf(town) is not { voice: { met: false } voice }) return;
        voice.met = true;
        NamedArgument who = voice.name.Named("NAME"), where = town.LabelCap.Named("TOWN"), caller = colonist.LabelShort.Named("COLONIST");
        TownRadios.Say((voice.fate switch
        {
            TownVoiceFate.Stays => "PhobosRadioTown_VoiceStays".Translate(caller, where, who),
            TownVoiceFate.Careful => "PhobosRadioTown_VoiceCareful".Translate(caller, where, who),
            _ => "PhobosRadioTown_VoiceGone".Translate(caller, where, who),
        }).Resolve(), town, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.town-voice", colonist, voice.fate.ToString())) Seen.Note("radio.town-voice", colonist, town.LabelCap, voice.fate.ToString());
    }

    /// <summary>Whether whoever is at a town's radio speaks freely now: a careful voice does only at night.</summary>
    internal static bool SpeaksFreely(Settlement town) => TownRadios.HeldOf(town) is not { voice.fate: TownVoiceFate.Careful } || Night(town);

    static bool Night(Settlement town) => GenLocalDate.HourOfDay(town.Tile) is >= 22 or < 4;

    /// <summary>Once an hour: at night, a careful voice under the colony's enemies may whisper to it.</summary>
    internal static void Hourly(Dictionary<int, TownRadio> towns)
    {
        if (!placed) Place(towns);
        foreach (TownRadio held in towns.Values)
        {
            if (held.voice is not { fate: TownVoiceFate.Careful } voice || TownRadios.Today - voice.day > TownChangeRule.WhisperDays) continue;
            if (Find.WorldObjects.Settlements.Find(each => each.ID == held.id) is not { } town || !town.Faction.HostileTo(Faction.OfPlayer) || !Night(town)) continue;
            // A quarter of the hours are night.
            if (!Rand.MTBEventOccurs(PhobosTownRadioRulesDef.Only.whisperDays / 4f, GenDate.TicksPerDay, GenDate.TicksPerHour)) continue;
            Whisper(town, voice);
            // One an hour is enough for anybody, and the towns held may have changed.
            return;
        }
    }

    /// <summary>They tell one true thing of the place, where a home hears them and somebody listens. False when nobody did.</summary>
    internal static bool Whisper(Settlement town, TownVoice voice)
    {
        if (SettlementRadios.EndOf(town) is not { } there || HomeHearing(there) is not { } listener) return false;
        TownRadios.Say("PhobosRadioTown_Whisper".Translate(listener.LabelShort.Named("LISTENER"), voice.name.Named("NAME"), town.LabelCap.Named("TOWN"), TownNews.Lines(town).RandomElement().Named("WHAT")).Resolve(),
            town, MessageTypeDefOf.NeutralEvent);
        if (Seen.Wants("radio.town-whisper", listener)) Seen.Note("radio.town-whisper", listener, town.LabelCap);
        return true;
    }

    /// <summary>Who at one of the colony's homes hears this end now, over a station that gets it well enough to follow; null when nobody does. Where it
    /// <paramref name="matters"/> and nobody is up, somebody is woken for it.</summary>
    internal static Pawn? HomeHearing(RelayNode there, bool matters = false)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        foreach (Map map in Find.Maps)
            if (map.IsPlayerHome && RadioNet.For(map).Stations.Count > 0 && FactionDoctors.StationEnds(map).Exists(station => LinkBudgetService.EvaluateWorld(station, there, rules) is { Outcome: >= LinkOutcome.Marginal })
                && RadioWatch.Reaches(map, matters) is { } listener) return listener;
        return null;
    }
}
