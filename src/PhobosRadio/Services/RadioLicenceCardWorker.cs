using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// The radio licence on the Identity tab (Radio 0.228.0; docs/development/identity-cards.md, ID8, ID9 and ID13). For the colony's own: a QSL-style
/// card of their own station (the home it was issued at, the sky at the hour it was issued, their callsign large, the grid locator), and on its back
/// their hours on the air and their contacts; an empty sleeve, with the hours still to go, before they have earned one. For a stranger who holds
/// one: their callsign and home station, and whether the colony's log has worked it; the first reading of it writes that in the log.
/// </summary>
public class RadioLicenceCardWorker : PhobosIdentityCardWorker
{
    public override void Cards(Pawn pawn, bool ours, List<IdentityCard> into)
    {
        if (ours) Own(pawn, into);
        else Stranger(pawn, into);
    }

    void Own(Pawn pawn, List<IdentityCard> into)
    {
        // Asking for the callsign issues the licence of one who earned it before Radio 0.228.0.
        if (RadioOperators.CallsignOf(pawn) is null || RadioLicences.Of(pawn) is not { } licence)
        {
            if (!pawn.RaceProps.Humanlike || pawn.DevelopmentalStage.Baby()) return;
            float need = RadioRulesDef.Current.operatorCallsignHours;
            into.Add(new IdentityCard
            {
                Key = "licence-none:" + pawn.thingIDNumber,
                Title = Def.LabelCap,
                Empty = true,
                Subline = "PhobosRadioId_NoLicence".Translate(RadioOperators.Hours(pawn).ToString("0.#").Named("HOURS"), need.ToString("0").Named("NEED")).Resolve(),
            });
            return;
        }
        PlanetTile tile = licence.Tile;
        var card = new IdentityCard
        {
            Key = "licence:" + pawn.thingIDNumber + ":" + licence.Call,
            Title = Def.LabelCap,
            Headline = licence.Call,
            Subline = tile.Valid ? "PhobosRadioId_Grid".Translate(QslCalls.Locator(tile).Named("GRID"), QslCalls.AreaOf(tile).Named("AREA")).Resolve() : "",
            Seed = pawn.thingIDNumber ^ GenText.StableStringHash(licence.Call),
            Tile = tile,
            Tick = (int)(licence.IssuedAt % GenDate.TicksPerDay),
            Tech = Faction.OfPlayer.def.techLevel,
            IssuedAt = licence.IssuedAt,
        };
        List<IdentityLine> back = card.Back;
        back.Add(new IdentityLine("PhobosRadioId_Callsign".Translate(), licence.Call));
        back.Add(new IdentityLine("PhobosRadioId_IssuedOn".Translate(), IdentityCards.DateAt(licence.IssuedAt, tile)));
        if (tile.Valid) back.Add(new IdentityLine("PhobosRadioId_IssuedAt".Translate(), Find.WorldObjects.SettlementAt(tile)?.LabelCap ?? QslCalls.AreaOf(tile)));
        back.Add(new IdentityLine("PhobosRadioId_Hours".Translate(), RadioOperators.Hours(pawn).ToString("0.#")));
        List<QslCard> cards = RadioQsl.Cards.Where(each => each.OperatorId == pawn.thingIDNumber || each.OperatorId < 0 && each.Operator == pawn.LabelShort).ToList();
        back.Add(new IdentityLine("PhobosRadioId_Contacts".Translate(), cards.Count.ToString()));
        if (cards.Count > 0)
        {
            int places = cards.Select(static each => each.Settlement?.ID ?? each.TileId).Where(static id => id >= 0).Distinct().Count();
            int peoples = cards.Select(static each => each.Faction).Where(static faction => faction != null).Distinct().Count();
            back.Add(new IdentityLine("PhobosRadioId_Places".Translate(), "PhobosRadioId_PlacesValue".Translate(places.Named("PLACES"), peoples.Named("PEOPLES")).Resolve()));
            QslCard first = cards.MinBy(static each => each.Tick)!, latest = cards.MaxBy(static each => each.Tick)!;
            back.Add(new IdentityLine("PhobosRadioId_First".Translate(), first.Call + ", " + first.Place + ", " + IdentityCards.DateAt(first.Tick, tile)));
            back.Add(new IdentityLine("PhobosRadioId_LatestContact".Translate(), latest.Call + ", " + latest.Place + ", " + IdentityCards.DateAt(latest.Tick, tile)));
        }
        into.Add(card);
    }

    void Stranger(Pawn pawn, List<IdentityCard> into)
    {
        if (RadioLicences.Stranger(pawn) is not { } found) return;
        (string call, PlanetTile home) = found;
        bool worked = RadioLicences.Worked(home);
        var card = new IdentityCard
        {
            Key = "licence-stranger:" + pawn.thingIDNumber,
            Title = Def.LabelCap,
            Headline = call,
            Subline = worked ? "PhobosRadioId_WorkedHere".Translate().Resolve() : "PhobosRadioId_Grid".Translate(QslCalls.Locator(home).Named("GRID"), QslCalls.AreaOf(home).Named("AREA")).Resolve(),
            Seed = pawn.thingIDNumber ^ GenText.StableStringHash(call),
            Tile = home,
            Tick = pawn.thingIDNumber % GenDate.TicksPerDay,
            Tech = pawn.Faction?.def.techLevel ?? TechLevel.Industrial,
        };
        card.Back.Add(new IdentityLine("PhobosRadioId_Callsign".Translate(), call));
        card.Back.Add(new IdentityLine("PhobosRadioId_Station".Translate(), Find.WorldObjects.SettlementAt(home)?.LabelCap ?? QslCalls.AreaOf(home)));
        card.Back.Add(new IdentityLine("PhobosRadioId_GridLabel".Translate(), QslCalls.Locator(home)));
        card.Back.Add(new IdentityLine("PhobosRadioId_InOurLog".Translate(), worked ? "PhobosRadioId_InOurLogYes".Translate().Resolve() : "PhobosRadioId_InOurLogNo".Translate().Resolve()));
        into.Add(card);
    }

    /// <summary>A stranger's licence is read: a line in the log, saying whether the colony has talked to their station before (ID13).</summary>
    public override void FirstRead(Pawn pawn, Pawn? reader)
    {
        if (RadioLicences.Stranger(pawn) is not { } found) return;
        (string call, PlanetTile home) = found;
        string place = Find.WorldObjects.SettlementAt(home)?.LabelCap ?? QslCalls.AreaOf(home);
        bool worked = RadioLicences.Worked(home);
        string who = reader?.LabelShort ?? "?";
        string text = worked
            ? "PhobosRadioId_FoundWorked".Translate(who.Named("READER"), pawn.LabelShort.Named("NAME"), call.Named("CALL"), place.Named("PLACE")).Resolve()
            : "PhobosRadioId_Found".Translate(who.Named("READER"), pawn.LabelShort.Named("NAME"), call.Named("CALL"), place.Named("PLACE")).Resolve();
        RadioLog.Add(RadioLogKind.World, text, new RadioLogContact(call, null, null, "", 0f, pawn.Faction));
        if (worked) Messages.Message(text, pawn.Corpse is { Spawned: true } corpse ? new LookTargets(corpse) : pawn.Spawned ? new LookTargets(pawn) : LookTargets.Invalid, MessageTypeDefOf.NeutralEvent, historical: false);
        if (Seen.Wants("radio.licence-stranger", pawn, worked ? "worked" : "unknown")) Seen.Note("radio.licence-stranger", pawn, call, worked ? "worked" : "unknown");
    }
}
