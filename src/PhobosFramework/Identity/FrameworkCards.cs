using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Correspondence;
using Phobos.Framework.Interface;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Identity;

/// <summary>
/// The identity card (Framework 0.472.0; docs/development/identity-cards.md, ID5 and ID6), the first in everybody's row. Its front is the landscape
/// of where they come from under the sky at the hour they were born, on their faction's paper, in their favourite colour, with marks for their
/// xenotype and ideology; its back says who they are, and ends with a line for each other card they carry.
/// </summary>
public class IdentityCardWorker : PhobosIdentityCardWorker
{
    public override void Cards(Pawn pawn, bool ours, List<IdentityCard> into)
    {
        Faction? faction = pawn.Faction;
        // A copy's papers are a copy (DU1): painted from the original's number, mirrored, until it is issued papers of its own (DU4).
        bool copy = Duplicates.IsCopy(pawn), own = copy && Duplicates.OwnPapers(pawn);
        int seed = copy && !own ? Duplicates.SetOf(pawn) : Persons.Of(pawn);
        var card = new IdentityCard
        {
            // The number it is painted from is in the key, or a body with somebody else in it would show the old picture.
            Key = "identity:" + pawn.thingIDNumber + (Persons.Of(pawn) == pawn.thingIDNumber ? "" : ":" + seed) + (own ? ":own" : ""),
            Title = Def.LabelCap,
            Headline = pawn.Name?.ToStringFull ?? pawn.LabelShortCap,
            Subline = faction?.Name ?? "PhobosIdentity_NoFaction".Translate().Resolve(),
            Seed = seed,
            Tile = HomeOf(pawn, ours, seed),
            Tick = BornHour(pawn),
            Tech = faction?.def.techLevel ?? TechLevel.Neolithic,
            Gilt = pawn.royalty?.MostSeniorTitle != null,
            Tint = pawn.story?.favoriteColor?.color,
            Mirrored = copy && !own,
            // A copy's hidden fault shows in its papers before the body shows it (DU3, the owner's card of 5 Dec 2026).
            Cracks = copy ? Duplicates.Fault(pawn) : 0f,
        };
        if (copy) card.IssuedAt = own ? Duplicates.OwnPapersAt(pawn) : Duplicates.CopiedAt(pawn);
        if (copy && Seen.Wants("framework.duplicate-card", pawn, own ? "own" : card.Cracks > 0f ? "cracked" : "mirrored"))
            Seen.Note("framework.duplicate-card", pawn, card.Cracks.ToString("0.00"), own ? "own" : card.Cracks > 0f ? "cracked" : "mirrored");
        if (ModsConfig.BiotechActive && pawn.genes is { } genes && genes.XenotypeIcon is { } xenotypeIcon)
            card.Marks.Add(new IdentityMark(xenotypeIcon, Color.white, genes.XenotypeLabelCap) { Source = genes.iconDef != null ? genes.iconDef : genes.CustomXenotype == null ? genes.Xenotype : null });
        if (ModsConfig.IdeologyActive && pawn.Ideo is { } ideo && ideo.Icon is { } ideoIcon)
            card.Marks.Add(new IdentityMark(ideoIcon, ideo.Color, ideo.name.CapitalizeFirst()) { Source = ideo.iconDef });

        List<IdentityLine> back = card.Back;
        back.Add(new IdentityLine("PhobosIdentity_Name".Translate(), card.Headline));
        if (pawn.ageTracker is { } age)
        {
            int body = age.AgeBiologicalYears, years = age.AgeChronologicalYears;
            back.Add(new IdentityLine("PhobosIdentity_Age".Translate(), years - body >= 1
                ? "PhobosIdentity_AgeAsleep".Translate(body.Named("BODY"), years.Named("YEARS"), (years - body).Named("ASLEEP")).Resolve()
                : body.ToString()));
        }
        back.Add(new IdentityLine("PhobosIdentity_Faction".Translate(), card.Subline));
        if (card.Tile.Valid) back.Add(new IdentityLine("PhobosIdentity_From".Translate(), PlaceName(card.Tile)));
        if (pawn.story is { } story)
        {
            if (story.Childhood is { } childhood) back.Add(new IdentityLine("PhobosIdentity_Childhood".Translate(), childhood.TitleCapFor(pawn.gender)));
            if (story.Adulthood is { } adulthood) back.Add(new IdentityLine("PhobosIdentity_Adulthood".Translate(), adulthood.TitleCapFor(pawn.gender)));
            if (story.favoriteColor is { } colour) back.Add(new IdentityLine("PhobosIdentity_Colour".Translate(), colour.LabelCap));
        }
        if (ModsConfig.BiotechActive && pawn.genes != null) back.Add(new IdentityLine("PhobosIdentity_Xenotype".Translate(), pawn.genes.XenotypeLabelCap));
        if (ModsConfig.IdeologyActive && pawn.Ideo is { } belief) back.Add(new IdentityLine("PhobosIdentity_Ideology".Translate(), belief.name.CapitalizeFirst()));
        if (ModsConfig.RoyaltyActive && pawn.royalty?.MostSeniorTitle is { } title)
            back.Add(new IdentityLine("PhobosIdentity_Title".Translate(), title.def.GetLabelCapFor(pawn) + (title.faction != null ? ", " + title.faction.Name : "")));
        if (card.IssuedAt >= 0) back.Add(new IdentityLine("PhobosIdentity_IssuedOn".Translate(), IdentityCards.DateAt(card.IssuedAt, card.Tile)));
        if (pawn.Dead) back.Add(new IdentityLine("PhobosIdentity_Died".Translate(), pawn.Corpse is { } corpse ? IdentityCards.DateAt(Find.TickManager.TicksAbs - corpse.Age, card.Tile) : "?"));
        into.Add(card);
    }

