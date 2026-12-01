using System.Linq;
using Phobos.Radio.Services;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The SSTV album (Radio 0.133.0; docs/development/radio-eme-sstv-propaganda.md, SS6): every picture sent and received, newest first, each with
/// who sent it and their callsign laid on as real SSTV senders do; click one to see it large and mark it to be printed and framed.
/// Presentation only: marking goes through <see cref="RadioSstv.MarkToPrint"/>.
/// </summary>
public class Dialog_SstvAlbum : Window
{
    private Vector2 scroll;
    private SstvPicture? shown;
    const float Thumb = 128f;
    const float ThumbHeight = Thumb * SstvArt.Height / SstvArt.Width;
    const float Gap = 10f;

    public Dialog_SstvAlbum()
    {
        doCloseX = true;
        doCloseButton = true;
        closeOnClickedOutside = true;
        absorbInputAroundWindow = true;
    }

    public override Vector2 InitialSize => new(860f, 640f);

    public override void DoWindowContents(Rect inRect)
    {
        using (new TextBlock(GameFont.Medium)) Widgets.Label(new Rect(0f, 0f, inRect.width, 34f), "PhobosRadioSstv_AlbumTitle".Translate());
        var pictures = RadioSstv.Album.Reverse().ToList();
        Rect body = new(0f, 40f, inRect.width, inRect.height - 40f - CloseButSize.y - 10f);
        if (pictures.Count == 0)
        {
            using (new TextBlock(TextAnchor.MiddleCenter, ColoredText.SubtleGrayColor)) Widgets.Label(body, "PhobosRadioSstv_AlbumEmpty".Translate());
            return;
        }
        if (shown != null)
        {
            DrawLarge(body, shown);
            return;
        }
        int perRow = Mathf.Max(1, (int)((body.width - 16f + Gap) / (Thumb + Gap)));
        int rows = (pictures.Count + perRow - 1) / perRow;
        float rowHeight = ThumbHeight + 40f;
        Rect view = new(0f, 0f, body.width - 16f, rows * rowHeight);
        Widgets.BeginScrollView(body, ref scroll, view);
        for (int i = 0; i < pictures.Count; i++)
        {
            SstvPicture picture = pictures[i];
            Rect cell = new(i % perRow * (Thumb + Gap), i / perRow * rowHeight, Thumb, rowHeight - 4f);
            Rect image = new(cell.x, cell.y, Thumb, ThumbHeight);
            GUI.DrawTexture(image, SstvArt.Picture(picture));
            Widgets.DrawBox(image);
            Caption(new Rect(cell.x, image.yMax + 2f, Thumb, 36f), picture);
            if (Widgets.ButtonInvisible(image)) shown = picture;
            TooltipHandler.TipRegion(image, "PhobosRadioSstv_ClickToOpen".Translate());
        }
        Widgets.EndScrollView();
    }

    private static void Caption(Rect rect, SstvPicture picture)
    {
        string who = picture.Sent ? "PhobosRadioSstv_Sent".Translate(picture.From.Named("FROM")).Resolve() : picture.From;
        using (new TextBlock(GameFont.Tiny))
        {
            Widgets.Label(rect, who + "\n" + picture.Call + (picture.ToPrint ? " · " + "PhobosRadioSstv_ToPrint".Translate() : ""));
        }
    }

    private void DrawLarge(Rect body, SstvPicture picture)
    {
        float w = Mathf.Min(body.width, (body.height - 80f) * SstvArt.Width / SstvArt.Height);
        float h = w * SstvArt.Height / SstvArt.Width;
        Rect image = new(body.x + (body.width - w) / 2f, body.y, w, h);
        GUI.DrawTexture(image, SstvArt.Picture(picture));
        Widgets.DrawBox(image);
        // The sender's callsign laid on, as SSTV senders do.
        using (new TextBlock(GameFont.Medium, TextAnchor.UpperLeft, Color.white))
            Widgets.Label(new Rect(image.x + 8f, image.y + 6f, image.width - 16f, 32f), picture.Call);
        Rect bar = new(body.x, image.yMax + 10f, body.width, 30f);
        Caption(new Rect(bar.x, bar.y, 300f, 36f), picture);
        if (Widgets.ButtonText(new Rect(bar.xMax - 360f, bar.y, 170f, 30f), picture.ToPrint ? "PhobosRadioSstv_Unprint".Translate() : "PhobosRadioSstv_Print".Translate()))
            RadioSstv.MarkToPrint(picture, !picture.ToPrint);
        TooltipHandler.TipRegion(new Rect(bar.xMax - 360f, bar.y, 170f, 30f), "PhobosRadioSstv_PrintTip".Translate());
        if (Widgets.ButtonText(new Rect(bar.xMax - 180f, bar.y, 170f, 30f), "PhobosRadioSstv_Back".Translate())) shown = null;
    }
}
