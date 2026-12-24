using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Items;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A relay standing on the world map that can be given a mailbox, so that it keeps the colony's mail and sends it on.</summary>
public interface IMailboxSite
{
    bool Mailbox { get; }
    void FitMailbox();
    /// <summary>It as a relay now, or null while it does not work.</summary>
    RelayNode? Node();
}

/// <summary>
/// The places that hold the colony's mail, and the hours its stations connect at by themselves (Radio 0.188.0; docs/development/radio-mail.md, ML8, ML9 and ML11; the
/// owner's card of 4 Dec 2026, "Friendly towns and your own"). Up to three, chosen by the player for the whole colony: friendly towns with an HF set, the colony's other
/// homes, and its own masts and posts with a mailbox. Saved with the mail.
/// <para>Cost: nothing on its own.</para>
/// </summary>
public static class MailPlaces
{
    static readonly int[] UsualHours = { 2, 8, 14, 20 };

    static List<WorldObject> holders = new();
    static List<int> hours = new(UsualHours);

    /// <summary>The places the player chose, whether or not they hold mail now. At most the rules' number.</summary>
    public static IReadOnlyList<WorldObject> Chosen => holders;

    static readonly List<WorldObject> all = new();
    static int allTick = -1, allVersion = -1;

    /// <summary>
    /// Every place that holds the colony's mail: those chosen, and each home of the colony's in orbit with a station that has power, which holds
    /// it by itself, outside the number chosen (Radio 0.258.0; docs/development/radio-from-orbit.md, OH5: a store-and-forward station over
    /// everyone below it, as the amateur PACSATs were). Worked out at most once a tick.
    /// </summary>
    public static IReadOnlyList<WorldObject> Holders
    {
        get
        {
            int now = Phobos.Framework.GameNow.Ticks();
            if (now == allTick && Version == allVersion) return all;
            (allTick, allVersion) = (now, Version);
            all.Clear();
            all.AddRange(holders);
            foreach (Map map in Find.Maps)
                if (map.Parent is { } home && HoldsInOrbit(home) && !holders.Contains(home)) all.Add(home);
            return all;
        }
    }

    /// <summary>Whether a place is a home of the colony's in orbit with a station that has power, which holds mail without being chosen (OH5).</summary>
    public static bool HoldsInOrbit(WorldObject place) =>
        place is MapParent { HasMap: true } home && SatelliteMail.OwnHome(home) && SpacePath.InSpace(home.Tile) && SatelliteMail.HasStation(home.Map);
    /// <summary>The hours of its own clock at which each home connects, in order.</summary>
    public static IReadOnlyList<int> Hours => hours;
    /// <summary>Goes up whenever either is changed.</summary>
    public static int Version { get; private set; }

    public static void Clear()
    {
        holders = new List<WorldObject>();
        hours = new List<int>(UsualHours);
        Version++;
    }

