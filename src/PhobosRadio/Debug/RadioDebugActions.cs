using System.Collections.Generic;
using System.Linq;
using System.Text;
using LudeonTK;
using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio;

/// <summary>Readouts in the dev menu, and a few actions that set up a test (each says so). Most change no saved state.</summary>
public static class RadioDebugActions
{
    private const string Category = "Phobos Radio";

    /// <summary>Select people: logs each one's best radio link, in engineer's figures, or that they reach no station. Reads
    /// only.</summary>
    [DebugAction(Category, "Log link budgets of selected pawns", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void LogSelectedLinks()
    {
        var map = Find.CurrentMap;
        if (map == null) return;
        var net = RadioNet.For(map);
        var sb = new StringBuilder();
        foreach (var selected in Find.Selector.SelectedObjects)
        {
            if (selected is not Pawn pawn) continue;
            sb.AppendLine(pawn.LabelShortCap);
            if (net.TryGetBest(pawn, out var link) && link != null)
            {
                sb.AppendLine(LinkText.Describe(link, DisplayMode.Engineer));
            }
            else
            {
                sb.AppendLine("  " + "PhobosRadio_NoStation".Translate());
            }
        }
        Log.Message(sb.Length == 0 ? "[PhobosRadio] No pawn selected." : "[PhobosRadio]\n" + sb);
    }

    /// <summary>Click a cell on the map: logs the local radio noise there and the loss its roof gives. Reads only.</summary>
    [DebugAction(Category, "Log noise at cell", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void LogNoiseAtCell()
    {
        var map = Find.CurrentMap;
        if (map == null) return;
        var cell = Verse.UI.MouseCell();
        var noise = RadioNet.For(map).NoiseAt(cell);
        var roof = ObstructionService.RoofLossDb(map, cell, RadioRulesDef.Current);
        Log.Message($"[PhobosRadio] {cell}: local noise {(double.IsNegativeInfinity(noise) ? "none" : noise.ToString("0.0") + " dBm")}, roof loss {roof:0} dB");
    }

    /// <summary>
    /// The coverage overlay's cost on this colony (Radio 0.2.0): one whole pass for each selected station or antenna, timed. Performance is
    /// the mod's first concern, so this is how its rules' budget is tuned. It pauses the game for as long as the pass takes.
    /// </summary>
    [DebugAction(Category, "Time coverage of selected station or antenna", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void TimeCoverage()
    {
        var map = Find.CurrentMap;
        if (map == null) return;
        var coverage = RadioCoverage.For(map);
        var sb = new StringBuilder();
        foreach (var selected in Find.Selector.SelectedObjects)
        {
            if (selected is not Thing thing || (thing.TryGetComp<CompRadio>()?.Props.isStation != true && thing.TryGetComp<CompAntenna>() == null)) continue;
            var (milliseconds, cells, ends) = coverage.TimeFullPass(thing);
            var budget = RadioRulesDef.Current.coverageBudgetMsPerFrame;
            sb.AppendLine($"  {thing.LabelCap}: {cells} cells through {ends} antenna(s) in {milliseconds:0.0} ms " +
                          $"({(cells == 0 ? 0 : milliseconds * 1000 / cells):0.0} µs a cell); about {milliseconds / budget:0} frames at {budget} ms a frame");
        }
        Log.Message(sb.Length == 0
            ? "[PhobosRadio] Select a base station or an antenna first."
            : $"[PhobosRadio] Coverage, one whole pass ({map.Size.x} x {map.Size.z} map):\n{sb}");
    }

    /// <summary>Marks the current map's radio net to be worked out again from its stations and antennas at its next use. Nothing saved
    /// changes.</summary>
    [DebugAction(Category, "Recompute radio net now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RecomputeNow()
    {
        var map = Find.CurrentMap;
        if (map == null) return;
        RadioNet.For(map).MarkDirty();
        Log.Message("[PhobosRadio] Net marked for recompute.");
    }

    /// <summary>Radio 0.634.0: a full coat of soot on the aerial of each selected stack, for testing how it weakens and is wiped down.</summary>
    [DebugAction(Category, "Soot up selected stack's aerial", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void SootStackAerial()
    {
        int sooted = 0;
        foreach (object selected in Find.Selector.SelectedObjects)
        {
            if (selected is not Thing thing || thing.TryGetComp<CompStackAerial>() is not { Fitted: true } aerial) continue;
            aerial.DebugSoot();
            sooted++;
        }
        Log.Message(sooted == 0 ? "[PhobosRadio] Select a stack with an aerial first." : $"[PhobosRadio] Sooted {sooted} aerial(s).");
    }

    /// <summary>Radio 0.144.0: finishes the leg every piece of satellite mail is on, for testing.</summary>
    [DebugAction(Category, "Satellite mail: finish this leg", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void FinishMailLegs() => Log.Message($"[PhobosRadio] Satellite mail moved on one leg; {SatelliteMail.FinishLegs()} piece(s) still under way.");

    /// <summary>Radio 0.184.0: a letter of each grade, each by another way, and one from a stranger.</summary>
    [DebugAction(Category, "Mail: a letter of each grade", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void PostSampleMail() =>
        Log.Message(Find.AnyPlayerHomeMap is { } home ? $"[PhobosRadio] {RadioMail.PostSamples(home)} letter(s) posted to {home.Parent.Label}." : "[PhobosRadio] No home to post to.");

    /// <summary>Radio 0.184.0: fills the mail to the limit, for testing what goes first and how the window bears it. Throw them away after, or load the save again.</summary>
    [DebugAction(Category, "Mail: fill the box", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void FillMail() =>
        Log.Message(Find.AnyPlayerHomeMap is { } home ? $"[PhobosRadio] {RadioMail.FillBox(home)} letter(s) posted; the mail holds {Phobos.Framework.Mail.PhobosMail.Messages.Count}." : "[PhobosRadio] No home to post to.");

    /// <summary>Radio 0.191.0: what can be asked of a town, answered by the nearest that can, the prices by three; with no goodwill asked and nothing on the air.</summary>
    [DebugAction(Category, "Mail: answers to everything asked", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void AnswerAsked() =>
        Log.Message(Find.AnyPlayerHomeMap is { } home ? $"[PhobosRadio] Answered, to {home.Parent.Label}: " + SatelliteMail.AnswerAsked(home) : "[PhobosRadio] No home to answer to.");

    /// <summary>Radio 0.191.0: every standing order is due now.</summary>
    [DebugAction(Category, "Mail: standing orders due now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void OrdersDue() => Log.Message($"[PhobosRadio] {MailOrders.AllDue()} standing order(s) looked at as if they were due. One that still waits says why in the mail's Ask part.");

    /// <summary>Radio 0.196.0: one of every letter the world writes of its own accord comes now, with nothing on the air.</summary>
    [DebugAction(Category, "Mail: one of everything the world writes", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void WorldWrites() =>
        Log.Message(Find.AnyPlayerHomeMap is { } home ? $"[PhobosRadio] Come to {home.Parent.Label}:\n" + WorldPost.OneOfEach(home) : "[PhobosRadio] No home to write to.");

    /// <summary>Radio 0.196.0: answers to the world's letters count now, and what is to come of them comes now. A further letter still has to travel.</summary>
    [DebugAction(Category, "Mail: what comes of the world's letters, now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void WorldMovesOn() => Log.Message($"[PhobosRadio] {WorldPost.MoveOn()} matter(s) between the world and the colony are open.");

    /// <summary>Radio 0.588.0: what is waited for has come true, whatever the world says; what comes of it still has to travel, and waits for room in the mail. The log says what waited.</summary>
    [DebugAction(Category, "Mail: what waits comes true now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void LongAffairsComeDue() => Log.Message("[PhobosRadio] Waited for something to come true:\n" + LongAffairs.ComeDue());

    /// <summary>Radio 0.588.0: the best speaker of those the colony writes with leads their people now, and will write.</summary>
    [DebugAction(Category, "Mail: a friend by letter comes to lead", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void FriendRises() => Log.Message("[PhobosRadio] " + FriendsWhoLead.RiseNow() + ".");

    /// <summary>Radio 0.588.0: a researcher the colony has finished a project with leaves an envelope, as if their town were having a hard time.</summary>
    [DebugAction(Category, "Mail: a sealed envelope", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void SealedEnvelope() => Log.Message("[PhobosRadio] " + SealedEnvelopes.Now());

    /// <summary>Radio 0.196.0: everybody the colony has met and is remembered by writes at the next hour's look, where a town can send it.</summary>
    [DebugAction(Category, "Mail: everybody met writes", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void MetWrite() => Log.Message($"[PhobosRadio] {PeopleMet.AllDue()} people the colony has met would write at the next hours' looks, one a day.");

    /// <summary>Radio 0.196.0: some words of every letter the world writes, in the log.</summary>
    [DebugAction(Category, "Mail: log the world's letters", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void WorldWords() => Log.Message(Find.AnyPlayerHomeMap is { } home ? "[PhobosRadio] What the world might write:\n" + WorldPost.Samples(home) : "[PhobosRadio] No home to write to.");

    /// <summary>Radio 0.590.0: every notice on the boards of the towns this home's mail reaches, in words, with what each tells of.</summary>
    [DebugAction(Category, "Mail: log the towns' boards", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void LogBoards() => Log.Message(Find.AnyPlayerHomeMap is { } home ? "[PhobosRadio] Boards read at " + home.Parent.Label + ": " + TownBoards.All(home) : "[PhobosRadio] No home to read them at.");

    /// <summary>Radio 0.197.0: a false letter comes now, whatever the setting says; only with an enemy on the world and another town that passes mail.</summary>
    [DebugAction(Category, "Mail: a false letter", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void FalseLetter() => Log.Message(Find.AnyPlayerHomeMap is { } home ? "[PhobosRadio] Come, and false if it can be: " + WorldLetterMeeting.FalseNow(home) : "[PhobosRadio] No home to write to.");

    /// <summary>Radio 0.197.0: the same letter as a town writes it.</summary>
    [DebugAction(Category, "Mail: a town asks to meet you", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void TrueMeeting() => Log.Message(Find.AnyPlayerHomeMap is { } home ? "[PhobosRadio] Come: " + WorldPost.OneNow(WorldDefOf.PhobosRadio_TownMeeting, home) : "[PhobosRadio] No home to write to.");

    /// <summary>Radio 0.197.0: an enemy has read of a caravan home has heard from, and the storyteller's ambush for it comes now. A real fight: save first.</summary>
    [DebugAction(Category, "Mail: enemies have read of a caravan (ambush)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void ReadOfRoad() => Log.Message(Find.AnyPlayerHomeMap is { } home ? "[PhobosRadio] " + MailEyes.ReadNow(home) : "[PhobosRadio] No home.");

    /// <summary>Radio 0.616.0: the nearest enemy has read how many live at a home, so their next raid there says so.</summary>
    [DebugAction(Category, "Mail: the nearest enemy has read of this home", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void ReadOfHome() => Log.Message("[PhobosRadio] " + (Find.CurrentMap is { IsPlayerHome: true } home ? MailEyes.ReadOfHome(home) : "This is not a home."));

    /// <summary>Radio 0.197.0: enemies have had the hours they need to reach the caravans they really read of. Since Radio 0.616.0 the storyteller picks the ambush, so this only
    /// lets it.</summary>
    [DebugAction(Category, "Mail: what was read on the road can be acted on now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void ReadIsDue() => Log.Message($"[PhobosRadio] {MailEyes.AllReady()} report(s) from the road are ready: the ambush may now be picked.");

    /// <summary>Radio 0.197.0: a home shares code books with its other homes and the nearest towns, so that what they write from now on is sealed.</summary>
    [DebugAction(Category, "Mail: code books with everybody near", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void CodesNow() => Log.Message(Find.AnyPlayerHomeMap is { } home ? "[PhobosRadio] In use with: " + CodeBooks.SomeNow(home) : "[PhobosRadio] No home.");

    /// <summary>Radio 0.197.0: a mailbag from the nearest town lies at home, and whatever towns still pack is ready.</summary>
    [DebugAction(Category, "Mail: a mailbag at home", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void BagNow() => Log.Message(Find.AnyPlayerHomeMap is { } home ? "[PhobosRadio] " + Mailbags.SomeNow(home) : "[PhobosRadio] No home.");

    /// <summary>Radio 0.230.0: a rare station comes on the air now, with its letter, mark and quest (one already on the air goes off first).</summary>
    [DebugAction(Category, "Rare station: on the air now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void RareNow() => Log.Message("[PhobosRadio] " + RareStations.StartNow());

    /// <summary>Radio 0.230.0: the rare station on the air goes off the air at the next hour's look.</summary>
    [DebugAction(Category, "Rare station: off the air at the next hour", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void RareOff() => Log.Message("[PhobosRadio] " + RareStations.EndSoon());

    /// <summary>Radio 0.230.0: a DX expedition is announced now, with its letter, mark and quest (one already planned is dropped first).</summary>
    [DebugAction(Category, "DX expedition: announce now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void ExpeditionNow() => Log.Message("[PhobosRadio] " + RadioExpeditions.PlanNow());

    /// <summary>Radio 0.189.0: everyone away who was heard is made to have been silent for four days, so that home misses them.</summary>
    [DebugAction(Category, "Away: make all overdue", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void MakeOverdue() => Log.Message($"[PhobosRadio] {LastHeard.MakeOverdue()} of {LastHeard.Tracks.Count} who are away are now overdue. The next hour's look hears them again if their radio gets home.");

    /// <summary>Radio 0.189.0: one hour's look now: positions, reports, letters and whatever waits.</summary>
    [DebugAction(Category, "Away: listen now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void ListenNow()
    {
        LastHeard.Hourly();
        Log.Message("[PhobosRadio] Away now:\n" + string.Join("\n", LastHeard.Tracks.Select(track => "  " + track.name + ": " + (LastHeard.Line(track) ?? "never heard") + "; " + (LastHeard.MailLine(track) ?? "no mail"))));
    }

    [DebugAction(Category, "Away: everyone writes home", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void WriteHome() => Log.Message($"[PhobosRadio] {RoadLetters.WriteNow()} letter(s) written; each goes home once its caravan's radio gets through clearly, at the next hour's look.");

    [DebugAction(Category, "Away: log a letter in every manner", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void LogLetters() => Log.Message(Find.AnyPlayerHomeMap is { } home ? "[PhobosRadio]\n" + RoadLetters.Samples(home) : "[PhobosRadio] No home.");

    [DebugAction(Category, "Reports: homes and far places now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void ReportNow() =>
        Log.Message($"[PhobosRadio] {HomeReports.ReportNow()} other home(s) and {FarPlaces.ReportNow()} far place(s) reported to {HomeReports.Main?.Label ?? "nobody"}. None is written with no way there, or while the last still waits.");

    /// <summary>Radio 0.183.0: sticks the dish of every big-dish satellite whose dish is open, or opens every stuck one, for testing.</summary>
    [DebugAction(Category, "Satellites: stick or open big dishes", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void StickOrOpenDishes()
    {
        var dishes = Satellites.InOrbit().Where(satellite => satellite.Payload.dish != null).ToList();
        bool open = dishes.Exists(satellite => satellite.DishStuck);
        foreach (WorldObject_PhobosSatellite satellite in dishes)
        {
            if (open) satellite.OpenDish();
            else satellite.StickDish();
        }
        Log.Message(dishes.Count == 0 ? "[PhobosRadio] No big-dish satellite is in orbit." : $"[PhobosRadio] {(open ? "Opened" : "Stuck")} the dish of {dishes.Count} satellite(s)."
            + (open || RadioMod.Settings.satellitesAge ? "" : " Satellites do not age by your settings, so it opens again at once."));
    }

    /// <summary>Radio 0.185.0: puts a radio telescope in orbit over the first home, as a silo would, for testing.</summary>
    [DebugAction(Category, "Sky map: put a telescope in orbit", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void LaunchTelescope()
    {
        if (Find.CurrentMap is not { } map || DefDatabase<ThingDef>.GetNamedSilentFail("PhobosRadio_SatelliteTelescope") is not { } item) return;
        Log.Message($"[PhobosRadio] {Satellites.PutInOrbit(map.Tile, item).Label} is in orbit.");
    }

    /// <summary>Radio 0.185.0: every telescope in orbit hears 10 strips and has them at home at once, for testing.</summary>
    [DebugAction(Category, "Sky map: bring 10 strips home", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void BringStripsHome() => Log.Message($"[PhobosRadio] {SkySurvey.BringHome(10)} strip(s) of the sky came home. With none: no telescope is in orbit, or each strip is known.");

    /// <summary>Radio 0.185.0: the selected colonist works out every strip at home at once, for testing.</summary>
    [DebugAction(Category, "Sky map: work out every strip (selected colonist)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void ChartStrips()
    {
        if (Find.Selector.SingleSelectedThing is Pawn { IsColonist: true } reader) Log.Message($"[PhobosRadio] {SkySurvey.ChartAll(reader)} strip(s) of the sky worked out.");
        else Log.Message("[PhobosRadio] Select a colonist first.");
    }

    /// <summary>Radio 0.398.0 (docs/development/recon-satellites.md): a recon satellite in orbit over the current map, for testing.</summary>
    [DebugAction(Category, "Recon: launch a recon satellite here", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void LaunchRecon()
    {
        if (Find.CurrentMap is not { } map || DefDatabase<ThingDef>.GetNamedSilentFail("PhobosRadio_SatelliteRecon") is not { } item) return;
        Log.Message($"[PhobosRadio] {Satellites.PutInOrbit(map.Tile, item).Label} is in orbit.");
    }

    /// <summary>Radio 0.398.0: every picture aboard every recon satellite is at home at once, for testing.</summary>
    [DebugAction(Category, "Recon: bring every picture home", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void BringReconHome() => Log.Message($"[PhobosRadio] {Recon.ReconPictures.BringHome()} recon picture(s) and quick look(s) came home. With none: no recon satellite has taken any yet.");

    /// <summary>Radio 0.591.0 (docs/development/signals-intelligence.md, SI58): what the pictures found is told now, whatever is still being read, for testing.</summary>
    [DebugAction(Category, "Recon: tell what waits now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void TellRecon() => Log.Message($"[PhobosRadio] {Recon.ReconNews.TellNow()} recon report(s) told. With none: nothing new is waiting.");

    /// <summary>Radio 0.398.0: the selected colonist reads every recon picture at home at once, for testing.</summary>
    [DebugAction(Category, "Recon: read every picture (selected colonist)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void ReadRecon()
    {
        if (Find.Selector.SingleSelectedThing is Pawn { IsColonist: true } reader) Log.Message($"[PhobosRadio] {Recon.ReconPictures.ReadAll(reader)} recon picture(s) read.");
        else Log.Message("[PhobosRadio] Select a colonist first.");
    }

    /// <summary>Radio 0.448.0 (track prediction): a sighting of every thing on the move now, and a prediction for each seen before, as the selected
    /// computer's work-up would make. Press it, let some hours pass, and press it again.</summary>
    [DebugAction(Category, "Recon: sight every mover now, and predict tracks (selected computer)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void SightMovers()
    {
        Thing? computer = Find.Selector.SingleSelectedThing is { } one && one.TryGetComp<Phobos.Framework.Computing.CompPhobosComputerJobs>() != null ? one : null;
        (int sighted, int predicted) = Recon.ReconTracks.SightAllNow(computer);
        Log.Message($"[PhobosRadio] {sighted} thing(s) on the move sighted; {predicted} track(s) predicted."
                    + (computer == null ? " Select a computer to predict tracks as well." : ""));
    }

    /// <summary>Radio 0.160.0: gives every joint project the bench work its next round needs, for testing.</summary>
    [DebugAction(Category, "Joint research: gather a round", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void GatherJointRound() => Log.Message($"[PhobosRadio] Work for a round gathered in {JointResearch.GatherNow()} joint project(s).");

    /// <summary>Radio 0.168.0: finishes what every round by road or by voice is doing now, for testing.</summary>
    [DebugAction(Category, "Joint research: finish this step by road or voice", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void StepJointJourneys() => Log.Message($"[PhobosRadio] {JointJourneys.StepNow()} round(s) by road or voice moved on.");

    /// <summary>Radio 0.171.0: a town's researcher writes first now, if any could.</summary>
    [DebugAction(Category, "Joint research: a town writes first", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void JointTownWrites() => Log.Message("[PhobosRadio] " + (JointInitiative.WriteNow(always: true) ? "A town has written." : "No town could write: none in reach is free, friendly enough and able to."));

    /// <summary>Radio 0.171.0: whoever waits for the colony asks whether anybody is there; and, pressed again, closes the file.</summary>
    [DebugAction(Category, "Joint research: towns tire of waiting", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void JointTownsTire() => Log.Message($"[PhobosRadio] {JointInitiative.QuietNow()} town(s) had waited long enough.");

    /// <summary>Radio 0.171.0: every set of notes that could be doubted is, until it is pressed again.</summary>
    [DebugAction(Category, "Joint research: always disagree (on or off)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void JointAlwaysDoubts()
    {
        JointInitiative.AlwaysDoubts = !JointInitiative.AlwaysDoubts;
        Log.Message("[PhobosRadio] Towns " + (JointInitiative.AlwaysDoubts ? "now doubt every set of notes they can: from the second round on, and never twice running." : "doubt notes by chance again."));
    }

    /// <summary>Radio 0.199.0: every town's kind, people and parts, in the log.</summary>
    [DebugAction(Category, "Towns: list their kinds and radios", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void TownRadiosList() => Log.Message("[PhobosRadio] " + TownRadios.Everything());

    /// <summary>Radio 0.201.0: the same, with what happened in each, whether or not the colony was told.</summary>
    [DebugAction(Category, "Towns: list their pasts", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void TownPastsList() => Log.Message("[PhobosRadio] " + TownRadios.Everything(withPast: true));

    /// <summary>Radio 0.199.0: every town drawn again as a new colony would find it, even those worked; what is known is forgotten.</summary>
    [DebugAction(Category, "Towns: draw every radio mix again", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void TownRadiosAgain()
    {
        TownRadios.DrawAgain();
        Log.Message("[PhobosRadio] " + TownRadios.Everything());
    }

    /// <summary>The town picked on the world map, or said so.</summary>
    private static Settlement? PickedTown()
    {
        if (Find.WorldSelector.SingleSelectedObject is Settlement { Faction.IsPlayer: false } town) return town;
        Log.Message("[PhobosRadio] Select another faction's town on the world map first.");
        return null;
    }

    /// <summary>Radio 0.208.0: something of the player's choosing happens in the town selected on the world map.</summary>
    [DebugAction(Category, "Towns: make something happen in the selected one...", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void TownHappens()
    {
        if (PickedTown() is not { } town) return;
        if (!TownRadios.MayChange(town))
        {
            Log.Message("[PhobosRadio] " + town.LabelCap + " never changes: a faction's main station, a town where all are alike, or one with no radio.");
            return;
        }
        Find.WindowStack.Add(new FloatMenu(PhobosTownEventDef.All.Where(static def => def.time == TownEventTime.InPlay && def.commonality > 0f).Select(def => new FloatMenuOption(def.LabelCap, () =>
            Log.Message("[PhobosRadio] " + town.LabelCap + ": " + (TownHappenings.Happen(town, def)?.Words(town) ?? "nothing: it does not fit this town now (no radio to lose, no enemy near, nothing to save for, or research or mail under way)")))).ToList()));
    }

    // ---- The sky (Radio 0.213.0; docs/development/living-region.md, slice 4) ----

    private static void Sky(System.Func<GameComponent_PhobosSky, int, string> act)
    {
        if (GameComponent_PhobosSky.Current is { } sky) Log.Message("[PhobosRadio] " + act(sky, Find.TickManager.TicksGame));
    }

    private const string NobodyFlies = "nobody: no two towns within reach of a home fit, or the way is shot at. See whether a radar works, and where the towns are.";

    /// <summary>A flight of the player's choosing sets out now.</summary>
    [DebugAction(Category, "Sky: a flight sets out now...", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void SkyFlies() => Find.WindowStack.Add(new FloatMenu(DefDatabase<PhobosSkyTrafficDef>.AllDefsListForReading.Where(static def => def.commonality > 0f)
        .Select(static def => new FloatMenuOption(def.LabelCap, () => Sky((sky, now) => sky.Single(now, def)?.Label(places: true) ?? NobodyFlies))).ToList()));

    /// <summary>Radio 0.483.0 (AZ7): the air defence zones' season turns now, for testing resentment and defiance.</summary>
    [DebugAction(Category, "Air defence zone: the season turns now (test)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void AirZoneSeason() => Log.Message("[PhobosRadio] " + (WorldComponent_PhobosAirZones.Current?.TurnNow() ?? "No world."));

    /// <summary>A regular flight begins, and is known at once.</summary>
    [DebugAction(Category, "Sky: a regular flight begins, and is known", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void SkyRouteBegins() => Sky(static (sky, now) =>
    {
        if (sky.NewRoute(now) is not { } route) return NobodyFlies;
        route.seen = Physics.SkyTrafficRule.KnownAfter;
        sky.Fly(route, now);
        return route.Label + ", every " + route.everyDays + " days; one is in the air now";
    });

    /// <summary>A regular flight of the player's choosing comes now, or fails to.</summary>
    [DebugAction(Category, "Sky: a regular flight comes, or does not...", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void SkyRouteDue() => Sky(static (sky, now) =>
    {
        List<FloatMenuOption> options = new();
        foreach (SkyRoute route in sky.Routes.Where(static each => each.ended < 0))
        {
            options.Add(new FloatMenuOption(route.Label + ": comes now", () => sky.Due(route, now, comes: true)));
            options.Add(new FloatMenuOption(route.Label + ": does not come", () => sky.Due(route, now, comes: false)));
        }
        if (options.Count > 0) Find.WindowStack.Add(new FloatMenu(options));
        return sky.Routes.Count + " regular flights, " + sky.Flights.Count + " flights now";
    });

    /// <summary>Two at war exchange something now.</summary>
    [DebugAction(Category, "Sky: two at war exchange missiles or a strike now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void SkyExchanges() => Sky(static (sky, now) => SkyCrossfire.Begin(sky, now) is { } made ? made.fromName + " sends " + made.sent + " (" + made.craft + ") at " + made.targetName
        : "nothing: no two at war near enough to a home");

    /// <summary>What is still to be said of the exchanges that are over is said now.</summary>
    [DebugAction(Category, "Sky: hear all the news of the exchanges now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void SkyNews() => Sky(static (sky, now) =>
    {
        SkyCrossfire.SayAllNow(sky, now);
        return sky.Exchanges.Count + " exchanges; those over have said all they can where somebody hears them";
    });

    /// <summary>No flights, routes or exchanges, as on the first day.</summary>
    [DebugAction(Category, "Sky: empty it", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void SkyEmpty() => Sky(static (sky, _) =>
    {
        sky.Empty();
        return "the sky is empty; new flights come within hours";
    });

    /// <summary>Radio 0.208.0: the selected town is given silver, as a gift of yours.</summary>
    [DebugAction(Category, "Towns: gift of 1,000 silver to the selected one", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void TownGift()
    {
        if (PickedTown() is { } town) TownSavings.Given(town, 1000);
    }

    /// <summary>Radio 0.208.0: a week goes by for the towns at once: what is silent nears its mending, savings grow, and a day's changes are drawn.</summary>
    [DebugAction(Category, "Towns: a week passes for their radios", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void TownsWeek()
    {
        TownRadios.DaysPass(7);
        Log.Message("[PhobosRadio] " + TownRadios.Everything());
    }

    /// <summary>Radio 0.214.0: sixty days go by for the towns, one after the other, so their strips of years fill.</summary>
    [DebugAction(Category, "Towns: a year passes for their radios", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void TownsYear()
    {
        for (int i = 0; i < GenDate.DaysPerYear; i++) TownRadios.DaysPass(1);
        Log.Message("[PhobosRadio] A year has gone by for the towns, and for nobody else.");
    }

    /// <summary>Radio 0.215.0: what the small pictures of signals show, made up.</summary>
    [DebugAction(Category, "Signals: make up fifteen days here", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void SignalsMakeUp() => Log.Message("[PhobosRadio] " + SignalBook.MakeUp(Find.CurrentMap) + " signals have fifteen days of it, made up.");

    /// <summary>Radio 0.216.0: the last list of each town gets eight made-up ones before it.</summary>
    [DebugAction(Category, "Prices: make up earlier lists", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void PricesMakeUp() => Log.Message("[PhobosRadio] " + TownPrices.MakeUpPast() + " towns have earlier lists, made up. With none, ask a town for its prices first.");

    /// <summary>Radio 0.208.0: the selected town goes to another faction, as a conquest by another mod would do it. The next day's look notices.</summary>
    [DebugAction(Category, "Towns: hand the selected one to...", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void TownHandOver()
    {
        if (PickedTown() is not { } town) return;
        TownRadios.Held(town).owner = town.Faction.loadID;
        Find.WindowStack.Add(new FloatMenu(Find.FactionManager.AllFactionsVisible.Where(faction => !faction.IsPlayer && faction != town.Faction && faction.def.humanlikeFaction).Select(faction => new FloatMenuOption(faction.Name, () =>
        {
            town.SetFaction(faction);
            TownRadios.DayNow();
        })).ToList()));
    }

    /// <summary>Radio 0.208.0: every careful voice under an enemy whispers now, whatever the hour.</summary>
    [DebugAction(Category, "Towns: careful voices whisper", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void TownWhisper()
    {
        int heard = 0, voices = 0;
        foreach (Settlement town in Find.WorldObjects.Settlements)
            if (TownRadios.HeldOf(town)?.voice is { fate: Physics.TownVoiceFate.Careful } voice)
            {
                voices++;
                if (TownOwners.Whisper(town, voice)) heard++;
            }
        Log.Message("[PhobosRadio] " + voices + " careful voice(s), " + heard + " heard at home.");
    }

    /// <summary>Radio 0.199.0: a visitor on the map, or anybody of a town's, tells of the nearest town not yet known.</summary>
    [DebugAction(Category, "Towns: somebody tells of the nearest", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void TownRadiosTell()
    {
        Map map = Find.CurrentMap;
        bool told = map.mapPawns.AllPawnsSpawned.Any(pawn => WordOfMouth.Visitor(pawn) && TownRadios.Tell(pawn, pawn.Faction, map, "visitors"));
        if (!told) Log.Message("[PhobosRadio] No friendly visitors here whose faction has a town nobody has told of.");
    }

    /// <summary>Radio 0.176.0: the research net is on now at the map in view, and a town asks for somebody to work with if one could.</summary>
    [DebugAction(Category, "Joint research: the research net, now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void ResearchNetNow()
    {
        JointNet.AlwaysCalls = true;
        try
        {
            if (JointNet.Hear(Find.CurrentMap) is { } why) Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            else UI.Window_ResearchNet.Open(Find.CurrentMap);
        }
        finally
        {
            JointNet.AlwaysCalls = false;
        }
    }

    /// <summary>Radio 0.160.0: writes two letters of every manner, at each degree of trust, to the log, so the words can be read without waiting for them.</summary>
    [DebugAction(Category, "Joint research: log sample letters", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void LogJointLetters() => Log.Message("[PhobosRadio]\n" + JointLetters.Samples(Find.CurrentMap));

    /// <summary>Radio 0.165.0: every town worked with asks for the kind chosen, where the home could meet it.</summary>
    [DebugAction(Category, "Joint research: ask for...", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void AskJointly() => Find.WindowStack.Add(new FloatMenu(DefDatabase<JointAskDef>.AllDefsListForReading.Select(kind =>
        new FloatMenuOption(kind.LabelCap, () => Log.Message($"[PhobosRadio] {JointAsks.AskNow(kind)} town(s) now ask for this: {kind.label}."))).ToList()));

    /// <summary>Radio 0.165.0: what every town worked with has asked for is met.</summary>
    [DebugAction(Category, "Joint research: meet what is asked", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void MeetJointAsks() => Log.Message($"[PhobosRadio] {JointAsks.MeetNow()} ask(s) met.");

    /// <summary>Radio 0.161.0: writes every project's field to the log, so the sorting can be read with any mod list.</summary>
    [DebugAction(Category, "Joint research: log every project's field", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void LogJointFields() => Log.Message("[PhobosRadio]\n" + JointFields.Everything());

    /// <summary>Radio 0.161.0: a paper of every kind, on three projects, beside the cell clicked, and their words in the log.</summary>
    [DebugAction(Category, "Joint research: make sample papers", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void MakeJointPapers() => Log.Message("[PhobosRadio]\n" + JointPapers.Samples(Find.CurrentMap, Verse.UI.MouseCell()));

    /// <summary>Radio 0.586.0: whoever would want the papers written with a town that has fallen writes for them now, if there is room in the mail.</summary>
    [DebugAction(Category, "Joint research: somebody asks for a fallen town's papers", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    private static void AskForLastCopies() => Log.Message("[PhobosRadio]\n" + PaperPromises.ComeDue());

    /// <summary>Radio 0.36.0: a neighbour asks now, for testing, if any can (the letter, as when a storyteller picks it).</summary>
    [DebugAction(Category, "Neighbour asks for help now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void NeighbourAsksNow() => RadioNeighbours.TryAsk(forced: true);

    /// <summary>Radio 0.138.0 (HP2): every agreed regular call is due now.</summary>
    [DebugAction(Category, "Regular calls: take them now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void SkedsNow()
    {
        if (RadioSkeds.All.Count == 0) Messages.Message("No regular call is agreed: call a faction and agree one first.", MessageTypeDefOf.RejectInput, historical: false);
        foreach (RadioSked sked in System.Linq.Enumerable.ToList(RadioSkeds.All)) RadioSkeds.Take(sked);
    }

    /// <summary>Radio 0.138.0 (HP3): a far faction calls now, if one is in reach by HF.</summary>
    [DebugAction(Category, "Far faction calls now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void FarCallNow()
    {
        if (RadioFarCalls.TryCall() is { } why) Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>Radio 0.121.0 (RN25): two neighbours who cannot hear each other ask us to pass traffic on, now.</summary>
    [DebugAction(Category, "Regional net: neighbour asks us to relay now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RegionalRelayNow() => RadioRegionalNet.TryRelay(forced: true);

    /// <summary>Radio 0.123.0 (RN31): guests of each faction in reach go to call home now.</summary>
    [DebugAction(Category, "Guests call home now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void GuestsCallHomeNow()
    {
        int went = RadioGuests.GuestsCallHome(Find.CurrentMap, RadioRulesDef.Current);
        Messages.Message(went + " guest(s) went to call home", MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Radio 0.123.0 (RN31): the selected prisoner calls their people now, if physics lets them (the setting is not asked).</summary>
    [DebugAction(Category, "Prisoner calls their people now (selected)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void PrisonerCallsNow()
    {
        foreach (Pawn pawn in Find.Selector.SelectedPawns)
        {
            string? why = RadioGuests.PrisonerCallNow(pawn);
            Messages.Message(pawn.LabelShort + ": " + (why ?? "called; their people know where they are held, and it is a cause for their raids"), MessageTypeDefOf.NeutralEvent, historical: false);
        }
    }

    /// <summary>Radio 0.124.0 (RN43): a strange signal on this map now, whatever the setting and the chance (Anomaly still needed).</summary>
    [DebugAction(Category, "Strange signal now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void StrangeSignalNow()
    {
        string? why = RadioStrangeSignals.Hear(Find.CurrentMap);
        if (why != null) Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>Radio 0.131.0 (RE9): overhear the region now, though nobody called.</summary>
    [DebugAction(Category, "Overhear the region now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void OverhearNow()
    {
        string? why = RadioRegion.Pretend();
        if (why != null) Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>Radio 0.131.0 (RE14): an old radio in this map's ruins now, whatever the chance.</summary>
    [DebugAction(Category, "Place an old radio in the ruins", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void PlaceOldRadio()
    {
        Thing? radio = RadioFoundRadios.Place(Find.CurrentMap, RadioRulesDef.Current);
        Messages.Message(radio == null ? "no ruins with enough walls of no faction" : "placed: " + radio.Position, MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Radio 0.132.0 (EM2 to EM6): the bounces open from this map now, to the log.</summary>
    [DebugAction(Category, "Log bounces open now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void LogBounces()
    {
        RadioEme.Clear();
        var open = RadioEme.Open(Find.CurrentMap);
        if (open.Count == 0) Log.Message("[D'thorga Radio] no bounce open: no station with weak-signal digital on a band to orbit, nothing both ends see, or too weak");
        foreach (EmeLink link in open)
            Log.Message("[D'thorga Radio] bounce off " + link.Reflector.Label + " (" + link.Reflector.SquareMetres + " m²) to "
                + (link.Settlement?.LabelCap ?? link.Colony?.Parent.LabelCap ?? "?") + ": " + link.Link.Band.label + ", margin " + link.Link.MarginDb.ToString("0.0") + " dB");
    }

    /// <summary>Radio 0.182.0 (SG14): a trade ship is heard coming now, as if the storyteller sent one, or why none is.</summary>
    [DebugAction(Category, "Ships: one heard coming", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void ShipHeardComing()
    {
        IncidentDef incident = IncidentDefOf.OrbitalTraderArrival;
        if (OrbitShips.Hold(Find.CurrentMap, incident, StorytellerUtility.DefaultParmsNow(incident.category, Find.CurrentMap)) is { } why)
            Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>Radio 0.182.0 (SG14): ships overhead that nobody announced are announced by the radio now, rather than at the hour.</summary>
    [DebugAction(Category, "Ships: announce those overhead", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void AnnounceShips() => OrbitShips.Announce(Find.CurrentMap);

    /// <summary>Radio 0.122.0 (RN26): the trade net on this map, now.</summary>
    [DebugAction(Category, "Trade net now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void TradeNetNow()
    {
        string? why = RadioTradeNet.Hear(Find.CurrentMap);
        if (why != null) Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>Radio 0.73.0 (RN4): who on this map is listening for calls now, and who the selective call would wake. Reads only.</summary>
    [DebugAction(Category, "Radio watch: who is listening", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void WhoIsListening()
    {
        RadioWatchState state = RadioWatch.Of(Find.CurrentMap, fresh: true);
        Log.Message($"[PhobosRadio] Radio watch: station {state.HasStation}; at desks [{string.Join(", ", state.AtDesks.ConvertAll(p => p.LabelShort))}]; " +
            $"on hand-helds [{string.Join(", ", state.OnHandhelds.ConvertAll(p => p.LabelShort))}]; on watch [{string.Join(", ", state.Watchers.ConvertAll(p => p.LabelShort))}]; " +
            $"selective call {(state.SelectiveCallStation?.LabelShort ?? "none")}, would wake {(state.OnCall?.LabelShort ?? "nobody")}; " +
            $"subpersona {(state.Operator?.LabelShort ?? "none")}, up {(state.Up?.LabelShort ?? "nobody")}, what it hears reaches {(state.Reached?.LabelShort ?? "nobody")}.");
    }

    /// <summary>Radio 0.73.0 (RN5): the standing order to ask a trader in, now rather than at its hour, for testing; says why when it does not.</summary>
    [DebugAction(Category, "Standing orders: ask a trader now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void AskTraderNow()
    {
        if (RadioStandingOrders.TryAskTrader(Find.CurrentMap) is { } reason) Messages.Message(reason, MessageTypeDefOf.RejectInput, historical: false);
    }

    /// <summary>Radio 0.63.0: each selected colonist calls someone for a chat on the air now, the chance skipped, for testing.</summary>
    [DebugAction(Category, "Chat on the air now (selected)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void ChatNow()
    {
        var sb = new StringBuilder();
        foreach (var selected in Find.Selector.SelectedObjects)
        {
            if (selected is not Pawn pawn) continue;
            sb.AppendLine($"  {pawn.LabelShortCap}: {(RadioTalk.ChatNow(pawn) ? "chatting" : "no chat (not in touch, busy, or nobody out of earshot to call)")}");
        }
        Log.Message(sb.Length == 0 ? "[PhobosRadio] Select a colonist first." : "[PhobosRadio] Chat on the air:\n" + sb);
    }

    /// <summary>Radio 0.63.0: the evening calls to colonists away in caravans, now, whatever the hour, for testing.</summary>
    [DebugAction(Category, "Evening calls now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void EveningCallsNow()
    {
        if (Find.CurrentMap is { } map) RadioTalk.EveningNow(map);
    }

    /// <summary>Radio 0.76.0 (RN16): each selected colonist calls for help now, alone or not, about the trouble they are in, for testing.</summary>
    [DebugAction(Category, "Call for help now (selected)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void CallForHelpNow()
    {
        var sb = new StringBuilder();
        foreach (var selected in Find.Selector.SelectedObjects)
        {
            if (selected is not Pawn pawn) continue;
            sb.AppendLine($"  {pawn.LabelShortCap}: {RadioUrgent.CallNow(pawn) ?? "calling"}");
        }
        Log.Message(sb.Length == 0 ? "[PhobosRadio] Select a colonist first." : "[PhobosRadio] Call for help:\n" + sb);
    }

    /// <summary>Radio 0.76.0 (RN17): forget the sightings already reported on this map and look again now, for testing.</summary>
    [DebugAction(Category, "Sightings: look again now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void SightingsNow()
    {
        if (Find.CurrentMap is { } map) RadioUrgent.SightingsAgain(map);
    }

    /// <summary>Radio 0.80.0 (RN11): open the gossip hour on this map now, for testing.</summary>
    [DebugAction(Category, "Gossip hour now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void GossipHourNow()
    {
        if (Find.CurrentMap is not { } map) return;
        Log.Message(RadioGossipHour.OpenOn(map) ? "[PhobosRadio] The gossip hour is open for an hour." : "[PhobosRadio] No faction in reach: no gossip hour.");
    }

    /// <summary>Radio 0.80.0 (RN24): each selected colonist's radio friend calls now, with news, for testing.</summary>
    [DebugAction(Category, "Radio friend calls now (selected)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void FriendCallsNow()
    {
        var sb = new StringBuilder();
        foreach (var selected in Find.Selector.SelectedObjects)
        {
            if (selected is not Pawn pawn) continue;
            string result = RadioFriends.Of(pawn) is not { } held ? "no radio friend"
                : RadioFriends.CallsFirst(pawn, held) ? "called" : "not in reach, or nobody heard";
            sb.AppendLine($"  {pawn.LabelShortCap}: {result}");
        }
        Log.Message(sb.Length == 0 ? "[PhobosRadio] Select a colonist first." : "[PhobosRadio] Radio friend calls:\n" + sb);
    }

    /// <summary>Radio 0.80.0 (RN14): mark each selected colonist a silent key (alive, for testing) and hold the memorial net on this map now.</summary>
    [DebugAction(Category, "Silent key and memorial net now (selected)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void SilentKeyNow()
    {
        foreach (var selected in Find.Selector.SelectedObjects)
            if (selected is Pawn { IsColonist: true } pawn) RadioSilentKey.Mark(pawn);
        if (Find.CurrentMap is { } map) RadioSilentKey.Memorial(map);
    }

    /// <summary>Radio 0.80.0 (RN44): each selected visitor tells their news now, for testing.</summary>
    [DebugAction(Category, "Word of mouth now (selected visitor)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void WordOfMouthNow()
    {
        var sb = new StringBuilder();
        foreach (var selected in Find.Selector.SelectedObjects)
        {
            if (selected is not Pawn { Faction: { IsPlayer: false } faction, Map: { } map } pawn) continue;
            sb.AppendLine($"  {pawn.LabelShortCap}: {(RadioWordOfMouth.Tell(pawn, faction, map) ? "told" : "nothing new to tell")}");
        }
        Log.Message(sb.Length == 0 ? "[PhobosRadio] Select a visitor first." : "[PhobosRadio] Word of mouth:\n" + sb);
    }

    /// <summary>Radio 0.81.0 (RN46): a runner comes now with a request, for testing.</summary>
    [DebugAction(Category, "Runner with a request now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RunnerNow() => RadioRunners.SendNow();

    /// <summary>Radio 0.159.0: every faction in radio reach is thanked as for a colonist who came, so those at the goodwill limit owe a favour.</summary>
    [DebugAction(Category, "Factions in reach thank us (favours)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void ThankedNow()
    {
        foreach (FactionDoctorLink link in RadioDiplomacy.InReach(Find.CurrentMap))
            RadioFavours.Thank(link.Faction, Phobos.Radio.Physics.WorldRule.RunnerGoodwill, WordOfMouthDefOf.PhobosRadio_HelpedInPerson);
    }

    /// <summary>Radio 0.81.0 (RN47): each selected colonist with a pen friend hears from them now, as if a caravan had come, for testing.</summary>
    [DebugAction(Category, "Pen friend letter now (selected colonist)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void PenFriendLetterNow()
    {
        var sb = new StringBuilder();
        foreach (var selected in Find.Selector.SelectedObjects)
        {
            if (selected is not Pawn { IsColonist: true, Map: { } map } pawn) continue;
            if (RadioPenFriends.Of(pawn) is not { } held)
            {
                sb.AppendLine($"  {pawn.LabelShortCap}: no pen friend");
                continue;
            }
            RadioPenFriends.Deliver(pawn, held, map, inPerson: false);
            sb.AppendLine($"  {pawn.LabelShortCap}: word from {held.Friend.LabelShortCap}");
        }
        Log.Message(sb.Length == 0 ? "[PhobosRadio] Select a colonist first." : "[PhobosRadio] Pen friends:\n" + sb);
    }

    /// <summary>Radio 0.82.0 (RN3): the roll call on this map now, whatever the hour, for testing.</summary>
    [DebugAction(Category, "Roll call now (this map)", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void RollCallNow()
    {
        string? why = RadioRollCall.Call(Find.CurrentMap, RadioRulesDef.Current);
        Log.Message("[PhobosRadio] Roll call: " + (why ?? "made; see the station's Log tab."));
    }

    /// <summary>Radio 0.200.0 (OH2): an over-the-horizon radar's two sites, finished and powered, behind this map's home and looking over it at the nearest enemy town.</summary>
    [DebugAction(Category, "Over-the-horizon radar: both sites behind this home", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void OverHorizonPair() => Messages.Message(RadarSites.DevPair(Find.CurrentMap), MessageTypeDefOf.NeutralEvent, historical: false);

    /// <summary>Radio 0.276.0 (PU8): a large strategic burst's darkened sky over this home, as IRBM's extinction-class warhead gives, through the
    /// same event a strike uses; nothing is struck.</summary>
    [DebugAction(Category, "Nuclear sky blackout over this home", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void NuclearSkyHere() => Phobos.Framework.Health.SkyBlackouts.Tell(Find.CurrentMap.Tile,
        new Phobos.Framework.Health.PhobosSkyBlackout { radiusKm = 800f, peakDbAt10MHz = 30f, fadeHours = 3f }, "the dev action");

    /// <summary>Radio 0.300.0 (PU1): a nuclear burst's pulse at the clicked cell, through the same event every burst on a map tells; nothing
    /// is struck, nobody is dosed.</summary>
    [DebugAction(Category, "Nuclear pulse here (radios only)", actionType = DebugActionType.ToolMap, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    private static void NuclearPulseHere() => Phobos.Framework.Health.NuclearBursts.Tell(Find.CurrentMap, Verse.UI.MouseCell(), "the dev action");
}
