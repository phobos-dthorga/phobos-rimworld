using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>How far the question is whether a town wrote a letter at all.</summary>
public enum MeetingAsked { No, There, Told }

/// <summary>
/// A town asks the colony to meet its people half-way, to trade (Radio 0.197.0; docs/development/radio-mail.md, ML34). With <b>False letters</b> on, some of these are nobody's
/// from that town: an enemy wrote them, handed them in somewhere else, and waits at the place. <b>Every false one has something wrong that the player can see for themselves</b>: its
/// first postmark is another town's, and besides that its stamp, its signature or its season does not fit, or it is not sealed where that town's own letters are. Looking at it
/// closely may find it, and asking the town by mail always does. What is said beside it is the same for both.
/// <para>Cost: one path over the world map for each town it is drawn for, when one is due to be written. Once a game hour, a look at the caravans for the one that stands.</para>
/// </summary>
public sealed class WorldLetterMeeting : WorldLetterWorker
{
    /// <summary>The shortest and the longest way there and back from the middle that anybody is asked to go, on foot, in days [authored].</summary>
    const float ShortestDays = 0.6f, LongestDays = 7f;
    /// <summary>How long they leave for the letter to come and for people to pack, in days; what one that is warned is worth to a town; how far from the middle of the way they may choose.</summary>
    const int SpareDays = 3, Warned = 2, AroundMiddle = 3;

    static bool forceFalse;

    static bool FalseOnes => RadioMod.Settings.falseLetters;

    public override bool Minds => false;
    public override bool Asks(WorldAffair affair) => affair.outcome.Length == 0;
    /// <summary>The place can be shown for as long as they are there, whatever is under way.</summary>
    public override bool Stands(WorldAffair affair) => affair.dueAt > 0;
    public override Settlement? HandedInAt(WorldAffair affair) => affair.forger != null ? affair.other : affair.town;

    // ---- Writing one ----

    public override bool Begin(WorldAffair affair)
    {
        if (affair.HomeMap is not { } home || affair.town is not { CanTradeNow: true, TraderKind: not null } town || Middle(home, town) is not { } tile) return false;
        float half = CaravanArrivalTimeEstimator.EstimatedTicksToArrive(home.Tile, tile, null) / (float)GenDate.TicksPerDay;
        if (half is < ShortestDays or > LongestDays) return false;
        affair.tile = tile;
        // The day begins at midnight where they meet, and they stay until its end.
        long shift = GenDate.LocalTicksOffsetFromLongitude(Find.WorldGrid.LongLatOf(tile).x);
        affair.day = (Now + shift) / GenDate.TicksPerDay * GenDate.TicksPerDay - shift + (Mathf.CeilToInt(half * 1.2f) + SpareDays) * (long)GenDate.TicksPerDay;
        if (forceFalse || FalseOnes && Rand.Chance((float)MailEyesRule.FalseShare)) Forge(affair, town, home);
        (affair.honest, affair.forced) = (affair.forger == null, forceFalse);
        Say(affair, "day", DayOf(affair));
        Say(affair, "place", WorldDistance.Where(tile));
        Say(affair, "season", (affair.clue == "season" ? Other(GenLocalDate.Season(town.Tile)) : GenLocalDate.Season(town.Tile)).Label());
        return true;
    }

    /// <summary>A free place near the middle of the way between two, or null.</summary>
    static PlanetTile? Middle(Map home, Settlement town)
    {
        if (!Find.WorldReachability.CanReach(home.Tile, town.Tile)) return null;
        using WorldPath path = home.Tile.Layer.Pather.FindPath(home.Tile, town.Tile, null);
        if (!path.Found || path.NodeCount < 4) return null;
        List<PlanetTile> nodes = path.NodesReversed;
        int middle = nodes.Count / 2;
        for (int off = 0; off <= AroundMiddle; off++)
            foreach (int i in new[] { middle - off, middle + off })
                if (i > 0 && i < nodes.Count - 1 && !Find.WorldObjects.AnyWorldObjectAt(nodes[i])) return nodes[i];
        return null;
    }

