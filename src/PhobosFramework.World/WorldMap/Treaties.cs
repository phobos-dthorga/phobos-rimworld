using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using RimWorld;
using Verse;

namespace Phobos.Framework.WorldMap;

/// <summary>
/// What a treaty binds (DS8, Framework 0.694.0): every reader asks whether a treaty binds one of these, never a kind's name, so a later step plugs in by
/// reading a bind (step 2's calls read <see cref="Defence"/>, passage reads territory, tribute adds a bind of its own).
/// </summary>
public static class TreatyBinds
{
    /// <summary>Closes the pair to wars of ours both ways for the treaty's term: none begins from tension, and neither may declare one.</summary>
    public const string NoWar = "noWar";
    public const string Trade = "trade";
    public const string Passage = "passage";
    public const string Defence = "defence";
    public const string Alliance = "alliance";
    /// <summary>
    /// Forbids trade between the pair (Framework 0.772.0; world industry IN21): their towns' deals break, told once. No kind of ours binds it yet, so it is
    /// read and never found until a Def adds a kind that does.
    /// </summary>
    public const string Embargo = "embargo";
    /// <summary>
    /// Limits how many launchers for strike missiles the side it binds may hold (Framework 0.981.0; WM15 in docs/development/strategic-submarine-world.md):
    /// <see cref="PhobosTreaty.limit"/> is the number, and <see cref="LauncherLimits"/> counts them. A kind that binds it is proposed with a number.
    /// </summary>
    public const string Launchers = "launchers";
}

/// <summary>
/// A kind of treaty (DS8, DS10): what it binds and the lines a proposal must pass. The kinds are data (Signals and Society's <c>Defs/Treaties.xml</c>), so a pack
/// of Defs can add one or change a line. Its label and description are the game's usual Def text, for translators.
/// </summary>
public class PhobosTreatyKindDef : Def
{
    /// <summary>What it binds, from <see cref="TreatyBinds"/>.</summary>
    public List<string> binds = new();
    /// <summary>The goodwill a faction must have with the colony to sign; -101 or less for none (non-aggression, signed with a hostile faction too).</summary>
    public int goodwillLine;
    /// <summary>Their trust in the colony needed, before the term and the voice.</summary>
    public float trustLine;
    /// <summary>The terms offered, in years; 0 is "until ended".</summary>
    public List<int> terms = new() { 1, 2, 5 };
    /// <summary>Whether a proposal may be made at all yet; false shows it greyed with <see cref="waitsFor"/> (passage waits for territory, card S5).</summary>
    public bool proposable = true;
    /// <summary>Why it cannot be proposed yet, shown on its greyed button.</summary>
    public string waitsFor = "";
    /// <summary>Its icon on the Diplomacy page; the game's own path or ours.</summary>
    public string iconPath = "";
    /// <summary>Its order on the page.</summary>
    public int order;

    public bool Binds(string bind) => binds.Contains(bind);
}

/// <summary>Which side of the ledger an entry is on (DS6): the faction's trust in the colony, or the colony's in the faction.</summary>
public enum TrustSide
{
    /// <summary>The faction's trust in the colony: what the colony kept and broke.</summary>
    Theirs,
    /// <summary>The colony's trust in the faction: what they kept and broke.</summary>
    Ours,
}

/// <summary>What an entry of the trust ledger was for (DS7). Saved by name.</summary>
public enum TrustDeed
{
    TreatyKept,
    TreatyBroken,
    PromiseKept,
    PromiseBroken,
    CallAnswered,
    CallIgnored,
    Help,
    WarDeclared,
    Raid,
    Attack,
    /// <summary>Another faction heard the colony broke a treaty with someone else.</summary>
    HeardBreak,
    /// <summary>A missile of the colony's struck a place of theirs, and they lay it to the colony (Framework 0.973.0; WM35 in docs/development/strategic-submarine-world.md).</summary>
    Struck,
    /// <summary>The same, with a nuclear warhead.</summary>
    StruckNuclear,
    /// <summary>Another faction heard of a missile strike of the colony's on someone else.</summary>
    HeardStrike,
    /// <summary>The same, with a nuclear warhead.</summary>
    HeardNuclear,
    /// <summary>The colony was the first in this world to use one: booked once in a game, with everyone who heard of it.</summary>
    FirstNuclear,
    /// <summary>A boat of the colony's was found under in their own water, and was seen out of it or would not go (Framework 0.974.0; WM23).</summary>
    CaughtInWater,
    /// <summary>The same, and they held her at a port of theirs.</summary>
    HeldInWater,
    /// <summary>Another faction heard that someone else held a boat of the colony's.</summary>
    HeardHeld,
    /// <summary>A contract over many days was paid to its end, as for a boat built to order (Framework 0.997.0; SO21 in docs/development/strategic-submarine-order.md).</summary>
    ContractKept,
    /// <summary>They learnt that the colony put their own dead in a bone works (Framework 0.1047.0; HM483 in docs/development/machines-and-chemistry/works-grim-side.md).</summary>
    Desecrated,
    /// <summary>They learnt that it did so with somebody else's.</summary>
    HeardDesecrated,
}

