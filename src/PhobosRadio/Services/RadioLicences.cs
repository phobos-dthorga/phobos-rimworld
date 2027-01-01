using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>A colonist's radio licence (Radio 0.228.0; docs/development/identity-cards.md, ID7): their callsign, and when and where it was issued.</summary>
public sealed class RadioLicence : IExposable
{
    public int PawnId = -1;
    public string Call = "";
    /// <summary>When it was issued, as ticks since the world began; and the tile of the home it was issued at.</summary>
    public long IssuedAt;
    public int TileId = -1;

    public PlanetTile Tile => TileId >= 0 && Find.WorldGrid != null ? new PlanetTile(TileId, Find.WorldGrid.Surface) : PlanetTile.Invalid;

    public void ExposeData()
    {
        Scribe_Values.Look(ref PawnId, "PhobosLicencePawn", -1);
        Scribe_Values.Look(ref Call, "PhobosLicenceCall", "");
        Scribe_Values.Look(ref IssuedAt, "PhobosLicenceIssuedAt");
        Scribe_Values.Look(ref TileId, "PhobosLicenceTile", -1);
        Call ??= "";
    }
}

/// <summary>
/// The colony's radio licences (Radio 0.228.0, ID7). A callsign is kept once earned, so it no longer changes when the colony's first home is
/// abandoned (a gravship leaving, say), as it did while it was worked out afresh each time it was shown. A colonist who earned one before is issued
/// theirs the first time it is asked for. Removing the radio drops the list harmlessly.
/// <para>Cost: a dictionary look-up each time a callsign is asked for; a few numbers and a word saved for each licence.</para>
/// </summary>
public static class RadioLicences
{
    static readonly Dictionary<int, RadioLicence> byPawn = new();

    static GameComponent_PhobosRadioLicences? Kept => Current.Game?.GetComponent<GameComponent_PhobosRadioLicences>();

    public static IReadOnlyCollection<RadioLicence> All => byPawn.Values;

    /// <summary>This person's licence, or null.</summary>
    public static RadioLicence? Of(Pawn pawn) => byPawn.TryGetValue(Persons.Of(pawn), out RadioLicence? held) ? held : null;

    /// <summary>The licence of the person of this number, for somebody who has no body to ask by (Radio 0.636.0); or null.</summary>
    public static RadioLicence? OfPerson(int person) => byPawn.TryGetValue(person, out RadioLicence? held) ? held : null;

    /// <summary>Issues this person a licence for this callsign, at this home, now; nothing if they hold one already.</summary>
    public static RadioLicence? Issue(Pawn pawn, string call, PlanetTile tile)
    {
        if (call.Length == 0 || Kept is not { } kept) return null;
        if (Of(pawn) is { } held) return held;
        var licence = new RadioLicence { PawnId = Persons.Of(pawn), Call = call, IssuedAt = Find.TickManager.TicksAbs, TileId = tile.Valid ? tile.tileId : -1 };
        kept.licences.Add(licence);
        byPawn[licence.PawnId] = licence;
        IdentityCards.Changed();
        if (Seen.Wants("radio.licence-issued", pawn)) Seen.Note("radio.licence-issued", pawn, call);
        return licence;
    }

    internal static void Load(List<RadioLicence> licences)
    {
        byPawn.Clear();
        foreach (RadioLicence licence in licences)
            if (licence.PawnId >= 0 && licence.Call.Length > 0) byPawn[licence.PawnId] = licence;
    }

    /// <summary>For testing: takes this person's licence away, so it is issued again by the rules.</summary>
    internal static bool Revoke(Pawn pawn)
    {
        if (Kept is not { } kept || Of(pawn) is not { } held) return false;
        kept.licences.Remove(held);
        byPawn.Remove(Persons.Of(pawn));
        IdentityCards.Changed();
        return true;
    }

    // ---- Strangers (ID13) ----

    /// <summary>
    /// A stranger's licence, worked out and never saved: whether they hold one (their people talk by radio, and <see cref="LicenceRule"/> says so),
    /// their home station's tile and their callsign. Null for those who hold none.
    /// </summary>
    public static (string Call, PlanetTile Home)? Stranger(Pawn pawn)
    {
        if (pawn.Faction is not { IsPlayer: false } faction || !FactionDoctors.Talks(faction) || !LicenceRule.StrangerHolds(Persons.Of(pawn), (int)faction.def.techLevel)) return null;
        PlanetTile home = IdentityCardWorker.HomeOf(pawn, ours: false);
        if (!home.Valid) return null;
        return (QslRule.Callsign(QslCalls.PlacePrefixOf(home), Find.WorldGrid.LongLatOf(home).y, Persons.Of(pawn)), home);
    }

    /// <summary>Whether the colony's log has a contact with the station at this tile: a card from it, other than one only heard.</summary>
    public static bool Worked(PlanetTile home) =>
        RadioQsl.Cards.Any(card => card.Kind != QslContact.Listener && (card.Settlement != null ? card.Settlement.Tile == home : card.TileId == home.tileId));
}

/// <summary>Keeps the licences with the game (Radio 0.228.0).</summary>
public sealed class GameComponent_PhobosRadioLicences : GameComponent
{
    internal List<RadioLicence> licences = new();

    public GameComponent_PhobosRadioLicences(Game game) => RadioLicences.Load(licences);

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref licences, "PhobosRadioLicences", LookMode.Deep);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        licences ??= new List<RadioLicence>();
        licences.RemoveAll(static licence => licence == null || licence.Call.Length == 0);
        RadioLicences.Load(licences);
    }
}
