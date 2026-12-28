using System.IO;
using Phobos.Framework.Guide;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;

namespace Phobos.Previews;

/// <summary>
/// The in-game guide's window. Its pages are made at install and never kept, so the one here is a short sample of the same shape: a table
/// whose rows have pictures, one whose picture no loaded mod has, and a table with none at all.
/// </summary>
public sealed class GuideScenes : IScenes
{
    public void Add(SceneList scenes)
    {
        DefFiles.Read(Path.Combine(scenes.Root, "tools/Previews/GuideSample.xml"));
        scenes.Window("guide", "The guide, open at a page with pictures in its tables", () => new Window_PhobosGuide(ModGuide.Page("sample"), null, null));
        scenes.Window("guide-section", "The same, opened at a table with no pictures", () => new Window_PhobosGuide(ModGuide.Page("sample"), "words-alone", null));
    }
}
