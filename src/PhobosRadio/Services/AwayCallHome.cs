using System;
using Phobos.Framework.Persistence;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Whether a caravan can talk to home by voice now, and why, in words.</summary>
public readonly record struct CallHome(bool Voice, string Line);

/// <summary>
/// A caravan's call home (Radio 0.168.0; docs/development/radio-data-links.md, DL70), for anything in the core that needs somebody to talk home from the road. The
/// vehicles tie-in answers with the convoy's own reach, which counts its vehicles' radios, HF, Morse and digital; without it, the best hand-held does, straight or
/// through relays (<see cref="RelayNodes.BestChain(RelayNode, System.Collections.Generic.IReadOnlyList{RelayNode}, System.Collections.Generic.IEnumerable{RelayNode}, object)"/>).
/// <para>Cost: nothing unless asked. Asked, one relay search for each caravan, kept a tenth of a game hour.</para>
/// </summary>
public static class AwayCallHome
{
    const int KeptTicks = 250;

    static Func<Caravan, CallHome?>? tieIn;
    static readonly TickCache<Caravan, CallHome> kept = new(KeptTicks, 64);

    /// <summary>The tie-in's answer; null from it when it knows of no radio.</summary>
    public static void Register(Func<Caravan, CallHome?> answer) => tieIn = answer;

    public static CallHome From(Caravan caravan) => tieIn?.Invoke(caravan) ?? kept.Get(caravan, ByHandheld);

    static CallHome ByHandheld(Caravan caravan)
    {
        if (CaravanRadios.BestHandheld(caravan) is not { } handheld) return new CallHome(false, "PhobosRadioJoint_CaravanNoRadio".Translate().Resolve());
        var from = new RelayNode(RadioEndpoint.BuiltIn(handheld.parent, IntVec3.Zero, handheld), caravan.Tile, caravan.LabelCap, caravan, SiteMetres: RelayNode.SiteOf(caravan.Tile));
        var homes = RelayNodes.HomeEnds();
        bool reaches = homes.Count > 0 && RelayNodes.BestChain(from, homes, RelayNodes.All()) != null;
        return new CallHome(reaches, (reaches ? "PhobosRadioJoint_CaravanReaches" : "PhobosRadioJoint_CaravanNoReach").Translate().Resolve());
    }
}
