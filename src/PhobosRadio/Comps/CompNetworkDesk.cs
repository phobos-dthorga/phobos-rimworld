using System.Collections.Generic;
using Phobos.Radio.Services;
using RimWorld;
using Verse;

namespace Phobos.Radio;

/// <summary>Makes a computer on the data network a radio desk (Radio 0.467.0): its mail button, its calls and its pane line.</summary>
public class CompProperties_PhobosNetworkDesk : CompProperties
{
    public CompProperties_PhobosNetworkDesk() => compClass = typeof(CompPhobosNetworkDesk);
}

/// <summary>
/// A desktop as a radio desk (Radio 0.467.0; docs/development/remote-mail-and-data.md, slice 1): the mail button the station has, and the
/// faction calls a station's desk makes, carried by a station on its network (<see cref="NetworkDesks"/>). Presentation only: whether it is a
/// desk, and through which station, is the service's; a button it cannot use stays in view, greyed, with the one thing it waits for.
/// </summary>
public class CompPhobosNetworkDesk : ThingComp
{
    bool Ours => parent is { Spawned: true, Faction.IsPlayer: true };

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (!Ours) yield break;
        Command_Action mail = UI.Window_RadioMail.Button(parent.Map);
        if (NetworkDesks.Refusal(parent) is { } why) mail.Disable(why);
        else if (!RadioMail.Offered) mail.Disable("PhobosRadioMail_NotYet".Translate().Resolve());
        yield return mail;
    }

    public override IEnumerable<FloatMenuOption> CompFloatMenuOptions(Pawn selPawn)
    {
        foreach (FloatMenuOption option in base.CompFloatMenuOptions(selPawn)) yield return option;
        if (!Ours) yield break;
        foreach (FloatMenuOption option in UI.CallMenus.ForDesktop(parent, selPawn)) yield return option;
    }

    public override string CompInspectStringExtra() => Ours ? NetworkDesks.Line(parent) : string.Empty;
}
