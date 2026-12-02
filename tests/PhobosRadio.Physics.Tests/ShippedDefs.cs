using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace Phobos.Radio.Physics.Tests;

/// <summary>The Radio Framework's shipped Defs, for tests that hold their figures to the rules.</summary>
internal static class ShippedDefs
{
    /// <summary>One file of Defs, by its path under mods/PhobosRadioFramework.</summary>
    public static XElement Load(params string[] path)
    {
        DirectoryInfo? at = new(AppContext.BaseDirectory);
        while (at != null && !Directory.Exists(Path.Combine(at.FullName, "mods", "PhobosRadioFramework"))) at = at.Parent;
        Assert.NotNull(at);
        return XDocument.Load(Path.Combine(new[] { at!.FullName, "mods", "PhobosRadioFramework" }.Concat(path).ToArray())).Root!;
    }

    /// <summary>The Def of this name in a file.</summary>
    public static XElement Def(XElement defs, string defName) => defs.Elements().Single(def => def.Element("defName")?.Value == defName);

    public static double Figure(XElement of, string name) => double.Parse(of.Descendants(name).First().Value, CultureInfo.InvariantCulture);
}
