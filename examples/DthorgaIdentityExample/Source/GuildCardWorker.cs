using System.Collections.Generic;
using Phobos.Framework.Identity;
using RimWorld;
using Verse;

namespace DthorgaIdentityExample;

/// <summary>A crafters' guild card for the colony's own people: a member from crafting 10, an empty sleeve below it.</summary>
public class GuildCardWorker : PhobosIdentityCardWorker
{
    const int Joins = 10, Master = 18;

    public override void Cards(Pawn pawn, bool ours, List<IdentityCard> into)
    {
        // Nothing to say, so no card: somebody who can never craft.
        if (pawn.skills?.GetSkill(SkillDefOf.Crafting) is not { TotallyDisabled: false } crafting) return;
        // Unique to this card and this person, and to all its front shows.
        string key = "DthorgaIdentityExample.guild:" + pawn.thingIDNumber;
        if (crafting.Level < Joins)
        {
            // An empty sleeve says how far they still have to go.
            into.Add(new IdentityCard
            {
                Key = key,
                Title = Def.LabelCap,
                Empty = true,
                Subline = "DthorgaIdentityExample_NotYet".Translate(crafting.Level.Named("LEVEL"), Joins.Named("NEEDED")),
            });
            return;
        }
        var card = new IdentityCard
        {
            Key = key,
            Title = Def.LabelCap,
            Headline = pawn.LabelShortCap,
            Subline = "DthorgaIdentityExample_Member".Translate(),
            // The usual front: the land at this tile, seeded by Seed, under the sky at the hour of Tick, on the paper of Tech.
            Seed = pawn.thingIDNumber,
            Tile = IdentityCardWorker.HomeOf(pawn, ours),
            Tick = Find.TickManager.TicksAbs,
            Tech = Faction.OfPlayer.def.techLevel,
            Gilt = crafting.Level >= Master,
            Tint = pawn.story?.favoriteColor?.color,
        };
        card.Back.Add(new IdentityLine("DthorgaIdentityExample_Crafting".Translate(), crafting.Level.ToString()));
        card.Back.Add(new IdentityLine("DthorgaIdentityExample_Rank".Translate(), crafting.Level >= Master
            ? "DthorgaIdentityExample_Master".Translate()
            : "DthorgaIdentityExample_Journeyman".Translate()));
        into.Add(card);
    }
}
