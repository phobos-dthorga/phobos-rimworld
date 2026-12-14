using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Phobos.Framework.Rules;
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
        yield return SettleAtMainMenu();
        yield return Take(folder, closeAfter: true);
    }

    /// <summary>
    /// Waits until loading has finished and the main menu has been up for a moment: every run the tools start begins here, the run
    /// harness's too (<c>Phobos.Framework.Runs.GameRuns</c>), so the wait is written once, in the kit, which may reach nothing else.
    /// </summary>
    public static IEnumerator SettleAtMainMenu()
    {
        for (int i = 0; i < SettleFrames || Current.ProgramState != ProgramState.Entry || LongEventHandler.AnyEventNowOrWaiting; i++)
            yield return null;
    }

    /// <summary>
    /// Takes every gallery piece's picture into <paramref name="folder"/> with pictures.json beside them, from the settled main menu;
    /// also the run harness's <c>kit-pictures</c> kind (GR1, 6 Dec 2026), which closes the game itself after writing run.json.
    /// </summary>
    public static IEnumerator Take(string folder, bool closeAfter)
    {
        Directory.CreateDirectory(folder);
        var taken = new List<string>();
        foreach (KitGalleryPiece piece in KitGallery.Pieces)
        {
            var window = new Window_KitPicture(piece);
            Find.WindowStack.Add(window);
            yield return null;
            yield return null;
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame(); // two: see Save
            try
            {
                Save(window.windowRect, Path.Combine(folder, piece.Key + ".png"));
                taken.Add(piece.Key);
            }
            catch (Exception e)
            {
                Logger.Error("The kit's picture of \"" + piece.Key + "\" could not be saved.", e);
            }
            window.Close(doCloseSound: false);
            yield return null;
        }
        File.WriteAllText(Path.Combine(folder, "pictures.json"),
            "{\n  \"taken\": " + GameRunRule.Quote(DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ")) + ",\n  \"framework\": " +
            GameRunRule.Quote(BuiltVersionRule.Of(typeof(KitPictures).Assembly)) + ",\n  \"pieces\": " + GameRunRule.List(taken) + "\n}\n");
        Logger.Info("The kit's pictures are saved in " + folder + ".");
        if (closeAfter) Root.Shutdown();
    }

    /// <summary>
    /// Saves what is on the screen under <paramref name="rect"/> (in the interface's units, from the top left, as a window's rect is) as a
    /// picture, cut to the screen. Call it right after two <c>WaitForEndOfFrame</c> in a row, in the
    /// coroutine itself, never a nested one, so the frame is whole and can be read. Framework 0.688.3: RimWorld 1.7's renderer keeps a
    /// frame's picture for reading only when a wait for its end was already set as the frame began, so one wait, started mid-frame, read
    /// nothing (the night run of 14 Dec 2026: no kit or setup picture taken); the second wait is set at the first one's end, in time. The run harness's screens run uses it too.
    /// </summary>
    public static void Save(Rect rect, string path)
    {
        float scale = Prefs.UIScale;
        // Framework 0.606.0: each edge is cut to the screen on its own. A window reaching above the screen's top had its top moved down to
        // the edge with its height kept, so the picture took in what lay below the window (the screens run of 10 Dec 2026).
        int x = Mathf.Clamp(Mathf.RoundToInt(rect.x * scale), 0, Screen.width);
        int top = Mathf.Clamp(Mathf.RoundToInt(rect.y * scale), 0, Screen.height);
        int w = Mathf.Clamp(Mathf.RoundToInt(rect.xMax * scale), 0, Screen.width) - x;
        int h = Mathf.Clamp(Mathf.RoundToInt(rect.yMax * scale), 0, Screen.height) - top;
        if (w <= 0 || h <= 0) throw new ArgumentException("The area " + rect + " is not on the screen.");
        var picture = new Texture2D(w, h, TextureFormat.RGB24, false);
        try
        {
            picture.ReadPixels(new Rect(x, Screen.height - top - h, w, h), 0, 0);
            picture.Apply();
            // Framework 0.552.0: a screen the game could not read gives an all-black picture (night run 28, 8 Dec 2026: all 24 screens),
            // which is refused rather than saved as taken.
            if (AllBlack(picture)) throw new InvalidOperationException("the screen could not be read (nothing was drawn, or the window was minimised)");
            File.WriteAllBytes(path, picture.EncodeToPNG());
        }
        finally
        {
            UnityEngine.Object.Destroy(picture);
        }
    }

    static bool AllBlack(Texture2D picture)
    {
        Color32[] pixels = picture.GetPixels32();
        for (int i = 0; i < pixels.Length; i++)
        {
            if (pixels[i].r != 0 || pixels[i].g != 0 || pixels[i].b != 0) return false;
        }
        return true;
    }
}
