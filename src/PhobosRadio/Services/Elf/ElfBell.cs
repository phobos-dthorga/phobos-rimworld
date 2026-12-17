using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using RimWorld;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>One thing waiting on the ELF line: a code group from the book, or a slow letter. Saved.</summary>
public sealed class ElfItem : IExposable
{
    public int id;
    public PhobosElfCodeDef? code;
    public string letter = "";
    /// <summary>Game minutes of sending it still needs.</summary>
    public int minutesLeft;

    public bool IsLetter => code == null;

    /// <summary>What it is, as the hut's list and the radio log show it.</summary>
    public string Label => code != null ? code.LabelCap.Resolve() : "PhobosElf_LetterLabel".Translate(letter.Named("TEXT")).Resolve();

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "PhobosElf_Id");
        Scribe_Defs.Look(ref code, "PhobosElf_Code");
        Scribe_Values.Look(ref letter, "PhobosElf_Letter", "");
        Scribe_Values.Look(ref minutesLeft, "PhobosElf_MinutesLeft");
    }
}

/// <summary>
/// The ELF line's bell (Radio 0.508.0; docs/development/submarine-signals.md, VL16; the owner's card of 16 Dec 2026, "Code groups, and slow letters"). One way, to
/// every boat of the colony's whose aerial is no deeper than the best line on the air rings, anywhere on the planet [S: the aim was boats "anywhere in the world";
/// ELF loses little along the Earth, and the limit is depth]. <b>While a line is on the air its steady ringing is a heartbeat</b>: each boat in reach hears home
/// once a game hour (<see cref="GameComponent_PhobosHomeHeard"/>). Code groups and slow letters wait in turn and go out at the line's slow pace.
/// <para>Cost: nothing by the tick but one comparison; once a game hour, with a line on the air, one look at the colony's listeners (as the VLF timetable's) and a
/// comparison each. With no transmitter, nothing.</para>
/// </summary>
public sealed class GameComponent_PhobosElfBell : GameComponent
{
    List<ElfItem> items = new();
    int nextId = 1;
    /// <summary>The game tick of the next hourly step: worked out again after a load, not saved.</summary>
    int nextHour = -1;

    static ElfFigures F => RadioRulesDef.Current.elf;

    public GameComponent_PhobosElfBell(Game game) { }

    public static GameComponent_PhobosElfBell? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosElfBell>();

    /// <summary>What waits on the line, the next first.</summary>
    public static IReadOnlyList<ElfItem> Items => Current?.items ?? (IReadOnlyList<ElfItem>)System.Array.Empty<ElfItem>();

    public static bool Full => Items.Count >= F.mostWaiting;

    // ---- Posting ----

    /// <summary>Why a code group cannot go on the line now; null when it can.</summary>
    public static string? CodeRefusal(CompElfTransmitter from) =>
        from.OffAirReason() is { } off ? "PhobosElf_RefuseOffAir".Translate(off.Named("WHY")).Resolve()
        : Full ? "PhobosElf_RefuseFull".Translate(F.mostWaiting.Named("COUNT")).Resolve() : null;

    /// <summary>Why a slow letter cannot go on the line now; null when it can.</summary>
    public static string? LetterRefusal(CompElfTransmitter from, string text)
    {
        if (CodeRefusal(from) is { } refused) return refused;
        int letters = ElfRule.Letters(text);
        if (letters == 0) return "PhobosElf_RefuseEmpty".Translate();
        if (letters > F.mostLetters) return "PhobosElf_RefuseLong".Translate(letters.Named("COUNT"), F.mostLetters.Named("MOST"));
        return null;
    }

    /// <summary>Puts a code group on the line; the refusal when it cannot.</summary>
    public static string? PostCode(CompElfTransmitter from, PhobosElfCodeDef code)
    {
        if (CodeRefusal(from) is { } refused) return refused;
        if (Current is not { } bell) return "PhobosElf_RefuseNoGame".Translate();
        bell.Add(new ElfItem { code = code, minutesLeft = F.codeGroupMinutes });
        return null;
    }

    /// <summary>Puts a slow letter on the line; the refusal when it cannot.</summary>
    public static string? PostLetter(CompElfTransmitter from, string text)
    {
        if (LetterRefusal(from, text) is { } refused) return refused;
        if (Current is not { } bell) return "PhobosElf_RefuseNoGame".Translate();
        string clean = text.Trim();
        bell.Add(new ElfItem { letter = clean, minutesLeft = ElfRule.LetterMinutes(ElfRule.Letters(clean), F.lettersPerHour) });
        return null;
    }

    void Add(ElfItem item)
    {
        item.id = nextId++;
        items.Add(item);
        RadioLog.Add(RadioLogKind.World, "PhobosElf_LogPosted".Translate(item.Label.Named("WHAT"), ToClock(item.minutesLeft).Named("TIME")).Resolve());
    }

