using Phobos.Framework.Incidents;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A far station on the air, on the world map (Radio 0.230.0; docs/development/radio-menus-clear.md, MC4, the owner's card of 5 Dec 2026):
/// a rare station, or a DX expedition from its letter until it goes off the air. Its inspect text is its service's, so it says what is
/// true now: the time left, whether a band is open to it, and how to call it. It does nothing each tick.
/// </summary>
public sealed class WorldObject_PhobosOnAir : WorldObject
{
    internal string call = "";
    /// <summary>Whose it is: <see cref="OnAirMarks.Rare"/> or <see cref="OnAirMarks.Expedition"/>.</summary>
    internal string source = OnAirMarks.Rare;

    public override string Label => call.Length > 0 ? call : base.Label;

    public override Material Material => MaterialPool.MatFrom(def.texture, ShaderDatabase.WorldOverlayTransparentLit, Color.white, 3550);

    public override string GetInspectString() => source == OnAirMarks.Expedition ? RadioExpeditions.MarkText() : RareStations.MarkText();

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref call, "PhobosOnAirCall", "");
        Scribe_Values.Look(ref source, "PhobosOnAirSource", OnAirMarks.Rare);
    }
}

/// <summary>
/// What the far stations on the air share (Radio 0.230.0): their mark on the world map and their quest, which only keeps time
/// (<see cref="TimedQuests"/>, in D'thorga Framework). Cost: one world object and one quest per station, a few a year.
/// </summary>
public static class OnAirMarks
{
    public const string Rare = "Rare", Expedition = "Dx";
    const string MarkDefName = "PhobosRadio_OnAirStation", QuestDefName = "PhobosRadio_OnAirQuest";

    public static QuestScriptDef? QuestDef => DefDatabase<QuestScriptDef>.GetNamedSilentFail(QuestDefName);

    /// <summary>Puts a mark on the world map, or null when its Def is missing.</summary>
    public static WorldObject_PhobosOnAir? Place(PlanetTile tile, string call, string source)
    {
        if (DefDatabase<WorldObjectDef>.GetNamedSilentFail(MarkDefName) is not { } def
            || WorldObjectMaker.MakeWorldObject(def) is not WorldObject_PhobosOnAir mark) return null;
        mark.Tile = tile;
        mark.call = call;
        mark.source = source;
        Find.WorldObjects.Add(mark);
        if (Seen.Wants("radio.on-air-mark", null, source)) Seen.Note("radio.on-air-mark", null, call, source);
        return mark;
    }

    /// <summary>Takes a mark off the world map, if it is still there.</summary>
    public static void Remove(WorldObject? mark)
    {
        if (mark is { Destroyed: false }) mark.Destroy();
    }

    /// <summary>Where a letter, a message or the quest's alert points: the mark, or else the bare tile.</summary>
    public static GlobalTargetInfo Target(WorldObject? mark, PlanetTile tile) => mark is { Destroyed: false } ? new GlobalTargetInfo(mark) : new GlobalTargetInfo(tile);

    /// <summary>Notes a quest made, for the test list.</summary>
    public static void NoteQuest(Quest? quest, string call, string source)
    {
        if (quest != null && Seen.Wants("radio.on-air-quest", null, source)) Seen.Note("radio.on-air-quest", null, call, source);
    }
}
