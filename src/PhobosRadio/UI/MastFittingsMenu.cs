using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Kit;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.UI;

/// <summary>
/// What a relay mast can be given, asked of the mast itself (Radio 0.552.0). The buttons that fit things are on a caravan standing at it, so with the mast alone
/// selected nothing said that a listening post, or any other, could be had. Presentation only: it lists each with its price or that the mast has it, and picks
/// the caravan there.
/// <para>Cost: nothing until it is pressed.</para>
/// </summary>
public static class MastFittingsMenu
{
    static RadioRulesDef Rules => RadioRulesDef.Current;

    /// <summary>The button; null at a radar site, which takes none of these but a generator and says so itself.</summary>
    public static Command_Action? Button(WorldObject_PhobosRelayMast mast) => mast is WorldObject_PhobosRadarSite ? null : new Command_Action
    {
        defaultLabel = "PhobosRadio_MastFittings".Translate(),
        defaultDesc = "PhobosRadio_MastFittingsDesc".Translate(mast.LabelCap.Named("MAST")),
        icon = MastListening.Picture(tall: true, wire: true),
        action = () => Find.WindowStack.Add(new FloatMenu(Options(mast))),
    };

    static List<FloatMenuOption> Options(WorldObject_PhobosRelayMast mast)
    {
        Caravan? here = Find.WorldObjects.Caravans.FirstOrDefault(caravan => caravan.IsPlayerControlled && caravan.Tile == mast.Tile);
        var options = new List<FloatMenuOption>
        {
            new(here == null ? "PhobosRadio_MastFittingsSend".Translate().Resolve() : "PhobosRadio_MastFittingsHere".Translate(here.LabelCap.Named("CARAVAN")).Resolve(), null),
            Option("PhobosRadarSite_SetGenerator", mast.GeneratorRoom <= 0, "PhobosRadio_MastFittingGenerator".Translate("PhobosRadarSite_SetGenerator".Translate().Named("FITTING"),
                mast.PackedGenerators.Count.Named("COUNT"), mast.MostGenerators.Named("MOST")).Resolve()),
        };
        Add("PhobosRadio_MastListeningTallFit", mast.HasAerial(ListeningAerial.Tall), MastFittings.CostText(Rules.mastListeningTallCosts));
        Add("PhobosRadio_MastListeningWireFit", mast.HasAerial(ListeningAerial.Wire), MastFittings.CostText(Rules.mastListeningWireCosts));
        Add("PhobosRadio_MastWeatherFit", mast.WeatherStation, MastFittings.CostText(Rules.mastWeatherStationCosts));
        Add("PhobosRadio_MastBeaconFit", mast.Beacon, MastFittings.CostText(Rules.mastBeaconCosts));
        Add("PhobosRadio_DataRelayFit", mast.CarriesData, DataRelays.CostTextAt(mast), DataRelays.Awaits);
        Add("PhobosRadio_SecondRadioFit", mast.SecondRadio, SecondRelayRadios.CostTextAt(mast));
        if (mast.SecondRadio) Add("PhobosRadio_CavityCombinerFit", mast.CavityCombiner, MastFittings.CostText(Rules.cavityCombinerCosts));
        Add("PhobosRadioSteps_MailboxFit", mast.Mailbox, Mailboxes.CostText, Mailboxes.Awaits);
        return options;

        void Add(string label, bool has, string cost, ResearchProjectDef? awaits = null) =>
            options.Add(Option(label, has, "PhobosRadio_MastFittingTakes".Translate(label.Translate().Named("FITTING"), cost.Named("COST")).Resolve()
                + (awaits == null ? "" : " (" + "PhobosRadarSite_Research".Translate(awaits.LabelCap.Named("PROJECT")).Resolve() + ")")));

        FloatMenuOption Option(string label, bool has, string takes) => has
            ? new FloatMenuOption("PhobosRadio_MastFittingHas".Translate(label.Translate().Named("FITTING")).Resolve(), null)
            : new FloatMenuOption(takes, here == null ? null : () => CameraJumper.TryJumpAndSelect(here));
    }
}
