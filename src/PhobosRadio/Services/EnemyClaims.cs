using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>What the colony made of an enemy's claim on guard (EB1 to EB5).</summary>
public enum ClaimOutcome
{
    /// <summary>No claim was made: the setting is off, the enemy has no radios, or no faction fits.</summary>
    NoClaim = 0,
    /// <summary>It called, and nobody (and no subpersona) kept watch on a guard frequency to hear it.</summary>
    Unheard = 1,
    /// <summary>Only a subpersona heard it: logged as unconfirmed; it never names a liar, nor believes one.</summary>
    Unconfirmed = 2,
    /// <summary>The listener believed it: the batteries hold, and the radar names it only once it is close.</summary>
    Believed = 3,
    /// <summary>The listener saw through it: named at once, and the faction claimed hears of it.</summary>
    SeenThrough = 4,
}

/// <summary>An enemy's claim weighed: what came of it, whom it claimed, who heard it, and the bar and the Social level it was weighed on.</summary>
public readonly record struct ClaimVerdict(ClaimOutcome Outcome, Faction? Claimed = null, Pawn? Listener = null, int Bar = 0, int Social = -1)
{
    public static readonly ClaimVerdict None = new(ClaimOutcome.NoClaim);
}

/// <summary>
/// Enemies bluff your batteries (Radio 0.484.0; docs/development/air-zones-and-identification.md, EB1 to EB8; the owner's cards of 15 Dec 2026). A hostile aircraft coming at a
/// home calls the colony's station on guard as another faction's flight, the best plausible one (<see cref="BluffClaims"/>). Whoever keeps radio watch sees through it when their
/// Social reaches the bar (<see cref="IffRule.SeesThrough"/>), raised when the faction claimed really has a flight plan due and lowered by each of the home's radar aids.
/// <para><b>One call any attacker can make</b> (EB8): <see cref="Weigh"/> says what the colony made of a claim, and <see cref="Caught"/> what a caught one costs the liar; the held
/// raid and a scout over a zone use them, and any other attack may.</para>
/// <para>Cost: one pick and one look at the home's radars and batteries the first time an attack comes in sight; nothing kept beyond two numbers on the raid.</para>
/// </summary>
public static class EnemyClaims
{
    /// <summary>How far in a believed raid comes before the radar names it anyway (authored, four fifths of its way).</summary>
    public const float CloseShare = 0.8f;

    /// <summary>What a caught claim costs the liar with the faction it pretended to be, in goodwill (authored).</summary>
    public const int CaughtGoodwill = 10;

    /// <summary>How near a faction's flight must be to make it the likeliest claim (authored; the guard bluff's own figure, RD36).</summary>
    public const double NearTiles = 10.0;

    /// <summary>The living sky's flights of the faction aloft within <see cref="NearTiles"/> of the tile, by each flight's own path.</summary>
    public static bool FliesNear(Faction faction, PlanetTile tile)
    {
        if (GameComponent_PhobosSky.Current is not { } sky) return false;
        foreach (SkyFlight flight in sky.Flights)
            if (flight.faction == faction && flight.Aloft && WorldPlaces.SameLayer(flight.from, tile) && flight.Way.TilesFrom(tile, out _) <= NearTiles) return true;
        return false;
    }

    /// <summary>How many of the radar aids the home has (EB3): a working radar with the moving-target filter, one with the plot extractor, a fire-control radar with the optical tracker.</summary>
    public static int Aids(Map home)
    {
        var picture = MapComponent_PhobosRadar.For(home);
        int aids = 0;
        if (picture.Radars.Any(static radar => radar.Working && RadioUpgrades.Figure(radar.parent, RadioUpgrades.MovingTargetFilter, 0f) >= 1f)) aids++;
        if (picture.Radars.Any(static radar => radar.Working && radar.HasPlotExtractor)) aids++;
        if (home.GetComponent<MapComponent_PhobosAirDefence>() is { } defence && defence.Controls.Any(static control => control.parent.Faction == Faction.OfPlayer && control.Working && control.HasCamera)) aids++;
        return aids;
    }

    static int Social(Pawn pawn) => pawn.skills?.GetSkill(SkillDefOf.Social) is { TotallyDisabled: false } skill ? skill.Level : -1;

