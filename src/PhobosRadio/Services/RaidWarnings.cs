using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Incidents;
using Phobos.Framework.Mail;
using Phobos.Framework.Operations;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What a warning tells of a raid (Radio 0.546.0; RH14 in docs/development/raid-warnings.md).</summary>
[Flags]
public enum RaidTells
{
    None = 0,
    /// <summary>Which faction's they are.</summary>
    Whose = 1,
    /// <summary>About how many.</summary>
    Count = 2,
    /// <summary>From which side they come.</summary>
    Side = 4,
    All = Whose | Count | Side,
}

/// <summary>One source's warning of a raid (Radio 0.546.0): how long it gives, what its words tell, and the words themselves, made once the time is known.</summary>
/// <param name="Source">What warned, as a seen-in-play case.</param>
/// <param name="Says">What its own words tell. <see cref="Knows"/> may be more.</param>
internal sealed record RaidWarned(string Source, float Hours, RaidTells Says, string Label, Func<NamedArgument, string> Words)
{
    /// <summary>What the source knows beyond what its own words say.</summary>
    public RaidTells Also { get; set; }
    public RaidTells Knows => Says | Also;
    /// <summary>How far out along their way they were when it knew of them, in tiles; 0 where it was not worked out.</summary>
    public float Tiles { get; init; }
    public RadioLogKind Kind { get; init; } = RadioLogKind.Diplomacy;
    /// <summary>What the letter points at, where that is not the raiders themselves.</summary>
    public LookTargets? At { get; init; }
    /// <summary>The source's own seen-in-play note, given the time as text.</summary>
    public Action<string>? Noted { get; init; }
}

/// <summary>Our own people beside a road, who would see raiders pass (Radio 0.546.0, RH13): what they are called, where they stand, what they see, and the radios they would call home with.</summary>
public sealed record RaidPicket(object Owner, string Label, PlanetTile Tile, Func<PlanetTile, bool> Sees, Func<IReadOnlyList<RelayNode>> Ends);

/// <summary>Something that has pickets out: the core's halted caravans, and the vehicle part's radar trucks.</summary>
public interface IRaidPicketSource
{
    IEnumerable<RaidPicket> Pickets(Map home);
}

/// <summary>A caravan of the player's that has halted (Radio 0.546.0, RH13), on foot or with vehicles: it sees who passes as near as it sees traders pass.</summary>
public sealed class CaravanPickets : IRaidPicketSource
{
    public IEnumerable<RaidPicket> Pickets(Map home)
    {
        foreach (Caravan caravan in Find.WorldObjects.Caravans)
        {
            if (!caravan.IsPlayerControlled || caravan.AllOwnersDowned || !CaravanTravel.Halted(caravan)) continue;
            yield return new RaidPicket(caravan, caravan.LabelCap, caravan.Tile, tile => WorldPlaces.TilesApart(caravan.Tile, tile) <= RadioRulesDef.Current.groundTrafficSeenTiles,
                () => RadioDuties.CaravanEnds(caravan));
        }
    }
}

/// <summary>
/// How long raiders on foot are warned of (Radio 0.546.0; docs/development/raid-warnings.md, RH1 to RH18, slice fa-s10): when the storyteller sends a raid that walks in by
/// land from its town, every source the colony has is asked how far out along that very way it would first know of them. Each gives the walk from there, up to a most of
/// its own (<see cref="RadioRulesDef"/>); <b>the longest holds the raid, once</b>, and what the others know is told in the same letter. Hours are never added together.
/// <para>Nothing about the raid changes but when it comes, and that only for the warning's sake: the storyteller's choices stand, and a raid nobody warns of is put
/// back as it came. No dice but word of mouth's own one in three, asked only when nothing else has warned. Raids by air, by drop pod, by water or with no way by land keep each source's own hold.</para>
/// <para>Each source keeps its own setting. The pickets have none [A]: they are people the player sent there.</para>
/// <para>Cost: once per such raid, nothing per tick. The way (kept by <see cref="RaidHomes"/>' own search); a link sum for each station at up to 5 places on it; the same for each
/// other home and each listening post, at up to 10; a few distances for friends, pickets and radars; and a search for a way home only for what heard them.</para>
/// </summary>
public static class RaidWarnings
{
    static readonly List<IRaidPicketSource> pickets = new() { new CaravanPickets() };

    public static void Register(IRaidPicketSource source)
    {
        if (!pickets.Contains(source)) pickets.Add(source);
    }

