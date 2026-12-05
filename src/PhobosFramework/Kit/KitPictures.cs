using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Kit;

/// <summary>
/// The gallery: every piece of the UI kit drawn as a sample, for modders to see what the kit draws (Framework 0.475.0; the owner's card
/// "a gallery window"). Opened by a dev action. A panel: it stays open while you play.
/// </summary>
public sealed class Window_KitGallery : KitPanel
{
    const float Gap = 14f;

    readonly KitScroll scroll = new();

    protected override Vector2 WantedSize => new(KitGallery.Width + 2f * Margin + GenUI.ScrollBarWidth + 4f, 760f);

    protected override string Title => "PhobosKit_GalleryTitle".Translate();

    protected override void DrawBody(Rect body, Rect whole)
    {
        Rect view = scroll.Begin(body);
        float y = 0f;
        foreach (KitGalleryPiece piece in KitGallery.Pieces)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.UpperLeft, KitColours.Quiet))
                Widgets.Label(new Rect(0f, y, view.width, 24f), piece.LabelKey.Translate());
            y += 26f;
            KitGallery.DrawPiece(new Rect(0f, y, KitGallery.Width, piece.Height), piece);
            y += piece.Height + Gap;
        }
        scroll.End(y);
    }
}

/// <summary>
/// One gallery piece in a window of its own at the screen's corner, for the picture run to save. A panel, as the gallery is, so the picture
/// shows a real window's frame, title and close X.
/// </summary>
public sealed class Window_KitPicture : KitPanel
{
    readonly KitGalleryPiece piece;

    public Window_KitPicture(KitGalleryPiece piece) => this.piece = piece;

    protected override Vector2 WantedSize => new(KitGallery.Width + 2f * Margin, piece.Height + KitText.TitleHeight + KitText.TitleGap + 2f * Margin);

    protected override string Title => piece.LabelKey.Translate();

    protected override void SetInitialSizeAndPosition()
    {
        base.SetInitialSizeAndPosition();
        windowRect.position = Vector2.zero;
    }

    protected override void DrawBody(Rect body, Rect whole) => KitGallery.DrawPiece(new Rect(body.x, body.y, KitGallery.Width, piece.Height), piece);
}

/// <summary>
/// The picture run (Framework 0.475.0; the owner's card "the game takes them, the gate checks"): started with
/// <c>-dthorga-kit-pictures=FOLDER</c>, the game waits at the main menu, shows each gallery piece in a window of its own at the screen's
/// corner, saves it as FOLDER/KEY.png, writes FOLDER/pictures.json (when they were taken, and which), and quits. Started without the
/// argument, it does nothing. The pictures are what the kit draws at 100% interface scale or the player's own, so they may differ a
/// little from one run to the next; the modders' guide says so.
/// </summary>
[StaticConstructorOnStartup]
public static class KitPictures
{
    /// <summary>The command-line argument that starts the run: its value is the folder the pictures go to.</summary>
    public const string Argument = "dthorga-kit-pictures";

    /// <summary>The frames the run waits at the main menu first, once loading has finished, so the menu has settled.</summary>
    const int SettleFrames = 90;

    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Screens");

    static KitPictures()
    {
        if (!GenCommandLine.TryGetCommandLineArg(Argument, out string folder) || folder.NullOrEmpty()) return;
        Find.Root.StartCoroutine(Run(folder));
    }

    static IEnumerator Run(string folder)
    {
        Directory.CreateDirectory(folder);
        for (int i = 0; i < SettleFrames || Current.ProgramState != ProgramState.Entry || LongEventHandler.AnyEventNowOrWaiting; i++)
            yield return null;
        var taken = new StringBuilder();
        foreach (KitGalleryPiece piece in KitGallery.Pieces)
        {
            var window = new Window_KitPicture(piece);
            Find.WindowStack.Add(window);
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            try
            {
                Save(window.windowRect, Path.Combine(folder, piece.Key + ".png"));
                if (taken.Length > 0) taken.Append(", ");
                taken.Append('"').Append(piece.Key).Append('"');
            }
            catch (Exception e)
            {
                Logger.Error("The kit's picture of \"" + piece.Key + "\" could not be saved.", e);
            }
            window.Close(doCloseSound: false);
            yield return null;
        }
        File.WriteAllText(Path.Combine(folder, "pictures.json"),
            "{\n  \"taken\": \"" + DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ") + "\",\n  \"framework\": \"" + typeof(KitPictures).Assembly.GetName().Version +
            "\",\n  \"pieces\": [" + taken + "]\n}\n");
        Logger.Info("The kit's pictures are saved in " + folder + "; the game closes now.");
        Root.Shutdown();
    }

    /// <summary>Saves what is on the screen under <paramref name="rect"/> (in the interface's units) as a picture.</summary>
    static void Save(Rect rect, string path)
    {
        float scale = Prefs.UIScale;
        int w = Mathf.Min(Mathf.RoundToInt(rect.width * scale), Screen.width), h = Mathf.Min(Mathf.RoundToInt(rect.height * scale), Screen.height);
        var picture = new Texture2D(w, h, TextureFormat.RGB24, false);
        try
        {
            picture.ReadPixels(new Rect(0f, Screen.height - h, w, h), 0, 0);
            picture.Apply();
            File.WriteAllBytes(path, picture.EncodeToPNG());
        }
        finally
        {
            UnityEngine.Object.Destroy(picture);
        }
    }
}
