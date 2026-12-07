using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A fix, written down (Radio 0.310.0; docs/development/radio-mail-answers.md, MA30): when direction finding fixes a sender, its operator writes a note at that moment, in the
/// home's mail: what was fixed, where, on what band, when, and how sure (how wide the fix is, by <see cref="BearingRule.Spread"/>, and how well the bearings crossed). Fixes
/// themselves are never saved; the note is. It can be sent on to a friendly town near the place, which is glad to know.
/// <para>Cost: nothing but at a fix, which comes once for each sender; then a look over the world's towns for the nearest to the place.</para>
/// </summary>
public static class FixNotes
{
    /// <summary>How near a town must be to the fix to care, in world tiles, and the goodwill it gives for the note [A].</summary>
    public const int NearTiles = 10, SendOnGoodwill = 2;
    /// <summary>Crossing angles for a good and a fair cut, in degrees [A]: an operator's own words for how far to trust a fix.</summary>
    public const double GoodCut = 60, FairCut = 35;

    const string FactTile = "fixTile", DoneSentOn = "fixon";

    /// <summary>Writes the note: at a home, on a map (<paramref name="where"/> a few words), or over the world (<paramref name="at"/>).</summary>
    public static void Write(Map? onMap, PlanetTile at, string what, string band, string where, double spreadKm, double crossDegrees, string by)
    {
        MapParent? home = onMap is { IsPlayerHome: true, Parent: { } parent } ? parent
            : Find.Maps.Where(static map => map.IsPlayerHome && map.Parent != null).OrderBy(map => Find.WorldGrid.ApproxDistanceInTiles(map.Tile, at)).FirstOrDefault()?.Parent;
        if (home == null) return;
        string cut = (crossDegrees >= GoodCut ? "PhobosRadioFix_CutGood" : crossDegrees >= FairCut ? "PhobosRadioFix_CutFair" : "PhobosRadioFix_CutShallow").Translate().Resolve();
        string spread = spreadKm >= 1 ? "PhobosRadioFix_Km".Translate(WorldDistance.Text(spreadKm).Named("KM")).Resolve()
            : "PhobosRadioFix_Metres".Translate(((int)System.Math.Round(spreadKm * 1000)).Named("METRES")).Resolve();
        string words = "PhobosRadioFix_Words".Translate(by.Named("BY"), what.Named("WHAT"), where.Named("WHERE"), band.Named("BAND"),
            GenDate.DateFullStringWithHourAt(Find.TickManager.TicksAbs, Find.WorldGrid.LongLatOf(home.Tile)).Named("WHEN"), spread.Named("SPREAD"),
            ((int)crossDegrees).Named("ANGLE"), cut.Named("CUT")).Resolve();
        var note = new PhobosMessage(FixDefOf.PhobosRadio_FixNote, MailGrade.Priority, "PhobosRadioFix_Subject".Translate(what.Named("WHAT")).Resolve(), words) { signed = by }
            .From(home).To(home);
        if (at.Valid) note.data = MailFactsRule.Set(note.data, FactTile, new[] { at.tileId.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        PhobosMail.Deliver(note);
        if (Seen.Wants("radio.fix-note", null, "written")) Seen.Note("radio.fix-note", null, what + ", " + spread, "written", new[] { new System.Collections.Generic.KeyValuePair<string, double>("angle", crossDegrees) });
    }

    /// <summary>A sender's place in the band, as a note gives it: the middle of the first span it sends on, or every band for a jammer of all.</summary>
    public static string Band(System.Collections.Generic.IReadOnlyList<FloatRange>? mhz) => mhz is { Count: > 0 }
        ? "PhobosRadioFix_Mhz".Translate(((mhz[0].min + mhz[0].max) / 2f).ToString("0.###").Named("MHZ")).Resolve()
        : "PhobosRadioFix_AllBands".Translate().Resolve();

    /// <summary>The friendly town nearest the place a note fixed, that knows the colony a little, within <see cref="NearTiles"/>; or null.</summary>
    public static Settlement? FriendNear(PhobosMessage note)
    {
        if (note.kind != FixDefOf.PhobosRadio_FixNote || !MailFactsRule.Get(note.data, FactTile).Any()) return null;
        var at = new PlanetTile((int)MailFactsRule.Long(note.data, FactTile), Find.WorldGrid.Surface);
        return Find.WorldObjects.Settlements
            .Where(town => town is { Destroyed: false, Faction: { IsPlayer: false } faction } && !faction.HostileTo(Faction.OfPlayer) && FactionDoctors.Talks(faction)
                && TownPost.Stage(town) >= TownPost.SoonerFrom && WorldPlaces.SameLayer(town.Tile, at) && Find.WorldGrid.ApproxDistanceInTiles(town.Tile, at) <= NearTiles)
            .OrderBy(town => Find.WorldGrid.ApproxDistanceInTiles(town.Tile, at)).FirstOrDefault();
    }

    public static string? SendOnRefusal(PhobosMessage note) => MailAnswers.Done(note, DoneSentOn) ? "PhobosRadioReply_AlreadySent".Translate().Resolve() : null;

    /// <summary>The note goes on to the town: it is glad to know, and knows the colony better.</summary>
    public static void SendOn(PhobosMessage note, Settlement town)
    {
        if (SendOnRefusal(note) != null) return;
        MailAnswers.MarkDone(note, DoneSentOn);
        town.Faction.TryAffectGoodwillWith(Faction.OfPlayer, SendOnGoodwill, canSendMessage: false, canSendHostilityLetter: false);
        PhobosMail.AddResult(note, new MailResult(PhobosMailResultDefOf.PhobosMailResult_Goodwill, SendOnGoodwill, town.Faction.Name, town));
        TownPost.Exchanged(town, note);
        if (Seen.Wants("radio.fix-note", null, "sent-on")) Seen.Note("radio.fix-note", null, town.LabelCap, "sent-on");
    }
}

[DefOf]
public static class FixDefOf
{
    public static PhobosMailKindDef PhobosRadio_FixNote = null!;

    static FixDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(FixDefOf));
}
