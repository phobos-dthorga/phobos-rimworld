using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What the colony knows of one part of a town's radio.</summary>
public enum TownRadioKnown
{
    NotHeard,
    /// <summary>Heard, or worked, on it.</summary>
    Heard,
    /// <summary>Told, or seen on a visit, that it is there.</summary>
    Told,
    /// <summary>Told, or seen on a visit, that they have none.</summary>
    None,
}

/// <summary>
/// One town's own radios and past, and what the colony knows of them (Radio 0.199.0). Saved, so a later version's odds change no town already drawn: since 0.201.0 as one short line
/// (<see cref="TownLineRule"/>).
/// </summary>
public sealed class TownRadio : IExposable
{
    public int id;
    /// <summary>It keeps its faction's whole set: the colony was already working it when towns were given mixes.</summary>
    public bool whole;
    /// <summary>What it has; meaningless while <see cref="whole"/>.</summary>
    public List<PhobosTownRadioPartDef> parts = new();
    public bool drawn;
    /// <summary>What it has been heard on.</summary>
    public List<PhobosTownRadioPartDef> heard = new();
    /// <summary>Somebody said what they have, or it was seen: nothing is left to find out.</summary>
    public bool told;

    /// <summary>What happened there (<see cref="TownPast"/>), oldest first; null while nobody has told of it.</summary>
    public List<TownEvent>? past;

    /// <summary>Its set, made when first asked for; null for a town that sends on nothing.</summary>
    internal RadioEndpoint? end;
    internal ThingDef? endOf;

    internal string Line() => TownLineRule.Write(new TownLine(id, whole, told, drawn ? parts.ConvertAll(static part => part.defName) : null, heard.ConvertAll(static part => part.defName),
        past?.ConvertAll(static each => new TownLineEvent(each.year, each.def.defName, each.wording, each.person, each.told))));

    /// <summary>The town a line is of. What is of a mod no longer there is left out.</summary>
    internal static TownRadio? Of(string? text)
    {
        if (TownLineRule.Read(text) is not { } line) return null;
        static List<PhobosTownRadioPartDef> Parts(IReadOnlyList<string> names) =>
            names.Select(static name => DefDatabase<PhobosTownRadioPartDef>.GetNamedSilentFail(name)).Where(static part => part != null).ToList();
        return new TownRadio
        {
            id = line.Id, whole = line.Whole, told = line.Told, drawn = line.Has != null, parts = Parts(line.Has ?? new List<string>()), heard = Parts(line.Heard),
            past = line.Past?.Select(static each => new TownEvent
                { year = each.Year, def = DefDatabase<PhobosTownEventDef>.GetNamedSilentFail(each.Name), wording = each.Wording, person = each.Person, told = each.Told }).Where(static each => each.def != null).ToList(),
        };
    }

    /// <summary>Only to read a save of Radio 0.199.0 or 0.200.0, which kept a town as a list of its own.</summary>
    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosTown", -1);
        Scribe_Values.Look(ref whole, "PhobosTownWhole");
        Scribe_Values.Look(ref drawn, "PhobosTownDrawn");
        Scribe_Values.Look(ref told, "PhobosTownTold");
        Scribe_Collections.Look(ref parts, "PhobosTownParts", LookMode.Def);
        Scribe_Collections.Look(ref heard, "PhobosTownHeard", LookMode.Def);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        (parts ??= new List<PhobosTownRadioPartDef>()).RemoveAll(static part => part == null);
        (heard ??= new List<PhobosTownRadioPartDef>()).RemoveAll(static part => part == null);
    }
}

/// <summary>
/// Each town's own mix of radios, found out by listening (Radio 0.199.0; docs/development/living-region.md, LR1, LR2 and LR5; the owner, 4 Dec 2026: "some towns might end up with VHF and
/// UHF transceivers of their own but not HF, and other towns could have a totally different mix to that"). A town's parts are drawn from its own number, its kind and size
/// (<see cref="TownKinds"/>), its land, its neighbours and its beliefs; its faction's kit says how strong the set is. A faction's main station keeps the kit's whole set, so every faction that has radio
/// can still be heard somewhere.
/// <para><b>What was in use is never cut</b> (LR5): when towns are first given mixes in a save, or the setting changes, a town the colony has worked keeps what it had.</para>
/// <para>Cost: a town is drawn once, when first asked for (a look at its kind, its tile, and once over the towns for how near the next one is), and kept; a dictionary look-up after that. Once a
/// game hour, a look at each caravan for the town it stands in; once a day, one pass over the towns for those that are gone. A drawn town is one line of the save.</para>
/// </summary>
public static class TownRadios
{
    static readonly Dictionary<int, TownRadio> towns = new();
    /// <summary>How the towns were drawn. A save from before has nothing here, and its towns were all alike.</summary>
    static TownMixing drawnFor = TownMixing.Alike;
    static List<string>? lines;
    /// <summary>The towns of a save of Radio 0.199.0 or 0.200.0.</summary>
    static List<TownRadio>? before201;
    static readonly Dictionary<(ThingDef Set, long Parts, int Power, int Mast), RadioEndpoint?> sets = new();

