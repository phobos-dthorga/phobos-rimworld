using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.Grammar;

namespace Phobos.Radio.Services;

/// <summary>Who does the research in a town: their name and how they write.</summary>
public sealed record JointResearcher(string Name, JointMannerDef? Manner);

/// <summary>
/// The one researcher each town has (Radio 0.160.0; docs/development/radio-data-links.md, DL65), made from the town's own number and the world's seed, so a town's
/// is the same whenever it is asked about. Their name is of their faction's own people. Once a project is begun with them, the name is saved with it.
/// <para>Cost: a name made once a town a session, when its row is first shown.</para>
/// </summary>
public static class JointResearchers
{
    static readonly Dictionary<int, JointResearcher> known = new();

    public static void Clear() => known.Clear();

    public static int SeedOf(Settlement town) => Gen.HashCombineInt(town.ID, Find.World.info.Seed);

    public static JointResearcher Of(Settlement town)
    {
        if (JointResearch.PartnerOf(town) is { } partner) return new JointResearcher(partner.researcher, partner.manner);
        if (known.TryGetValue(town.ID, out JointResearcher? person)) return person;
        Rand.PushState(SeedOf(town));
        try
        {
            // An elder is like no other town's researcher.
            bool elder = JointJourneys.NoRadio(town);
            return known[town.ID] = new JointResearcher(NameFor(town.Faction), DefDatabase<JointMannerDef>.AllDefsListForReading.Where(manner => manner.elder == elder)
                .RandomElementByWeightWithFallback(manner => manner!.commonality));
        }
        finally
        {
            Rand.PopState();
        }
    }

    static string NameFor(Faction? faction)
    {
        Gender gender = Rand.Bool ? Gender.Female : Gender.Male;
        CultureDef? culture = faction?.ideos?.PrimaryCulture ?? faction?.def.allowedCultures?.FirstOrDefault();
        Name name = PawnBioAndNameGenerator.GenerateFullPawnName(ThingDefOf.Human, primaryCulture: culture, gender: gender, forceNoNick: true);
        return name is NameTriple { First.Length: > 0, Last.Length: > 0 } full ? full.First + " " + full.Last : name.ToStringShort;
    }
}

/// <summary>
/// A researcher's letters (DL66): put together by the game's grammar from rule packs in XML, and fed what really happened. Written once, when the notes come home,
/// and kept as written. A line comes back only when every other that fits has been used as often (<see cref="JointPartner.used"/>).
/// <para>Cost: one run of the grammar a letter.</para>
/// </summary>
public static class JointLetters
{
    /// <summary>Days from sending to notes home after which a round counts as slow in a letter (authored).</summary>
    const float SlowDays = 4f;

    /// <summary>Prefers the lines this researcher has used least. Facts (a name, a time) are not lines, and are not remembered.</summary>
    sealed class Least(Dictionary<int, int> used, HashSet<string> facts) : GrammarRequest.ICustomizer
    {
        static int KeyOf(Rule rule) => GenText.StableStringHash(rule.keyword + "|" + rule.Generate());

        public int PriorityBucket(Rule rule) => 1000000 - used.GetValueOrDefault(KeyOf(rule));
        public void Notify_RuleUsed(Rule rule)
        {
            if (!facts.Contains(rule.keyword)) used[KeyOf(rule)] = used.GetValueOrDefault(KeyOf(rule)) + 1;
        }
        public bool ValidateRule(Rule rule) => true;
    }

    internal static string Write(JointPartner partner, JointRound round, WorldObject_PhobosSatellite? satellite, Map home, bool done, bool paper, bool again)
    {
        float days = (Find.TickManager.TicksAbs - round.sentAt) / (float)GenDate.TicksPerDay;
        return Write(partner, round, done, paper, days, satellite, home, again, JointJourneys.NoRadio(partner.town), Gen.HashCombineInt(partner.id * 397 + partner.rounds, (int)round.sentAt));
    }