    static RadioRulesDef Rules => RadioRulesDef.Current;

    /// <summary>What warned of the last raid held here and the hours each gave, for the dev action that sends one. Never saved.</summary>
    internal static string LastAsked = "";

    /// <summary>
    /// Holds a fresh raid on foot for the longest warning any source gives. True when it was held (the caller skips it). <paramref name="walks"/>: it is such a raid, so
    /// nothing else is asked to hold it.
    /// </summary>
    internal static bool TryHold(FiringIncident fi, out bool walks)
    {
        walks = false;
        // One hold per raid (the owner's card of 28 Nov 2026): one another hold is letting go is never held again.
        if (RaidHolds.Releasing || fi?.def == null || fi.parms is not { forced: false, quest: null, target: Map map } parms || !map.IsPlayerHome) return false;
        if (fi.def.Worker is not IncidentWorker_RaidEnemy worker || !worker.CanFireNow(parms) || !RadarWarning.Resolve(worker, parms)) return false;
        if (parms.faction is not { } faction || RaidColumns.WayOf(parms) is not { Count: > 0 } way) return false;
        walks = true;
        var look = new Look(parms, map, faction, way);
        if (look.Longest() is not { } best) return false;
        LastAsked = look.Asked;
        string more = look.More(best, out RaidTells known);
        // Who they are, from whichever source knows, is what the column on the world map is named by.
        best.Also |= known;
        Hold(fi, map, best, more);
        if (Seen.Wants("radio.raid-ladder", null, best.Source))
            Seen.Note("radio.raid-ladder", null, faction.Name + ", " + best.Hours.ToString("0.0") + " h; asked: " + look.Asked, best.Source, new[]
            {
                new KeyValuePair<string, double>("hours", best.Hours), new KeyValuePair<string, double>("tiles", best.Tiles), new KeyValuePair<string, double>("sources", look.Count),
            });
        return true;
    }

    /// <summary>Holds a raid for a warning and tells of it: through the game's own queue, with the Framework's one hold per raid, a letter and a line of the log.</summary>
    internal static void Hold(FiringIncident fi, Map map, RaidWarned warned, string more = "")
    {
        int delay = Mathf.RoundToInt(warned.Hours * GenDate.TicksPerHour), fireTick = Find.TickManager.TicksGame + delay;
        // Queued, it fires through the storyteller again, then as any raid does; RetryDurationTicks as the game queues its own.
        Find.Storyteller.incidentQueue.Add(fi.def, fireTick, fi.parms, GenDate.TicksPerDay);
        // When it fires, D'thorga Framework lets it through Rimatomics' and Fortified's holds (Framework 0.383.0).
        RaidHolds.MarkHeld(fi, fireTick, known: (warned.Knows & RaidTells.Whose) != 0);
        string time = delay.ToStringTicksToPeriod(), text = warned.Words(time.Named("TIME")) + more;
        Find.LetterStack.ReceiveLetter(warned.Label, text, LetterDefOf.ThreatSmall,
            warned.At ?? (RaidColumns.ColumnOf(fi) is { } column ? new LookTargets(column) : new LookTargets(map.Parent)));
        RadioLog.Add(warned.Kind, text);
        warned.Noted?.Invoke(time);
    }

    /// <summary>One raid asked of every source. Lives for one call.</summary>
    sealed class Look
    {
        readonly IncidentParms parms;
        readonly Map map;
        readonly Faction faction;
        /// <summary>From their town to the tile beside the colony; see <see cref="At"/>.</summary>
        readonly List<PlanetTile> way;
        readonly float pace = RaidColumns.TilesPerHour;
        readonly List<RaidWarned> warnings = new();
        readonly NamedArgument colony, who;

        RelayNode? theirSet;
        bool askedSet, askedListener;
        Pawn? listener;
        List<RelayNode>? stations, homeEnds;

        internal Look(IncidentParms parms, Map map, Faction faction, List<PlanetTile> way)
        {
            (this.parms, this.map, this.faction, this.way) = (parms, map, faction, way);
            colony = map.Parent.LabelCap.Named("COLONY");
            who = faction.Name.Named("FACTION");
        }

        internal int Count => warnings.Count;
        internal string Asked => string.Join(", ", warnings.Select(static each => each.Source + " " + each.Hours.ToString("0.0")));

        /// <summary>The tile at a place on their way, counted from the colony (<see cref="RaidWarningRule"/>): 1 beside it, the last their town.</summary>
        PlanetTile At(int place) => way[way.Count - place];

