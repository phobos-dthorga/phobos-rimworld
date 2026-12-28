using LudeonTK;
using Phobos.Framework.Buildings;
using Phobos.Framework.Knowledge;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>Dev actions for what a great work of the colony's does to its region (Radio 0.567.0; YD27 to YD29), so a test need not wait a quadrum. Save first.</summary>
public static class GreatWorkDebugActions
{
    const string Category = "Phobos Radio";

    static void Say(string text)
    {
        Messages.Message(text, MessageTypeDefOf.NeutralEvent, historical: false);
        Log.Message("[D'thorga Radio] " + text);
    }

    [DebugAction(Category, "Great works: every people hears of those being built here", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void EverybodyHears()
    {
        int works = 0, told = 0;
        foreach ((IPhobosNoticedWork work, _) in NoticedWorks.On(Find.CurrentMap))
        {
            works++;
            foreach (Faction faction in Find.FactionManager.AllFactionsVisible)
                if (faction is { IsPlayer: false, defeated: false, temporary: false }
                    && NoticedWorks.Learn(faction, work.Building, KnowledgeDefOf.PhobosFramework_WayWorkSeen, work.StagesStanding, told: true)) told++;
        }
        Say(works == 0 ? "Nothing others would notice is being built on this map." : works + " being built here; " + told + " peoples learnt of it now.");
    }

    [DebugAction(Category, "Great works: every hostile people pictures those in the open now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.PlayingOnMap)]
    static void HostilesPicture()
    {
        int works = 0, open = 0, took = 0;
        foreach ((IPhobosNoticedWork work, _) in NoticedWorks.On(Find.CurrentMap))
        {
            works++;
            if (!NoticedWorks.SeenFromAbove(work.Building)) continue;
            open++;
            foreach (Faction faction in Find.FactionManager.AllFactionsVisible)
            {
                if (faction is not { IsPlayer: false, defeated: false, temporary: false } || !faction.HostileTo(Faction.OfPlayer)) continue;
                NoticedWorks.Learn(faction, work.Building, RadioKnowledgeDefOf.PhobosRadio_WayWorkPictured, work.StagesStanding, told: true);
                took++;
            }
        }
        Say(works == 0 ? "Nothing others would notice is being built on this map." : works + " being built here, " + open + " of them in the open; " + took + " pictures taken now.");
    }

    [DebugAction(Category, "Great works: ask the towns for an offer now", actionType = DebugActionType.Action, allowedGameStates = AllowedGameStates.Playing)]
    static void OfferNow() =>
        Say(WorkOffers.Ask() ? "A town wrote: see its letter."
            : "No town wrote: one must know of the work, lie within reach, take orders for goods, and have a hall that makes something the work still wants.");
}