    static string Write(JointPartner partner, JointRound round, bool done, bool paper, float days, WorldObject_PhobosSatellite? satellite, Map home, bool again, bool elder, int seed)
    {
        if (partner.manner?.words is not { } words) return "";
        (ResearchProjectDef? project, string colonist, float worth, JointAsk? brought) = (round.project, round.colonist, round.worth, round.brought);
        JointAsk? ask = worth > 0f ? partner.ask : null;
        // What was asked for before Radio 0.165.0, or by a mod that is gone, has no words to be thanked in.
        if (brought?.def?.thanks == null) brought = null;
        Rand.PushState(seed);
        try
        {
            GrammarRequest request = default;
            request.Includes.Add(JointResearchDefOf.PhobosRadio_JointLetter);
            request.Includes.Add(words);
            if (ask?.def?.words is { } asking) request.Includes.Add(asking);
            if (brought?.def?.thanks is { } thanking) request.Includes.Add(thanking);
            var facts = new HashSet<string>();
            void Fact(string name, string? text)
            {
                if (!text.NullOrEmpty() && facts.Add(name)) request.Rules.Add(new Rule_String(name, text));
            }
            string? thing = ThingOf(project);
            Fact("researcher", partner.researcher);
            Fact("colonist", colonist);
            Fact("home", home.Parent.Label);
            Fact("town", partner.townName);
            Fact("faction", partner.faction?.Name);
            Fact("project", project?.label);
            Fact("thing", thing);
            Fact("field", JointFields.Of(project)?.label);
            Fact("satellite", satellite?.Label);
            Fact("visitor", round.visitor);
            Fact("time", ((int)(days * GenDate.TicksPerDay)).ToStringTicksToPeriod());
            Fact("weather", home.weatherManager?.curWeather?.label);
            if (ask != null)
            {
                Fact("asked", JointAsks.Asked(partner, ask));
                Fact("count", UnityEngine.Mathf.CeilToInt(ask.need).ToString());
            }
            if (brought != null)
            {
                Fact("gave", JointAsks.Asked(partner, brought));
                Fact("helper", brought.helper);
                Fact("noted", brought.Noted);
            }
            SkillDef? learnt = done && FactionDoctors.On && partner.faction is { } theirs && FactionDoctors.LevelOf(theirs) > 0 ? JointFields.Of(project)?.helperSkill : null;
            if (learnt != null) Fact("role", (learnt == SkillDefOf.Medicine ? "PhobosRadioJoint_RoleDoctor" : "PhobosRadioJoint_RoleMechanic").Translate().Resolve());
            float warmth = partner.town is { } town ? GenTemperature.GetTemperatureFromSeasonAtTile(Find.TickManager.TicksAbs, town.Tile) : 15f;
            void Says(string name, bool is_) => request.Constants[name] = is_ ? "true" : "false";
            request.Constants["trust"] = (partner.Trust < 0.34f ? 0 : partner.Trust < 1f ? 1 : 2).ToString();
            request.Constants["way"] = round.way switch { JointWay.Voice => "voice", JointWay.Road => "road", _ => "mail" };
            Says("elder", elder);
            Says("hasVisitor", round.visitor.Length > 0);
            Says("hasColonist", !colonist.NullOrEmpty());
            Says("hasThing", thing != null);
            Says("cold", warmth < 0f);
            Says("hot", warmth > 30f);
            Says("high", satellite is { Geostationary: true });
            Says("slow", days > SlowDays);
            Says("done", done);
            Says("asks", ask != null);
            Says("again", again);
            Says("hasThanks", brought != null);
            Says("hasHelper", brought is { helper.Length: > 0 });
            Says("hasNoted", brought?.Noted != null);
            Says("learnt", learnt != null);
            Says("inField", JointFields.GoodAt(partner.town, project));
            Says("hasPaper", paper);
            request.customizer = new Least(partner.used, facts);
            return GrammarResolver.Resolve("r_letter", request, "PhobosRadio joint letter").Trim();
        }
        finally
        {
            Rand.PopState();
        }
    }

    /// <summary>One thing the project would let the colony make or build, in words; null when it unlocks nothing with a name.</summary>
    internal static string? ThingOf(ResearchProjectDef? project) =>
        project?.UnlockedDefs?.Where(def => def is ThingDef or TerrainDef && !def.label.NullOrEmpty()).RandomElementWithFallback()?.label;

    /// <summary>For testing: letters of every manner at each degree of trust, by each way its towns are written to, on projects that could be begun now.</summary>
    internal static string Samples(Map home)
    {
        var text = new StringBuilder();
        List<ResearchProjectDef> projects = DefDatabase<ResearchProjectDef>.AllDefsListForReading.Where(JointResearch.Possible).ToList();
        List<Settlement> towns = Find.WorldObjects.Settlements.Where(each => each.Faction is { IsPlayer: false }).ToList();
        if (projects.Count == 0 || towns.Count == 0) return "No project to write about, or no town to write from.";
        string colonist = home.mapPawns.FreeColonistsSpawned.FirstOrDefault()?.LabelShort ?? "";
        foreach (JointMannerDef manner in DefDatabase<JointMannerDef>.AllDefsListForReading)
        {
            // A town of the right sort where the world has one, so that what it knows and asks for fits.
            Settlement town = towns.FirstOrDefault(each => JointJourneys.NoRadio(each) == manner.elder) ?? towns[0];
            foreach (float sent in new[] { 0f, 1.5f, 3f })
            {
                var partner = new JointPartner { town = town, faction = town.Faction, townName = town.Label, researcher = JointResearchers.Of(town).Name, manner = manner, sent = sent, home = home.Parent };
                foreach (JointWay way in manner.elder ? new[] { JointWay.Voice, JointWay.Road } : new[] { JointWay.Mail, JointWay.Voice, JointWay.Road })
                {
                    bool done = way == JointWay.Road;
                    // Something else asked for, and thanked for, in each.
                    JointAsk brought = JointAsks.New(partner, home, 60f, 1000f);
                    brought.helper = colonist;
                    partner.ask = JointAsks.New(partner, home, 60f, 1000f);
                    var round = new JointRound { way = way, project = projects.RandomElement(), colonist = colonist, visitor = way == JointWay.Mail ? "" : colonist, worth = 100f, brought = brought };
                    text.AppendLine("--- " + manner.LabelCap + ", " + JointResearch.TrustText(partner.Trust) + ", by " + way + "; thanks for: " + brought.def?.label + "; asks for: " + partner.ask.def?.label)
                        .AppendLine(Write(partner, round, done, done, done ? 5f : 1f, null, home, false, manner.elder, Rand.Int)).AppendLine();
                }
            }
        }
        return text.ToString();
    }
}