    /// <summary>An enemy writes it in the town's name, where there is one, and another town to hand it in at. [Simplification: that town takes in anybody's letters.]</summary>
    static void Forge(WorldAffair affair, Settlement town, Map home)
    {
        Faction? forger = Find.FactionManager.AllFactionsVisible.Where(static faction => !faction.IsPlayer && !faction.temporary && !faction.defeated && faction.def.humanlikeFaction && faction.HostileTo(Faction.OfPlayer)
            && Find.WorldObjects.Settlements.Exists(theirs => theirs.Faction == faction)).RandomElementWithFallback();
        Settlement? other = Find.WorldObjects.Settlements.Where(other => other != town && other.Faction is { IsPlayer: false } && WorldPlaces.SameLayer(other.Tile, home.Tile) && MailPlaces.Passes(other))
            .OrderBy(other => WorldPlaces.TilesApart(other.Tile, home.Tile)).Take(6).OrderBy(static _ => Rand.Value).FirstOrDefault(other => MailSteps.Due(other, home.Parent, affair.def!.kilobytes * 8000.0).At != null);
        if (forger == null || other == null) return;
        (affair.forger, affair.other) = (forger, other);
        affair.clue = CodeBooks.Between(town, home.Parent) ? "seal" : new[] { "stamp", "signature", "season" }.RandomElement();
        if (affair.clue == "signature") affair.writer = WorldPost.NameFor(town.Faction);
    }

    static Season Other(Season season) => season switch
    {
        Season.Spring => Season.Fall, Season.Fall => Season.Spring, Season.Winter or Season.PermanentWinter => Season.Summer, _ => Season.Winter,
    };

    public override void Dress(WorldAffair affair, PhobosMessage message)
    {
        if (affair.forger == null) return;
        // Whoever wrote it has not got the book.
        message.isSealed = false;
        if (affair.clue != "stamp") return;
        Color.RGBToHSV(message.stampColour, out float hue, out float depth, out float light);
        message.stampColour = Color.HSVToRGB(Mathf.Repeat(hue + 0.4f, 1f), Mathf.Max(depth, 0.45f), Mathf.Max(light, 0.5f));
    }

    static string DayOf(WorldAffair affair) => GenDate.DateFullStringAt(affair.day, Find.WorldGrid.LongLatOf(affair.tile));

    // ---- It has come ----

    static long EndOf(WorldAffair affair) => affair.day + GenDate.TicksPerDay;

    public override void Came(WorldAffair affair, PhobosMessage message, Map home)
    {
        // What they write afterwards asks for nothing.
        if (affair.outcome.Length > 0) return;
        long left = EndOf(affair) - Now;
        if (left <= 0)
        {
            message.note = "PhobosRadioMeet_TooLate".Translate().Resolve();
            affair.outcome = "past";
            return;
        }
        affair.dueAt = EndOf(affair);
        int ticks = CaravanArrivalTimeEstimator.EstimatedTicksToArrive(home.Tile, affair.tile, null);
        message.note = "PhobosRadioMeet_Note".Translate(affair.townName.Named("TOWN"), DayOf(affair).Named("DAY"), ((int)left).ToStringTicksToPeriod().Named("LEFT"), ticks.ToStringTicksToPeriod().Named("ROAD"), Def.goodwill.Named("GOODWILL")).Resolve();
        var place = (WorldObject_PhobosMeeting)WorldObjectMaker.MakeWorldObject(MailEyesDefOf.PhobosRadio_Meeting);
        (place.affair, place.townName, place.until, place.Tile) = (affair.id, affair.townName, EndOf(affair), affair.tile);
        if (affair.town?.Faction is { } faction) place.SetFaction(faction);
        Find.WorldObjects.Add(place);
        if (affair.forger == null || !CodeBooks.Between(affair.town, affair.home)) return;
        affair.seen = true;
        message.note += "\n\n" + "PhobosRadioMeet_NotSealed".Translate(affair.townName.Named("TOWN")).Resolve();
    }

    static WorldObject_PhobosMeeting? PlaceOf(WorldAffair affair) => Find.WorldObjects.AllWorldObjects.OfType<WorldObject_PhobosMeeting>().FirstOrDefault(place => place.affair == affair.id);

