using System.Collections.Generic;
using Phobos.Framework.Interface;
using Phobos.Framework.Kit;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// The laptop's button (Radio 0.364.0; docs/development/radio-pocket-computers.md, PT1 and PT2): on a colonist who carries one, "Open the mail", greyed
/// with its reason where it cannot (a flat battery, no radio, a caravan on the move). Through D'thorga Framework's <see cref="PawnCommands"/>, as a
/// hand-held carried in an inventory is, since the game never asks an inventory for buttons. Presentation only: <see cref="LaptopDesks"/> decides.
/// </summary>
[StaticConstructorOnStartup]
public static class LaptopButton
{
    static LaptopButton() => PawnCommands.Register(For);

    /// <summary>The laptop's own picture, or the mail's where its Def has none.</summary>
    internal static Texture2D Icon => KitIcons.Or((laptop ??= DefDatabase<ThingDef>.GetNamedSilentFail(LaptopDef))?.uiIcon, SatelliteTextures.Mail);

    const string LaptopDef = "PhobosRadio_Laptop";
    static ThingDef? laptop;

    static IEnumerable<Gizmo> For(Pawn pawn)
    {
        if (!pawn.IsColonistPlayerControlled || LaptopDesks.Carried(pawn) == null) yield break;
        var open = new Command_Action
        {
            defaultLabel = "PhobosRadioLaptop_Open".Translate(),
            defaultDesc = "PhobosRadioLaptop_OpenDesc".Translate(pawn.LabelShort.Named("PAWN")),
            icon = Icon,
            action = () => LaptopDesks.Open(pawn),
        };
        if (!RadioMail.Offered) open.Disable("PhobosRadioMail_NotYet".Translate().Resolve());
        else if (LaptopDesks.Refusal(pawn) is { } why) open.Disable(why);
        yield return open;
    }
}

/// <summary>
/// A caravan's laptop on the move (Radio 0.364.0): its button stays in view, greyed, saying to make camp (the owner's card of 10 Dec 2026: the desk opens at
/// camp). Added to the game's Caravan Def by Patches/Laptop.xml. Asked only while the caravan is selected: one look over its goods.
/// </summary>
public class WorldObjectComp_PhobosLaptop : WorldObjectComp
{
    public override IEnumerable<Gizmo> GetGizmos()
    {
        if (parent is not Caravan { IsPlayerControlled: true } caravan) yield break;
        foreach (Thing item in CaravanInventoryUtility.AllInventoryItems(caravan))
        {
            if (item.TryGetComp<CompPhobosLaptop>() == null) continue;
            var open = new Command_Action
            {
                defaultLabel = "PhobosRadioLaptop_Open".Translate(),
                defaultDesc = "PhobosRadioLaptop_OpenCaravanDesc".Translate(),
                icon = LaptopButton.Icon,
                action = static () => { },
            };
            open.Disable("PhobosRadioLaptop_MakeCamp".Translate().Resolve());
            yield return open;
            yield break;
        }
    }
}