    /// <summary>
    /// Where somebody comes from: for the colony's own, its first home still standing (as the radio's callsigns go); for anybody else, one of their
    /// faction's settlements, the same one each time for the same person; else wherever they are.
    /// </summary>
    public static PlanetTile HomeOf(Pawn pawn, bool ours) => HomeOf(pawn, ours, Persons.Of(pawn));

    /// <summary>As above, the town picked by <paramref name="seed"/>: a copy's card picks its original's (DU1).</summary>
    public static PlanetTile HomeOf(Pawn pawn, bool ours, int seed)
    {
        if (ours)
        {
            Map? home = Find.Maps.Where(static map => map.IsPlayerHome).OrderBy(static map => map.uniqueID).FirstOrDefault();
            if (home != null) return home.Tile;
        }
        else if (pawn.Faction is { } faction)
        {
            List<Settlement> towns = Find.WorldObjects.Settlements.FindAll(town => town.Faction == faction);
            if (towns.Count > 0) return towns.OrderBy(static town => town.ID).ElementAt(Rules.CardArtRule.Pick(seed, towns.Count)).Tile;
        }
        return pawn.Corpse?.Tile ?? pawn.Tile;
    }

    /// <summary>A copy not of the colony has had its things looked through: its own people of the colony have seen their papers on it (DU6).</summary>
    public override void FirstRead(Pawn pawn, Pawn? reader)
    {
        if (Duplicates.SetOf(pawn) != int.MinValue) Duplicates.SawPapers(pawn);
    }

    /// <summary>The hour they were born, as a tick within a day: their card's sky.</summary>
    static int BornHour(Pawn pawn)
    {
        long born = pawn.ageTracker?.BirthAbsTicks ?? 0;
        return (int)(((born % GenDate.TicksPerDay) + GenDate.TicksPerDay) % GenDate.TicksPerDay);
    }

    /// <summary>A tile's settlement, or the named place it lies in, or its biome.</summary>
    static string PlaceName(PlanetTile tile)
    {
        if (Find.WorldObjects.SettlementAt(tile) is { } town) return town.LabelCap;
        if (Find.WorldGrid[tile] is { } at) return at.feature?.name ?? at.PrimaryBiome?.LabelCap ?? "?";
        return "?";
    }
}

/// <summary>
/// A card for each correspondence somebody has going (Framework 0.472.0, ID10): a pen pal, a counsellor, a frenemy, or another mod's kind. A
/// stamp-like front from the place the other one writes from, seeded by the pair; its back says who, since when and how many letters. A stranger's
/// cards say whom of the colony they write to, and the first reading of them tells the player (ID14).
/// </summary>
public class LettersCardWorker : PhobosIdentityCardWorker
{
    /// <summary>The stamp's perforations, in pixels across (authored).</summary>
    const int Hole = 10;

    public override void Cards(Pawn pawn, bool ours, List<IdentityCard> into)
    {
        // A body somebody left behind has no letters: they went with the person. One that somebody borrows shows theirs.
        if (Persons.LeftBehind(pawn) && Persons.Of(pawn) == Persons.SettledOf(pawn)) return;
        foreach (PhobosCorrespondence pair in Correspondences.All)
        {
            bool mine = pair.IsOurs(pawn);
            if (pair.def is not { } kind || !mine && !pair.IsOther(pawn)) continue;
            Pawn? them = mine ? pair.other : pair.ours;
            string with = mine ? pair.other?.LabelShortCap ?? pair.otherName : pair.OursName;
            into.Add(Card(kind, "letters:" + pair.id + ":" + pawn.thingIDNumber, with, them?.Faction, pair.StageLabel, pair.id,
                pair.place?.Tile ?? them?.Tile ?? PlanetTile.Invalid, pair.exchanges, pair.begunAt, pair.lastAt, -1));
        }
        // Those that ended still say whom they wrote to: a dead colonist's, and a dead stranger's (ID14).
        foreach (PhobosPastCorrespondence past in Correspondences.Past)
        {
            if (past.def is not { } kind || past.oursId != Persons.Of(pawn) && past.otherId != Persons.Of(pawn)) continue;
            bool mine = past.oursId == Persons.Of(pawn);
            PlanetTile tile = past.placeTile >= 0 ? new PlanetTile(past.placeTile, Find.WorldGrid.Surface) : PlanetTile.Invalid;
            into.Add(Card(kind, "letters-past:" + past.begunAt + ":" + past.oursId + ":" + past.otherId + ":" + pawn.thingIDNumber, mine ? past.otherName : past.oursName,
                null, past.stage, past.oursId ^ past.otherId, tile, past.exchanges, past.begunAt, past.lastAt, past.endedAt));
        }
    }

