using System.Collections.Generic;
using Phobos.Framework.Identity;
using Phobos.Framework.Interface;
using RimWorld;
using UnityEngine;
using Verse;

namespace DthorgaIdentityExample;

/// <summary>A pass strangers carry from their own faction, with a front of its own: a band of the faction's colour, on perforated paper.</summary>
public class TravelPassWorker : PhobosIdentityCardWorker
{
    public override void Cards(Pawn pawn, bool ours, List<IdentityCard> into)
    {
        if (ours || pawn.Faction is not { } faction || faction.IsPlayer) return;
        var card = new IdentityCard
        {
            Key = "DthorgaIdentityExample.pass:" + pawn.thingIDNumber,
            Title = Def.LabelCap,
            Headline = pawn.LabelShortCap,
            Subline = "DthorgaIdentityExample_IssuedBy".Translate(faction.Name.Named("FACTION")),
            Tech = faction.def.techLevel,
            Tint = faction.Color,
        };
        // A small icon on the front's top right, with a tip.
        if (faction.def.FactionIcon is { } icon) card.Marks.Add(new IdentityMark(icon, faction.Color, faction.Name));
        card.Back.Add(new IdentityLine("DthorgaIdentityExample_Bearer".Translate(), pawn.LabelShortCap));
        card.Back.Add(new IdentityLine("DthorgaIdentityExample_Faction".Translate(), faction.Name));
        into.Add(card);
    }

    /// <summary>A front of its own: 256 by 176 colours, bottom row first, painted once for each key and kept.</summary>
    public override Color[] Paint(IdentityCard card)
    {
        Color colour = card.Tint ?? Color.grey;
        (Color paper, Color ink, Color edge, _) = PaperStock.Of(card.Tech, colour, card.Gilt);
        int width = CardLandscape.Width, height = CardLandscape.Height, band = height / 4;
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = y < band ? colour : y == band ? ink : paper;
        CardLandscape.Perforate(pixels, edge, 6);
        return pixels;
    }

    /// <summary>Once for each stranger, when a colonist first looks through their things: the only place a worker may change the game.</summary>
    public override void FirstRead(Pawn pawn, Pawn? reader)
    {
        if (pawn.Faction is not { } faction || faction.IsPlayer) return;
        Messages.Message("DthorgaIdentityExample_PassFound".Translate(pawn.LabelShort.Named("PERSON"), faction.Name.Named("FACTION")),
            MessageTypeDefOf.NeutralEvent, historical: false);
    }
}
