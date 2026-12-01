using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Phobos.Framework.Interface;

/// <summary>
/// What an alert that names things shares (Framework 0.399.0; docs/development/code-tidy-2026-12-01.md, round two: six vehicle alerts kept
/// their own copy of it): the things named and a line each, worked out afresh when the game asks for the report (or at most every
/// <see cref="RecheckTicks"/>), at most <see cref="MostLines"/> lines with a word for the rest, and the explanation as an intro above the
/// lines. Each alert says only which things it names and why, in <see cref="Collect"/>. Presentation only: it reads answers, never works
/// out game state of its own.
/// </summary>
public abstract class Alert_PhobosNamed : Alert
{
    readonly List<Thing> culprits = new();
    readonly List<string> lines = new();
    int more;
    int checkedTick;
    bool checkedOnce;

    protected Alert_PhobosNamed(string label, AlertPriority priority = AlertPriority.Medium)
    {
        defaultLabel = label;
        defaultPriority = priority;
    }

    /// <summary>The words above the lines.</summary>
    protected abstract TaggedString Intro { get; }

    /// <summary>Fills the alert: <see cref="Name"/> for each thing to name, with its line.</summary>
    protected abstract void Collect();

    /// <summary>How many lines are shown before the rest are counted (<see cref="More"/>); every line by default.</summary>
    protected virtual int MostLines => int.MaxValue;

    /// <summary>Ticks between rechecks; 0 (the default) works it out at every report.</summary>
    protected virtual int RecheckTicks => 0;

    /// <summary>The line saying how many more were named than shown.</summary>
    protected virtual string More(int count) => "";

    /// <summary>The whole explanation from the joined lines; by default the intro, a blank line, then the lines.</summary>
    protected virtual TaggedString Explain(string joinedLines) => Intro + "\n\n" + joinedLines;

    /// <summary>The first thing named this time, or null.</summary>
    protected Thing? FirstNamed => culprits.Count > 0 ? culprits[0] : null;

    /// <summary>Names a thing, with its line (counted instead of shown past <see cref="MostLines"/>).</summary>
    protected void Name(Thing thing, string line)
    {
        culprits.Add(thing);
        if (lines.Count < MostLines) lines.Add(line);
        else more++;
    }

    void Refresh()
    {
        if (RecheckTicks > 0)
        {
            int now = Find.TickManager.TicksGame;
            if (checkedOnce && now - checkedTick < RecheckTicks) return;
            checkedOnce = true;
            checkedTick = now;
        }
        culprits.Clear();
        lines.Clear();
        more = 0;
        Collect();
    }

    public override AlertReport GetReport()
    {
        Refresh();
        return culprits.Count == 0 ? AlertReport.Inactive : AlertReport.CulpritsAre(culprits);
    }

    public override TaggedString GetExplanation()
    {
        // An alert kept a while rechecks here too, as the report would; one worked out at every report reads what the report found.
        if (RecheckTicks > 0) Refresh();
        return Explain(string.Join("\n", lines)) + (more > 0 ? "\n" + More(more) : "");
    }
}