    static IdentityCard Card(PhobosCorrespondenceDef kind, string key, string with, Faction? theirs, string stage, int seed, PlanetTile tile, int letters, long begunAt,
        long lastAt, long endedAt)
    {
        var card = new IdentityCard
        {
            Key = key,
            Title = kind.LabelCap,
            Headline = with,
            Subline = endedAt >= 0 ? "PhobosIdentity_Ended".Translate().Resolve() : stage.CapitalizeFirst(),
            Seed = seed,
            Tile = tile,
            Tick = (int)(((begunAt % GenDate.TicksPerDay) + GenDate.TicksPerDay) % GenDate.TicksPerDay),
            Tech = theirs?.def.techLevel ?? TechLevel.Industrial,
            IssuedAt = begunAt,
        };
        card.Back.Add(new IdentityLine("PhobosIdentity_With".Translate(), with + (theirs is { IsPlayer: false } ? ", " + theirs.Name : "")));
        if (stage.Length > 0) card.Back.Add(new IdentityLine("PhobosIdentity_HowClose".Translate(), stage.CapitalizeFirst()));
        card.Back.Add(new IdentityLine("PhobosIdentity_Since".Translate(), IdentityCards.DateAt(begunAt, tile)));
        card.Back.Add(new IdentityLine("PhobosIdentity_Letters".Translate(), letters.ToString()));
        card.Back.Add(new IdentityLine("PhobosIdentity_Latest".Translate(), lastAt >= 0 ? IdentityCards.DateAt(lastAt, tile) : "PhobosIdentity_NoneYet".Translate().Resolve()));
        if (endedAt >= 0) card.Back.Add(new IdentityLine("PhobosIdentity_EndedOn".Translate(), IdentityCards.DateAt(endedAt, tile)));
        return card;
    }

    public override Color[] Paint(IdentityCard card)
    {
        Color[] pixels = CardLandscape.Pixels(card.Seed, card.Tile, card.Tick);
        (Color paper, _, Color edge, _) = PaperStock.Of(card.Tech, Color.grey, false);
        CardLandscape.Border(pixels, edge, Hole);
        CardLandscape.Perforate(pixels, paper, Hole);
        return pixels;
    }

    /// <summary>
    /// A stranger who writes to somebody of the colony has been looked through (ID14): a letter says so, whose words say what has become of them.
    /// A death's sorrow comes from the kind itself, when the two can write no more (as it always has); this only says who it was.
    /// </summary>
    public override void FirstRead(Pawn pawn, Pawn? reader)
    {
        Pawn? ours = null;
        foreach (PhobosCorrespondence pair in Correspondences.All)
            if (pair.IsOther(pawn) && !pair.BothOurs && pair.ours is { Dead: false } writer)
            {
                ours = writer;
                break;
            }
        // A dead stranger's pair has usually ended by the time anybody reads them: its record still says who wrote to them.
        if (ours == null)
            foreach (PhobosPastCorrespondence past in Correspondences.Past)
                if (past.otherId == Persons.Of(pawn) && OursById(past.oursId) is { } writer)
                {
                    ours = writer;
                    break;
                }
        if (ours == null) return;
        string other = pawn.LabelShort, our = ours.LabelShort;
        string variant = pawn.Dead ? "dead" : pawn.IsPrisonerOfColony ? "prisoner" : "alive";
        TaggedString text = variant switch
        {
            "dead" => "PhobosIdentity_PenFoundDead".Translate(other.Named("OTHER"), our.Named("OURS")),
            "prisoner" => "PhobosIdentity_PenFoundPrisoner".Translate(other.Named("OTHER"), our.Named("OURS")),
            _ => "PhobosIdentity_PenFoundAlive".Translate(other.Named("OTHER"), our.Named("OURS")),
        };
        Find.LetterStack.ReceiveLetter("PhobosIdentity_PenFoundLabel".Translate(other.Named("OTHER")), text, pawn.Dead ? LetterDefOf.NegativeEvent : LetterDefOf.NeutralEvent,
            IdentityCards.Spot(pawn) is { Spawned: true } spot ? new LookTargets(spot) : new LookTargets(ours));
        if (Seen.Wants("framework.identity-letters-found", pawn, variant)) Seen.Note("framework.identity-letters-found", pawn, our, variant);
    }

    /// <summary>One of the colony's living people by their ID number, wherever they are; or null.</summary>
    static Pawn? OursById(int id) => Persons.Among(PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists, id);
}