    // ---- What can be done about it ----

    public override IEnumerable<MailAction> Choices(WorldAffair affair, PhobosMessage message, Map home)
    {
        if (PlaceOf(affair) is { } place) yield return new MailAction("PhobosRadioMeet_Show".Translate().Resolve(), () => CameraJumper.TryJumpAndSelect(place), null, "PhobosRadioMeet_ShowTip".Translate().Resolve());
        if (affair.outcome.Length > 0 || affair.seen) yield break;
        Pawn? looks = Looks(home);
        yield return new MailAction("PhobosRadioMeet_Look".Translate().Resolve(), () => Look(affair, home),
            affair.looked ? "PhobosRadioMeet_LookedAlready".Translate().Resolve() : looks == null ? "PhobosRadioMeet_NobodyLooks".Translate().Resolve() : null,
            "PhobosRadioMeet_LookTip".Translate((looks?.LabelShort ?? "?").Named("PAWN"), Level(looks).Named("LEVEL")).Resolve());
        if (affair.asked == MeetingAsked.No && affair.answer.Length == 0)
            yield return Choice(affair, home, "PhobosRadioMeet_Ask".Translate().Resolve(), "ask", "PhobosRadioMeet_AskTip".Translate(affair.townName.Named("TOWN")).Resolve());
    }

    static int Level(Pawn? pawn) => pawn?.skills?.GetSkill(SkillDefOf.Intellectual) is { TotallyDisabled: false } skill ? skill.Level : 0;

    static Pawn? Looks(Map home) => home.mapPawns.FreeColonistsSpawned.Where(static pawn => !pawn.Downed && pawn.Awake() && !pawn.InMentalState && pawn.health.capacities.CapableOf(PawnCapacityDefOf.Sight)).MaxByWithFallback(Level);

    /// <summary>Whoever is cleverest goes through it, once: they find what is wrong, or nothing, which proves nothing.</summary>
    static void Look(WorldAffair affair, Map home)
    {
        if (affair.looked || affair.outcome.Length > 0 || Looks(home) is not { } pawn) return;
        affair.looked = true;
        NamedArgument name = pawn.LabelShort.Named("PAWN");
        if (affair.forger != null && Rand.Chance((float)MailEyesRule.NoticeChance(Level(pawn))))
        {
            affair.seen = true;
            WorldPost.Note(affair, "PhobosRadioMeet_Found".Translate(name, (affair.other?.LabelCap ?? "?").Named("OTHER"), affair.townName.Named("TOWN"), Clue(affair).Named("CLUE")).Resolve());
        }
        else WorldPost.Note(affair, "PhobosRadioMeet_FoundNothing".Translate(name).Resolve());
        SatelliteMail.Changed();
        string how = affair.seen ? "found" : "nothing";
        if (Seen.Wants("radio.meeting-looked", pawn, how)) Seen.Note("radio.meeting-looked", pawn, affair.townName + (affair.forger != null ? ", false: " + affair.clue : ", true"), how);
    }

    static string Clue(WorldAffair affair) => affair.clue switch
    {
        "stamp" => "PhobosRadioMeet_ClueStamp".Translate((affair.town?.Faction?.Name ?? "?").Named("FACTION")).Resolve(),
        "signature" => "PhobosRadioMeet_ClueSignature".Translate(affair.writer.Named("WRITER"), affair.townName.Named("TOWN")).Resolve(),
        "season" => "PhobosRadioMeet_ClueSeason".Translate(affair.townName.Named("TOWN")).Resolve(),
        _ => "PhobosRadioMeet_ClueSeal".Translate(affair.townName.Named("TOWN")).Resolve(),
    };

    /// <summary>The question is there: from now on they try to answer it.</summary>
    public override void Answered(WorldAffair affair, string answer)
    {
        (affair.answer, affair.answerSent, affair.asked) = ("", false, MeetingAsked.There);
        if (affair.forger != null) WorldPost.Goodwill(affair.town?.Faction, Warned);
        Tells(affair);
    }

