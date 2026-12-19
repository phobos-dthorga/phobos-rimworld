using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Mail;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Physics;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// Everything the colony knows of a town, for its sheet (Radio 0.280.0; docs/development/radio-mail-answers.md, MA64): its kind and people, its land, its radios, how far along it
/// is saving for its next set, its fighters, where it stands with the colony (goodwill, favours owed, the tie), what it has and lacks by its last price list, and its years. Each
/// part is what its own card already says, gathered: nothing here is known that is not known elsewhere.
/// </summary>
public sealed record TownSheetFacts(
    string Name,
    string Kind,
    string Faction,
    string Land,
    IReadOnlyList<(PhobosTownRadioPartDef Part, TownRadioKnown Known)> Radios,
    string? SavingFor,
    int SavingAlong,
    double FighterShare,
    string FightersLine,
    int Goodwill,
    string Relation,
    int FavoursOwed,
    int TieStage,
    int TieStages,
    string TieLabel,
    string TieNext,
    IReadOnlyList<string> Has,
    IReadOnlyList<string> Lacks,
    long? PricesAt,
    bool PricesOld,
    string VehiclesLine = "");

/// <summary>
/// Reads a town's sheet (Radio 0.280.0, MA64). Presentation asks for it; it decides nothing.
/// <para>Cost: read when the sheet opens, and again only when the town's radios, the mail or the prices change; a look at the town's parts, its tie, its kept price list (at
/// most <see cref="MostHas"/> lines kept) and the rules' list of goods.</para>
/// </summary>
public static class TownSheet
{
    /// <summary>The steps of how far along a town's savings are, as its card says them in words (<see cref="TownSavings.AlongText"/>).</summary>
    public const int AlongSteps = 4;
    /// <summary>The most things listed as what it has.</summary>
    public const int MostHas = 6;

    public static TownSheetFacts Read(Settlement town)
    {
        TownKind? kind = TownKinds.Of(town);
        string kindText = kind == null ? "" : "PhobosRadioSheet_Kind".Translate(kind.Def.LabelCap.Named("KIND"), kind.People.Named("PEOPLE")).Resolve();
        Tile tile = Find.WorldGrid[town.Tile];
        var land = new List<string>();
        if (tile.PrimaryBiome is { } biome) land.Add(biome.LabelCap);
        land.Add(tile.hilliness.GetLabelCap());
        if (WorldPlaces.OnSurface(town.Tile) && Find.World.CoastDirectionAt(town.Tile).IsValid) land.Add("PhobosRadioSheet_Coast".Translate().Resolve());
        string landText = string.Join(", ", land) + (LandQuality.PaneLine(town) is { Length: > 0 } quality ? "\n" + quality : "");

        (PhobosTownRadioPartDef Next, double Saved)? along = TownSavings.Along(town);
        int alongStep = along is var (next, saved) ? Phobos.Radio.Physics.TownChangeRule.Along(saved, next.price) : 0;

        Faction faction = town.Faction;
        int stage = MailTies.Stage(town);
        PhobosMailTieStagesDef stages = PhobosMailTieStagesDef.Only;
        string tieNext = stage < stages.stages.Count ? "PhobosRadioTies_NextGives".Translate(stages.stages[stage].label.Named("STAGE"), stages.stages[stage].gives.Named("GIVES")).Resolve() : "";

        PriceSheet? prices = TownPrices.Sheets.FirstOrDefault(sheet => sheet.town == town);
        var has = new List<string>();
        var lacks = new List<string>();
        if (prices != null)
        {
            foreach (PriceLine line in prices.sells.Where(static line => line.thing != null).OrderByDescending(static line => line.price * line.count).Take(MostHas))
                has.Add("PhobosRadioSheet_HasLine".Translate(line.thing!.LabelCap.Named("THING"), line.count.Named("COUNT")).Resolve());
            RadioRulesDef rules = RadioRulesDef.Current;
            if (town.trader?.TraderKind is { } trader && rules.tradeNetGoods != null)
                foreach (ThingDef good in rules.tradeNetGoods)
                {
                    if (lacks.Count >= rules.tradeNetShort) break;
                    if (trader.WillTrade(good) && !prices.sells.Any(line => line.thing == good)) lacks.Add(good.LabelCap);
                }
        }

        return new TownSheetFacts(town.LabelCap, kindText, faction?.Name ?? "", landText, TownRadios.CardOf(town).Parts,
            along?.Next.SetLabel, alongStep, TownLosses.DefenderShare(town), TownLosses.PaneLine(town),
            faction?.PlayerGoodwill ?? 0, faction == null || faction.IsPlayer ? "" : faction.PlayerRelationKind.GetLabelCap(), faction == null ? 0 : RadioFavours.Owed(faction),
            stage, stages.stages.Count, stages.LabelOf(stage), tieNext, has, lacks,
            prices?.at, prices != null && TownPrices.AgeOf(prices) == PriceAge.Old, VehiclesLine(town, stage));
    }

    /// <summary>
    /// What the colony may expect of the town's vehicles under VehicleRaid Framework (Radio 0.332.0, VR11 in docs/development/vehicleraid-tie-in.md): nothing known
    /// until the town is known by letters; then about how many it keeps and how often; once familiar, of what kinds too. Empty without VehicleRaid, or when it keeps none.
    /// </summary>
    static string VehiclesLine(Settlement town, int tieStage)
    {
        if (TownVehicles.Guess(town) is not { } guess) return "";
        if (tieStage < 1) return "PhobosRadioSheet_VehiclesUnknown".Translate().Resolve();
        // Radio 0.524.0 (FA37): a town's pool is kept, so the card says what is at home of what it keeps, once the town is known by letters.
        string line = guess.Full >= 0
            ? "PhobosRadioSheet_VehiclesKept".Translate(guess.About.Named("HOME"), guess.Full.Named("FULL")).Resolve()
            : "PhobosRadioSheet_Vehicles".Translate(guess.About.Named("COUNT"), guess.Chance.ToStringPercent().Named("CHANCE")).Resolve();
        if (tieStage >= 2 && guess.Kinds.Count > 0) line += "\n" + "PhobosRadioSheet_VehicleKinds".Translate(string.Join(", ", guess.Kinds).Named("KINDS")).Resolve();
        return line;
    }

    /// <summary>What changes a sheet: the town's radios, the mail, or the prices.</summary>
    public static int VersionOf() => TownRadios.Version * 31 + PhobosMail.Version * 17 + TownPrices.Version;
}
