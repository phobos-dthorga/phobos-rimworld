using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Phobos.Framework.WorldLines;

/// <summary>
/// The texts of a kind of line (Framework 0.853.0; docs/development/world-lines.md, WL11). Each is asked for by a short name: <c>Plan</c>, <c>WorkLay</c>, <c>Fell</c>. A line's own key, its beginning and
/// that name, comes first; what it does not have is the kit's, <c>PhobosLines_</c> and the name (<c>PhobosWorldLines.xml</c> has them all, with what each is given), which calls the line by its label. So a line
/// written in XML needs no texts at all, and may have any of its own.
/// </summary>
public sealed class WorldLineTexts
{
    /// <summary>What the kit's own keys begin with.</summary>
    const string Shared = "PhobosLines_";

    readonly string own;
    readonly Func<string> label;

    public WorldLineTexts(string own, Func<string> label) => (this.own, this.label) = (own, label);

    static bool Has(string key) => LanguageDatabase.activeLanguage.HaveTextForKey(key) || LanguageDatabase.defaultLanguage.HaveTextForKey(key);

    string Key(string name) => !own.NullOrEmpty() && Has(own + name) ? own + name : Shared + name;

    /// <summary>One of its texts. LINE and LINECAP, its label, are always given.</summary>
    public string Of(string name, params NamedArgument[] args) =>
        Key(name).Translate(args.Append(label().Named("LINE")).Append(label().CapitalizeFirst().Named("LINECAP")).ToArray()).Resolve();

    // Each kind of work has four texts. Their short names stand here whole, so that a text can be found by its name.

    /// <summary>What a kind of work is called: on its button, and while a caravan goes to it.</summary>
    internal string Work(LineWorkKind kind) => Of(kind switch { LineWorkKind.Lay => "WorkLay", LineWorkKind.Mend => "WorkMend", LineWorkKind.Tend => "WorkTend", _ => "WorkTakeDown" });

    /// <summary>What its button says of it.</summary>
    internal string WorkDesc(LineWorkKind kind) =>
        Of(kind switch { LineWorkKind.Lay => "WorkLayDesc", LineWorkKind.Mend => "WorkMendDesc", LineWorkKind.Tend => "WorkTendDesc", _ => "WorkTakeDownDesc" });

    /// <summary>A caravan at it now.</summary>
    internal string Job(LineWorkKind kind, params NamedArgument[] args) =>
        Of(kind switch { LineWorkKind.Lay => "JobLay", LineWorkKind.Mend => "JobMend", LineWorkKind.Tend => "JobTend", _ => "JobTakeDown" }, args);

    /// <summary>A caravan that has nothing left to do of it.</summary>
    internal string Done(LineWorkKind kind, params NamedArgument[] args) =>
        Of(kind switch { LineWorkKind.Lay => "DoneLay", LineWorkKind.Mend => "DoneMend", LineWorkKind.Tend => "DoneTend", _ => "DoneTakeDown" }, args);

    /// <summary>What something takes, in words.</summary>
    public static string Cost(IEnumerable<ThingDefCountClass> cost) => cost.Select(static one => one.count + " " + one.thingDef.label).ToCommaList(useAnd: true);
}
