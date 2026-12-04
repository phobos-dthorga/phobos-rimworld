using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>How far the colony has come with the signal that is not natural.</summary>
public enum OddStage { None, Heard, Sure, Read, Answered, Silent }

/// <summary>
/// The signal that is not natural (Radio 0.193.0; docs/development/radio-huge-telescopes.md, HT14; the owner's answer of 4 Dec 2026: danger may follow, on by default, with a warning first).
/// Once the colony has worked out enough tapes, a strip of the sky may hold one: a thin line that drifts. A tape of it, pointing away and back, rules home out; three more gather its pulses; laid
/// out, they are a picture, this world's own. Whoever sent it has also left something within reach: one of the game's own quests. Then the colony may answer, or not.
/// <para>Once a game. Saved: how far it has come, where it stands and who may come. Cost: nothing while nobody is expected; then one comparison an hour.</para>
/// </summary>
public static class OddSignal
{
    static OddStage stage;
    static int column, row, tapes, comesAt = -1;
    static bool friendly;
    static string telescope = "";

    public static OddStage Stage => stage;
    public static bool Listening => stage is OddStage.Heard or OddStage.Sure;
    public static int Tapes => tapes;
    /// <summary>How many more tapes of it there is a use for: those that rule home out, and those that gather its pulses.</summary>
    public static int TapesWanted => stage switch
    {
        OddStage.Heard => TelescopeRulesDef.Current.oddSureTapes + TelescopeRulesDef.Current.oddReadTapes - tapes,
        OddStage.Sure => TelescopeRulesDef.Current.oddReadTapes - tapes,
        _ => 0,
    };
    public static Vec3 Direction => SkySurveyRule.Direction(column, row);
    public static int Row => row;

    public static void Clear() => (stage, column, row, tapes, comesAt, friendly, telescope) = (OddStage.None, 0, 0, 0, -1, false, "");

    public static void ExposeData()
    {
        Scribe_Values.Look(ref stage, "PhobosOddStage");
        Scribe_Values.Look(ref column, "PhobosOddColumn");
        Scribe_Values.Look(ref row, "PhobosOddRow");
        Scribe_Values.Look(ref tapes, "PhobosOddTapes");
        Scribe_Values.Look(ref comesAt, "PhobosOddComesAt", -1);
        Scribe_Values.Look(ref friendly, "PhobosOddFriendly");
        Scribe_Values.Look(ref telescope, "PhobosOddTelescope", "");
    }

    /// <summary>Whether a tape of this strip may be the one it is first heard on.</summary>
    internal static bool MayBegin(int onRow) => stage == OddStage.None && TelescopeFinds.Read >= TelescopeRulesDef.Current.oddAfterTapes && Rand.Chance(TelescopeRulesDef.Current.oddChance);

    /// <summary>Something thin and drifting on a tape of the sky. Where it stands is drawn from the world's seed and the strip.</summary>
    internal static void Begin(SkyTape tape, Pawn reader)
    {
        (stage, row, tapes, telescope) = (OddStage.Heard, Mathf.Clamp(tape.target, 0, SkySurveyRule.Rows - 1), 0, tape.from);
        column = new SkyDice(SkySurvey.GalaxySeed, 6100 + row).Below(SkySurveyRule.Columns);
        Find.LetterStack.ReceiveLetter("PhobosRadioOdd_HeardLabel".Translate(), "PhobosRadioOdd_Heard".Translate(reader.LabelShort.Named("PAWN"), tape.from.Named("TELESCOPE")),
            LetterDefOf.NeutralEvent, reader);
        RadioLog.Add(RadioLogKind.World, "PhobosRadioOdd_LogHeard".Translate(reader.LabelShort.Named("PAWN")).Resolve());
        if (Seen.Wants("radio.odd-signal", reader, "heard")) Seen.Note("radio.odd-signal", reader, tape.from, "heard");
    }

    /// <summary>A tape of it worked out: one to rule home out, then those that gather its pulses. Whether it was news.</summary>
    internal static bool Heard(SkyTape tape, Pawn reader)
    {
        if (!Listening) return false;
        TelescopeRulesDef rules = TelescopeRulesDef.Current;
        tapes++;
        telescope = tape.from;
        if (stage == OddStage.Heard)
        {
            if (tapes < rules.oddSureTapes) return true;
            (stage, tapes) = (OddStage.Sure, 0);
            Find.LetterStack.ReceiveLetter("PhobosRadioOdd_SureLabel".Translate(), "PhobosRadioOdd_Sure".Translate(reader.LabelShort.Named("PAWN"), rules.oddReadTapes.Named("COUNT")),
                LetterDefOf.PositiveEvent, reader);
            if (Seen.Wants("radio.odd-signal", reader, "sure")) Seen.Note("radio.odd-signal", reader, tape.from, "sure");
            return true;
        }
        if (tapes >= rules.oddReadTapes) Read(reader);
        return true;
    }