    /// <summary>How long so many minutes on the line are, in words.</summary>
    public static string ToClock(int minutes) => minutes < 60
        ? "PhobosVlf_Minutes".Translate(minutes.Named("COUNT")).Resolve()
        : "PhobosVlf_Hours".Translate((minutes / 60.0).ToString("0.#").Named("COUNT")).Resolve();

    /// <summary>When the next thing waiting will have gone out, in game minutes from now, with a line on the air.</summary>
    public static int MinutesUntilAllSent => Items.Sum(static item => item.minutesLeft);

    // ---- The hour ----

    public override void GameComponentTick()
    {
        int now = Find.TickManager.TicksGame;
        if (now < nextHour) return;
        nextHour = now + GenDate.TicksPerHour;
        if (ElfLines.All.Count == 0) return;
        Hourly();
    }

    void Hourly()
    {
        if (ElfLines.Best is not { } line) return;
        double reach = line.Antenna.ReachMetres;
        List<VlfListener> hearing = Hearing(reach);
        // The heartbeat: every boat in reach heard home this hour.
        var home = GameComponent_PhobosHomeHeard.Current;
        foreach (VlfListener listener in VlfListeners.All())
            if (listener.Hulls is { Count: > 0 } hulls) home?.Listening(hulls);
        foreach (VlfListener listener in hearing)
            if (listener.Hulls is { Count: > 0 } hulls) home?.Heard(hulls);
        if (hearing.Count > 0 && Seen.Wants("radio.elf-heartbeat", line.parent))
            Seen.Note("radio.elf-heartbeat", line.parent, line.parent.LabelShort, null,
                new[] { new KeyValuePair<string, double>("reachMetres", reach), new KeyValuePair<string, double>("tiles", line.Antenna.Tiles.Count),
                    new KeyValuePair<string, double>("aerialMetres", hearing.Max(static l => l.AerialDepthMetres)) });
        // An hour of sending, the next first.
        int minutes = 60;
        while (minutes > 0 && items.Count > 0)
        {
            ElfItem item = items[0];
            int take = System.Math.Min(minutes, item.minutesLeft);
            item.minutesLeft -= take;
            minutes -= take;
            if (item.minutesLeft > 0) break;
            items.RemoveAt(0);
            Deliver(item, line, hearing);
        }
    }

    /// <summary>The colony's listeners away from home that hear a bell reaching so deep now: a boat's fitted receiver under way, a carried one at a halt.</summary>
    static List<VlfListener> Hearing(double reachMetres) =>
        VlfListeners.All().Where(listener => listener.Caravan != null && listener.Listening && ElfRule.Hears(listener.AerialDepthMetres, reachMetres)).ToList();

    /// <summary>A code group or a letter has gone out: logged, and told for each place that heard it, whose people are glad of the word.</summary>
    void Deliver(ElfItem item, CompElfTransmitter line, List<VlfListener> hearing)
    {
        RadioLog.Add(RadioLogKind.World, "PhobosElf_LogSent".Translate(line.parent.LabelCap.Named("STATION"), item.Label.Named("WHAT"), hearing.Count.Named("COUNT")).Resolve());
        foreach (VlfListener listener in hearing)
        {
            if (item.IsLetter)
            {
                Find.LetterStack.ReceiveLetter("PhobosElf_LetterTitle".Translate(listener.Label.Named("PLACE")),
                    "PhobosElf_LetterText".Translate(listener.Label.Named("PLACE"), item.letter.Named("TEXT")), LetterDefOf.NeutralEvent, listener.Caravan);
                foreach (Pawn pawn in listener.People.ToList())
                    pawn.needs?.mood?.thoughts?.memories?.TryGainMemory(ThoughtMaker.MakeThought(VlfDefOf.PhobosRadio_WordByVlf, 1));
            }
            else if (item.code is { } code)
            {
                string text = "PhobosElf_CodeHeard".Translate(listener.Label.Named("PLACE"), code.LabelCap.Named("CODE"), code.description.Named("MEANING")).Resolve();
                if (code.urgent)
                    Find.LetterStack.ReceiveLetter("PhobosElf_CodeTitle".Translate(listener.Label.Named("PLACE"), code.LabelCap.Named("CODE")), text,
                        LetterDefOf.ThreatSmall, listener.Caravan);
                else Messages.Message(text, listener.Caravan, MessageTypeDefOf.NeutralEvent);
            }
        }
        if (Seen.Wants("radio.elf-sent", line.parent, item.IsLetter ? "letter" : "code"))
            Seen.Note("radio.elf-sent", line.parent, item.Label, item.IsLetter ? "letter" : "code",
                new[] { new KeyValuePair<string, double>("heardBy", hearing.Count), new KeyValuePair<string, double>("reachMetres", line.Antenna.ReachMetres) });
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref items, "PhobosElf_Items", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosElf_NextId", 1);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) items = items?.Where(static item => item != null && (item.code != null || item.letter.Length > 0)).ToList() ?? new List<ElfItem>();
    }
}
