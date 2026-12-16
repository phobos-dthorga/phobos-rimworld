using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// A bluff on guard (Framework 0.693.0; docs/development/radar-and-air-defence.md, RD36; the owner's cards of 15 Dec 2026). With its switch on, a crew an enemy's air
/// defence calls answers as another faction's aircraft instead of keeping radio silence. Whether it is believed is <see cref="IffRule.Believes"/>: the Social level of
/// whoever answers against a bar a player can read, raised by a more advanced enemy, by guns and by coming in close, and never once the aircraft is given away. A
/// believed bluff holds the site's fire; one seen through is fired on as at a named enemy, and the faction claimed hears of it and thinks less of the player.
/// <para>Cost: nothing with the switch off. With it on, once a contact, one pass over the factions and the world's towns to pick whom to claim; saved with the contact.</para>
/// </summary>
public static class GuardBluff
{
    /// <summary>The goodwill the claimed faction loses with the player when a bluff is seen through, once a contact (authored, for the owner to revise).</summary>
    public const int CaughtGoodwill = 10;

    /// <summary>Whether the switch is offered: the player's own aircraft, with the radio installed to answer calls at all.</summary>
    public static bool Offered(VehiclePawn? vehicle) => Transponder.Offered(vehicle) && GuardChallenge.Offered;

    /// <summary>Whether the aircraft's crew bluffs when an enemy calls.</summary>
    public static bool On(VehiclePawn? vehicle) => vehicle?.GetComp<CompPhobosVehicleSystems>() is { BluffsEnemies: true };

    /// <summary>Whether this answer can be a bluff: the switch is on and somebody in touch kept silent to an enemy's call (a subpersona answers, but never lies).</summary>
    public static bool Tries(VehiclePawn vehicle, GuardAnswer answer) => answer.Reply == GuardReply.KeptSilent && On(vehicle);

    /// <summary>Sets whether the crew bluffs, and says so. The button's one call.</summary>
    public static void Set(CompPhobosVehicleSystems systems, bool on)
    {
        systems.BluffsEnemies = on;
        NamedArgument who = systems.Vehicle.LabelShort.Named("VEHICLE");
        Messages.Message((on ? "PhobosIff_BluffSetOn" : "PhobosIff_BluffSetOff").Translate(who).Resolve(), MessageTypeDefOf.SilentInput, historical: false);
        string variant = on ? "bluff" : "silence";
        if (Seen.Wants("vehicles.guard-bluff-mode", systems.Vehicle, variant)) Seen.Note("vehicles.guard-bluff-mode", systems.Vehicle, variant, variant);
    }

    /// <summary>The faction this contact's bluff claims, picked once and saved with it; null where none fits, and the crew keeps silent.</summary>
    public static Faction? ClaimFor(SkyContact met, SkySite site, PlanetTile here)
    {
        if (met.claim == SkyContact.NotPicked)
        {
            met.claim = BluffClaims.Pick(site.Faction, here, GuardChallenge.FliesNear)?.loadID ?? SkyContact.NoClaim;
            return met.claim == SkyContact.NoClaim ? null : Find.FactionManager.AllFactionsListForReading.Find(f => f.loadID == met.claim);
        }
        if (met.claim == SkyContact.NoClaim) return null;
        // A faction gone since (defeated, or now at war with the site) is passed off no longer; another is picked.
        Faction? kept = Find.FactionManager.AllFactionsListForReading.Find(f => f.loadID == met.claim);
        if (kept != null && BluffClaims.Plausible(kept, site.Faction)) return kept;
        met.claim = SkyContact.NotPicked;
        return ClaimFor(met, site, here);
    }

    /// <summary>What the site weighs: who answered, how far on it is, and what gives the aircraft away.</summary>
    public static BluffLook Look(SkySite site, GuardAnswer answer, IffLook look) =>
        new(answer.Social, BluffClaims.Against(site.Faction), look.Armed, look.Closing, look.RadarHeard || look.AnswersEveryone || look.Jamming);

    /// <summary>The site believed the bluff and holds its fire; the player is told once a contact (G15), though the site asks again while the aircraft stays near.</summary>
    public static void Believed(AerialVehicleInFlight flight, VehiclePawn vehicle, SkySite site, SkyContact met, Faction claim, GuardAnswer answer, BluffLook bluff)
    {
        if (Seen.Wants("aircraft.guard-bluff", vehicle, "believed"))
            Seen.Note("aircraft.guard-bluff", vehicle, site.Says + " as " + claim.Name + ", Social " + bluff.Social + " against " + IffRule.BluffBar(bluff.Against, bluff.Armed, bluff.Closing), "believed");
        if (vehicle.Faction == Faction.OfPlayer && !met.believedTold && (met.believedTold = true))
            Messages.Message("PhobosIff_BluffBelieved".Translate(site.Faction.Name.Named("FACTION"), site.Place.Named("PLACE"), vehicle.LabelShort.Named("VEHICLE"), claim.Name.Named("CLAIM"),
                (answer.Who ?? "").Named("WHO")).Resolve(), new GlobalTargetInfo(flight), MessageTypeDefOf.PositiveEvent, historical: false);
    }

    /// <summary>
    /// The site saw through the bluff: the faction claimed hears of it once a contact and thinks less of the player (the owner's card: "Fires, and word spreads"), and
    /// the message says why it failed. Returns the reason for the shot's own message.
    /// </summary>
    public static string CaughtOut(AerialVehicleInFlight flight, VehiclePawn vehicle, SkySite site, SkyContact met, Faction claim, GuardAnswer answer, BluffLook bluff, IffLook look)
    {
        int bar = IffRule.BluffBar(bluff.Against, bluff.Armed, bluff.Closing);
        string why = bluff.GivenAway
            ? "PhobosIff_BluffGivenAway".Translate((look.Jamming ? "PhobosIff_CueJamming" : look.AnswersEveryone ? "PhobosIff_CueTransponder" : "PhobosIff_CueRadarHeard").Translate().Named("CUE")).Resolve()
            : "PhobosIff_BluffBelowBar".Translate((answer.Who ?? "").Named("WHO"), bluff.Social.Named("SOCIAL"), bar.Named("BAR")).Resolve();
        if (Seen.Wants("aircraft.guard-bluff", vehicle, "caught"))
            Seen.Note("aircraft.guard-bluff", vehicle, site.Says + " as " + claim.Name + ", Social " + bluff.Social + " against " + bar + (bluff.GivenAway ? ", given away" : ""), "caught");
        if (!met.caught && vehicle.Faction == Faction.OfPlayer)
        {
            met.caught = true;
            // Word spreads by the game's own goodwill, with its letter if the faction turns hostile.
            claim.TryAffectGoodwillWith(Faction.OfPlayer, -CaughtGoodwill, canSendMessage: false, canSendHostilityLetter: true);
            Messages.Message("PhobosIff_BluffCaught".Translate(site.Faction.Name.Named("FACTION"), vehicle.LabelShort.Named("VEHICLE"), claim.Name.Named("CLAIM"), why.Named("WHY"),
                CaughtGoodwill.Named("GOODWILL")).Resolve(), new GlobalTargetInfo(flight), MessageTypeDefOf.NegativeEvent, historical: false);
        }
        return "PhobosIff_WhyBluffFailed".Translate(claim.Name.Named("CLAIM")).Resolve();
    }
}
