using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Radio.Physics;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Recon;

/// <summary>
/// What the colony's recon pictures found, as dated marks on the world map (Radio 0.398.0; docs/development/recon-satellites.md, RS11), through the
/// world map kit: a soft patch over each place read, coloured by the plainest thing its newest mark found there, fading as it goes stale; its label says
/// how old it is, and its card and selected pane what each sense found and when (Radio 0.402.0: a place keeps a mark for each sense). Presentation only:
/// the marks are <see cref="ReconPictures.MarksByTile"/>.
/// <para>Cost: nothing unless the planet is shown. While it is, one mark a place read a frame; the card's text only while the mouse is over it.</para>
/// </summary>
public class WorldComponent_PhobosReconMarks : WorldComponent
{
    public WorldComponent_PhobosReconMarks(World world) : base(world) { }

    public override void WorldComponentUpdate()
    {
        if (!WorldRendererUtility.WorldSelected || ReconPictures.Marks.Count == 0) return;
        foreach ((PlanetTile tile, List<ReconMark> at) in ReconPictures.MarksByTile)
        {
            if (!tile.Valid || at.Count == 0) continue;
            ReconMark mark = at[0];
            Color colour = ColourOf(mark.First);
            colour.a = ReconPictures.Strength(mark);
            KitGlobe.Mark(new KitGlobeMark(mark, Find.WorldGrid.GetTileCenter(tile), tile)
            {
                Shape = KitMarkShape.Patch,
                Tiles = 1.5f,
                Colour = colour,
                Label = "PhobosRadioRecon_MarkLabel".Translate(Ago(mark).Named("AGO")).Resolve(),
                LabelShow = KitLabelShow.OnHover,
                Hover = () => Text(at),
                Selection = new ReconMarkSelection(mark, at),
            });
        }
    }

    /// <summary>A mark's colour by the plainest thing found [authored]: towns amber, camps and fights red, convoys blue, ruins and wrecks grey, nothing pale.</summary>
    static Color ColourOf(ReconSeenKind? kind) => kind switch
    {
        ReconSeenKind.Town => new Color(1f, 0.75f, 0.3f),
        ReconSeenKind.Camp or ReconSeenKind.Fight => new Color(1f, 0.35f, 0.3f),
        ReconSeenKind.Convoy => new Color(0.4f, 0.7f, 1f),
        ReconSeenKind.Ruin or ReconSeenKind.Wreck => new Color(0.7f, 0.7f, 0.7f),
        _ => new Color(0.85f, 0.85f, 0.85f),
    };

    static string Ago(ReconMark mark) => (Find.TickManager.TicksGame - mark.taken).ToStringTicksToPeriod();

    /// <summary>A place's marks in words: the place, then for each sense, newest first, what was found, when it was taken, by what and who read it.</summary>
    internal static string Text(List<ReconMark> at)
    {
        var lines = new List<string> { at[0].place.CapitalizeFirst() };
        foreach (ReconMark mark in at)
        {
            if (lines.Count > 1) lines.Add("");
            if (mark.lines.Count == 0) lines.Add("PhobosRadioRecon_FoundNothing".Translate().Resolve());
            else lines.AddRange(mark.lines.Select(line => "  - " + line));
            lines.Add((mark.quick ? "PhobosRadioRecon_MarkQuick" : "PhobosRadioRecon_MarkWhole").Translate(Ago(mark).Named("AGO"), mark.reader.Named("PAWN"),
                ("PhobosRadioRecon_By" + mark.sense).Translate().Named("BY")).Resolve());
        }
        return string.Join("\n", lines);
    }
}

/// <summary>What the selected recon mark shows (RS11): its text, and the button to ask a close look of the place.</summary>
internal sealed class ReconMarkSelection : IKitGlobeSelection
{
    readonly ReconMark mark;
    readonly List<ReconMark> at;

    public ReconMarkSelection(ReconMark mark, List<ReconMark> at) => (this.mark, this.at) = (mark, at);

    public string Inspect() => WorldComponent_PhobosReconMarks.Text(at);

    public IEnumerable<Gizmo> Gizmos()
    {
        WorldObjectComp_ReconCamera? camera = ReconPictures.Cameras().FirstOrDefault(one => !one.Satellite.Dead);
        var ask = new Command_Action
        {
            defaultLabel = "PhobosRadioRecon_AskHere".Translate(),
            defaultDesc = "PhobosRadioRecon_AskHereDesc".Translate(),
            icon = ReconPictures.AskIcon,
            action = () => camera?.Ask(mark.tile),
        };
        if (camera == null) ask.Disable("PhobosRadioRecon_NoCamera".Translate());
        yield return ask;
    }
}

/// <summary>
/// A recon satellite's memory is nearly full (RS6): the next picture nobody asked for will push an older one out unseen. Settled at each look,
/// never asked of the world each frame.
/// </summary>
public class Alert_PhobosReconMemory : Alert
{
    public Alert_PhobosReconMemory()
    {
        defaultLabel = "PhobosRadioRecon_AlertLabel".Translate();
        defaultPriority = AlertPriority.Medium;
    }

    public override TaggedString GetExplanation() =>
        WorldObjectComp_ReconCamera.FullKey("PhobosRadioRecon_AlertDesc").Translate(string.Join(", ", ReconAlert.Full.Select(camera => camera.Satellite.Label)).Named("CALLS"));

    public override AlertReport GetReport() => ReconAlert.Full.Count == 0 ? AlertReport.Inactive
        : AlertReport.CulpritsAre(ReconAlert.Full.Select(camera => new GlobalTargetInfo(camera.Satellite)).ToList());
}

/// <summary>Which recon satellites' memories are nearly full, settled each look.</summary>
public static class ReconAlert
{
    static readonly List<WorldObjectComp_ReconCamera> full = new();

    public static IReadOnlyList<WorldObjectComp_ReconCamera> Full => full;

    internal static void Settle()
    {
        full.Clear();
        foreach (WorldObjectComp_ReconCamera camera in ReconPictures.Cameras())
            if (!camera.Satellite.Dead && camera.NearlyFull) full.Add(camera);
    }

    public static void Clear() => full.Clear();
}
