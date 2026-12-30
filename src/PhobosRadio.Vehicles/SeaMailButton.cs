using System.Collections.Generic;
using System.Linq;
using Phobos.Radio.Services;
using Phobos.VehicleSystems;
using RimWorld;
using RimWorld.Planet;
using Vehicles;
using Vehicles.World;
using Verse;

namespace Phobos.Radio.Vehicles;

/// <summary>
/// "Send the mail" on a convoy at sea (Radio 0.533.0; PE29 of docs/development/strategic-submarine-people.md, slice sub-pe-s5): her crew's answers to their
/// letters from home wait aboard until she can send, on the surface or at periscope depth with her masts up; deep, the button says why not.
/// <para>Cost: drawn only while the convoy is selected; one count of the answers waiting among its people. Saves nothing.</para>
/// </summary>
public class WorldObjectComp_PhobosSeaMail : WorldObjectComp
{
    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos()) yield return gizmo;
        if (!RadioMod.Settings.seaLetters || parent is not VehicleCaravan convoy || convoy.Faction != Faction.OfPlayer) yield break;
        List<Pawn> aboard = convoy.VehiclesListForReading.SelectMany(static vehicle => vehicle.AllPawnsAboard).ToList();
        int waiting = SeaLetters.AnswersWaiting(aboard);
        if (waiting == 0) yield break;
        var command = new Command_Action
        {
            defaultLabel = "PhobosSeaMail_Send".Translate(),
            defaultDesc = "PhobosSeaMail_SendDesc".Translate(waiting.Named("COUNT")),
            icon = VlfIcons.Send,
            action = () => Send(convoy, aboard),
        };
        if (TooDeep(convoy)) command.Disable("PhobosSeaMail_TooDeep".Translate());
        yield return command.In(BarFamilyDefOf.PhobosBar_Business, "town.mail");
    }

    /// <summary>Whether any boat of the convoy is under with her masts down: a transmission needs a mast in the air.</summary>
    public static bool TooDeep(VehicleCaravan convoy) =>
        convoy.VehiclesListForReading.Any(static vehicle => Submersibles.CompOf(vehicle) is { Down: true, MastsUp: false });

    static void Send(VehicleCaravan convoy, List<Pawn> aboard)
    {
        int sent = SeaLetters.SendAnswers(aboard, convoy.LabelCap);
        Messages.Message("PhobosSeaMail_Sent".Translate(sent.Named("COUNT")), convoy, MessageTypeDefOf.TaskCompletion, historical: false);
    }
}
