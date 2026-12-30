using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Identity;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The Ties tab as a ring (Radio 0.275.0; docs/development/radio-mail-answers.md, MA58 and MA60): the people who write stand round a ring, grouped by the home or town they are at,
/// each with their portrait where they are someone the game can draw, and a line crosses it for each tie, wider the closer. With the mouse over one, their lines stay and the rest
/// fade. A click finds them on the map: their place is the one whose ties stand out there too. Drawn with the kit's ring (<see cref="KitRing"/>).
/// <para>Cost: its nodes and lines are made again only when the ties are read; a portrait comes from the game's own cache.</para>
/// </summary>
public sealed partial class Window_RadioMail
{
    /// <summary>Whether the Ties tab shows the ring, in place of the list.</summary>
    bool tieRing;
    readonly List<KitRingNode> ringNodes = new();
    readonly List<KitRingLink> ringLinks = new();
    readonly List<WorldObject?> ringPlaces = new();
    readonly List<Pawn?> ringPawns = new();
    readonly Dictionary<int, string> ringGroups = new();
    readonly HashSet<int> ringLit = new();
    List<TieLine>? ringOf;

    /// <summary>The ring's people and lines, from the ties as last read: only those between people.</summary>
    void ReadRing()
    {
        if (ringOf == ties) return;
        ringOf = ties;
        ringNodes.Clear();
        ringLinks.Clear();
        ringPlaces.Clear();
        ringPawns.Clear();
        ringGroups.Clear();
        var people = new List<(string Key, string Name, Pawn? Pawn, WorldObject? Place, Color Colour)>();
        int Person(string key, string name, Pawn? pawn, WorldObject? place, Color colour)
        {
            int found = people.FindIndex(each => each.Key == key);
            if (found >= 0) return found;
            people.Add((key, name, pawn, place, colour));
            return people.Count - 1;
        }
        var pairs = new List<(int A, int B, TieLine Line)>();
        foreach (TieLine line in ties)
        {
            if (line.OursName.Length == 0 || line.OtherName.Length == 0 || ThenOf(line) is { Shown: false }) continue;
            int a = Person(line.OursPerson >= 0 ? "person|" + line.OursPerson : "ours|" + line.OursName, line.OursName, line.OursPawn, line.Near, TieColours[TieKind.Homes]);
            int b = Person(line.OtherPerson >= 0 ? "person|" + line.OtherPerson : "other|" + line.OtherName + "|" + line.Far?.ID, line.OtherName, line.OtherPawn, line.Far, line.Far?.Faction?.Color ?? Soft);
            pairs.Add((a, b, line));
        }
        // Grouped by place: the colony's homes first, then towns, then those whose place is not known.
        List<int> order = Enumerable.Range(0, people.Count).OrderBy(i => people[i].Place == null ? 2 : people[i].Place!.Faction == Faction.OfPlayer ? 0 : 1)
            .ThenBy(i => people[i].Place?.Label ?? "").ThenBy(i => people[i].Name).ToList();
        var placeOf = new Dictionary<int, int>();
        foreach (int i in order)
        {
            (string _, string name, Pawn? pawn, WorldObject? place, Color colour) = people[i];
            int group = place?.ID ?? -1;
            ringGroups[group] = place?.LabelCap ?? "PhobosRadioTies_RingElsewhere".Translate().Resolve();
            placeOf[i] = ringNodes.Count;
            ringNodes.Add(new KitRingNode(group, name, null, colour, "PhobosRadioTies_RingTip".Translate(name.Named("WHO"), (place?.LabelCap ?? "PhobosRadioTies_RingElsewhere".Translate().Resolve()).Named("PLACE")).Resolve()));
            ringPlaces.Add(place);
            ringPawns.Add(pawn is { Dead: false } ? pawn : null);
        }
        foreach ((int a, int b, TieLine line) in pairs)
        {
            TieReplay? then = ThenOf(line);
            ringLinks.Add(new KitRingLink(placeOf[a], placeOf[b], TieColours[line.Kind], 1.2f + 3.2f * line.Closeness * (then?.Share ?? 1f), then?.Faded ?? line.Faint));
        }
    }

    /// <summary>The ring, in place of the list.</summary>
    void Ring(Rect rect)
    {
        ReadRing();
        if (ringNodes.Count == 0)
        {
            using (new TextBlock(GameFont.Small, TextAnchor.MiddleCenter, Soft)) Widgets.Label(rect.ContractedBy(40f), "PhobosRadioTies_RingNone".Translate());
            return;
        }
        // What is chosen on the map stands out here too.
        ringLit.Clear();
        for (int i = 0; i < ringPlaces.Count; i++)
            if (tieFocus != null && ringPlaces[i] == tieFocus) ringLit.Add(i);
        // Portraits are asked of the game's cache as they are drawn, as its own tabs do, never kept.
        if (Event.current.type == EventType.Repaint)
            for (int i = 0; i < ringPawns.Count; i++)
                if (ringPawns[i] is { } pawn)
                    ringNodes[i] = ringNodes[i] with { Picture = PortraitsCache.Get(pawn, new Vector2(KitRing.NodeSize, KitRing.NodeSize), Rot4.South, default, 1.25f) };
        int clicked = KitRing.Draw(rect, ringNodes, ringLinks, ringGroups, ringLit);
        if (clicked < 0) return;
        // A click finds them on the map: their place's ties stand out there.
        tieFocus = ringPlaces[clicked] is { } place && place == tieFocus ? null : ringPlaces[clicked];
        tieShown = null;
        readTick = -99999;
        if (Seen.Wants("radio.mail-ties", null, "ring")) Seen.Note("radio.mail-ties", null, ringNodes[clicked].Label, "ring");
    }
}