        /// <summary>The place past a window that lies nearest a tile, or 0: where something standing there is likeliest to notice them first.</summary>
        int Nearest(PlanetTile to, int window)
        {
            int nearest = 0;
            float best = float.MaxValue;
            for (int place = window + 1; place <= way.Count; place++)
                if (WorldPlaces.TilesApart(to, At(place)) is var apart && apart < best) (nearest, best) = (place, apart);
            return nearest;
        }

        int Window(float most) => RaidWarningRule.Window(pace, most, way.Count);
        float Hours(double tiles, float most, float least = 0f) => (float)RaidWarningRule.Hours(tiles, pace, most, least);

        /// <summary>Whoever at this home takes what the radio hears, asked once: it may wake somebody.</summary>
        Pawn? Listener()
        {
            if (askedListener) return listener;
            askedListener = true;
            return listener = RadioWatch.Reaches(map, matters: true);
        }

        List<RelayNode> Stations => stations ??= FactionDoctors.StationEnds(map);
        List<RelayNode> HomeEnds => homeEnds ??= FactionDoctors.CallEnds(map);

        /// <summary>Their set at a place on the way, or null for raiders who carry none.</summary>
        RelayNode? NetAt(int place)
        {
            if (!askedSet)
            {
                askedSet = true;
                if (SettlementRadios.KeepsRadio(faction) && RaidNets.SetOf(parms, hf: false) is { } set) theirSet = Node(set, At(1));
            }
            return theirSet is { } net ? net with { Tile = At(place), SiteMetres = RelayNode.SiteOf(At(place)) } : null;
        }

        RelayNode Node(RadioEndpoint set, PlanetTile tile) => new(set, tile, faction.Name, faction, SiteMetres: RelayNode.SiteOf(tile));

        static LinkOutcome HeardBy(List<RelayNode> ears, RelayNode net)
        {
            LinkOutcome best = LinkOutcome.NoContact;
            foreach (RelayNode ear in ears)
                if (LinkBudgetService.EvaluateOneWay(net, ear, Rules) is { } link && Rules.MarginBands.Classify(link.Budget.Forward.MarginDb) is var how && how > best) best = how;
            return best;
        }

        // ---- The sources ----

        /// <summary>Every source's warning, and of them the longest; of two alike, the one that tells more.</summary>
        internal RaidWarned? Longest()
        {
            Jammed();
            Posts();
            OverheardAtHome();
            OtherHomes();
            Pickets();
            RadarsOnFoot();
            Letters();
            float soFar = warnings.Count > 0 ? warnings.Max(static each => each.Hours) : 0f;
            // An ally's call tells only that they come, and is a call somebody has to take: asked for only where it would be the first word.
            Allies(soFar);
            if (warnings.Count == 0 && RadioWordOfMouthWarning.On && RadioWordOfMouthWarning.Word(map, faction) is { } word) warnings.Add(word);
            RaidWarned? best = null;
            foreach (RaidWarned each in warnings)
                if (best == null || each.Hours > best.Hours) best = each;
            return best;
        }

        /// <summary>RH5: our aircraft drown their net on the way in.</summary>
        void Jammed()
        {
            int place = Math.Min(Mathf.RoundToInt(Rules.overheardRaidTiles), way.Count);
            if (place >= 1 && RaidNets.Drowned(parms, map, faction, At(place)) is { } jammed) warnings.Add(jammed);
        }

