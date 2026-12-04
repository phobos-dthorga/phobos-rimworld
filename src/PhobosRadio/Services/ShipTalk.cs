using System.Collections.Generic;
using System.Linq;
using System.Text;
using RimWorld;
using Verse;
using Verse.AI;
using Verse.Grammar;

namespace Phobos.Radio.Services;

/// <summary>
/// Children talk to a ship's crew (Radio 0.182.0; docs/development/radio-orbit-gear.md, SG15; RN39 of radio-life-on-the-air.md), as schools do with the International Space
/// Station: once a ship, a child sits at the radio for an hour and asks, the other children in the room sit round and listen, and all of them learn. What is said is put
/// together by the game's grammar from Defs. Needs Biotech, as children do.
/// <para>Cost: nothing on its own. When a child picks radio school or is told to ask, a look at the home's ships; the words once, at the end. Saved: which of the ships
/// still overhead have been asked.</para>
/// </summary>
public static class ShipTalk
{
    static List<string> asked = new();
    /// <summary>The lines used so far, so that one comes back only when the others have been used as often. Never saved, nor is what the last ship was asked about.</summary>
    static readonly Dictionary<int, int> used = new();
    static List<string> lastTopics = new();

    public static void Clear()
    {
        asked = new List<string>();
        used.Clear();
        lastTopics = new List<string>();
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref asked, "PhobosRadioShipsAsked", LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) asked ??= new List<string>();
    }

    /// <summary>Ships that have gone are forgotten.</summary>
    internal static void Forget()
    {
        if (asked.Count > 0) asked.RemoveAll(id => !Find.Maps.Any(map => OrbitShips.Over(map).Any(ship => ship.GetUniqueLoadID() == id)));
    }

    /// <summary>Whether somebody is a child who learns.</summary>
    public static bool IsChild(Pawn pawn) => ModsConfig.BiotechActive && pawn.DevelopmentalStage.Child() && pawn.needs?.learning != null;

    /// <summary>Why a child cannot ask this ship's crew now, whatever station they sit at, or null.</summary>
    public static string? Refusal(Pawn child, PassingShip ship)
    {
        if (OrbitShips.Gone(ship, child.Map)) return "PhobosRadioShips_Gone".Translate().Resolve();
        if (asked.Contains(ship.GetUniqueLoadID())) return "PhobosRadioShips_AlreadyAsked".Translate().Resolve();
        if (ship.ticksUntilDeparture < RadioRulesDef.Current.shipTalkTicks) return "PhobosRadioShips_LeavingSoon".Translate().Resolve();
        Pawn? other = child.Map.mapPawns.FreeColonistsSpawned.FirstOrDefault(pawn => pawn != child && pawn.CurJob is { } job
            && job.def == OrbitShipDefOf.PhobosRadio_AskShip && job.commTarget == ship);
        return other == null ? null : "PhobosRadioShips_OtherChild".Translate(other.LabelShort.Named("CHILD")).Resolve();
    }

    /// <summary>The job to ask a ship's crew, for a child who wants to learn by radio, or null: the first ship not yet asked, from the nearest station that reaches her.</summary>
    public static Job? JobFor(Pawn child)
    {
        if (child.Map is not { } map || OrbitShips.Over(map).Count == 0 || !IsChild(child)) return null;
        PassingShip? ship = OrbitShips.Over(map).FirstOrDefault(over => over is not TradeShip { WasAnnounced: false } && Refusal(child, over) == null);
        if (ship == null) return null;
        Thing? desk = RadioNet.For(map).Stations.Select(station => (Thing)station.parent)
            .Where(station => !station.IsForbidden(child) && RadioRoutes.AtDesk(child, station, RadioCallNeeds.Ship) == null && child.CanReach(station, PathEndMode.Touch, Danger.Some))
            .OrderBy(station => station.Position.DistanceToSquared(child.Position)).FirstOrDefault();
        return desk == null ? null : Make(desk, ship);
    }

    public static Job Make(Thing desk, PassingShip ship)
    {
        Job job = JobMaker.MakeJob(OrbitShipDefOf.PhobosRadio_AskShip, desk);
        job.commTarget = ship;
        return job;
    }

    /// <summary>The children who sit round the radio and listen, the nearest first: awake, in the same room, and close by.</summary>
    static List<Pawn> Listeners(Pawn child, Thing station)
    {
        if (station.GetRoom() is not { PsychologicallyOutdoors: false } room) return new List<Pawn>();
        int cells = RadioRulesDef.Current.shipTalkListenCells;
        return child.Map.mapPawns.FreeColonistsSpawned.Where(other => other != child && IsChild(other) && RadioUsers.Hears(other) && other.Awake() && !other.InMentalState
                && other.Position.InHorDistOf(station.Position, cells) && other.GetRoom() == room)
            .OrderBy(other => other.Position.DistanceToSquared(station.Position)).ToList();
    }

    /// <summary>The talk is over: what it taught, what it leaves, and what was said, in a letter and the Log.</summary>
    public static void Done(Pawn child, PassingShip ship, Thing station)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        asked.Add(ship.GetUniqueLoadID());
        List<Pawn> listeners = Listeners(child, station);
        Gain(child, rules.shipTalkLearning, 0);
        foreach (Pawn listener in listeners) Gain(listener, rules.shipTalkListenerLearning, 1);
        (string said, string first) = Transcript(child, listeners, ship);
        NamedArgument who = child.LabelShort.Named("CHILD"), where = ship.name.Named("SHIP");
        string text = (listeners.Count == 0 ? "PhobosRadioShips_TalkAlone".Translate(who, where)
            : "PhobosRadioShips_TalkWith".Translate(who, where, listeners.Select(other => other.LabelShort).ToCommaList(useAnd: true).Named("LISTENERS"))).Resolve();
        var children = new List<Pawn> { child };
        children.AddRange(listeners);
        Find.LetterStack.ReceiveLetter("PhobosRadioShips_TalkLabel".Translate(where), text + "\n\n" + said, LetterDefOf.PositiveEvent, new LookTargets(children));
        RadioLog.Add(RadioLogKind.Lesson, "PhobosRadioShips_LogTalk".Translate(who, where, first.Named("QUESTION")).Resolve());
        string variant = listeners.Count == 0 ? "alone" : "together";
        if (Seen.Wants("radio.ship-talk", child, variant))
            Seen.Note("radio.ship-talk", child, ship.name + ": " + first, variant,
                new[] { new KeyValuePair<string, double>("listeners", listeners.Count), new KeyValuePair<string, double>("learning", child.needs?.learning?.CurLevel ?? 0f) });
        OrbitShips.Worked(ship, child, station);
    }

    static void Gain(Pawn child, float learning, int stage)
    {
        child.needs?.learning?.Learn(learning);
        if (child.needs?.mood?.thoughts?.memories is not { } memories) return;
        var memory = (Thought_Memory)ThoughtMaker.MakeThought(OrbitShipDefOf.PhobosRadio_TalkedToShip);
        memory.SetForcedStage(stage);
        memories.TryGainMemory(memory);
    }

    /// <summary>Whoever answers aboard a ship: always the same name for the same ship.</summary>
    static string Crew(PassingShip ship)
    {
        Rand.PushState(OrbitShips.SeedOf(ship));
        try
        {
            Name name = PawnBioAndNameGenerator.GenerateFullPawnName(ThingDefOf.Human, gender: Rand.Bool ? Gender.Female : Gender.Male, forceNoNick: true);
            return name is NameTriple { First.Length: > 0 } full ? full.First : name.ToStringShort;
        }
        finally
        {
            Rand.PopState();
        }
    }

    /// <summary>What was said, and the first question of it: the crew's hello, the questions, each by the next child round the radio, with their answers, and goodbye.</summary>
    internal static (string Said, string First) Transcript(Pawn child, IReadOnlyList<Pawn> listeners, PassingShip ship)
    {
        RadioRulesDef rules = RadioRulesDef.Current;
        string crew = Crew(ship), first = "";
        var text = new StringBuilder();
        // What the last ship was asked about comes last.
        List<string> topics = rules.shipTalkTopics.InRandomOrder().OrderBy(topic => lastTopics.Contains(topic)).Take(rules.shipTalkQuestions).ToList();
        Line(crew, Write("hello", child.LabelShort));
        for (int i = 0; i < topics.Count; i++)
        {
            int turn = i % (listeners.Count + 1);
            string asks = (turn == 0 ? child : listeners[turn - 1]).LabelShort, question = Write("q_" + topics[i], asks);
            if (i == 0) first = question;
            Line(asks, question);
            Line(crew, Write("a_" + topics[i], asks));
        }
        Line(crew, Write("bye", child.LabelShort));
        lastTopics = topics;
        return (text.ToString().TrimEndNewlines(), first);

        void Line(string who, string words) =>
            text.AppendLine("PhobosRadioShips_Said".Translate(who.Colorize(ColoredText.NameColor).Named("WHO"), words.Named("WORDS")).Resolve());

        string Write(string part, string asks)
        {
            GrammarRequest request = default;
            request.Includes.Add(OrbitShipDefOf.PhobosRadio_ShipTalk);
            var facts = new HashSet<string>();
            void Fact(string name, string? value)
            {
                if (!value.NullOrEmpty() && facts.Add(name)) request.Rules.Add(new Rule_String(name, value));
            }
            Map map = child.Map;
            string? cargo = (ship as ITrader)?.Goods.Where(thing => thing is not Pawn).Select(thing => thing.def.label).Distinct().RandomElementWithFallback();
            Fact("child", asks);
            Fact("ship", ship.name);
            Fact("crew", crew);
            Fact("home", map.Parent.LabelCap);
            Fact("weather", map.weatherManager.curWeather.label);
            Fact("land", map.Biome.label);
            Fact("cargo", cargo);
            void Says(string name, bool is_) => request.Constants[name] = is_ ? "true" : "false";
            Says("hasCargo", !cargo.NullOrEmpty());
            Says("dark", GenCelestial.CurCelestialSunGlow(map) < 0.3f);
            Says("space", SpacePath.InSpace(map.Tile));
            request.customizer = new JointLetters.Least(used, facts);
            return GrammarResolver.Resolve(part, request, "PhobosRadio ship talk").Trim();
        }
    }
}
