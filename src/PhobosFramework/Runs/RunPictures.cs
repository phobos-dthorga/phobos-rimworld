using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Runs;

/// <summary>
/// The pictures run (huge pictures, HM78 to HM81; <c>docs/development/huge-pictures.md</c>): in a new colony it loads each test picture of the
/// request in turn, by the game's own loader and from a mod folder of the picture's own that stands outside every mod, puts down a building
/// drawn with it, and writes what the game then holds: its width, height, format and zoom levels, and the largest side the card states. The
/// tools read the game's graphics memory from outside; each line says from when to when one picture alone was held, and when none was.
/// </summary>
/// <remarks>
/// Every line goes to FOLDER/pictures.jsonl at once, with one before each picture is tried, so a picture that closes the game is still named.
/// A picture the game will not take is an answer, never an error of ours. The engine draws a picture's first use to the card, so the building
/// is looked at from above and the reading waits until the picture is there. The waits are the request's; the rest is authored [A].
/// </remarks>
static class RunPictures
{
    /// <summary>What the run writes, one JSON object a line.</summary>
    public const string PicturesFile = "pictures.jsonl";

    /// <summary>Real seconds a picture may take to reach the card once its building is on the screen (the engine packs a PNG first).</summary>
    const float ReadyLimitSeconds = 300f;

    static readonly Phobos.Logging.PhobosLog Logger = Logging.Logs.For("D'thorga Framework", "Runs");

    /// <summary>Starts a colony and holds each picture in turn, writing each answer as it comes.</summary>
    public static IEnumerator Run(RunRequest request, string folder, Dictionary<string, string> found)
    {
        string file = Path.Combine(folder, PicturesFile);
        File.Delete(file);
        bool begun = false;
        yield return RunColony.Start(found, ok => begun = ok);
        if (!begun) yield break;
        RunScreens.CloseAll();
        Write(file, Engine());
        float began = Time.realtimeSinceStartup;
        yield return Wait(request.SettleSeconds);
        yield return Hold(file, "", request.HoldSeconds);
        foreach (RunPicture picture in request.Pictures)
        {
            yield return Show(picture, request, folder, file);
            yield return Wait(request.SettleSeconds);
            yield return Hold(file, "", request.HoldSeconds);
        }
        found["pictureSeconds"] = Number(Time.realtimeSinceStartup - began);
        Write(file, new() { ["event"] = GameRunRule.Quote("done") });
    }

    /// <summary>Loads one picture, stands its building up, reads it and takes both away again.</summary>
    static IEnumerator Show(RunPicture picture, RunRequest request, string folder, string file)
    {
        Write(file, new() { ["event"] = GameRunRule.Quote("trying"), ["key"] = GameRunRule.Quote(picture.Key) });
        string? why = null;
        ModContentPack? pack = null;
        Texture2D? texture = null;
        Func<Rect?>? area = null;
        float from = Time.realtimeSinceStartup;
        try
        {
            pack = Load(picture);
            texture = ContentFinder<Texture2D>.Get(picture.Path, reportFailure: false);
            if (texture == null) why = "the game found no picture at " + picture.Path;
            else if (KitIcons.Or(texture) == KitIcons.Missing) why = "the game could not read it and gave its own missing picture";
            else area = RunPutDown.Put(Building(picture), stage: null, out why);
        }
        catch (Exception e)
        {
            why = e.GetType().Name + ": " + e.Message;
        }
        float loaded = Time.realtimeSinceStartup;
        if (why == null)
        {
            while (!OnCard(texture!) && Time.realtimeSinceStartup - loaded < ReadyLimitSeconds) yield return Wait(0f);
            float ready = Time.realtimeSinceStartup;
            if (!OnCard(texture!)) why = "it was not on the card after " + ReadyLimitSeconds.ToString("0", CultureInfo.InvariantCulture) + " s";
            else
            {
                yield return Wait(request.SettleSeconds);
                yield return Hold(file, picture.Key, request.HoldSeconds);
                Dictionary<string, string> line = Facts(picture, texture!);
                line["loadSeconds"] = Number(loaded - from);
                line["readySeconds"] = Number(ready - loaded);
                Write(file, line);
                yield return new WaitForEndOfFrame();
                yield return new WaitForEndOfFrame(); // two: see KitPictures.Save
                try
                {
                    if (area!() is { } rect) KitPictures.Save(rect, Path.Combine(folder, picture.Key + ".png"));
                }
                catch (Exception e)
                {
                    Logger.Info("The test picture " + picture.Key + " was held, but no picture of its building could be saved: " + e.Message);
                }
            }
        }
        if (why != null)
            Write(file, new() { ["event"] = GameRunRule.Quote("refused"), ["key"] = GameRunRule.Quote(picture.Key), ["why"] = GameRunRule.Quote(why) });
        RunPutDown.TakeAway();
        if (pack == null) yield break;
        LoadedModManager.RunningModsListForReading.Remove(pack);
        pack.ClearDestroy();
    }