    /// <summary>Its pulses lie in their rows: the picture, the page in the book, what was left within reach, and the question whether to answer.</summary>
    static void Read(Pawn reader)
    {
        stage = OddStage.Read;
        TelescopeFinds.FoundOdd(telescope, reader);
        foreach (Pawn colonist in PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists)
            colonist.needs?.mood?.thoughts?.memories?.TryGainMemory(TelescopeDefOf.PhobosRadio_SomebodyThere);
        bool quest = Leaves(reader);
        Ask(reader, quest);
        if (Seen.Wants("radio.odd-signal", reader, "read")) Seen.Note("radio.odd-signal", reader, quest ? "with a quest" : "with no quest", "read");
    }

    static void Ask(Pawn reader, bool quest)
    {
        if (LetterMaker.MakeLetter(DefDatabase<LetterDef>.GetNamed("PhobosRadio_OddSignalLetter")) is not ChoiceLetter_PhobosOddSignal letter) return;
        OddMessage message = TelescopeSky.Message;
        letter.Label = "PhobosRadioOdd_ReadLabel".Translate();
        letter.Text = "PhobosRadioOdd_Read".Translate(reader.LabelShort.Named("PAWN"), message.Pulses.Length.Named("PULSES"), message.Width.Named("WIDTH"), message.Height.Named("HEIGHT"),
                message.Planets.Named("PLANETS"), (message.TheirPlanet + 1).Named("THEIRS"), message.Legs.Named("LEGS")).Resolve()
            + (quest ? "\n\n" + "PhobosRadioOdd_ReadQuest".Translate().Resolve() : "")
            + "\n\n" + (RadioMod.Settings.oddSignalDanger ? "PhobosRadioOdd_Warning" : "PhobosRadioOdd_NoWarning").Translate().Resolve();
        letter.lookTargets = new LookTargets(reader);
        Find.LetterStack.ReceiveLetter(letter);
    }

    /// <summary>One of the game's own quests: with Odyssey one its orbital scanner could find, else any of its ordinary ones. False when the game had none to give.</summary>
    static bool Leaves(Pawn reader)
    {
        Map? home = reader.MapHeld ?? Find.AnyPlayerHomeMap;
        if (home == null) return false;
        try
        {
            float points = StorytellerUtility.DefaultThreatPointsNow(home);
            var slate = new Slate();
            slate.Set("points", points);
            slate.Set("discoveryMethod", "PhobosRadioOdd_QuestFrom".Translate(reader.LabelShort.Named("PAWN")).Resolve());
            List<QuestScriptDef> scanner = QuestUtility.GetGiverQuests(QuestGiverTag.OrbitalScanner).Where(quest => quest.CanRun(slate, home)).ToList();
            QuestScriptDef? script = scanner.Count > 0
                ? scanner.RandomElementByWeight(quest => Mathf.Max(0.01f, NaturalRandomQuestChooser.GetNaturalRandomSelectionWeight(quest, points, Find.World.StoryState)))
                : NaturalRandomQuestChooser.ChooseNaturalRandomQuest(points, home);
            if (script == null) return false;
            Quest made = QuestUtility.GenerateQuestAndMakeAvailable(script, slate);
            if (!made.hidden && script.sendAvailableLetter) QuestUtility.SendLetterQuestAvailable(made, slate.Get<string>("discoveryMethod"));
            return true;
        }
        catch (System.Exception e)
        {
            // A quest is another author's as often as the game's: one that cannot be made costs the colony nothing else.
            RadioMod.Logger.Warn("The signal's quest could not be made: " + e.Message);
            return false;
        }
    }

    // ---- Answering ----

    /// <summary>The colony answers, with everything it has. Who comes, if anybody, is settled now and told to nobody.</summary>
    public static void Answer()
    {
        if (stage != OddStage.Read && stage != OddStage.Silent) return;
        stage = OddStage.Answered;
        TelescopeRulesDef rules = TelescopeRulesDef.Current;
        if (RadioMod.Settings.oddSignalDanger)
        {
            comesAt = Find.TickManager.TicksGame + Mathf.RoundToInt(rules.oddVisitDays.RandomInRange * GenDate.TicksPerDay);
            friendly = Rand.Chance(rules.oddFriendlyChance);
        }
        Messages.Message("PhobosRadioOdd_Answered".Translate().Resolve(), MessageTypeDefOf.NeutralEvent);
        RadioLog.Add(RadioLogKind.World, "PhobosRadioOdd_LogAnswered".Translate().Resolve());
        if (Seen.Wants("radio.odd-signal", null, "answered")) Seen.Note("radio.odd-signal", null, comesAt < 0 ? "nobody will come" : friendly ? "friendly" : "not friendly", "answered");
    }