    /// <summary>How many times anything here changed, for a line that is drawn every frame.</summary>
    public static int Version { get; private set; }

    public static void Clear()
    {
        towns.Clear();
        drawnFor = TownMixing.Alike;
        lines = null;
        before201 = null;
        TownPast.Clear();
        Changed();
    }

    /// <summary>Something here is not as it was: what is drawn of a town is worked out again.</summary>
    internal static void Changed() => Version++;

    public static void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving) lines = towns.Values.Select(static town => town.Line()).ToList();
        Scribe_Values.Look(ref drawnFor, "PhobosTownsDrawnFor", TownMixing.Alike);
        Scribe_Collections.Look(ref lines, "PhobosTowns", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.Saving) Scribe_Collections.Look(ref before201, "PhobosTownRadios", LookMode.Deep);
        if (Scribe.mode == LoadSaveMode.Saving) lines = null;
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        towns.Clear();
        foreach (TownRadio? town in (before201 ?? new List<TownRadio>()).Concat((lines ?? new List<string>()).Select(TownRadio.Of)))
            if (town != null && town.id >= 0) towns[town.id] = town;
        lines = null;
        before201 = null;
        Changed();
    }

    // ---- What a town has ----

    /// <summary>The town's own parts and set, or null where it keeps its faction's whole set: every town alike, a kit that does not mix, a town worked before, machines and insects.</summary>
    internal static TownRadio? MixOf(Settlement town, SettlementRadioKitDef kit)
    {
        TownMixing mixing = RadioMod.Settings.townRadioMix;
        // While a save is read nothing is drawn: what the colony has worked is not all there yet.
        if (Scribe.mode != LoadSaveMode.Inactive) return null;
        if (mixing != drawnFor) Follow(mixing);
        if (mixing == TownMixing.Alike || !kit.Mixes || TownKinds.Of(town) is not { } kind) return null;
        TownRadio mine = Held(town);
        if (!mine.whole && !mine.drawn) Draw(town, mine, kind, mixing);
        return mine.whole ? null : mine;
    }

    static TownRadio Held(Settlement town)
    {
        if (!towns.TryGetValue(town.ID, out TownRadio? held)) towns[town.ID] = held = new TownRadio { id = town.ID };
        return held;
    }

    static void Draw(Settlement town, TownRadio mine, TownKind kind, TownMixing mixing)
    {
        List<PhobosTownRadioPartDef> all = PhobosTownRadioPartDef.InOrder;
        int seed = TownKinds.SeedOf(town);
        var odds = new List<TownPartOdds>(all.Count);
        Land land = LandOf(town);
        foreach (PhobosTownRadioPartDef part in all)
            odds.Add(new TownPartOdds(SeededPickRule.One(seed, GenText.StableStringHash(part.defName), Rolls) / (double)Rolls, ChanceOf(part, town, kind.People, land, mixing), part.Near,
                part.NeedsNear, part.receiveOnly));
        bool[] has = TownMixRule.Draw(odds);
        List<PhobosTownRadioPartDef> parts = all.Where((_, at) => has[at]).ToList();
        // A past tells why its radios are as they are: with others, it has another.
        if (!parts.SequenceEqual(mine.parts)) mine.past = null;
        mine.parts = parts;
        mine.drawn = true;
        mine.endOf = null;
        Version++;
        string what = mine.parts.Count == 0 ? "nothing" : mine.parts.All(static part => part.receiveOnly) ? "a receiver" : mine.parts.Exists(static part => part.Near) ? "near" : "far only";
        if (Seen.Wants("radio.town-mix", null, what)) Seen.Note("radio.town-mix", null, town.LabelCap + " (" + kind.Def.label + ", " + kind.People + "): " + NamesOf(mine.parts), what);
    }

    const int Rolls = 100000;

    internal readonly record struct Land(bool Coast, bool Hills, bool Lonely);

    internal static Land LandOf(Settlement town)
    {
        bool ground = WorldPlaces.OnSurface(town.Tile);
        float near = PhobosTownRadioRulesDef.Only.lonelyTiles;
        bool lonely = !Find.WorldObjects.Settlements.Any(other => other != town && other.Faction is { IsPlayer: false } && WorldPlaces.TilesApart(other.Tile, town.Tile) <= near);
        return new Land(ground && Find.World.CoastDirectionAt(town.Tile).IsValid, ground && Find.WorldGrid[town.Tile].hilliness >= Hilliness.LargeHills, lonely);
    }

    static double ChanceOf(PhobosTownRadioPartDef part, Settlement town, int people, Land land, TownMixing mixing)
    {
        if (part.needsCoast && !land.Coast) return 0.0;
        TechLevel tech = town.Faction.def.techLevel;
        TownRadioOdds? odds = null;
        foreach (TownRadioOdds each in part.odds)
            if (tech >= each.minTechLevel && (odds == null || each.minTechLevel > odds.minTechLevel)) odds = each;
        if (odds == null) return 0.0;
        float leans = (land.Coast ? part.coastAdds : 0f) + (land.Hills ? part.hillsAdds : 0f) + (land.Lonely ? part.lonelyAdds : 0f);
        if (part.beliefs.Count > 0 && town.Faction.ideos?.PrimaryIdeo is { } ideo)
            foreach (TownRadioBelief belief in part.beliefs)
                if (belief.meme != null && ideo.HasMeme(belief.meme)) leans += belief.adds;
        return TownMixRule.Chance(odds.byPeople.Evaluate(people), leans, mixing);
    }

    /// <summary>The town's set as the end of a link: its kit's, with its own bands and modems, as strong as a town its size has; null when it sends on nothing.</summary>
    internal static RadioEndpoint? SetOf(Settlement town, TownRadio mine, ThingDef kitSet)
    {
        if (mine.endOf == kitSet) return mine.end;
        mine.endOf = kitSet;
        return mine.end = Make(kitSet, mine.parts, TownKinds.Of(town)?.People ?? 0);
    }

    static RadioEndpoint? Make(ThingDef kitSet, List<PhobosTownRadioPartDef> parts, int people)
    {
        if (!parts.Exists(static part => part.bands.Count > 0)) return null;
        PhobosTownRadioRulesDef rules = PhobosTownRadioRulesDef.Only;
        double power = TownMixRule.Step(rules.powerByPeople.Evaluate(people)), mast = TownMixRule.Step(rules.mastByPeople.Evaluate(people));
        long mask = 0;
        foreach (PhobosTownRadioPartDef part in parts) mask |= 1L << PhobosTownRadioPartDef.InOrder.IndexOf(part);
        var key = (kitSet, mask, (int)(power * 100), (int)(mast * 100));
        if (sets.TryGetValue(key, out RadioEndpoint? held)) return held;
        // A thing of its own for each kind of set, as whatever keeps an answer by the set keeps it by the thing.
        Thing unit = ThingMaker.MakeThing(kitSet);
        if (unit.TryGetComp<CompRadio>() is not { } radio) return sets[key] = null;
        CompProperties_Radio kit = radio.Props;
        // What no part speaks of, such as another mod's band in its own kit, every town of the kit has.
        var bands = kit.bands.Where(band => PhobosTownRadioPartDef.For(band) is not { } part || parts.Contains(part)).ToList();
        bands.AddRange(parts.SelectMany(static part => part.bands).Where(band => !bands.Contains(band)));
        var modems = kit.modems.Where(modem => PhobosTownRadioPartDef.InOrder.Where(part => part.modems.Contains(modem)).ToList() is var bring && (bring.Count == 0 || bring.Any(parts.Contains))).ToList();
        radio.props = kit.For(bands, modems, kit.transmitPowerWatts * (float)power, kit.antennaHeightMetres * (float)mast);
        return sets[key] = RadioEndpoint.BuiltIn(unit, IntVec3.Zero, radio);
    }

    /// <summary>What a town has on the air, whatever is known of it: its own parts, or those its faction's whole set amounts to.</summary>
    public static List<PhobosTownRadioPartDef> PartsOf(Settlement town)
    {
        if (town.Faction is not { } faction || SettlementRadios.KitOf(faction.def) is not { radio: { } set } kit) return new List<PhobosTownRadioPartDef>();
        if (!SettlementRadios.IsMain(town) && MixOf(town, kit) is { } mine) return mine.parts;
        CompProperties_Radio props = (SettlementRadios.IsMain(town) ? kit.mainRadio! : set).GetCompProperties<CompProperties_Radio>();
        bool near = props.bands.Any(static band => band.path != BandPath.Hf);
        return PhobosTownRadioPartDef.InOrder.Where(part => !part.receiveOnly
            && (part.bands.Any(props.bands.Contains) || part.bands.Count == 0 && (part.satellites ? near : part.modems.Any(props.modems.Contains)))).ToList();
    }

    // ---- What is kept ----

    /// <summary>
    /// The setting is not as the towns were drawn, or the save is from before: they are drawn again, but for those the colony has worked. Where all were alike those keep the
    /// whole set; otherwise the mix they had. What was found out is kept.
    /// </summary>
    static void Follow(TownMixing mixing)
    {
        TownMixing before = drawnFor;
        drawnFor = mixing;
        HashSet<int> worked = Worked();
        if (before == TownMixing.Alike)
        {
            foreach (QslCard card in RadioQsl.Cards)
                if (card.Settlement is { Destroyed: false } town && PhobosTownRadioPartDef.For(card.Band) is { } part && !Held(town).heard.Contains(part)) Held(town).heard.Add(part);
            foreach (Settlement town in Find.WorldObjects.Settlements)
                if (worked.Contains(town.ID)) Held(town).whole = true;
        }
        if (mixing != TownMixing.Alike)
            foreach (TownRadio town in towns.Values)
                if (!town.whole && !worked.Contains(town.id)) town.drawn = false;
        int kept = towns.Values.Count(static town => town.whole);
        RadioMod.Logger.Info("Towns' radios are " + mixing + " (they were " + before + "); " + kept + " towns the colony has worked keep their whole set.");
        if (before == TownMixing.Alike && kept > 0 && Seen.Wants("radio.town-kept", null)) Seen.Note("radio.town-kept", null, kept + " towns", null, new[] { new KeyValuePair<string, double>("kept", kept) });
        Forget();
    }

    /// <summary>What was worked out with the towns' old sets is worked out again.</summary>
    static void Forget()
    {
        Version++;
        Phobos.Framework.Persistence.TickCaches.EmptyAll();
        HfMail.Forget();
    }

    /// <summary>How many of a faction's nearest towns are kept for a friend or a regular call, which belong to the faction and not to one town.</summary>
    const int NearestKept = 3;

    /// <summary>The towns the colony has worked: a card, research together, mail, letters; and the nearest few of a faction it has a radio friend or a regular call in.</summary>
    static HashSet<int> Worked()
    {
        var found = new HashSet<int>();
        void Add(Settlement? town)
        {
            if (town is { Destroyed: false }) found.Add(town.ID);
        }
        foreach (QslCard card in RadioQsl.Cards)
            if (card.Kind != QslContact.Listener) Add(card.Settlement);
        foreach (JointPartner partner in JointResearch.Partners) Add(partner.town);
        foreach (SatelliteMailItem item in SatelliteMail.Items) Add(item.town);
        foreach (Settlement? town in LastLetters.WrittenWith) Add(town);
        foreach (Faction faction in RadioFriends.Factions.Concat(RadioSkeds.All.Select(static sked => sked.faction)).OfType<Faction>().Distinct())
            foreach (Map home in Find.Maps.Where(static map => map.IsPlayerHome))
                foreach (Settlement town in Find.WorldObjects.Settlements.Where(town => town.Faction == faction && WorldPlaces.SameLayer(home.Tile, town.Tile))
                    .OrderBy(town => WorldPlaces.TilesApart(home.Tile, town.Tile)).Take(NearestKept)) Add(town);
        return found;
    }

    // ---- What is known ----

    /// <summary>What the colony knows of each part a town may have, in order; a receiver only where one is known to be all there is.</summary>
    static List<(PhobosTownRadioPartDef, TownRadioKnown)> Known(Settlement town)
    {
        towns.TryGetValue(town.ID, out TownRadio? mine);
        List<PhobosTownRadioPartDef> has = PartsOf(town);
        bool all = AllKnown(town);
        var known = new List<(PhobosTownRadioPartDef, TownRadioKnown)>();
        foreach (PhobosTownRadioPartDef part in PhobosTownRadioPartDef.InOrder)
        {
            bool there = has.Contains(part);
            if (part.receiveOnly && !(all && there) || part.needsCoast && all && !there) continue;
            known.Add((part, there && mine != null && mine.heard.Contains(part) ? TownRadioKnown.Heard : !all ? TownRadioKnown.NotHeard : there ? TownRadioKnown.Told : TownRadioKnown.None));
        }
        return known;
    }

    /// <summary>Whether nothing is left to find out about a town: it was told of or seen, the player asked to know them all, or every town of a faction has the same.</summary>
    public static bool AllKnown(Settlement town) => RadioMod.Settings.townRadiosKnown || RadioMod.Settings.townRadioMix == TownMixing.Alike
        || towns.TryGetValue(town.ID, out TownRadio? mine) && mine.told;

    /// <summary>What a town's tab and pane show of it: worked out when it is looked at, and kept while nothing here has changed, an hour at most.</summary>
    public sealed record Card(int Town, int Version, int Hour, TownMixing Mixing, bool All, IReadOnlyList<(PhobosTownRadioPartDef Part, TownRadioKnown Known)> Parts, string? Pane,
        IReadOnlyList<(int Year, string Words)> Past, bool MorePast);

    static Card? card;

    public static Card CardOf(Settlement town)
    {
        var settings = RadioMod.Settings;
        int hour = Find.TickManager.TicksGame / GenDate.TicksPerHour;
        if (card != null && card.Town == town.ID && card.Version == Version && card.Hour == hour && card.Mixing == settings.townRadioMix && card.All == settings.townRadiosKnown) return card;
        List<(PhobosTownRadioPartDef Part, TownRadioKnown Known)> parts = Known(town);
        var there = parts.Where(static each => each.Part.bands.Count > 0 && each.Known is TownRadioKnown.Heard or TownRadioKnown.Told).Select(static each => each.Part).ToList();
        string? pane = there.Count == 0 || settings.townRadioMix == TownMixing.Alike ? null : "PhobosRadioTown_Pane".Translate(NamesOf(there).Named("PARTS")).Resolve();
        towns.TryGetValue(town.ID, out TownRadio? mine);
        var past = (mine?.past ?? new List<TownEvent>()).Where(static each => each.told).Select(each => (Year: each.year, Words: each.Words(town))).ToList();
        if (TownPast.FirstTalk(town) is { } talk) past.Add(talk);
        // Read after the parts, which may have been drawn just now.
        return card = new Card(town.ID, Version, hour, settings.townRadioMix, settings.townRadiosKnown, parts, pane, past.OrderBy(static each => each.Year).ToList(),
            mine?.past == null || mine.past.Exists(static each => !each.told));
    }

    /// <summary>The line on a town's pane on the world map: what it is known to have on the air; null while nothing is.</summary>
    public static string? PaneLine(WorldObject place) =>
        place is Settlement { Faction.IsPlayer: false } town && SettlementRadios.HasRadio(town.Faction) && TownKinds.Of(town) != null ? CardOf(town).Pane : null;

    /// <summary>A town was heard, or worked, on a band; by satellite too where <paramref name="sky"/>.</summary>
    public static void Heard(Settlement? town, BandDef? band, bool sky = false)
    {
        if (town is not { Destroyed: false, Faction.IsPlayer: false }) return;
        Heard(town, PhobosTownRadioPartDef.For(band));
        if (sky) Heard(town, PhobosTownRadioPartDef.InOrder.Find(static part => part.satellites));
    }

    /// <summary>A town was heard from the country around, on its own band from VHF up: the first it has.</summary>
    public static void HeardNearby(Settlement town) => Heard(town, SettlementRadios.EndOf(town)?.End.Bands.FirstOrDefault(static band => band.path != BandPath.Hf));

    static void Heard(Settlement town, PhobosTownRadioPartDef? part)
    {
        if (part == null || towns.TryGetValue(town.ID, out TownRadio? held) && held.heard.Contains(part) || !PartsOf(town).Contains(part)) return;
        Held(town).heard.Add(part);
        Version++;
        if (Seen.Wants("radio.town-heard", null, part.defName)) Seen.Note("radio.town-heard", null, town.LabelCap + " on " + part.label, part.defName);
    }

    /// <summary>A call with a town says which band its own set was on: ours where nothing lies between, else that of the last hop into it.</summary>
    public static void Heard(FactionDoctorLink link)
    {
        BandDef? band = link.Relays == 0 && link.Way == null ? link.Band
            : link.TheyHearMHz > 0 ? DefDatabase<BandDef>.AllDefsListForReading.Find(each => System.Math.Abs(each.centreMHz - link.TheyHearMHz) < 0.001) : null;
        Heard(link.Settlement, band, sky: link.Way != null);
    }

    /// <summary>Somebody said what a town has, or it was seen there. False when that was already known.</summary>
    public static bool Told(Settlement town, string how)
    {
        if (AllKnown(town)) return false;
        Held(town).told = true;
        Version++;
        if (Seen.Wants("radio.town-told", null, how)) Seen.Note("radio.town-told", null, town.LabelCap + ": " + NamesOf(PartsOf(town)), how);
        return true;
    }

    /// <summary>How many tiles farther a town seems to who speaks of one, for each thing of its past the colony knows already: so they come to speak of others [A].</summary>
    const float KnownTiles = 8f;

    /// <summary>
    /// One of a faction's people speaks of a town of theirs, a near one the colony knows little of: what it has on the air, where that is not all known, and one thing that happened there
    /// (Radio 0.201.0). Written in the log, and said. False with nothing left to tell.
    /// </summary>
    public static bool Tell(Pawn teller, Faction faction, Map home, string how)
    {
        bool keeps = SettlementRadios.HasRadio(faction);
        Settlement? town = null;
        float best = float.MaxValue;
        foreach (Settlement each in Find.WorldObjects.Settlements)
        {
            if (each.Faction != faction || !WorldPlaces.SameLayer(home.Tile, each.Tile) || TownKinds.Of(each) == null) continue;
            int known = towns.TryGetValue(each.ID, out TownRadio? held) && held.past != null ? held.past.Count(static of => of.told) : 0;
            if (held?.past != null && known == held.past.Count && (!keeps || AllKnown(each))) continue;
            float far = WorldPlaces.TilesApart(home.Tile, each.Tile) + KnownTiles * known;
            if (far >= best) continue;
            best = far;
            town = each;
        }
        if (town == null) return false;
        string? radio = keeps && Told(town, how) ? Sentence(town) : null, past = TownPast.Tell(town, Held(town), how);
        if (radio == null && past == null) return false;
        Say("PhobosRadioTown_Says".Translate(teller.LabelShort.Named("TELLER"), faction.Name.Named("FACTION"), town.LabelCap.Named("TOWN"),
            string.Join(" ", new[] { radio, past }.Where(static each => each != null)).Named("WHAT")).Resolve(), town);
        return true;
    }

    /// <summary>After a call with a town, now and then, whoever talked heard something of its past (Radio 0.201.0). Once a day at most.</summary>
    public static void Chatted(Settlement? town, Pawn colonist)
    {
        if (town is not { Destroyed: false, Faction.IsPlayer: false } || town.Faction.HostileTo(Faction.OfPlayer) || TownKinds.Of(town) == null || !Rand.Chance(PhobosTownRadioRulesDef.Only.callTellsChance)) return;
        if (TownPast.Tell(town, Held(town), "call", onceADay: true) is { } past)
            Say("PhobosRadioTown_HeardOnCall".Translate(colonist.LabelShort.Named("COLONIST"), town.LabelCap.Named("TOWN"), past.Named("WHAT")).Resolve(), town);
    }

    /// <summary>The colony's people in a town see all it has on the air, and each day hear one thing of its past (Radio 0.201.0).</summary>
    static void Visited(Settlement town)
    {
        Told(town, "seen on a visit");
        if (TownKinds.Of(town) != null && TownPast.Tell(town, Held(town), "visit", onceADay: true) is { } past)
            Say("PhobosRadioTown_HeardThere".Translate(town.LabelCap.Named("TOWN"), past.Named("WHAT")).Resolve(), town);
    }

    static void Say(string text, Settlement town)
    {
        RadioLog.Add(RadioLogKind.World, text);
        Messages.Message(text, new LookTargets(town), MessageTypeDefOf.SilentInput, historical: false);
    }

    /// <summary>What a town has, as somebody would say it.</summary>
    static string Sentence(Settlement town)
    {
        List<PhobosTownRadioPartDef> parts = PartsOf(town);
        return parts.Count == 0 ? "PhobosRadioTown_SaysNothing".Translate().Resolve()
            : parts.All(static part => part.receiveOnly) ? "PhobosRadioTown_SaysReceiver".Translate().Resolve()
            : "PhobosRadioTown_SaysHas".Translate(NamesOf(parts).Named("PARTS")).Resolve();
    }

    static string NamesOf(List<PhobosTownRadioPartDef> parts) => parts.Count == 0 ? "-" : parts.Select(static part => part.label).ToCommaList(useAnd: true);

    // ---- As the hours go by ----

    /// <summary>Once a game hour: a caravan that stands in a town sees its masts. Once a day: towns that are gone are forgotten.</summary>
    public static void Hourly()
    {
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
            if (caravan.IsPlayerControlled && CaravanVisitUtility.SettlementVisitedNow(caravan) is { Faction.IsPlayer: false } town) Visited(town);
        foreach (Map map in Find.Maps)
            if (map.Parent is Settlement { Faction.IsPlayer: false } there && map.mapPawns.FreeColonistsSpawned.Count > 0 && !there.Faction.HostileTo(Faction.OfPlayer)) Visited(there);
            else if (map.Parent is Settlement { Faction.IsPlayer: false } taken && map.mapPawns.FreeColonistsSpawned.Count > 0) Told(taken, "seen on a visit");
        if (Find.TickManager.TicksGame % GenDate.TicksPerDay != 0) return;
        HashSet<int> standing = Find.WorldObjects.Settlements.Select(static town => town.ID).ToHashSet();
        foreach (int gone in towns.Keys.Where(id => !standing.Contains(id)).ToList()) towns.Remove(gone);
    }

    // ---- Testing ----

    /// <summary>For testing: every town drawn again as a new game would, what is known forgotten.</summary>
    internal static void DrawAgain()
    {
        towns.Clear();
        drawnFor = RadioMod.Settings.townRadioMix;
        Forget();
    }

    /// <summary>For testing: what every town is and has, and how many have each part; and what happened there, with a star where the colony was told.</summary>
    internal static string Everything(bool withPast = false)
    {
        var text = new System.Text.StringBuilder();
        var all = Find.WorldObjects.Settlements.Where(static town => town.Faction is { IsPlayer: false }).OrderBy(static town => town.Faction.Name).ThenBy(static town => town.ID).ToList();
        var counts = new Dictionary<PhobosTownRadioPartDef, int>();
        foreach (Settlement town in all)
        {
            List<PhobosTownRadioPartDef> parts = PartsOf(town);
            foreach (PhobosTownRadioPartDef part in parts) counts[part] = counts.GetValueOrDefault(part) + 1;
            towns.TryGetValue(town.ID, out TownRadio? mine);
            TownKind? kind = TownKinds.Of(town);
            text.Append("  ").Append(town.Faction.Name).Append(", ").Append(town.LabelCap).Append(": ").Append(kind?.Def.label ?? "no kind").Append(" of ").Append(kind?.People ?? 0).Append("; ")
                .Append(NamesOf(parts)).Append(SettlementRadios.IsMain(town) ? " (main station)" : mine is { whole: true } ? " (kept whole)" : "").AppendLine(mine is { told: true } ? " [known]" : "");
            if (withPast)
                foreach (TownEvent each in mine?.past ?? TownPast.Make(town)) text.Append("      ").Append(each.year).Append(each.told ? "* " : "  ").AppendLine(each.Words(town));
        }
        string shares = PhobosTownRadioPartDef.InOrder.Select(part => part.label + " " + counts.GetValueOrDefault(part)).ToCommaList();
        return all.Count + " towns, " + RadioMod.Settings.townRadioMix + ": " + shares + "\n" + text;
    }
}

/// <summary>Keeps the towns' radios with the game (Radio 0.199.0). A save without it loads with none drawn, and every town the colony has worked keeps what it had.</summary>
public class GameComponent_PhobosTownRadios : GameComponent
{
    /// <summary>Where in the hour it looks, apart from the rest of the radio's hour (authored).</summary>
    const int Offset = 0;

    public GameComponent_PhobosTownRadios(Game game) => TownRadios.Clear();

    public override void ExposeData() => TownRadios.ExposeData();

    public override void GameComponentTick()
    {
        if (Find.TickManager.TicksGame % GenDate.TicksPerHour == Offset) TownRadios.Hourly();
    }
}
