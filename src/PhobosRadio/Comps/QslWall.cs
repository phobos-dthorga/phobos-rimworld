using Phobos.Radio.Services;
using Phobos.Radio.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio;

/// <summary>
/// The QSL wall (Radio 0.68.0; docs/development/radio-qsl-in-play.md, part 2, the owner's words of 28 Nov 2026: "make it like how the
/// bookshelf operates"): the game's own bookcase, holding QSL cards, so colonists take a card down to read it and the cards add beauty,
/// as books do. Until Radio 0.114.0 it stood as furniture, drawn as a cork board with each card's own front in its six slots.
/// <para>Since Radio 0.114.0 it hangs on a wall as the game's wall lamp does (the owner's answer of 30 Nov 2026: "a thinnish sliver, like
/// you're viewing it from the top-down"): its rotation points at the wall, the Def's draw offsets put the board's edge against the wall's
/// face, and each held card shows as a thin edge in front of it, as a bookcase shows its books' spines.</para>
/// <para>Cost: drawn each frame as the game's bookcases are, six small quads at most; each card's front is painted once and kept.</para>
/// </summary>
public class Building_QslWall : Building_Bookcase
{
    /// <summary>
    /// The card edges along the board, in the board's own frame with the wall towards +z: their centres across it, then their size, as
    /// shares of a cell (authored, to sit just in front of the sliver the Def draws at 0.125 of a cell deep).
    /// </summary>
    static readonly float[] SlotsAcross = { -0.375f, -0.225f, -0.075f, 0.075f, 0.225f, 0.375f };
    static readonly Vector2 CardEdge = new(0.11f, 0.05f);

    /// <summary>The picture an award on paper shows in its slot, loaded once.</summary>
    static Texture2D? AwardFace;

    /// <summary>Which way the wall it hangs on lies, for its seen-in-play note: a fixed word, never translated (it is a note's case).</summary>
    static string WallFacing(Rot4 rot) => rot == Rot4.North ? "north" : rot == Rot4.East ? "east" : rot == Rot4.South ? "south" : "west";

    protected override void DrawAt(Vector3 drawLoc, bool flip = false)
    {
        Rot4 rot = Rotation;
        Graphic.Draw(drawLoc, rot, this);
        Quaternion turn = Graphic.QuatFromRot(rot);
        Vector3 board = drawLoc + Graphic.DrawOffset(rot);
        float front = -(def.graphicData.drawSize.y + CardEdge.y) / 2f;
        float alt = drawLoc.y + 0.01f;
        int slot = 0;
        foreach (Book book in HeldBooks)
        {
            if (slot >= SlotsAcross.Length) break;
            // An award on paper (8 Dec 2026) shows as the certificate's own picture; any other book is held but not drawn.
            Texture2D? face = book switch
            {
                QslCardBook { Card: { } card } => QslCardArt.Front(card),
                QslAwardBook => AwardFace ??= ContentFinder<Texture2D>.Get("Phobos/Radio/Things/QslCertificate"),
                _ => null,
            };
            if (face == null) continue;
            Vector3 offset = turn * new Vector3(SlotsAcross[slot++], 0f, front);
            var pos = new Vector3(board.x + offset.x, alt, board.z + offset.z);
            Material mat = MaterialPool.MatFrom(new MaterialRequest(face, ShaderDatabase.Cutout));
            Matrix4x4 matrix = Matrix4x4.TRS(pos, turn, new Vector3(CardEdge.x, 1f, CardEdge.y));
            Graphics.DrawMesh(MeshPool.plane10, matrix, mat, 0);
        }
        if (slot > 0 && Seen.Wants("radio.qsl-wall", this)) Seen.Note("radio.qsl-wall", this, slot + " cards shown");
        // Seen in play (Radio 0.114.0, row 901): a board hung on a wall, by the way it faces.
        string facing = WallFacing(rot);
        if (slot > 0 && Seen.Wants("radio.qsl-wall-hung", this, facing))
            Seen.Note("radio.qsl-wall-hung", this, slot + " cards, on the wall to the " + facing, facing);
    }
}

/// <summary>
/// An award's certificate, framed (Radio 0.68.0, part 2: "rewards ... observed from a distance"): art, so colonists admire it with the
/// game's own art viewing; its title is the award, not a made-up name. Posted by the QSL bureau with the cards.
/// </summary>
public class CompQslCertificate : CompArt
{
    public string award = "";

    public override bool Active => award.Length > 0;

    /// <summary>Names the certificate for its award.</summary>
    public void SetAward(string label)
    {
        award = label;
        titleInt = label;
    }

    protected override void InitializeArtInternal(Thing relatedThing, ArtGenerationContext source) => titleInt = award;

    public override TaggedString GenerateImageDescription() =>
        "PhobosRadioQsl_CertificateText".Translate(award.Named("AWARD"), Faction.OfPlayer.Name.Named("COLONY"));

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref award, "PhobosQslAward", "");
        if (Scribe.mode == LoadSaveMode.PostLoadInit && award.Length > 0) titleInt = award;
    }
}
