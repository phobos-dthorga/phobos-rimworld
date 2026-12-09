using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A radio contest announced or running (Radio 0.119.0), and the colony's entry so far.</summary>
public sealed class ContestRun : IExposable
{
    public ContestDef? Def;
    public int StartsTick;
    public int EndsTick;
    public bool StartSaid;
    public int Contacts;
    public List<int> Worked = new();
    public List<string> Areas = new();
    public List<string> Operators = new();
    public int Next;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref Def, "PhobosContestDef");
        Scribe_Values.Look(ref StartsTick, "PhobosContestStarts");
        Scribe_Values.Look(ref EndsTick, "PhobosContestEnds");
        Scribe_Values.Look(ref StartSaid, "PhobosContestStartSaid");
        Scribe_Values.Look(ref Contacts, "PhobosContestContacts");
        Scribe_Collections.Look(ref Worked, "PhobosContestWorked", LookMode.Value);
        Scribe_Collections.Look(ref Areas, "PhobosContestAreas", LookMode.Value);
        Scribe_Collections.Look(ref Operators, "PhobosContestOperators", LookMode.Value);
        Scribe_Values.Look(ref Next, "PhobosContestNext");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            Worked ??= new List<int>();
            Areas ??= new List<string>();
            Operators ??= new List<string>();
        }
    }

    public bool OnAir => Find.TickManager.TicksGame >= StartsTick && Find.TickManager.TicksGame < EndsTick;
    public string Label => Def?.label ?? "?";
    public int Score => ContestRule.Score(Contacts, Areas.Count);
}

/// <summary>
/// Radio contests (Radio 0.119.0; docs/development/radio-contests-and-expeditions.md, the owner's cards of 1 Dec 2026: entered or left alone
/// per contest, crowding on with a setting, its rate a setting). A letter days ahead; while it runs its bands are crowded (HF's noise up by
/// the contest's figure, the setting <c>contestCrowding</c>), more listener cards come in, and a colonist may sit at an HF station working
/// it (<see cref="Try"/>). At its end an entry's score (contacts times areas) is placed against the contest's field and its certificate goes
/// to the bureau.
/// <para>
/// Radio 0.264.0 (docs/development/radio-from-orbit.md, OH9): a home in orbit enters a contest on VHF and UHF, scoring the towns in its
/// footprint (with circling on, during its passes: <see cref="SpacePath.InView(PlanetTile, PlanetTile)"/>); an HF contest stays the
/// ground's, as skywave. A contest is announced only when a home has a station on its bands.
/// </para>
/// <para>Cost: once a game hour, one roll while none is planned; while a colonist works it, a few links every half hour. The crowding is a
/// lookup on HF's noise. Nothing per tick.</para>
/// </summary>
public static class RadioContests
{
    public static readonly int[] PerYearPresets = { 0, 2, 4, 8 };
    public const int NoticeDaysMin = 2, NoticeDaysMax = 4;
    /// <summary>Towns weighed a try, a sitting's length and a try's interval (authored).</summary>
    public const int TownsATry = 4, SittingTicks = GenDate.TicksPerHour * 4, TryTicks = GenDate.TicksPerHour / 2;

    public static ContestRun? Current;

    public static void Clear() => Current = null;

    public static void ExposeData() => Scribe_Deep.Look(ref Current, "PhobosRadioContest");

    public static bool Running => Current is { OnAir: true };

    /// <summary>How much a running contest raises HF's noise on this band, in dB: 0 off its bands, with none running, or with crowding off.</summary>
    public static double CrowdingDb(BandDef band) =>
        RadioMod.Settings.contestCrowding && Current is { OnAir: true, Def: { } def } && def.bands.Contains(band) ? def.crowdingDb : 0;

