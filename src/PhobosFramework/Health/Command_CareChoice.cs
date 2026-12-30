using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Health;

/// <summary>
/// A person's care choice as a button. With several people selected the game merges their buttons into one, and this one then sets
/// everybody at once (Framework 0.1030.0); before, each person's button opened a menu of its own, only the last stayed open, and one
/// person was set. People whose answers differ still share the button, which then says so.
/// </summary>
public sealed class Command_CareChoice : Command
{
    readonly PatientPreference preference;
    readonly Pawn first;
    readonly int choice;
    // Made only once a second person joins: with sixty selected, these buttons are made afresh for every frame.
    HashSet<Pawn>? all;
    bool answersDiffer;

    public Command_CareChoice(Pawn pawn, PatientPreference preference)
    {
        this.preference = preference;
        first = pawn;
        choice = PatientPreferences.Choice(pawn, preference);
        // Worked out once: the game compares every button's label with every group's on each event, so a label made on each read would cost dearly.
        defaultLabel = LabelFor(preference.OptionKeys[choice]);
        defaultDesc = preference.DescKey.Translate();
        icon = PatientPreferences.IconFor(preference);
        groupKeyIgnoreContent = GroupKeyOf(preference);
        // One menu for the whole group, opened below: the others in it are not pressed as well.
        alsoClickIfOtherInGroupClicked = false;
    }

    string LabelFor(string answerKey) => preference.LabelKey.Translate(answerKey.Translate().Named("CHOICE"));

    public override string Desc => all is { Count: > 1 }
        ? defaultDesc + "\n\n" + "PhobosFramework_CareChoiceSetsAll".Translate(all.Count.Named("COUNT")) : defaultDesc;

    public override void MergeWith(Gizmo other)
    {
        // Asked again for the same buttons on every event of a frame, so each person is counted once.
        if (other is not Command_CareChoice same || same.preference != preference) return;
        Gather(all ??= new HashSet<Pawn> { first }, same);
        if (answersDiffer || same.choice == choice && !same.answersDiffer) return;
        answersDiffer = true;
        defaultLabel = LabelFor("PhobosFramework_CareChoiceDiffers");
    }

    public override void ProcessGroupInput(Event ev, List<Gizmo> group)
    {
        var everybody = new HashSet<Pawn>();
        Gather(everybody, this);
        for (int i = 0; i < group.Count; i++)
        {
            if (group[i] is Command_CareChoice same && same.preference == preference) Gather(everybody, same);
        }
        Find.WindowStack.Add(PatientPreferences.MenuWindow(new List<Pawn>(everybody), preference));
    }

    static void Gather(HashSet<Pawn> into, Command_CareChoice from)
    {
        into.Add(from.first);
        if (from.all != null) into.UnionWith(from.all);
    }

    /// <summary>A number of its own for each choice, the same all through a session, and never the game's "no number".</summary>
    static int GroupKeyOf(PatientPreference preference)
    {
        int key = GenText.StableStringHash(preference.Key);
        return key == -1 ? -2 : key;
    }
}