        /// <summary>RH3: their radios overheard at this home. On a good line from as far out as they are made out; on a poor one, the old two hours.</summary>
        void OverheardAtHome()
        {
            if (!RadioMod.Settings.overhearRaiders || Stations.Count == 0 || NetAt(1) == null) return;
            int window = Window(Rules.raidRadioMostHours), faint = 0, last = Math.Min(Mathf.RoundToInt(Rules.overheardRaidTiles), way.Count);
            LinkOutcome how = LinkOutcome.NoContact;
            int place = RaidWarningRule.FirstWithin(window, i =>
            {
                LinkOutcome here = HeardBy(Stations, NetAt(i)!);
                if (NetworkRule.MadeOut(here))
                {
                    how = here;
                    return true;
                }
                if (faint == 0 && i <= last && NetworkRule.Heard(here)) faint = i;
                return false;
            });
            if (place == 0 && faint == 0)
            {
                // Radio 0.335.0 (NR3, VR6): our own jamming, at our end, is what holds the link back.
                foreach (RelayNode station in Stations)
                    if (LinkBudgetService.EvaluateWorld(station, NetAt(last)!, Rules) is { JammingLimits: true } link && !double.IsNegativeInfinity(link.JammingAtADbm))
                    {
                        RaidNets.Deafened(parms, map);
                        break;
                    }
                return;
            }
            // Nobody on watch: nobody heard.
            if (Listener() is not { } ear) return;
            float hours = place > 0 ? Hours(place, Rules.raidRadioMostHours, Rules.overheardRaidHours) : Rules.overheardRaidHours;
            RaidWarned talk = RadioOverheardRaiders.Talk(parms, map, faction, ear, place > 0 ? how : LinkOutcome.Marginal, hours) with { Tiles = Math.Max(place, faint) };
            // RH15: an array gives their side even where nobody can follow the words.
            if (place == 0 && DirectionFinding.ArrayOn(map) is { } array)
            {
                talk.Also |= RaidTells.Side;
                if (Seen.Wants("radio.raid-side-array", array)) Seen.Note("radio.raid-side-array", array, faction.Name);
            }
            warnings.Add(talk);
        }

        /// <summary>RH3: another home of ours makes them out, has somebody listening, and gets word here by radio.</summary>
        void OtherHomes()
        {
            if (!RadioMod.Settings.overhearRaiders || NetAt(1) == null || HomeEnds.Count == 0) return;
            int window = Window(Rules.raidRadioMostHours);
            foreach (Map other in Find.Maps)
            {
                if (other == map || !other.IsPlayerHome || !WorldPlaces.SameLayer(other.Tile, map.Tile)) continue;
                List<RelayNode> ears = FactionDoctors.StationEnds(other);
                if (ears.Count == 0) continue;
                int place = RaidWarningRule.FirstWithin(window, i => NetworkRule.MadeOut(HeardBy(ears, NetAt(i)!)), Nearest(other.Tile, window));
                if (place == 0 || !TownEars.CarriesHome(HomeEnds, FactionDoctors.CallEnds(other), (other, "PhobosRaidWord"))
                    || RadioWatch.Reaches(other, matters: true) == null || Listener() is not { } ear) continue;
                warnings.Add(Passed("radio at another home", place, Rules.raidRadioMostHours, "PhobosRadioOverheard_Label".Translate(), time =>
                    "PhobosRaidLadder_OtherHome".Translate(ear.LabelShort.Named("LISTENER"), other.Parent.LabelCap.Named("HOME"), who, CountText, SideText, colony, time).Resolve(), Rules.overheardRaidHours));
            }
        }

        /// <summary>RH4: a listening post's tall antenna makes out their hand-helds, and its word gets home.</summary>
        void Posts()
        {
            if (!RadioMod.Settings.overhearRaiders || NetAt(1) == null) return;
            int window = Window(Rules.raidPostMostHours);
            foreach (WorldObject_PhobosRelayMast mast in MastFittings.WithGenerators())
            {
                if (mast.Destroyed || !mast.HasAerial(ListeningAerial.Tall) || !mast.ListeningRuns || !WorldPlaces.SameLayer(mast.Tile, map.Tile)
                    || MastListening.End(mast, ListeningAerial.Tall) is not { } post) continue;
                int place = RaidWarningRule.FirstWithin(window, i => WorldPlaces.TilesApart(mast.Tile, At(i)) <= Rules.mastListeningSearchTiles
                    && MastListening.Heard(NetAt(i)!, post) != null, Nearest(mast.Tile, window));
                if (place == 0) continue;
                if (mast.Node() is not { } node || !TownEars.CarriesHome(HomeEnds, new[] { node }, (mast, "PhobosRadioMastListening")))
                {
                    if (Seen.Wants("radio.mast-listening", null, "no way home")) Seen.Note("radio.mast-listening", null, mast.LabelCap + " heard " + faction.Name, "no way home");
                    continue;
                }
                if (Listener() is not { } ear) continue;
                warnings.Add(Passed("listening post", place, Rules.raidPostMostHours, "PhobosRadioOverheard_Label".Translate(), time =>
                    "PhobosRaidLadder_Post".Translate(ear.LabelShort.Named("LISTENER"), mast.LabelCap.Named("MAST"), who, CountText, SideText, colony, time).Resolve()));
            }
        }