    static void Tells(WorldAffair affair)
    {
        if (affair.asked != MeetingAsked.There) return;
        if (affair.forger == null ? WorldPost.Aside(affair, "r_yessubject", "r_yes") : WorldPost.Aside(affair, "r_nosubject", "r_no")) affair.asked = MeetingAsked.Told;
    }

    public override void AsideCame(WorldAffair affair, PhobosMessage message)
    {
        if (affair.forger != null)
        {
            affair.seen = true;
            message.note = "PhobosRadioMeet_NotTheirs".Translate(affair.townName.Named("TOWN"), Warned.Named("GOODWILL")).Resolve();
        }
        WorldPost.Note(affair, (affair.forger != null ? "PhobosRadioMeet_ToldNo" : "PhobosRadioMeet_ToldYes").Translate(affair.townName.Named("TOWN")).Resolve());
        string how = affair.forger != null ? "false" : "true";
        if (Seen.Wants("radio.meeting-asked", null, how)) Seen.Note("radio.meeting-asked", null, affair.townName, how);
    }

    // ---- At the place ----

    /// <summary>The caravan of the colony's that has stopped there, or null.</summary>
    static Caravan? There(WorldAffair affair) => Find.WorldObjects.Caravans.Find(caravan => caravan.Tile == affair.tile && caravan.IsPlayerControlled && !caravan.pather.Moving);

    public override void Hour(WorldAffair affair)
    {
        Tells(affair);
        if (affair.dueAt == 0) return;
        // An honest town that is no more, or no friend by now, sends nobody; and nobody waits with the setting turned off.
        if (affair.forger == null ? affair.town is not { Destroyed: false, Faction: { } faction } || faction.HostileTo(Faction.OfPlayer) : !FalseOnes && !affair.forced || affair.forger.deactivated || !affair.forger.HostileTo(Faction.OfPlayer))
        {
            if (affair.outcome.Length == 0) affair.outcome = "past";
            affair.dueAt = 0;
            GoneFrom(affair);
            return;
        }
        if (There(affair) is not { } caravan) return;
        if (affair.forger != null) Spring(affair, caravan);
        else if (!affair.told)
        {
            affair.told = true;
            Tell("PhobosRadioMeet_Here".Translate(affair.townName.Named("TOWN"), caravan.LabelCap.Named("CARAVAN")).Resolve(), caravan, MessageTypeDefOf.PositiveEvent);
        }
    }

    public override void Over(WorldAffair affair) => GoneFrom(affair);

    static void GoneFrom(WorldAffair affair)
    {
        if (PlaceOf(affair) is { Destroyed: false } place) place.Destroy();
    }

    /// <summary>Nobody from the town is there. False where the game allows no fight at this place now: then they keep their heads down.</summary>
    static bool Spring(WorldAffair affair, Caravan caravan)
    {
        string text = "PhobosRadioMeet_Sprung".Translate(affair.townName.Named("TOWN"), (affair.forger?.Name ?? "?").Named("FACTION")).Resolve();
        if (affair.forger is not { } forger || !MailEyes.Strike(forger, caravan, text)) return false;
        (affair.outcome, affair.dueAt) = ("sprung", 0);
        GoneFrom(affair);
        WorldPost.Note(affair, text);
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.meeting-sprung")) Seen.Note("radio.meeting-sprung", null, affair.townName + " by " + forger.Name + ", " + affair.clue);
        return true;
    }

    /// <summary>Why a caravan cannot meet anybody there now, or null.</summary>
    internal static string? Refusal(WorldAffair affair, Caravan caravan) => caravan.pather.Moving ? "PhobosRadioMeet_Moving".Translate().Resolve()
        : affair.forger == null && (affair.town is not { CanTradeNow: true } town || Trader(caravan, town) == null) ? "PhobosRadioMeet_NobodyTrades".Translate().Resolve() : null;

    static Pawn? Trader(Caravan caravan, Settlement town) => BestCaravanPawnUtility.FindBestNegotiator(caravan, town.Faction, town.TraderKind);

