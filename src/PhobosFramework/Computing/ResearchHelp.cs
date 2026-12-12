using System.Collections.Generic;
using Phobos.Framework.Notices;
using RimWorld;
using Verse;

namespace Phobos.Framework.Computing;

/// <summary>
/// Research help (Framework 0.649.0; docs/development/computers-kit.md, CK29): a standing job. While nothing is queued and its switch is on, a computer works on
/// the colony's current project, 5 points for each 100 units of work (the owner's card of 13 Dec 2026), until machines have done a quarter of that project;
/// the rest is for researchers. Projects of the industrial age and later qualify, being the kind of sums a computer does [A]; a project of knowledge from the
/// unknown does not. Points are reckoned as the game reckons a researcher's: the storyteller's research speed and the project's cost for the colony's age.
/// </summary>
public class ResearchHelpWorker : ComputerJobWorker
{
    /// <summary>The project machines may help with now, or null.</summary>
    public static ResearchProjectDef? Project()
    {
        if (Find.ResearchManager.GetProject() is not { } project || project.IsFinished || project.knowledgeCategory != null) return null;
        return project.techLevel >= TechLevel.Industrial ? project : null;
    }

    public override double Standing(CompPhobosComputerJobs at, double units)
    {
        if (Project() is not { } project || GameComponent_PhobosMachineResearch.Instance is not { } done) return 0;
        double room = ComputerJobRule.ResearchRoom(project.Cost, done.Of(project));
        if (room <= 0) return 0;
        float costFactor = project.CostFactor(Faction.OfPlayer.def.techLevel);
        double points = System.Math.Min(room, ComputerJobRule.Points(units, Find.Storyteller.difficulty.researchSpeedFactor, costFactor, DebugSettings.fastResearch));
        if (points <= 0) return 0;
        done.Add(project, points);
        Find.ResearchManager.AddProgress(project, (float)points);
        if (Seen.Wants("computing.research-help", at.parent)) Seen.Note("computing.research-help", at.parent, project.defName + ": " + points.ToString("0.00") + " points",
            null, new[] { new KeyValuePair<string, double>("points", points) });
        if (ComputerJobRule.ResearchRoom(project.Cost, done.Of(project)) <= 0)
        {
            if (Def.notice != null) PhobosNotices.Send(Def.notice, "PhobosComputing_ResearchShareDone".Translate(project.LabelCap.Named("PROJECT"),
                ((float)ComputerJobRule.MachinesMostShare).ToStringPercent().Named("MOST")).Resolve(), at.parent);
            if (Seen.Wants("computing.research-help", at.parent, "share done")) Seen.Note("computing.research-help", at.parent, project.defName, "share done");
        }
        return units;
    }

    public override string? StandingLine(CompPhobosComputerJobs at)
    {
        if (!at.HelpResearch) return null;
        if (Project() is not { } project) return "PhobosComputing_ResearchNone".Translate().Resolve();
        double done = GameComponent_PhobosMachineResearch.Instance?.Of(project) ?? 0;
        double most = project.Cost * ComputerJobRule.MachinesMostShare;
        return (done >= most - 1e-6 ? "PhobosComputing_ResearchShareFull" : "PhobosComputing_ResearchHelping").Translate(project.LabelCap.Named("PROJECT"),
            done.ToString("0").Named("DONE"), most.ToString("0").Named("MOST")).Resolve();
    }
}

/// <summary>How much of each project machines have done (Framework 0.649.0): kept so their quarter is a quarter, however many computers help. Saved.</summary>
public sealed class GameComponent_PhobosMachineResearch : GameComponent
{
    Dictionary<string, double> done = new();

    public static GameComponent_PhobosMachineResearch? Instance { get; private set; }

    public GameComponent_PhobosMachineResearch(Game game) => Instance = this;

    public double Of(ResearchProjectDef project) => done.TryGetValue(project.defName, out double points) ? points : 0;

    public void Add(ResearchProjectDef project, double points) => done[project.defName] = Of(project) + points;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref done, "PhobosMachineResearch", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit) done ??= new Dictionary<string, double>();
    }
}