/// <summary>One entry of the trust ledger (DS6): a faction, a side, a deed, its weight when booked and its day. Faded by age when read.</summary>
public sealed class PhobosTrustEntry : IExposable
{
    public Faction? faction;
    public TrustSide side;
    public TrustDeed deed;
    public float weight;
    public int tick = -1;
    /// <summary>A few words for the ledger's row (a town, a treaty's kind), as the code wrote it; never translated text.</summary>
    public string about = "";

    public PhobosTrustEntry() { }

    public PhobosTrustEntry(Faction faction, TrustSide side, TrustDeed deed, float weight, int tick, string about)
    {
        this.faction = faction;
        this.side = side;
        this.deed = deed;
        this.weight = weight;
        this.tick = tick;
        this.about = about;
    }

    /// <summary>Whether it fades at the slower rate: a broken treaty, and a nuclear strike.</summary>
    public bool FadesSlowly => deed is TrustDeed.TreatyBroken or TrustDeed.HeardBreak or TrustDeed.StruckNuclear or TrustDeed.HeardNuclear or TrustDeed.FirstNuclear;

    public void ExposeData()
    {
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref side, "side");
        Scribe_Values.Look(ref deed, "deed");
        Scribe_Values.Look(ref weight, "weight");
        Scribe_Values.Look(ref tick, "tick", -1);
        Scribe_Values.Look(ref about, "about", "");
    }
}

/// <summary>How a treaty ended (DS12). Saved by name.</summary>
public enum TreatyEnd
{
    /// <summary>Still in force.</summary>
    None,
    /// <summary>It ran its term: kept.</summary>
    Kept,
    /// <summary>Renewed before its end: a new treaty follows it with no gap.</summary>
    Renewed,
    /// <summary>The colony ended it early, or went to war with the partner: a break.</summary>
    BrokenByColony,
    /// <summary>The partner went to war with the colony: a break of theirs.</summary>
    BrokenByThem,
    /// <summary>The game made the partner hostile, or the partner is gone: it lapsed, with no break.</summary>
    Lapsed,
}

/// <summary>
/// A treaty of the colony's with a faction (DS8, DS12, Framework 0.694.0): its kind, when signed, when its term ends (-1 for "until ended") and how it
/// ended. <see cref="by"/> is null for the colony, so treaties between other factions (slice 7's card 2) can use the same list later.
/// </summary>
public sealed class PhobosTreaty : IExposable
{
    public PhobosTreatyKindDef? kind;
    public Faction? with;
    /// <summary>The other party; null is the colony.</summary>
    public Faction? by;
    public int signed = -1;
    /// <summary>When its term ends, in ticks; -1 for "until ended".</summary>
    public int ends = -1;
    public int years;
    public int ended = -1;
    public TreatyEnd end;
    /// <summary>Whether the colony has been told its term is ending soon.</summary>
    public bool noticed;

    // A treaty that limits launchers (Framework 0.981.0; WM15 to WM19 in docs/development/strategic-submarine-world.md); nothing for any other kind.
    /// <summary>The most launchers the bound side may hold; -1 for a treaty that counts none.</summary>
    public int limit = -1;
    /// <summary>From when more than the number is a breach: the signing, or the end of the days to come down.</summary>
    public int dueFrom = -1;
    /// <summary>Whether the partner has been told the count that had to come down.</summary>
    public bool told;
    /// <summary>The constructed roofs that stood on the bound side's homes at the signing, and may stay.</summary>
    public List<RoofsThen> roofs = new();
    /// <summary>The bays that were sealed, opened again, and not told of: the thing's ID number and the bay's, as "1204/3".</summary>
    public List<string> openedQuietly = new();

    public bool InForce => end == TreatyEnd.None;

    public bool WithColony => by == null;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref kind, "kind");
        Scribe_References.Look(ref with, "with");
        Scribe_References.Look(ref by, "by");
        Scribe_Values.Look(ref signed, "signed", -1);
        Scribe_Values.Look(ref ends, "ends", -1);
        Scribe_Values.Look(ref years, "years");
        Scribe_Values.Look(ref ended, "ended", -1);
        Scribe_Values.Look(ref end, "end");
        Scribe_Values.Look(ref noticed, "noticed");
        Scribe_Values.Look(ref limit, "limit", -1);
        if (Scribe.mode == LoadSaveMode.Saving && limit < 0) return;
        Scribe_Values.Look(ref dueFrom, "dueFrom", -1);
        Scribe_Values.Look(ref told, "told");
        Scribe_Collections.Look(ref roofs, "roofs", LookMode.Deep);
        Scribe_Collections.Look(ref openedQuietly, "openedQuietly", LookMode.Value);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        roofs ??= new List<RoofsThen>();
        roofs.RemoveAll(static each => each?.marks == null);
        openedQuietly ??= new List<string>();
    }
}

/// <summary>The trust ledger and the colony's treaties, on the war list beside the wars and wrongs (DS14).</summary>
public sealed partial class GameComponent_PhobosWars
{
    List<PhobosTrustEntry> trust = new();
    List<PhobosTreaty> pacts = new();