        /// <summary>RH13: our own people beside their way see them pass, and their radio reaches home.</summary>
        void Pickets()
        {
            int window = Window(Rules.raidPicketMostHours);
            foreach (IRaidPicketSource source in pickets)
                foreach (RaidPicket picket in source.Pickets(map))
                {
                    if (!WorldPlaces.SameLayer(picket.Tile, map.Tile)) continue;
                    int place = RaidWarningRule.FirstWithin(window, i => picket.Sees(At(i)), Nearest(picket.Tile, window));
                    if (place == 0 || !TownEars.CarriesHome(HomeEnds, picket.Ends(), (picket.Owner, "PhobosRaidPicket")) || Listener() is not { } ear) continue;
                    warnings.Add(Passed("picket", place, Rules.raidPicketMostHours, "PhobosRaidLadder_PicketLabel".Translate(), time =>
                        "PhobosRaidLadder_Picket".Translate(ear.LabelShort.Named("LISTENER"), picket.Label.Named("PICKET"), who, CountText, SideText, colony, time).Resolve()));
                }
        }

        /// <summary>A warning by somebody who knows all there is to tell, from a place on the way.</summary>
        RaidWarned Passed(string source, int place, float most, string label, Func<NamedArgument, string> words, float least = 0f) =>
            new(source, Hours(place, most, least), RaidTells.All, label, words) { Tiles = place };

        /// <summary>
        /// RH12: a radar with the moving-target filter sees people on foot, by its own sum, as far along their way as the way stays in its sight. One at home sees out from
        /// here; another home's, whose picture comes by data link, sees them where they pass it, a picture's age later.
        /// </summary>
        void RadarsOnFoot()
        {
            if (!RadioMod.Settings.radarHoldsRaids || MapComponent_PhobosRadar.For(map) is not { } picture) return;
            const double height = GroundTrafficTargets.HeightMetres, size = GroundTrafficTargets.OnFootSquareMetres;
            double tileMetres = Rules.radarMetresPerWorldTile;
            int window = Window(Rules.raidFootRadarMostHours);
            float hours = 0f, tiles = 0f;
            Thing? best = null;
            foreach (CompRadar radar in picture.Watching())
            {
                if (RadioUpgrades.Figure(radar.parent, RadioUpgrades.MovingTargetFilter, 0f) < 1f) continue;
                Map from = radar.parent.Map;
                double seen;
                float here;
                if (from == map)
                {
                    seen = RaidWarningRule.RadarTiles(radar.SeesMetres(size, height) / tileMetres, window, i => WorldPlaces.TilesApart(map.Tile, At(i)),
                        i => MapComponent_PhobosRadar.Shadowed(map.Tile, At(i), radar.HeightMetres, height, WorldPlaces.TilesApart(map.Tile, At(i)) * tileMetres, Rules));
                    here = Hours(seen, Rules.raidFootRadarMostHours);
                }
                else
                {
                    seen = RaidWarningRule.FirstWithin(window, i => MapComponent_PhobosRadar.Sees(radar, At(i), height, size, Rules), Nearest(from.Tile, window));
                    here = Hours(seen, Rules.raidFootRadarMostHours) - picture.RefreshTicksOf(from) / (float)GenDate.TicksPerHour;
                }
                if (here > hours) (hours, tiles, best) = (here, (float)seen, radar.parent);
            }
            if (best == null || hours < Rules.radarMinimumWarningHours) return;
            string name = best.LabelShort;
            warnings.Add(new RaidWarned("radar", hours, RaidTells.Count | RaidTells.Side, "PhobosRaidLadder_RadarLabel".Translate(),
                time => "PhobosRaidLadder_Radar".Translate(name.CapitalizeFirst().Named("RADAR"), CountText, SideText, colony, time).Resolve()) { Tiles = tiles });
        }

        /// <summary>The farthest place on their way within a friend's sight of one of these towns, or 0.</summary>
        int Passes(List<Settlement> towns) => RaidWarningRule.FirstWithin(way.Count, i => towns.Exists(town => WorldPlaces.TilesApart(town.Tile, At(i)) <= Rules.raidFriendTiles));

