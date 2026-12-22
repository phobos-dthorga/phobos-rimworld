using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldLines;
using RimWorld;
using Verse;

namespace DthorgaLineExample;

/// <summary>What the bell wire does: when one home is attacked, the bell rings at every other home the wire joins it to.</summary>
public class BellWireWorker : WorldLineWorker
{
    // The homes that have rung already, so that each attack rings once. Not saved: after a load it may ring once more.
    readonly HashSet<int> rung = new();

    static IEnumerable<Map> Homes => Find.Maps.Where(static map => map.IsPlayerHome);

    // Asked once a game hour, while there is any bell wire.
    public override void Hour()
    {
        foreach (Map home in Homes)
        {
            if (home.dangerWatcher.DangerRating != StoryDanger.High) rung.Remove(home.uniqueID);
            else if (rung.Add(home.uniqueID)) Ring(home);
        }
    }

    void Ring(Map attacked)
    {
        foreach (Map other in Homes)
            if (other != attacked && Net.Joined(attacked.Tile, other.Tile))
                Messages.Message("DthorgaLineExample_Rings".Translate(other.Parent.LabelCap.Named("HOME"), attacked.Parent.LabelCap.Named("ATTACKED")), attacked.Parent, MessageTypeDefOf.ThreatSmall);
    }

    // A figure of its own on each line's card in the window.
    public override WorldLineTile Tile(WorldLineRun<WorldStretch> run) =>
        new("DthorgaLineExample_Bells".Translate(), Homes.Count(home => home.Tile == run.From || Net.Joined(run.From, home.Tile)).ToString(), "DthorgaLineExample_BellsTip".Translate());
}