    /// <summary>A caravan goes up to whoever waits there.</summary>
    internal static void Meet(WorldAffair affair, Caravan caravan)
    {
        if (affair.dueAt == 0 || Refusal(affair, caravan) != null) return;
        if (affair.forger != null)
        {
            if (!Spring(affair, caravan)) Messages.Message("PhobosRadioMeet_NobodyYet".Translate(), caravan, MessageTypeDefOf.NeutralEvent, historical: false);
            return;
        }
        Settlement town = affair.town!;
        if (affair.outcome.Length == 0)
        {
            (affair.outcome, affair.told) = ("met", true);
            WorldPost.Goodwill(town.Faction, affair.def!.goodwill);
            WorldPost.Note(affair, "PhobosRadioMeet_Met".Translate(caravan.LabelCap.Named("CARAVAN"), affair.townName.Named("TOWN")).Resolve());
            if (Seen.Wants("radio.meeting-met")) Seen.Note("radio.meeting-met", null, affair.townName);
        }
        Find.WindowStack.Add(new Dialog_Trade(Trader(caravan, town), town));
    }

    /// <summary>For testing: a false one comes to a home now, whatever the setting says. What came, in words.</summary>
    internal static string FalseNow(Map home)
    {
        forceFalse = true;
        try
        {
            string clue = "nobody to write it, or to hand it in at: it is true";
            return WorldPost.OneNow(WorldDefOf.PhobosRadio_TownMeeting, home, affair =>
            {
                if (affair.forger != null) clue = affair.clue + ", by " + affair.forger.Name + ", handed in at " + affair.other?.LabelCap;
            }) + " (" + clue + ")";
        }
        finally
        {
            forceFalse = false;
        }
    }

    /// <summary>The day is over. They write once that nobody came; of a false one, nobody ever hears.</summary>
    public override void Due(WorldAffair affair)
    {
        GoneFrom(affair);
        if (affair.outcome.Length == 0) affair.outcome = affair.forger == null ? "missed" : "past";
        if (affair.outcome == "missed") WorldPost.WriteAgain(affair, "r_missedsubject", "r_missed");
    }
}

/// <summary>
/// The place where somebody is to be met (Radio 0.197.0, ML34), on the world map from the day their letter comes until the day it names is over. It knows only which letter it is
/// for; <see cref="WorldLetterMeeting"/> settles what is found there. It does nothing each tick.
/// </summary>
[StaticConstructorOnStartup]
public sealed class WorldObject_PhobosMeeting : WorldObject
{
    internal int affair;
    internal string townName = "?";
    internal long until;

    static readonly Texture2D MeetIcon = ContentFinder<Texture2D>.Get("UI/Commands/Trade");

    WorldAffair? Affair => WorldPost.WithId(affair);

    public override string Label => "PhobosRadioMeet_Place".Translate(townName.Named("TOWN")).Resolve();

    public override Material Material => MaterialPool.MatFrom(def.texture, ShaderDatabase.WorldOverlayTransparentLit, Faction?.Color ?? Color.white, 3550);

    public override string GetInspectString()
    {
        string text = "PhobosRadioMeet_PlaceUntil".Translate(((int)System.Math.Max(0, until - Find.TickManager.TicksAbs)).ToStringTicksToPeriod().Named("TIME")).Resolve();
        return Affair is { seen: true } ? text + "\n" + "PhobosRadioMeet_PlaceSeen".Translate(townName.Named("TOWN")).Resolve() : text;
    }

    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        foreach (Gizmo gizmo in base.GetCaravanGizmos(caravan)) yield return gizmo;
        if (Affair is not { dueAt: > 0 } about) yield break;
        var meet = new Command_Action
        {
            defaultLabel = "PhobosRadioMeet_Meet".Translate(), defaultDesc = "PhobosRadioMeet_MeetDesc".Translate(townName.Named("TOWN")), icon = MeetIcon,
            action = () => WorldLetterMeeting.Meet(about, caravan),
        };
        if (WorldLetterMeeting.Refusal(about, caravan) is { } why) meet.Disable(why);
        yield return meet;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref affair, "PhobosMeetingAbout");
        Scribe_Values.Look(ref townName, "PhobosMeetingTown", "?");
        Scribe_Values.Look(ref until, "PhobosMeetingUntil");
    }
}