        /// <summary>RH2: a town that trusts the colony by letter, near the raiders' town or beside their way.</summary>
        void Letters()
        {
            if (MailTies.All.Count == 0) return;
            List<Settlement>? theirs = null;
            RaidWarned? best = null;
            foreach (Settlement town in TownPost.Trusted(faction))
            {
                int place = Passes(new List<Settlement> { town });
                if (place == 0 && !TownPost.SeesThemGo(town, theirs ??= TownPost.TownsOf(faction))) continue;
                float hours = place == 0 ? Rules.radioRaidWarningHours : Hours(place, Rules.raidFriendMostHours, Rules.radioRaidWarningHours);
                if (best == null || hours > best.Hours) best = TownPost.Word(map, faction, town, hours, passing: place > 0) with { Tiles = place };
            }
            if (best != null) warnings.Add(best);
        }

        /// <summary>RH2: an ally in reach of our radios, sooner where the raiders pass a town of theirs.</summary>
        void Allies(float soFar)
        {
            if (!RadioMod.Settings.alliesWarnOfRaids) return;
            FactionDoctorLink? caller = null;
            float best = soFar;
            int from = 0;
            foreach (FactionDoctorLink ally in RadioNews.Allies(map))
            {
                int place = Passes(TownPost.TownsOf(ally.Faction));
                float hours = place == 0 ? Rules.radioRaidWarningHours : Hours(place, Rules.raidFriendMostHours, Rules.radioRaidWarningHours);
                if (hours > best) (caller, best, from) = (ally, hours, place);
            }
            if (caller != null && RadioNews.Heard(map, caller)) warnings.Add(RadioNews.Call(map, caller, best, passing: from > 0) with { Tiles = from });
        }

        // ---- What it adds up to ----

        NamedArgument CountText => RadarWarning.CountOf(parms.points).Named("COUNT");
        NamedArgument SideText => RadarWarning.CompassOf(RadarWarning.BearingOf(map, parms, out _)).Named("BEARING");

        /// <summary>
        /// What the others know that the longest warning does not say (RH7), as lines for its letter, and the same as <paramref name="known"/>. A plan the colony knew the sender of names
        /// them (RH8); so does their HF set, heard by the sky from no known distance (RH16).
        /// </summary>
        internal string More(RaidWarned best, out RaidTells known)
        {
            known = RaidTells.None;
            foreach (RaidWarned each in warnings) known |= each.Knows;
            if ((known & RaidTells.Whose) == 0 && AttackPlans.Of(parms) is { } plan && (PlanKnowledge.Told(plan) & PlanTold.Sender) != 0)
            {
                known |= RaidTells.Whose;
                if (Seen.Wants("radio.raid-known-plan")) Seen.Note("radio.raid-known-plan", null, faction.Name);
            }
            if ((known & RaidTells.Whose) == 0 && HeardOnHf())
            {
                known |= RaidTells.Whose;
                if (Seen.Wants("radio.raid-named-hf")) Seen.Note("radio.raid-named-hf", null, faction.Name);
            }
            RaidTells missing = known & ~best.Says;
            var text = new System.Text.StringBuilder();
            void Line(string line) => text.Append(text.Length == 0 ? "\n\n" : " ").Append(line);
            if ((missing & RaidTells.Whose) != 0)
                Line((RaidHomes.For(parms) is { } town ? "PhobosRaidLadder_WhoseFrom".Translate(who, town.LabelCap.Named("TOWN")) : "PhobosRaidLadder_Whose".Translate(who)).Resolve());
            if ((missing & RaidTells.Count) != 0) Line("PhobosRaidLadder_Count".Translate(CountText).Resolve());
            if ((missing & RaidTells.Side) != 0) Line("PhobosRaidLadder_Side".Translate(SideText).Resolve());
            if ((known & RaidTells.Whose) == 0) Line("PhobosRaidLadder_NobodyKnows".Translate().Resolve());
            // Their talk made out, by whoever heard it: what else it gives away. The home's own warning says it by itself.
            if (best.Source != "radio at home" && warnings.Exists(static each => each.Source is "radio at home" or "radio at another home" or "listening post"))
                text.Append(RadioOverheardRaiders.MadeOutToo(parms, faction));
            return text.ToString();
        }

        /// <summary>Whether a station here makes out their HF set at the far end of their way in, with somebody listening (RH16).</summary>
        bool HeardOnHf()
        {
            if (!RadioMod.Settings.overhearRaiders || !SettlementRadios.KeepsRadio(faction) || RaidNets.SetOf(parms, hf: true) is not { } set) return false;
            List<RelayNode> ears = HfReach.HfEnds(Stations);
            return ears.Count > 0 && NetworkRule.MadeOut(HeardBy(ears, Node(set, At(Math.Max(1, Window(Rules.raidRadioMostHours)))))) && Listener() != null;
        }
    }
}