    public static void Hourly()
    {
        int now = Find.TickManager.TicksGame;
        if (Current is { } run)
        {
            if (now >= run.EndsTick) Finish(run);
            else if (!run.StartSaid && now >= run.StartsTick)
            {
                run.StartSaid = true;
                Say("PhobosRadioContest_Started", run);
            }
            return;
        }
        int perYear = RadioMod.Settings.contestsPerYear;
        if (perYear <= 0 || !Rand.MTBEventOccurs(GenDate.DaysPerYear / (float)perYear, GenDate.TicksPerDay, GenDate.TicksPerHour)) return;
        if (!DefDatabase<ContestDef>.AllDefsListForReading.Where(Enterable).TryRandomElement(out ContestDef def)) return;
        int starts = now + Rand.RangeInclusive(NoticeDaysMin, NoticeDaysMax) * GenDate.TicksPerDay;
        Current = new ContestRun { Def = def, StartsTick = starts, EndsTick = starts + (int)(def.durationDays * GenDate.TicksPerDay) };
        string bands = string.Join(", ", def.bands.Select(b => b.label));
        string text = "PhobosRadioContest_Text".Translate(def.LabelCap.Named("CONTEST"), ((starts - now) / GenDate.TicksPerDay).Named("DAYS"),
            def.durationDays.ToString("0.#").Named("LENGTH"), bands.Named("BANDS"), def.description.Named("ABOUT")).Resolve();
        if (RadioMod.Settings.contestCrowding && def.crowdingDb > 0) text += "\n\n" + "PhobosRadioContest_Crowding".Translate(def.crowdingDb.ToString("0").Named("DB")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadioContest_Label".Translate(def.LabelCap.Named("CONTEST")), text, LetterDefOf.NeutralEvent);
        RadioLog.Add(RadioLogKind.World, text);
        if (Seen.Wants("radio.contest-announced", null, def.defName)) Seen.Note("radio.contest-announced", null, def.label, def.defName);
    }

    /// <summary>
    /// Whether a home could enter it (Radio 0.264.0; before it, any HF station): a station on its bands, at a home it could be worked from:
    /// on the ground for an HF contest, in orbit for one that asks for it.
    /// </summary>
    static bool Enterable(ContestDef def)
    {
        foreach (Map map in Find.Maps)
        {
            if (!WorldPlaces.PlayersPlace(map) || (SpacePath.InSpace(map.Tile) ? def.Skywave && !def.bands.Any(Upward) : def.onlyWithHomeInOrbit)) continue;
            if (RadioNet.For(map).Stations.Any(s => s.Bands.Any(def.bands.Contains))) return true;
        }
        return false;
    }

    /// <summary>A band that reaches between the ground and orbit by line of sight: above HF.</summary>
    static bool Upward(BandDef band) => band.path != BandPath.Hf;

    static void Say(string key, ContestRun run)
    {
        string text = key.Translate(run.Label.Named("CONTEST")).Resolve();
        Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
        RadioLog.Add(RadioLogKind.World, text);
    }

    static void Finish(ContestRun run)
    {
        Current = null;
        if (run.Contacts <= 0 || run.Def is not { } def)
        {
            Say("PhobosRadioContest_Ended", run);
            return;
        }
        int score = run.Score;
        int placing = ContestRule.Placing(score, def.middleScore, def.field);
        string certificate = "PhobosRadioContest_Certificate".Translate(def.LabelCap.Named("CONTEST"), score.Named("SCORE"), placing.Named("PLACE"),
            def.field.Named("FIELD")).Resolve();
        RadioQsl.PostCertificate(certificate);
        string text = "PhobosRadioContest_ResultText".Translate(def.LabelCap.Named("CONTEST"), run.Contacts.Named("CONTACTS"), run.Areas.Count.Named("AREAS"),
            score.Named("SCORE"), placing.Named("PLACE"), def.field.Named("FIELD"), string.Join(", ", run.Operators).Named("OPERATORS")).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosRadioContest_ResultLabel".Translate(def.LabelCap.Named("CONTEST")), text, LetterDefOf.PositiveEvent);
        RadioLog.Add(RadioLogKind.World, text);
        if (Seen.Wants("radio.contest-result", null))
            Seen.Note("radio.contest-result", null, def.label + ": " + score + " points, " + placing + " of " + def.field, null,
                new[] { new KeyValuePair<string, double>("placing", placing), new KeyValuePair<string, double>("score", score) });
    }

    /// <summary>Why a colonist cannot work the contest from this station now, or null.</summary>
    public static string? Refusal(CompRadio station)
    {
        if (Current is not { Def: { } def } run) return "PhobosRadioContest_None".Translate();
        if (!run.OnAir) return "PhobosRadioContest_NotYet".Translate(((run.StartsTick - Find.TickManager.TicksGame) / (float)GenDate.TicksPerDay).ToString("0.#").Named("DAYS"));
        if (!station.Bands.Any(def.bands.Contains)) return "PhobosRadioContest_NoBand".Translate();
        // Radio 0.264.0 (OH9): from orbit, only above HF; HF contacts go by the sky's bounce, which the ionosphere keeps below it.
        if (station.parent.Map is { } map && SpacePath.InSpace(map.Tile) && !station.Bands.Any(band => Upward(band) && def.bands.Contains(band)))
            return "PhobosRadioContest_OrbitHf".Translate();
        return null;
    }

    /// <summary>
    /// A colonist's sitting at the contest has ended (Radio 0.135.0: one ending for the desk and the hand-held): what they made and the run's
    /// totals, and a good memory when they made any.
    /// </summary>
    public static void SittingEnded(Pawn pawn, int made)
    {
        RadioOnAir.Release(pawn);
        if (Current is not { } run) return;
        Messages.Message("PhobosRadioContest_Sitting".Translate(pawn.LabelShort.Named("PAWN"), made.Named("MADE"), run.Contacts.Named("TOTAL"),
            run.Areas.Count.Named("AREAS"), run.Score.Named("SCORE")).Resolve(), new LookTargets(pawn), MessageTypeDefOf.NeutralEvent, historical: false);
        if (made > 0 && DefDatabase<ThoughtDef>.GetNamedSilentFail("PhobosRadio_WorkedContest") is { } thought)
            pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(thought);
    }

    /// <summary>
    /// One half hour of a colonist working the contest from a station: a few towns with radio weighed in turn, each worked once when the
    /// link holds on a contest band, and, while any contest band is open, the other contest stations a good talker reaches. Returns the
    /// contacts made.
    /// </summary>
    public static int Try(CompRadio station, Pawn op)
    {
        if (Current is not { OnAir: true, Def: { } def } run || station.parent.Map is not { } map) return 0;
        // Radio 0.264.0 (OH9): from orbit, the bands above HF to the towns in view below; on the ground, as before.
        bool up = SpacePath.InSpace(map.Tile);
        if (!up && !WorldPlaces.OnSurface(map.Tile)) return 0;
        bool skywave = def.Skywave && !up;
        List<BandDef> bands = up ? def.bands.Where(Upward).ToList() : def.bands;
        if (bands.Count == 0) return 0;
        op.skills?.Learn(SkillDefOf.Social, 20f);
        if (!run.Operators.Contains(op.LabelShort)) run.Operators.Add(op.LabelShort);
        var rules = RadioRulesDef.Current;
        // Radio 0.138.0 (HP1): the antennas nobody else is on; with none, they listen and wait.
        List<RadioEndpoint> ours = RadioNet.StationEndpoints(station, RadioMod.Settings.metresPerCell)
            .Where(end => end.Bands.Any(bands.Contains) && RadioOnAir.UserOf(map, end, op) == null).ToList();
        if (ours.Count == 0) return 0;
        RadioEndpoint used = ours.MaxBy(end => end.Bands.Where(bands.Contains).Max(end.GainOn))!;
        var towns = Find.WorldObjects.Settlements.Where(st => st.Faction is { IsPlayer: false } && SpacePath.InView(st.Tile, map.Tile)
            && !run.Worked.Contains(st.ID) && SettlementRadios.EndOf(st)?.End.Bands.Any(bands.Contains) == true).OrderBy(st => st.ID).ToList();
        int made = 0;
        for (int i = 0; i < System.Math.Min(TownsATry, towns.Count); i++)
        {
            Settlement town = towns[(run.Next + i) % towns.Count];
            if (SettlementRadios.EndOf(town) is not { } theirs || OnContestBands(theirs.End, bands) is not { } far) continue;
            bool through = false;
            foreach (RadioEndpoint end in ours)
                if ((skywave ? LinkBudgetService.EvaluateHfWorld(end, map.Tile, RelayNode.SiteOf(map.Tile), far, town.Tile, theirs.SiteMetres, rules)
                        : LinkBudgetService.EvaluateWorld(end, map.Tile, RelayNode.SiteOf(map.Tile), far, town.Tile, theirs.SiteMetres, rules, out _)) is { InTouch: true })
                {
                    through = true;
                    used = end;
                    break;
                }
            if (!through) continue;
            run.Worked.Add(town.ID);
            TownRadios.Heard(town, far.Bands[0]);
            string area = QslCalls.AreaOf(town.Tile);
            if (area.Length > 0 && !run.Areas.Contains(area)) run.Areas.Add(area);
            made++;
        }
        run.Next += TownsATry;
        RadioOnAir.Hold(op, used, bands.FirstOrDefault(used.Bands.Contains), TryTicks + RadioCallsOnTheGo.LookTicks);
        // The other contest stations, which no town stands for: as many as a talker of this skill works in half an hour while a band is open;
        // above HF (Radio 0.264.0), only while some town below is worked, as the stations in the footprint come with it [A].
        if (made > 0 || skywave && AnyBandOpen(map, def))
        {
            int social = op.skills?.GetSkill(SkillDefOf.Social)?.Level ?? 0;
            made += Rand.RangeInclusive(0, 2 + social / 4);
        }
        run.Contacts += made;
        // Test row 2016: contacts made from orbit (OH9).
        if (made > 0 && up && Seen.Wants("radio.contest-orbit", station.parent))
            Seen.Note("radio.contest-orbit", station.parent, made + " contacts by " + op.LabelShort + " on " + def.label, null,
                new[] { new KeyValuePair<string, double>("contacts", made) });
        if (made > 0 && Seen.Wants("radio.contest-contact", station.parent))
            Seen.Note("radio.contest-contact", station.parent, made + " contacts by " + op.LabelShort, null,
                new[] { new KeyValuePair<string, double>("contacts", made) });
        return made;
    }

    static bool AnyBandOpen(Map map, ContestDef def)
    {
        foreach (HfForecast.Outlook outlook in HfForecast.Outlooks(map))
            if (def.bands.Contains(outlook.Band) && outlook.ByDistance.Any(r => r.Open)) return true;
        return false;
    }

    /// <summary>A town's set narrowed to the contest's bands worked from here, or null with none in common.</summary>
    static RadioEndpoint? OnContestBands(RadioEndpoint end, List<BandDef> worked)
    {
        var bands = end.Bands.Where(worked.Contains).ToList();
        if (bands.Count == 0 || end.Thing.TryGetComp<CompRadio>() is not { } radio) return null;
        return new RadioEndpoint(end.Thing, IntVec3.Zero, radio, bands, end.AntennaHeightMetres, end.AntennaGainDbi, new List<FeedSegment>(), end.AntennaLabel);
    }
}
