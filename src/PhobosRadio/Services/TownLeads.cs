using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using RimWorld.QuestGen;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A lead by mail (Radio 0.191.0; docs/development/radio-mail.md, ML26): a town's people tell of something they know of, with a sketch of where. It is one of the game's own quests,
/// made by the game and kept among its others: with Odyssey, one of those that traders pass on; without, one of its Def's <see cref="SatelliteMailDef.leads"/>. The letter is only
/// how the news of it comes, instead of the game's own letter, which still comes where this one is not kept.
/// <para>Cost: one quest made when an answer comes.</para>
/// </summary>
public static class TownLeads
{
    internal static void Answered(SatelliteMailItem item, Map home, Settlement town, string words)
    {
        string discovered = "PhobosRadioAsk_LeadDiscovered".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (item.def is not { } def || Make(def.leads, home, town, discovered) is not { } quest)
        {
            // Nothing was told, so nothing is owed.
            SatelliteMail.Forgive(item);
            PhobosMail.Deliver(RadioMail.Brought(item, RadioMailDefOf.PhobosRadio_Letter, town, home.Parent, item.ReplyBits, "PhobosRadioAsk_LeadSubject".Translate().Resolve(),
                "PhobosRadioAsk_LeadNone".Translate(town.LabelCap.Named("TOWN")).Resolve()));
            return;
        }
        PhobosMessage message = RadioMail.Brought(item, AskedDefOf.PhobosRadio_Lead, town, home.Parent, item.ReplyBits, quest.name, words);
        if (message.grade < Framework.Rules.MailGrade.Priority) message.grade = Framework.Rules.MailGrade.Priority;
        message.data = quest.id.ToString();
        message.note = "PhobosRadioAsk_LeadNote".Translate(quest.name.Named("QUEST"), quest.description.Resolve().Named("DESCRIPTION")).Resolve();
        if (quest is { State: QuestState.NotYetAccepted, TicksUntilExpiry: > 0 }) message.note += "\n\n" + "PhobosRadioAsk_LeadAccept".Translate(quest.TicksUntilExpiry.ToStringTicksToPeriod().Named("TIME")).Resolve();
        // Where their letters are thrown away or the box is full, the game tells of it as it would any other.
        if (!PhobosMail.Deliver(message) && !quest.hidden && quest.root is { sendAvailableLetter: true }) QuestUtility.SendLetterQuestAvailable(quest, discovered);
        RadioLog.Add(RadioLogKind.Diplomacy, "PhobosRadioAsk_LeadLog".Translate(town.Label.Named("TOWN"), quest.name.Named("QUEST")).Resolve());
        if (Seen.Wants("radio.mail-lead", null, ModsConfig.OdysseyActive ? "traders" : "own"))
            Seen.Note("radio.mail-lead", null, quest.root?.defName + " from " + town.LabelCap, ModsConfig.OdysseyActive ? "traders" : "own",
                new[] { new KeyValuePair<string, double>("tiles", SiteOf(quest) is { } site ? Find.WorldGrid.ApproxDistanceInTiles(home.Tile, site.Tile) : -1) });
    }

    /// <summary>Makes one of the game's own quests, told of by a town's people: one that traders pass on, or of <paramref name="leads"/> where the game has none. Null where none can be made now.</summary>
    public static Quest? Make(List<QuestScriptDef> leads, Map home, Settlement town, string discovered)
    {
        List<QuestScriptDef> scripts = QuestUtility.GetGiverQuests(QuestGiverTag.Traders).ToList();
        return MakeOf(scripts.Count > 0 ? scripts : leads, home, town, discovered);
    }

    /// <summary>
    /// Makes one of <paramref name="scripts"/> and no other, told of by a town's people (Radio 0.319.1: a notice asks for one kind of quest, and <see cref="Make"/> put the traders'
    /// own first). Null where none can be made now.
    /// </summary>
    /// <para><paramref name="set"/> puts more on the quest's slate before it is made (Radio 0.320.0: work by post names its own settlement).</para>
    public static Quest? MakeOf(IEnumerable<QuestScriptDef> scripts, Map home, Settlement town, string discovered, Action<Slate>? set = null) =>
        Try(scripts.Where(static script => script != null).ToList(), home, town, discovered, set);

    static Quest? Try(List<QuestScriptDef> scripts, Map home, Settlement town, string discovered, Action<Slate>? set = null)
    {
        while (scripts.Count > 0)
        {
            QuestScriptDef script = scripts.RandomElementByWeight(static script => Math.Max(0.01f, script.rootSelectionWeight));
            scripts.Remove(script);
            float points = Math.Max(StorytellerUtility.DefaultThreatPointsNow(home), script.rootMinPoints);
            var slate = new Slate();
            slate.Set("points", points);
            slate.Set("map", home);
            slate.Set("discoveryMethod", discovered);
            if (town.Faction?.leader is { } leader) slate.Set("asker", leader);
            set?.Invoke(slate);
            try
            {
                if (script.CanRun(slate, home)) return QuestUtility.GenerateQuestAndMakeAvailable(script, slate);
            }
            catch (Exception e)
            {
                // Another mod's quest that cannot be made is no reason to lose the letter: the next is tried.
                RadioMod.Logger.Warn($"A lead could not be made from {script.defName}: {e.Message}");
            }
        }
        return null;
    }

    /// <summary>The quest a letter tells of, while the game still keeps it.</summary>
    public static Quest? Of(PhobosMessage message) => int.TryParse(message.data, out int id) ? Find.QuestManager.QuestsListForReading.Find(quest => quest.id == id) : null;

    /// <summary>Where that is on the world map, while there is such a place.</summary>
    public static WorldObject? SiteOf(Quest quest) =>
        quest.QuestLookTargets.Select(static target => target.WorldObject).FirstOrDefault(static site => site is { Destroyed: false, Faction: not { IsPlayer: true } } and not Settlement && WorldPlaces.OnSurface(site.Tile));

    public static void Open(Quest quest)
    {
        Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Quests);
        (MainButtonDefOf.Quests.TabWindow as MainTabWindow_Quests)?.Select(quest);
    }
}
