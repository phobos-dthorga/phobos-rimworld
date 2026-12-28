using System.Collections.Generic;
using Phobos.Radio.Physics;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What a save from before Radio 0.583.0 holds by an old name, found among today's Defs (docs/development/research-letters-and-payback.md, slice rw-s2; the names are
/// <see cref="OldKindsRule"/>'s). Counted while a save loads, and noted once it has.
/// </summary>
static class OldKinds
{
    static int papers, rounds, mail, lost;

    public static JointPaperKindDef? Paper(string? stage) => Found<JointPaperKindDef>(OldKindsRule.Paper(stage), ref papers);
    public static JointWayDef? Way(string? way) => Found<JointWayDef>(OldKindsRule.Way(way), ref rounds);
    public static MailRouteDef? Route(bool microwave, bool dataRadio, bool steps) => Found<MailRouteDef>(OldKindsRule.Route(microwave, dataRadio, steps), ref mail);

    static T? Found<T>(string name, ref int count) where T : Def
    {
        T? def = DefDatabase<T>.GetNamedSilentFail(name);
        if (def == null) lost++;
        else count++;
        return def;
    }

    /// <summary>A save is loaded: what it had by an old name is noted, once.</summary>
    public static void Loaded()
    {
        if (papers + rounds + mail + lost > 0 && Seen.WantsResult("radio.old-kinds-kept", lost == 0))
            Seen.Result("radio.old-kinds-kept", lost == 0, values: new KeyValuePair<string, double>[] { new("papers", papers), new("rounds", rounds), new("mail", mail), new("lost", lost) });
        papers = rounds = mail = lost = 0;
    }
}
