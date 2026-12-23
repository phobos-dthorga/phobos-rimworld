using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Verse;

namespace Phobos.Framework.Space;

/// <summary>
/// The mark of each kind of thing in orbit (Framework 0.873.0; LC76 in docs/development/launch-control.md): what its Def asks for
/// (<see cref="PhobosSpaceKindDef.markShape"/>, <see cref="PhobosSpaceKindDef.markBar"/>, <see cref="PhobosSpaceKindDef.markLetter"/>), and for a kind that asks for none
/// the next that is free (<see cref="KindMarkRule.Settle"/>). Settled once, for every kind loaded, in their load order; never saved.
/// </summary>
public static class SpaceKindMarks
{
    static Dictionary<PhobosSpaceKindDef, KindMarkFace>? faces;

    public static KindMarkFace Of(PhobosSpaceKindDef kind)
    {
        if (faces == null || !faces.ContainsKey(kind)) faces = Settle(kind);
        return faces[kind];
    }

    static Dictionary<PhobosSpaceKindDef, KindMarkFace> Settle(PhobosSpaceKindDef asked)
    {
        List<PhobosSpaceKindDef> kinds = DefDatabase<PhobosSpaceKindDef>.AllDefsListForReading.ToList();
        // A kind made in play, and so in no list, still has one.
        if (!kinds.Contains(asked)) kinds.Add(asked);
        List<KindMarkFace> settled = KindMarkRule.Settle(kinds.Select(static kind => new KindMarkWish(kind.label ?? kind.defName, kind.markShape, kind.markBar, kind.markLetter)).ToList());
        var found = new Dictionary<PhobosSpaceKindDef, KindMarkFace>();
        for (int i = 0; i < kinds.Count; i++) found[kinds[i]] = settled[i];
        return found;
    }
}