    /// <summary>
    /// The picture's folder read as the game reads a mod's, and added to the mods it looks pictures up in, so a Def's path finds it. It is no
    /// mod of the game's list: nothing is written to its Mods folder, and it is taken out again once the picture has been read.
    /// </summary>
    static ModContentPack Load(RunPicture picture)
    {
        string id = "phobosdthorga.run." + picture.Key;
        List<ModContentPack> mods = LoadedModManager.RunningModsListForReading;
        var pack = new ModContentPack(new DirectoryInfo(picture.Folder), id, id, mods.Count, "Test picture " + picture.Key, official: false);
        mods.Add(pack);
        pack.GetContentHolder<Texture2D>().ReloadAll();
        return pack;
    }

    /// <summary>The building a picture is drawn on, held by the run alone: in no list of the game's, so no menu or trader ever meets it.</summary>
    static ThingDef Building(RunPicture picture) => new()
    {
        defName = "PhobosRun_Picture",
        label = "test picture " + picture.Key,
        thingClass = typeof(Building),
        category = ThingCategory.Building,
        building = new BuildingProperties(),
        size = new IntVec2(picture.Cells, picture.Cells),
        drawerType = DrawerType.MapMeshOnly,
        altitudeLayer = AltitudeLayer.Building,
        useHitPoints = false,
        rotatable = false,
        graphicData = new GraphicData
        {
            texPath = picture.Path,
            graphicClass = typeof(Graphic_Single),
            shaderType = ShaderTypeDefOf.Cutout,
            drawSize = new Vector2(picture.Cells, picture.Cells),
        },
    };

    /// <summary>What the game holds for a picture, by its own account.</summary>
    static Dictionary<string, string> Facts(RunPicture picture, Texture2D texture) => new()
    {
        ["event"] = GameRunRule.Quote("held"),
        ["key"] = GameRunRule.Quote(picture.Key),
        ["width"] = Number(texture.width),
        ["height"] = Number(texture.height),
        ["format"] = GameRunRule.Quote(texture.format.ToString()),
        ["zoomLevels"] = Number(texture.mipmapCount),
        ["inSystemMemory"] = texture.GpuTexture?.IsHostResident == true ? "true" : "false",
    };

    static bool OnCard(Texture2D texture) => texture.GpuTexture != null;

    /// <summary>Which engine runs, the card, the most a picture's side may be as the card and as the game state it, and the card's memory.</summary>
    static Dictionary<string, string> Engine() => new()
    {
        ["event"] = GameRunRule.Quote("engine"),
        ["engine"] = GameRunRule.Quote("Waylith"),
        ["engineVersion"] = GameRunRule.Quote(typeof(Waylith.Graphics.GpuInfo).Assembly.GetName().Version?.ToString()),
        ["card"] = GameRunRule.Quote(SystemInfo.graphicsDeviceName),
        ["cardMostPixels"] = Number(Waylith.Graphics.GpuInfo.MaxTextureSize),
        ["gameMostPixels"] = Number(SystemInfo.maxTextureSize),
        ["cardMegabytes"] = Number(SystemInfo.graphicsMemorySize),
    };

    /// <summary>
    /// A stretch in which nothing changes: from when to when, by the computer's clock, which picture was held ("" for none), and what the
    /// engine itself says its pictures and everything it keeps on the card come to.
    /// </summary>
    static IEnumerator Hold(string file, string key, int seconds)
    {
        string from = Clock();
        yield return Wait(seconds);
        Write(file, new()
        {
            ["event"] = GameRunRule.Quote("reading"),
            ["key"] = GameRunRule.Quote(key),
            ["from"] = GameRunRule.Quote(from),
            ["to"] = GameRunRule.Quote(Clock()),
            ["engineTextureBytes"] = Number(Waylith.Graphics.GpuMemoryTracker.TextureBytes()),
            ["engineBytes"] = Number(Waylith.Graphics.GpuMemoryTracker.TotalBytes()),
        });
    }

    /// <summary>Lets the game draw for so many real seconds, one frame at the least, paused and with no message over the map.</summary>
    static IEnumerator Wait(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        do
        {
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            Messages.Clear();
            yield return null;
        }
        while (Time.realtimeSinceStartup < until);
    }

    static void Write(string file, Dictionary<string, string> line) =>
        File.AppendAllText(file, "{" + string.Join(", ", line.Select(pair => GameRunRule.Quote(pair.Key) + ": " + pair.Value)) + "}\n");

    static string Clock() => DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);

    static string Number(long number) => number.ToString(CultureInfo.InvariantCulture);

    static string Number(float number) => number.ToString("0.0", CultureInfo.InvariantCulture);
}
