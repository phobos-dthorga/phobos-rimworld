using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Knowledge;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The colony holds more launchers than a treaty of its allows (Radio 0.593.0; WM18 in docs/development/strategic-submarine-world.md): each such treaty, its number, and what comes of
/// it. Presentation only.
/// <para>Cost: with no treaty that counts launchers, a look along the treaties each time the game asks its alerts; with one, a count of the launchers every 250 ticks.</para>
/// </summary>
public class Alert_PhobosLauncherLimit : Alert
{
    const int RecheckTicks = 250;

    List<(PhobosTreaty Pact, int Over)> over = new();
    List<GlobalTargetInfo> launchers = new();
    int checkedTick = -RecheckTicks;

    public Alert_PhobosLauncherLimit()
    {
        defaultLabel = "PhobosRadioLimit_Alert".Translate();
        defaultPriority = AlertPriority.High;
    }

    void Refresh()
    {
        int now = Find.TickManager.TicksGame;
        if (now >= checkedTick && now - checkedTick < RecheckTicks) return;
        checkedTick = now;
        over = LauncherTreaties.OverNow();
        launchers = over.Count == 0 ? new List<GlobalTargetInfo>()
            : KnownArms.HeldBy(Faction.OfPlayer).Where(static thing => KnownArms.Counted(thing) > 0).Select(static thing => thing.Spawned ? new GlobalTargetInfo(thing)
                : thing is Pawn pawn && pawn.GetCaravan() is { } caravan ? new GlobalTargetInfo(caravan) : GlobalTargetInfo.Invalid).Where(static target => target.IsValid).ToList();
    }

    public override TaggedString GetExplanation() => "PhobosRadioLimit_AlertDesc".Translate(LauncherTreaties.Held.Named("HELD"),
        over.Select(static each => LauncherTreaties.AlertLine(each.Pact, each.Over)).ToLineList("  - ").Named("LINES"));

    public override AlertReport GetReport()
    {
        if (Verse.Current.Game == null) return AlertReport.Inactive;
        Refresh();
        if (over.Count == 0) return AlertReport.Inactive;
        if (Seen.Wants("radio.limit-alert")) Seen.Note("radio.limit-alert", null, over[0].Pact.with?.Name, null, new[] { new KeyValuePair<string, double>("over", over[0].Over) });
        return AlertReport.CulpritsAre(launchers);
    }
}