    /// <summary>The trust ledger, the oldest first (DS6).</summary>
    public IReadOnlyList<PhobosTrustEntry> TrustLedger => trust;

    /// <summary>The colony's treaties, in force and lately ended, the oldest first (DS8).</summary>
    public IReadOnlyList<PhobosTreaty> Pacts => pacts;

    /// <summary>Raised whenever a treaty is signed or ends, so an answer kept from the treaties (the trade window's prices) is asked again only then.
    /// Not saved: it starts again with each game.</summary>
    public int PactsVersion { get; private set; }

    /// <summary>Books an entry of the trust ledger now.</summary>
    public PhobosTrustEntry Book(Faction faction, TrustSide side, TrustDeed deed, float weight, int now, string about = "")
    {
        var entry = new PhobosTrustEntry(faction, side, deed, weight, now, about);
        trust.Add(entry);
        if (Seen.Wants("framework.trust-booked", null, deed.ToString()))
            Seen.Note("framework.trust-booked", null, faction.Name + " " + side + ": " + deed, deed.ToString(),
                new[] { new KeyValuePair<string, double>("weight", weight) });
        return entry;
    }

    bool firstNuclear;

    /// <summary>True once in a game: the first time anyone hears that the colony used a nuclear missile (Framework 0.973.0; WM35).</summary>
    public bool TakeFirstNuclear()
    {
        if (firstNuclear) return false;
        firstNuclear = true;
        return true;
    }

    /// <summary>Lets go of entries whose faction is gone, or that <paramref name="forgotten"/> says have faded away.</summary>
    public int Forget(System.Func<PhobosTrustEntry, bool> forgotten) => trust.RemoveAll(entry => entry.faction == null || forgotten(entry));

    /// <summary>The treaties in force with a faction.</summary>
    public IEnumerable<PhobosTreaty> InForceWith(Faction faction) => pacts.Where(pact => pact.InForce && pact.WithColony && pact.with == faction);

    /// <summary>Whether a treaty in force between the colony and a faction binds this (<see cref="TreatyBinds"/>).</summary>
    public bool Binds(Faction faction, string bind)
    {
        for (int i = 0; i < pacts.Count; i++)
            if (pacts[i].InForce && pacts[i].WithColony && pacts[i].with == faction && pacts[i].kind?.Binds(bind) == true) return true;
        return false;
    }

    /// <summary>Whether a treaty in force binds the pair of two factions, either of which may be the colony.</summary>
    public bool Binds(Faction x, Faction y, string bind) => x.IsPlayer ? Binds(y, bind) : y.IsPlayer && Binds(x, bind);

    /// <summary>
    /// Whether a treaty in force between two factions binds this (Framework 0.772.0), the colony's own and, unlike <see cref="Binds(Faction, Faction, string)"/>,
    /// those between two other factions (<see cref="PhobosTreaty.by"/>) too.
    /// </summary>
    public bool BindsEitherWay(Faction x, Faction y, string bind)
    {
        for (int i = 0; i < pacts.Count; i++)
        {
            PhobosTreaty pact = pacts[i];
            if (!pact.InForce || pact.kind?.Binds(bind) != true) continue;
            bool xIn = pact.with == x || (pact.by == null ? x.IsPlayer : pact.by == x);
            bool yIn = pact.with == y || (pact.by == null ? y.IsPlayer : pact.by == y);
            if (xIn && yIn && x != y) return true;
        }
        return false;
    }

    /// <summary>A treaty signed now between the colony and a faction.</summary>
    public PhobosTreaty Sign(PhobosTreatyKindDef kind, Faction with, int years, int now, int ticksPerYear)
    {
        var pact = new PhobosTreaty { kind = kind, with = with, signed = now, years = years, ends = years > 0 ? now + years * ticksPerYear : -1 };
        pacts.Add(pact);
        PactsVersion++;
        return pact;
    }

    /// <summary>A treaty ends now, as given; ended treaties beyond the newest twenty are let go.</summary>
    public void EndPact(PhobosTreaty pact, TreatyEnd how, int now)
    {
        if (!pact.InForce) return;
        pact.end = how;
        pact.ended = now;
        // Only a treaty in force looks at them.
        pact.roofs.Clear();
        pact.openedQuietly.Clear();
        PactsVersion++;
        int ended = pacts.Count(static each => !each.InForce);
        if (ended > 20) pacts.RemoveAll(each => !each.InForce && each != pact && ended-- > 20);
    }

    void ExposeDiplomacy()
    {
        Scribe_Collections.Look(ref trust, "PhobosWars_Trust", LookMode.Deep);
        Scribe_Collections.Look(ref pacts, "PhobosWars_Pacts", LookMode.Deep);
        Scribe_Values.Look(ref firstNuclear, "PhobosWars_FirstNuclear");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        trust ??= new List<PhobosTrustEntry>();
        trust.RemoveAll(static each => each?.faction == null);
        pacts ??= new List<PhobosTreaty>();
        pacts.RemoveAll(static each => each?.with == null || each.kind == null);
    }
}