    public static void ExposeData()
    {
        Scribe_Collections.Look(ref holders, "PhobosRadioMailHolders", LookMode.Reference);
        Scribe_Collections.Look(ref hours, "PhobosRadioMailHours", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        holders ??= new List<WorldObject>();
        hours ??= new List<int>(UsualHours);
        holders.RemoveAll(static place => place == null);
    }

    // ---- Who holds mail ----

    /// <summary>Whether a place passes mail on now: a town while it talks to the colony, a home with a station that has power, a mast or a post with a mailbox while it works.</summary>
    public static bool Passes(WorldObject place) => !place.Destroyed && place switch
    {
        MapParent home when SatelliteMail.OwnHome(home) => SatelliteMail.HasStation(home.Map),
        Settlement { Faction: { } faction } => FactionDoctors.Talks(faction),
        IMailboxSite site => site.Mailbox && site.Node() != null,
        _ => false,
    };

    /// <summary>Why a place would not hold the colony's mail, or null.</summary>
    public static string? Refusal(WorldObject place)
    {
        if (place is MapParent home && SatelliteMail.OwnHome(home)) return SatelliteMail.HasStation(home.Map) ? null : "PhobosRadioSteps_HolderNoStation".Translate(home.LabelCap.Named("PLACE")).Resolve();
        if (place is IMailboxSite site) return site.Mailbox ? null : "PhobosRadioSteps_HolderNoMailbox".Translate(place.LabelCap.Named("PLACE")).Resolve();
        if (place is not Settlement { Faction: { } faction } town || !FactionDoctors.Talks(faction)) return "PhobosRadioMail_WillNotTalk".Translate(place.LabelCap.Named("TOWN")).Resolve();
        // Radio 0.268.0 (MA14): a town that trusts the colony by letter holds its mail whatever its people think of it.
        if (faction.PlayerGoodwill < RadioRulesDef.Current.mailHolderGoodwill && !TownPost.Holds(town))
            return "PhobosRadioSteps_HolderGoodwill".Translate(town.LabelCap.Named("TOWN"), RadioRulesDef.Current.mailHolderGoodwill.Named("GOODWILL")).Resolve();
        return HfMail.Has(town) ? null : "PhobosRadioSteps_HolderNoSet".Translate(town.LabelCap.Named("TOWN")).Resolve();
    }

    /// <summary>Every place that could be chosen, seen from a home: the colony's own first, then towns, the nearest of each first. Those chosen already are left out.</summary>
    public static List<WorldObject> Candidates(Map home)
    {
        bool Near(WorldObject place) => SpacePath.InView(home.Tile, place.Tile);
        IEnumerable<WorldObject> ours = Find.WorldObjects.AllWorldObjects.Where(place => place is MapParent other && other != home.Parent && SatelliteMail.OwnHome(other) || place is IMailboxSite { Mailbox: true });
        IEnumerable<WorldObject> towns = Find.WorldObjects.Settlements.Where(static town => town.Faction is { IsPlayer: false });
        return ours.Where(Near).OrderBy(Away).Concat(towns.Where(Near).OrderBy(Away)).Where(place => !Holders.Contains(place) && Refusal(place) == null).ToList();

        float Away(WorldObject place) => SpacePath.Apart(home.Tile, place.Tile);
    }

    public static bool Full => holders.Count >= RadioRulesDef.Current.mailHolders;

    public static void Add(WorldObject place)
    {
        string? why = Full ? "PhobosRadioSteps_HoldersFull".Translate(RadioRulesDef.Current.mailHolders.Named("MOST")).Resolve() : Refusal(place);
        if (why != null)
        {
            Messages.Message(why, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (holders.Contains(place)) return;
        holders.Add(place);
        Version++;
        MailSteps.LookAgain();
        Messages.Message("PhobosRadioSteps_HolderAdded".Translate(place.LabelCap.Named("PLACE")), new GlobalTargetInfo(place), MessageTypeDefOf.TaskCompletion, historical: false);
        string kind = place is IMailboxSite ? "mailbox" : place is MapParent home && SatelliteMail.OwnHome(home) ? "home" : "town";
        if (Seen.Wants("radio.mail-holder", null, kind)) Seen.Note("radio.mail-holder", null, place.LabelCap, kind);
    }

    /// <summary>No longer chosen. What it holds already still goes on from there.</summary>
    public static void Remove(WorldObject place)
    {
        if (!holders.Contains(place) && HoldsInOrbit(place))
        {
            Messages.Message("PhobosRadioSteps_OrbitHoldsAlways".Translate(place.LabelCap.Named("PLACE")), MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        if (!holders.Remove(place)) return;
        Version++;
        MailSteps.LookAgain();
        Messages.Message("PhobosRadioSteps_HolderRemoved".Translate(place.LabelCap.Named("PLACE")), MessageTypeDefOf.TaskCompletion, historical: false);
    }

    /// <summary>One that is no more is no longer chosen.</summary>
    internal static void Tidy()
    {
        if (holders.RemoveAll(static place => place.Destroyed) > 0) Version++;
    }

    /// <summary>How a home's mail crosses straight to a place, besides by HF, in words: "microwave", "data radio", "satellite". Empty with none.</summary>
    public static string JoinedBy(Map home, WorldObject place)
    {
        var ways = new List<string>();
        if (Backbone.Fastest(home.Parent, place) is { Worth: > 0 }) ways.Add(RadioMailDefOf.PhobosRadio_ByMicrowave.label);
        else if (DataWays.SpeedBetween(home.Parent, place) > 0) ways.Add(RadioMailDefOf.PhobosRadio_ByDataRadio.label);
        if (WireWays.SpeedBetween(home.Parent, place) > 0) ways.Add(RadioMailDefOf.PhobosRadio_ByWire.label);
        if (SatelliteMail.Carriers().Any(satellite => !satellite.Dead && SatelliteMail.Skies(satellite, home.Parent).Count > 0 && SatelliteMail.Skies(satellite, place).Count > 0))
            ways.Add(RadioMailDefOf.PhobosRadio_BySatellite.label);
        return ways.ToCommaList();
    }

    // ---- The hours ----

    /// <summary>Puts an hour among those the stations connect at, or takes it out.</summary>
    public static void ToggleHour(int hour)
    {
        if (!hours.Remove(hour))
        {
            if (hours.Count >= RadioRulesDef.Current.mailHours)
            {
                Messages.Message("PhobosRadioSteps_HoursFull".Translate(RadioRulesDef.Current.mailHours.Named("MOST")), MessageTypeDefOf.RejectInput, historical: false);
                return;
            }
            hours.Add(hour);
            hours.Sort();
        }
        Version++;
        MailSteps.LookAgain();
        if (Seen.Wants("radio.mail-set-hours")) Seen.Note("radio.mail-set-hours", null, string.Join(", ", hours), null, new[] { new KeyValuePair<string, double>("hours", hours.Count) });
    }

    /// <summary>An hour since the year nought by the clock of a place.</summary>
    public static int LocalHour(WorldObject place, long hour) => GenDate.HourOfDay(hour * GenDate.TicksPerHour, Find.WorldGrid.LongLatOf(place.Tile).x);

    /// <summary>
    /// Whether two places connect by HF in an hour by themselves. A home calls at its set hours and answers at any; what stands in towns is always listening, and they
    /// call each other at any hour.
    /// </summary>
    public static bool Connect(WorldObject a, WorldObject b, long hour)
    {
        bool first = a is MapParent one && SatelliteMail.OwnHome(one), second = b is MapParent two && SatelliteMail.OwnHome(two);
        return !first && !second || first && MailStepRule.Connects(hours, LocalHour(a, hour)) || second && MailStepRule.Connects(hours, LocalHour(b, hour));
    }
}

/// <summary>
/// The mailbox a caravan fits at a relay mast or a relay post (Radio 0.188.0, ML9): it holds the colony's mail there and sends it on by whatever that place has, be it
/// microwave, data radio or a satellite. It stays until the relay does not, and what it holds is lost with it. Its price is the rules' [authored].
/// </summary>
public static class Mailboxes
{
    static List<ThingDefCountClass> Costs => RadioRulesDef.Current.mailboxCosts;

    /// <summary>The research it still waits for, or null.</summary>
    public static ResearchProjectDef? Awaits => RadioMailDefOf.PhobosRadio_HfData.IsFinished ? null : RadioMailDefOf.PhobosRadio_HfData;

    public static string CostText => Costs.Select(static cost => cost.Summary).ToCommaList(useAnd: true);

    static IEnumerable<Thing> Carried(Caravan caravan, ThingDef what) => CaravanInventoryUtility.AllInventoryItems(caravan).Where(thing => thing.def == what);

    /// <summary>Why a caravan cannot fit one now, or null.</summary>
    public static string? Refusal(Caravan caravan, IMailboxSite site)
    {
        if (site.Mailbox) return "PhobosRadioSteps_MailboxFittedAlready".Translate().Resolve();
        if (!RadioMailDefOf.PhobosRadio_HfData.IsFinished) return "PhobosRadio_DataRelayResearch".Translate(RadioMailDefOf.PhobosRadio_HfData.LabelCap.Named("RESEARCH")).Resolve();
        return Costs.Any(cost => Stacks.Count(Carried(caravan, cost.thingDef)) < cost.count) ? "PhobosRadio_DataRelayShort".Translate(CostText.Named("COST")).Resolve() : null;
    }

    public static void Fit(Caravan caravan, IMailboxSite site)
    {
        if (Refusal(caravan, site) is { } why)
        {
            Messages.Message(why, caravan, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        foreach (ThingDefCountClass cost in Costs) Stacks.Spend(Carried(caravan, cost.thingDef), cost.count);
        site.FitMailbox();
        var place = (WorldObject)site;
        // With room among the places that hold mail, it is one of them at once: nobody fits a mailbox to leave it empty.
        bool chosen = !MailPlaces.Full;
        Messages.Message("PhobosRadioSteps_MailboxFitted".Translate(place.LabelCap.Named("PLACE")), place, MessageTypeDefOf.TaskCompletion, historical: false);
        if (chosen) MailPlaces.Add(place);
        string at = place is WorldObject_PhobosRelayMast ? "mast" : "post";
        if (Seen.Wants("radio.mailbox", null, at)) Seen.Note("radio.mailbox", null, place.LabelCap, at);
    }

    /// <summary>The button a caravan of the colony's has on its tile. Once fitted it stays, greyed out, saying so (Radio 0.248.1; as the data relay's).</summary>
    public static IEnumerable<Gizmo> ForCaravan(Caravan caravan, IMailboxSite site)
    {
        if (!caravan.IsPlayerControlled) yield break;
        var fit = new Command_Action
        {
            defaultLabel = "PhobosRadioSteps_MailboxFit".Translate(),
            defaultDesc = "PhobosRadioSteps_MailboxFitDesc".Translate(((WorldObject)site).LabelCap.Named("PLACE"), CostText.Named("COST")),
            icon = UI.SatelliteTextures.Mail,
            action = () => Fit(caravan, site),
        };
        if (Refusal(caravan, site) is { } why) fit.Disable(why);
        yield return fit;
    }

    /// <summary>The relay's own line: how much mail it holds; null with no mailbox.</summary>
    public static string? Line(IMailboxSite site)
    {
        if (!site.Mailbox) return null;
        int held = MailSteps.HeldAt((WorldObject)site);
        return held == 0 ? "PhobosRadioSteps_MailboxEmpty".Translate().Resolve() : "PhobosRadioSteps_MailboxHolds".Translate(held.Named("COUNT")).Resolve();
    }
}
