using System.Linq;
using Phobos.Framework.Interface;
using RimWorld;
using Verse;

namespace Phobos.Framework.Upgrades;

/// <summary>
/// Names everything of the player's whose upgrade queue is held with work waiting in it (Framework 0.1017.0; the owner's word of 30 Dec 2026, after their C-27J's
/// queue stood held unseen): buildings, vehicles and their fittings, on a map or away. A held queue with nothing left but the work under way is not
/// named, since that work goes on. A click opens the colony's list, where each is released. Presentation only.
/// <para>Cost: one test for each thing that takes upgrades when the game asks, and nothing is kept, so it goes as soon as Release is pressed.</para>
/// </summary>
public class Alert_PhobosHeldQueues : Alert_PhobosNamed
{
    public Alert_PhobosHeldQueues() : base("PhobosUpgradeQueue_AlertHeld".Translate()) { }

    /// <summary>How many things the alert names before it says how many more there are (authored, as the bay trips' alert).</summary>
    protected override int MostLines => 12;

    protected override TaggedString Intro => "PhobosUpgradeQueue_AlertHeldIntro".Translate();

    protected override string More(int count) => "PhobosUpgradeQueue_AlertHeldMore".Translate(count.Named("COUNT")).Resolve();

    public override string GetJumpToTargetsText => "PhobosUpgradeQueue_AlertHeldClick".Translate();

    protected override void Collect()
    {
        // A vehicle's upgrades and its fittings are two queues of one thing: one line for both.
        foreach (IGrouping<ThingWithComps, IUpgradeWork> held in UpgradeQueues.All().Where(work => work.Held).GroupBy(work => work.Thing))
        {
            int waiting = held.Sum(work => work.Waiting);
            if (waiting > 0) Name(held.Key, "PhobosUpgradeQueue_AlertHeldLine".Translate(held.Key.LabelShortCap.Named("THING"), waiting.Named("COUNT")).Resolve());
        }
        if (FirstNamed is { } first && Seen.Wants("framework.upgrade-queue.held-alert", first)) Seen.Note("framework.upgrade-queue.held-alert", first);
    }

    protected override void OnClick() => UpgradeQueues.OpenList();
}
