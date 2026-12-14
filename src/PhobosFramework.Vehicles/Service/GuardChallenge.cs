using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;

namespace Phobos.VehicleSystems;

/// <summary>What came of an air defence's call on guard to one of the player's aircraft, and who answered, if anybody.</summary>
/// <param name="Reply">What came of the call.</param>
/// <param name="Who">Who answered or kept silent, for the message: a colonist aboard, one at home, or the home station's subpersona. Null where nobody did.</param>
/// <param name="MHz">The guard frequency it was made on, or 0 with no call.</param>
/// <param name="Social">The Social level of the colonist who answered or kept silent, for a bluff (RD36); below 0 for a subpersona, a colonist who cannot talk anyone round, or nobody.</param>
public readonly record struct GuardAnswer(GuardReply Reply, string? Who = null, float MHz = 0f, int Social = -1)
{
    public static readonly GuardAnswer None = new(GuardReply.NoCall);
}

/// <summary>Answers for a call on guard; D'thorga Signals and Society's Vehicle Framework tie-in registers one.</summary>
public interface IGuardChallengeSource
{
    /// <summary>
    /// The site's call to the aircraft on a guard frequency and what came of it, by the one link sum, each way: whether its town keeps a radio on a guard band, whether
    /// the call reaches a set aboard that works one, whether jamming drowns it, and who aboard, or at home through the aircraft's radio, answers. An enemy's call is
    /// never answered. Worked out when asked, and asked only as a site decides whether to fire.
    /// </summary>
    GuardAnswer Challenge(AerialVehicleInFlight flight, VehiclePawn vehicle, SkySite site, bool enemy);

    /// <summary>Whether the aircraft's own radio jammer is sending (a radar-deceiving pod is the Framework's own to read).</summary>
    bool Jamming(VehiclePawn vehicle);

    /// <summary>
    /// A call came for a crewless aircraft and nobody at home could answer it: someone is asked to the radio desk (the radio's rule, RadioDeskCall), so the site's next
    /// call finds them there. Once for each contact.
    /// </summary>
    void NobodyHome(AerialVehicleInFlight flight, VehiclePawn vehicle, SkySite site);

    /// <summary>Whether the faction has a flight of its own in the sky near the tile now (RD36: the likeliest faction for a bluff to claim). The living sky is the radio's.</summary>
    bool FliesNear(Faction faction, PlanetTile tile);
}

/// <summary>
/// The guard challenge's seam (Framework 0.691.0; docs/development/radar-and-air-defence.md, RD35). D'thorga Framework knows nothing of radio: with no source registered
/// (the radio not installed), no site makes a call, and only a transponder answering everyone names an aircraft.
/// </summary>
public static class GuardChallenge
{
    static IGuardChallengeSource? source;

    /// <summary>Registers the radio's answers; called once, at start-up.</summary>
    public static void Register(IGuardChallengeSource challengeSource) => source = challengeSource;

    /// <summary>Whether sites call on guard at all: the radio is installed. The bluff's switch is offered only then, as there is nothing to answer without it.</summary>
    public static bool Offered => source != null;

    public static GuardAnswer Make(AerialVehicleInFlight flight, VehiclePawn vehicle, SkySite site, bool enemy) =>
        source?.Challenge(flight, vehicle, site, enemy) ?? GuardAnswer.None;

    public static bool RadioJamming(VehiclePawn vehicle) => source?.Jamming(vehicle) ?? false;

    public static void NobodyHome(AerialVehicleInFlight flight, VehiclePawn vehicle, SkySite site) => source?.NobodyHome(flight, vehicle, site);

    public static bool FliesNear(Faction faction, PlanetTile tile) => source?.FliesNear(faction, tile) ?? false;
}