    /// <summary>
    /// A hostile aircraft coming at <paramref name="home"/> claims to be another faction's flight: what the colony made of it. <paramref name="named"/> is whether the radar has
    /// named it hostile already. The same facts give the same answer; nothing here is a roll of the dice.
    /// </summary>
    public static ClaimVerdict Weigh(Map home, Faction liar, bool named)
    {
        if (!RadioMod.Settings.enemiesBluff || !liar.HostileTo(Faction.OfPlayer) || !BluffClaims.HasRadios(liar)) return ClaimVerdict.None;
        if (BluffClaims.Pick(Faction.OfPlayer, home.Tile, FliesNear, liar) is not { } claimed) return ClaimVerdict.None;
        if (!GuardWatch.HasGuardStation(home)) return new ClaimVerdict(ClaimOutcome.Unheard, claimed);
        RadioWatchState watch = RadioWatch.Of(home);
        if (watch.FirstListener is not { } listener)
            return new ClaimVerdict(watch.Operator != null ? ClaimOutcome.Unconfirmed : ClaimOutcome.Unheard, claimed);
        bool planDue = WorldComponent_PhobosAirZones.Current?.PlanDue(claimed, home) == true;
        int aids = Aids(home), social = Social(listener);
        int bar = IffRule.SeeThroughBar(BluffClaims.Against(liar), planDue, aids);
        bool through = IffRule.SeesThrough(social, BluffClaims.Against(liar), planDue, aids, named);
        var verdict = new ClaimVerdict(through ? ClaimOutcome.SeenThrough : ClaimOutcome.Believed, claimed, listener, bar, social);
        if (Seen.Wants("radio.enemy-claim", listener, verdict.Outcome.ToString()))
            Seen.Note("radio.enemy-claim", listener, liar.Name + " as " + claimed.Name, verdict.Outcome.ToString(),
                new[] { new System.Collections.Generic.KeyValuePair<string, double>("bar", bar), new System.Collections.Generic.KeyValuePair<string, double>("social", social),
                    new System.Collections.Generic.KeyValuePair<string, double>("aids", aids) });
        return verdict;
    }

    /// <summary>What the call was, in the radio log, as it came in (EB4, EB5): believed or unconfirmed, it reads as the flight it claimed to be.</summary>
    public static void Logged(Map home, ClaimVerdict verdict)
    {
        if (verdict.Claimed is not { } claimed) return;
        NamedArgument place = home.Parent.LabelCap.Named("HOME"), claimedName = claimed.Name.Named("CLAIMED");
        switch (verdict.Outcome)
        {
            case ClaimOutcome.Believed:
                RadioLog.Add(RadioLogKind.World, "PhobosEnemyClaim_Believed".Translate(place, claimedName, verdict.Listener!.LabelShort.Named("LISTENER")).Resolve());
                break;
            case ClaimOutcome.Unconfirmed:
                RadioLog.Add(RadioLogKind.World, "PhobosEnemyClaim_Unconfirmed".Translate(place, claimedName).Resolve());
                if (Seen.Wants("radio.enemy-claim", null, "Unconfirmed")) Seen.Note("radio.enemy-claim", null, claimed.Name, "Unconfirmed");
                break;
        }
    }

    /// <summary>
    /// A claim seen through (EB6): the faction it pretended to be hears of it, thinks less of the liar where the game lets their goodwill move, and trusts the colony more
    /// for the warning. Returns the line for the warning's letter.
    /// </summary>
    public static string Caught(Map home, Faction liar, ClaimVerdict verdict)
    {
        Faction claimed = verdict.Claimed!;
        bool moved = claimed.CanChangeGoodwillFor(liar, -CaughtGoodwill) && claimed.TryAffectGoodwillWith(liar, -CaughtGoodwill, canSendMessage: false, canSendHostilityLetter: false);
        Trust.Book(claimed, TrustSide.Theirs, TrustDeed.Help, "PhobosEnemyClaim_TrustAbout".Translate(liar.Name.Named("LIAR")).Resolve());
        string text = "PhobosEnemyClaim_SeenThrough".Translate(verdict.Listener!.LabelShort.Named("LISTENER"), liar.Name.Named("LIAR"), claimed.Name.Named("CLAIMED"),
            verdict.Social.Named("SOCIAL"), verdict.Bar.Named("BAR")).Resolve();
        if (moved) text += " " + "PhobosEnemyClaim_Grudge".Translate(claimed.Name.Named("CLAIMED"), liar.Name.Named("LIAR"), CaughtGoodwill.Named("GOODWILL")).Resolve();
        RadioLog.Add(RadioLogKind.Diplomacy, text);
        if (Seen.Wants("radio.enemy-claim-caught", null, moved ? "grudge" : "fixed"))
            Seen.Note("radio.enemy-claim-caught", null, liar.Name + " as " + claimed.Name, moved ? "grudge" : "fixed",
                new[] { new System.Collections.Generic.KeyValuePair<string, double>("goodwill", moved ? CaughtGoodwill : 0) });
        return text;
    }
}
