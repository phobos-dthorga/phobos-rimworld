using System.Collections.Generic;
using System.IO;
using System.Linq;
using Phobos.Framework.Computing;
using Phobos.Framework.Interface;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using RimWorld;
using Verse;

namespace Phobos.Previews;

/// <summary>A home's files: the names and sizes are the scene's own, the words, the kinds and the drawing the mods'.</summary>
public sealed class FileScenes : IScenes
{
    const double Kb = 8000, Mb = 8e6, Gb = 8e9;

    public void Add(SceneList scenes)
    {
        string mods = Path.Combine(scenes.Root, "mods");
        DefFiles.Read(Path.Combine(mods, "PhobosFramework/Common/Defs/Phobos/Framework/FileKinds.xml"), Path.Combine(mods, "PhobosRadioFramework/Common/Defs/Radio/FileKinds.xml"));
        scenes.Window("home-files", "A home's files, on a store of two disks that is filling up", () => Window(Full()));
        scenes.Window("home-files-station", "The same with no store: all at the station", () => Window(Plain()));
        scenes.Window("home-files-none", "A home with no files", () => Window(new HomeFiles("Amber Eyrie", 0, 500 * Gb, 0, null, null, new List<HomeFile>())));
    }

    static Window_HomeFiles Window(HomeFiles files) => new(() => files, static () => 0);

    static HomeFiles Full()
    {
        List<HomeFile> files = Files("PhobosComputing_FileOnDisk".Translate(1.Named("NUMBER")).Resolve(), "PhobosComputing_FileOnDisk".Translate(2.Named("NUMBER")).Resolve());
        double all = files.Sum(static file => file.Bits);
        return new HomeFiles("Amber Eyrie", all, 20 * Gb, all - 3.1 * Gb, "PhobosComputing_StoreCopying".Translate(1.Named("COUNT")).Resolve(),
            "PhobosComputing_StoreDaysLeft".Translate("4 days".Named("DAYS"), 10.Named("PACE")).Resolve(), files.Select(static (file, i) => file with { Copied = i < 9 && i != 1 }).ToList(),
            "PhobosCopies_Line".Translate(8.Named("COUNT"), "6.5 GB".Named("USED"), "500 GB".Named("ROOM")).Resolve() + " " + "PhobosCopies_Making".Translate(12.Named("COUNT")).Resolve());
    }

    static HomeFiles Plain()
    {
        string station = "PhobosComputing_FileAtStation".Translate().Resolve();
        List<HomeFile> files = Files(station, station);
        return new HomeFiles("Ryuketsu", files.Sum(static file => file.Bits), 0, 0, "PhobosComputing_FilesNoStore".Translate().Resolve(), null, files);
    }

    static List<HomeFile> Files(string one, string two)
    {
        var files = new List<HomeFile>();
        void Add(string kind, string label, double bits, float days, string where, bool keep = false) =>
            files.Add(new HomeFile(new File(label, keep), null!, label, DefDatabase<PhobosFileKindDef>.GetNamed("PhobosFile_" + kind), bits, (long)(days * GenDate.TicksPerDay), where));
        Add("Picture", "Close look at Saltmarsh, by radar", 6.4 * Gb, 1.2f, one, true);
        Add("Picture", "Wide picture of the ground near Amber Anchorage and the country west of it", 3.1 * Gb, .1f, "PhobosComputing_FileComing".Translate("1.2 of 3.1 GB".Named("PART")).Resolve());
        Add("Picture", "Quick look at Bluffhurst", 12 * Mb, 3f, two);
        Add("Copy", "Lesson: crafting, by Vesna", 22 * Mb, 2f, one);
        Add("Intercept", "Blue Union convoy net, 14 calls, 5th of Aprimay", 3.4 * Mb, 5f, two);
        for (int i = 0; i < 16; i++) Add("Mail", i % 3 == 0 ? "Saltmarsh, the Blue Union: what we sell" : "Ada Voss: the harvest is in", (1.4 + i * .7) * Kb, 1f + i, i % 2 == 0 ? one : two, i == 4);
        return files;
    }

    sealed class File : IDataFile
    {
        readonly string label;
        readonly bool keep;

        public File(string label, bool keep) => (this.label, this.keep) = (label, keep);

        public string FileKey => label;
        public string FileLabel => label;
        public double FileBits => 0;
        public PhobosFileKindDef FileKind => null!;
        public long FileSince => 0;
        public bool FileKeep => keep;
        public bool FileCanKeep => true;
    }
}