    public static void StaySilent()
    {
        if (stage == OddStage.Read) stage = OddStage.Silent;
    }

    public static void Hourly()
    {
        if (comesAt < 0 || Find.TickManager.TicksGame < comesAt) return;
        // Turned off meanwhile: whoever was on their way passes by.
        if (!RadioMod.Settings.oddSignalDanger) comesAt = -1;
        else if (Find.Maps.Where(map => map.IsPlayerHome && !map.IsPocketMap).OrderByDescending(map => Telescopes.All.Any(one => one.TelescopeMap == map)).FirstOrDefault() is { } home)
        {
            // With no way onto the map just now, they try again some hours later.
            comesAt = Come(home) ? -1 : Find.TickManager.TicksGame + 6 * GenDate.TicksPerHour;
        }
    }

    /// <summary>Whoever answers comes. False when the game found no way for them to.</summary>
    internal static bool Come(Map home)
    {
        if (friendly)
        {
            List<Thing> gifts = ThingSetMakerDefOf.Reward_ItemsStandard.root.Generate(new ThingSetMakerParams { totalMarketValueRange = new FloatRange(1100f, 2200f), techLevel = TechLevel.Ultra });
            IntVec3 at = DropCellFinder.TradeDropSpot(home);
            DropPodUtility.DropThingsNear(at, home, gifts, canRoofPunch: false, forbid: false);
            Find.LetterStack.ReceiveLetter("PhobosRadioOdd_FriendsLabel".Translate(), "PhobosRadioOdd_Friends".Translate(GenLabel.ThingsLabel(gifts).Named("GIFTS")), LetterDefOf.PositiveEvent, new TargetInfo(at, home));
        }
        else
        {
            IncidentParms parms = StorytellerUtility.DefaultParmsNow(IncidentCategoryDefOf.ThreatBig, home);
            parms.forced = true;
            parms.faction = Faction.OfMechanoids;
            parms.raidArrivalMode = PawnsArrivalModeDefOf.EdgeDrop;
            parms.customLetterLabel = "PhobosRadioOdd_FoesLabel".Translate();
            parms.customLetterText = "PhobosRadioOdd_Foes".Translate();
            // With no mechanoids in this world, whoever the game finds comes instead.
            if (parms.faction == null) parms.raidArrivalMode = null;
            if (!IncidentDefOf.RaidEnemy.Worker.TryExecute(parms)) return false;
        }
        if (Seen.Wants("radio.odd-signal", null, "came")) Seen.Note("radio.odd-signal", null, friendly ? "friendly" : "not friendly", "came");
        return true;
    }

    // ---- Testing ----

    internal static void Force(OddStage to, bool comesFriendly)
    {
        if (to == OddStage.Answered)
        {
            friendly = comesFriendly;
            if (Find.CurrentMap is { } map) Come(map);
            return;
        }
        if (Find.CurrentMap?.mapPawns.FreeColonistsSpawned.FirstOrDefault() is not { } reader) return;
        if (stage == OddStage.None) Begin(new SkyTape { target = 30, from = "PhobosRadioTelescope_Telescope".Translate() }, reader);
        else if (stage is OddStage.Read or OddStage.Silent or OddStage.Answered) Ask(reader, quest: false);
        else
        {
            tapes = 99;
            Heard(new SkyTape { subject = TelescopeSubject.Odd, from = telescope }, reader);
        }
    }
}

/// <summary>The question whether to answer whoever sent the signal. It stays until it is settled.</summary>
public class ChoiceLetter_PhobosOddSignal : ChoiceLetter
{
    public override bool CanDismissWithRightClick => false;
    public override bool CanShowInLetterStack => base.CanShowInLetterStack && OddSignal.Stage == OddStage.Read;

    public override IEnumerable<DiaOption> Choices
    {
        get
        {
            if (ArchivedOnly || OddSignal.Stage != OddStage.Read)
            {
                yield return Option_Close;
                yield break;
            }
            yield return new DiaOption("PhobosRadioOdd_Look".Translate()) { action = () => UI.Window_Telescope.Open(UI.TelescopeScreen.Odd), resolveTree = true };
            yield return new DiaOption("PhobosRadioOdd_YesAnswer".Translate()) { action = () => Settle(OddSignal.Answer), resolveTree = true };
            yield return new DiaOption("PhobosRadioOdd_NoAnswer".Translate()) { action = () => Settle(OddSignal.StaySilent), resolveTree = true };
            yield return Option_Postpone;
        }
    }

    void Settle(System.Action how)
    {
        how();
        Find.LetterStack.RemoveLetter(this);
    }
}
