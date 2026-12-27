using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Initiatives;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Places;

/// <summary>
/// What is said of a place (D'thorga Industry 0.4.0): its name after its town and its ground ("Bonna's steel mine"), the lines its mark and the Ledger's
/// Industry page show, and the news of one making way for a better. Words only: nothing here changes a place.
/// </summary>
static class PlaceWords
{
    static string KindLabel(string defName) => PhobosPlaceKindDef.Of(defName)?.label ?? defName;

    /// <summary>What a place is, without its town: "steel mine", "granite mine", "mill", "abandoned steel mine".</summary>
    public static string What(IndustryPlace place)
    {
        string kind = KindLabel(place.Abandoned && place.was.Length > 0 ? place.was : place.kind);
        string what = place.digs.Length > 0 && DefDatabase<ThingDef>.GetNamedSilentFail(place.digs) is { } dug
            ? "PhobosIndustry_PlaceDigs".Translate(dug.label.Named("WHAT"), kind.Named("KIND")).Resolve() : kind;
        return place.Abandoned && place.was.Length > 0 ? "PhobosIndustry_PlaceAbandoned".Translate(what.Named("PLACE")).Resolve() : what;
    }

    /// <summary>A place's own name: its town's, and what it is. One nobody works has no town's name.</summary>
    public static string Name(IndustryPlace place) => !place.Abandoned && GameComponent_PhobosIndustryPlaces.TownOf(place) is { } town
        ? "PhobosIndustry_PlaceName".Translate(town.Label.Named("TOWN"), What(place).Named("PLACE")).Resolve() : What(place).CapitalizeFirst();

    static string? StageLabel(IndustryPlace place) => place.Kind?.stages.Find(stage => stage.key == place.stage)?.label;

    /// <summary>How a place does now, as a sentence: left, at a stage of its opening, shut, or at work and for what.</summary>
    public static string Doing(IndustryPlace place)
    {
        if (place.Abandoned)
            return place.why.Length == 0 ? "PhobosIndustry_PlaceLeft".Translate().Resolve() : "PhobosIndustry_PlaceLeftWhy".Translate(
                (Find.TickManager.TicksGame - place.left).ToStringTicksToPeriod(allowSeconds: false).Named("AGO"), place.why.Named("REASON")).Resolve();
        if (place.stage.Length > 0) return "PhobosIndustry_PlaceStage".Translate((StageLabel(place) ?? place.stage).Named("STAGE")).Resolve();
        if (!Territory.On) return "PhobosIndustry_PlaceShut".Translate().Resolve();
        if (place.Shut) return Shut(place);
        return "PhobosIndustry_PlaceAtWork".Translate(Goods(place.family)).Resolve();
    }

    static NamedArgument Goods(string family) => (DefDatabase<PhobosGoodsFamilyDef>.GetNamedSilentFail(family)?.label ?? family).Named("GOODS");

    static string Shut(IndustryPlace place) => place.shut switch
    {
        nameof(PlaceLand.Held) => "PhobosIndustry_PlaceShutHeld".Translate().Resolve(),
        nameof(PlaceLand.Colonys) => "PhobosIndustry_PlaceShutYours".Translate().Resolve(),
        _ => "PhobosIndustry_PlaceShutNobodys".Translate().Resolve(),
    };

    // ---- Running down (0.7.0) ----

    /// <summary>How long a place's ground still lasts, at a quadrum's work each quadrum, in the game's words for a time.</summary>
    static NamedArgument Lasts(IndustryPlace place) =>
        ((place.deposit - place.worked) * GenDate.TicksPerQuadrum).ToStringTicksToPeriod(allowSeconds: false).Named("TIME");

    /// <summary>That its ground is nearly worked out, in its last year; empty before that, and for a town the colony has not heard from.</summary>
    static string Ending(IndustryPlace place) => !place.Abandoned && place.stage.Length == 0 && IndustryPlaceRule.Warns(place.deposit, place.worked, PhobosPlaceKindDef.F)
        && GameComponent_PhobosIndustryPlaces.TownOf(place) is { } town && LivingEconomy.Known(town) ? "PhobosIndustry_PlaceEnding".Translate(Lasts(place)).Resolve() : "";

    /// <summary>A place begins its last year (the owner, IN29: warned a year ahead): told once in the radio log, for a town the colony has heard from.</summary>
    public static void RunsDown(IndustryPlace place)
    {
        if (GameComponent_PhobosIndustryPlaces.TownOf(place) is not { } town) return;
        string sentence = "PhobosIndustry_NewsEnding".Translate(town.LabelCap.Named("TOWN"), What(place).Named("PLACE"), Lasts(place)).Resolve();
        bool told = LivingEconomy.Counts(town) && LivingEconomy.Known(town);
        if (told) RadioLog.Add(RadioLogKind.World, sentence);
        if (Seen.Wants("industry.place-run-down", null, "warned"))
            Seen.Note("industry.place-run-down", null, sentence, "warned", new[]
            {
                new KeyValuePair<string, double>("told", told ? 1 : 0), new KeyValuePair<string, double>("quadrums", place.deposit - place.worked),
            });
    }

    /// <summary>A place's people leave it, told with why in the radio log and the colony's paper, as a hall that closes is; a fallen town's goes without a word.</summary>
    public static void Left(IndustryPlace place, string why, string how)
    {
        Settlement? town = GameComponent_PhobosIndustryPlaces.TownOf(place);
        string sentence = town == null ? Name(place) + ": " + why
            : "PhobosIndustry_NewsClosed".Translate(town.LabelCap.Named("TOWN"), What(place).Named("HALL"), why.Named("REASON")).Resolve();
        bool told = town != null && TownWorksNews.Tell(town, GazetteKind.HallClosed, sentence, Math.Max(0f, place.gave));
        if (Seen.Wants("industry.place-run-down", null, how))
            Seen.Note("industry.place-run-down", null, sentence, how, new[] { new KeyValuePair<string, double>("told", told ? 1 : 0) });
    }

    // ---- Why a town opens one, or does not (0.5.0) ----

    /// <summary>What the ground holds, as the first half of a reason: after its leading yield, so it says "its hills hold ore" and never a figure.</summary>
    static string Holds(PhobosPlaceKindDef kind, string family, IReadOnlyDictionary<string, double>? yields)
    {
        PlaceWant? want = kind.Figures.Wants.FirstOrDefault(each => each.Family == family);
        return (want == null || yields == null ? null : IndustryPlaceRule.Leading(want, yields)) switch
        {
            GroundSheetRule.OreYield => "PhobosIndustry_GroundOre".Translate().Resolve(),
            GroundSheetRule.StoneYield => "PhobosIndustry_GroundStone".Translate().Resolve(),
            "Obsidian" => "PhobosIndustry_GroundObsidian".Translate().Resolve(),
            GroundSheetRule.FieldsYield => "PhobosIndustry_GroundFields".Translate().Resolve(),
            "Fertile soil" => "PhobosIndustry_GroundSoil".Translate().Resolve(),
            "Irrigation" => "PhobosIndustry_GroundIrrigation".Translate().Resolve(),
            IndustryPlaceRule.GrasslandYield => "PhobosIndustry_GroundGrassland".Translate().Resolve(),
            IndustryPlaceRule.ForestYield => "PhobosIndustry_GroundForest".Translate().Resolve(),
            GroundSheetRule.WaterPowerYield => "PhobosIndustry_GroundWaterPower".Translate().Resolve(),
            IndustryPlaceRule.SalvageYield => "PhobosIndustry_GroundSalvage".Translate().Resolve(),
            _ => "PhobosIndustry_GroundOther".Translate().Resolve(),
        };
    }

    /// <summary>Why a town opens a place: what its ground holds, who wants more of it, and the player's gifts where they paid for part.</summary>
    public static string Why(Settlement town, PhobosPlaceKindDef kind, PlaceAnswer answer, int cost) => Halls.TownWorkWords.Both(
        GameComponent_PhobosIndustryPlaces.Current?.TakesOver(kind, town, new PlanetTile(answer.Site.Tile, Find.WorldGrid.Surface)) is { } left
            ? "PhobosIndustry_GroundLeft".Translate(Find.ActiveLanguageWorker.WithIndefiniteArticle(What(left)).Named("PLACE")).Resolve()
            : Holds(kind, answer.Site.Family, PlaceGround.Of(new PlanetTile(answer.Site.Tile, Find.WorldGrid.Surface))), answer.Site.Family, answer.Lack.Buyer) + Halls.TownWorkWords.Gift(town, cost);

    /// <summary>What a town would open and why it does not; only what it would open where the silver alone is missing. Follows "It", with no full stop.</summary>
    public static string WhyNot(PhobosPlaceKindDef kind, PlaceAnswer answer)
    {
        NamedArgument place = Find.ActiveLanguageWorker.WithIndefiniteArticle(kind.label).Named("PLACE");
        return answer.Site.Why switch
        {
            PlaceSiting.NotKnownYet => "PhobosIndustry_WouldOpenLooking".Translate(place).Resolve(),
            PlaceSiting.AllTaken => "PhobosIndustry_WouldOpenTaken".Translate(place).Resolve(),
            PlaceSiting.NoGround => "PhobosIndustry_WouldOpenNoGround".Translate(place).Resolve(),
            PlaceSiting.Found when answer.Refusal is PlaceRefusal.NotBetter or PlaceRefusal.ClosedEnough or PlaceRefusal.CapNone => "PhobosIndustry_WouldOpenFull".Translate(place).Resolve(),
            PlaceSiting.Found when answer.Refusal == PlaceRefusal.None => "PhobosIndustry_WouldOpen".Translate(place).Resolve(),
            _ => "",
        };
    }

    // ---- The news (IN5, IN46) ----

    /// <summary>A town's place is open: told in the radio log and the colony's paper with its reason, as a hall is.</summary>
    public static void Opened(Settlement town, IndustryPlace place)
    {
        string sentence = "PhobosIndustry_NewsOpened".Translate(town.LabelCap.Named("TOWN"), Find.ActiveLanguageWorker.WithIndefiniteArticle(What(place)).Named("HALL"),
            place.why.Named("REASON")).Resolve();
        double worth = place.Kind is { } kind && WorldIndustry.Settled()?.Sums.TryGetValue(LivingEconomy.KeyOf(town), out IndustryTownSums? sums) == true
            ? IndustryPlaceRule.Gives(kind.Figures, place.ground, sums.Output, 1.0, 1.0) : 0.0;
        bool told = TownWorksNews.Tell(town, GazetteKind.HallOpened, sentence, worth);
        if (Seen.Wants("industry.place-opened"))
            Seen.Note("industry.place-opened", null, sentence, null, new[] { new KeyValuePair<string, double>("told", told ? 1 : 0) });
    }

    /// <summary>
    /// What became of a place when its land moved (the owner, card wi4-land-lost), told once in the radio log for a town the colony has heard from. Land that
    /// goes to nobody, or comes back from nobody, is not told: the edges of the land move with a town's people, so it would be told often and mean little.
    /// </summary>
    /// <param name="how">Which of its cases it is; empty for one that is only noted, not told.</param>
    public static void LandMoved(IndustryPlace place, Settlement? from, Settlement? to, PlaceLand land, string how)
    {
        NamedArgument what = What(place).Named("PLACE");
        static bool Heard(Settlement? town) => town != null && LivingEconomy.Counts(town) && LivingEconomy.Known(town);
        string sentence = how switch
        {
            "passed" when from != null && Heard(from) => "PhobosIndustry_PlacePassed".Translate(to!.Label.Named("TOWN"), what, from.Label.Named("BEFORE")).Resolve(),
            "passed" => "PhobosIndustry_PlacePassedOn".Translate(to!.Label.Named("TOWN"), what).Resolve(),
            "open again" when from != null => "PhobosIndustry_PlaceOpenAgain".Translate(from.Label.Named("TOWN"), what).Resolve(),
            "shut" when from != null && land == PlaceLand.Held => "PhobosIndustry_PlaceHeldNews".Translate(from.Label.Named("TOWN"), what).Resolve(),
            "shut" when from != null => "PhobosIndustry_PlaceYoursNews".Translate(from.Label.Named("TOWN"), what).Resolve(),
            "dropped" when from != null => "PhobosIndustry_PlaceDroppedNews".Translate(from.Label.Named("TOWN"), what).Resolve(),
            _ => "",
        };
        bool told = sentence.Length > 0 && (Heard(from) || Heard(to));
        if (told) RadioLog.Add(RadioLogKind.World, sentence);
        string variant = land.ToString();
        if (Seen.Wants("industry.place-land-moved", null, variant))
            Seen.Note("industry.place-land-moved", null, sentence.Length > 0 ? sentence : Name(place), variant, new[] { new KeyValuePair<string, double>("told", told ? 1 : 0) });
    }

    /// <summary>A place gives less than this share of what it could when its town is said to have little to spare [A].</summary>
    const float LittleShare = 0.9f;

    /// <summary>
    /// What it gave its town last quadrum, in goods' worth, and whether its town had too little to spare for more (0.6.0); empty before its first quadrum at
    /// work, and for a town the colony has not heard from.
    /// </summary>
    public static string Gave(IndustryPlace place)
    {
        if (!place.AtWork || place.could <= 0f || GameComponent_PhobosIndustryPlaces.TownOf(place) is not { } town || !LivingEconomy.Known(town)) return "";
        NamedArgument silver = place.gave.ToStringMoney("F0").Named("SILVER"), most = place.could.ToStringMoney("F0").Named("MOST");
        if (place.gave < 0.5f) return "PhobosIndustry_PlaceGaveNothing".Translate(most).Resolve();
        return (place.gave < place.could * LittleShare ? "PhobosIndustry_PlaceGaveLittle".Translate(silver, Goods(place.family), most)
            : "PhobosIndustry_PlaceGave".Translate(silver, Goods(place.family))).Resolve();
    }

    /// <summary>What a place sells, in words: the goods it digs or its kind names, else its family's.</summary>
    public static string SellsWords(IndustryPlace place) => PlaceTrade.Named(place) is { Count: > 0 } named
        ? named.Select(static good => good.label).ToCommaList(useAnd: true) : DefDatabase<PhobosGoodsFamilyDef>.GetNamedSilentFail(place.family)?.label ?? place.family;

    /// <summary>What a caravan could do at it, where it could do anything: buy what it sells, or strip what is left.</summary>
    static string Offers(IndustryPlace place) => place.Abandoned
        ? place.stripped ? "PhobosIndustry_PlaceStripped".Translate().Resolve() : PlaceTrade.AnythingLeft(place) ? "PhobosIndustry_PlaceStrips".Translate().Resolve() : ""
        : PlaceTrade.State(place) == null ? "PhobosIndustry_PlaceSells".Translate(SellsWords(place).Named("GOODS")).Resolve() : "";

    /// <summary>The lines its mark shows: how it does, what it gave, and why it was opened.</summary>
    public static IEnumerable<string> Lines(IndustryPlace place)
    {
        yield return Doing(place);
        if (Gave(place) is { Length: > 0 } gave) yield return gave;
        if (Ending(place) is { Length: > 0 } ending) yield return ending;
        if (SurveyWords.Place(place) is { Length: > 0 } surveyed) yield return surveyed;
        if (place.why.Length > 0 && !place.Abandoned) yield return "PhobosIndustry_PlaceWhy".Translate(place.why.Named("REASON")).Resolve();
        if (Offers(place) is { Length: > 0 } offers) yield return offers;
    }

    /// <summary>The Ledger's Industry page: a town's places, each with how it does and why it was opened.</summary>
    public static void PageLines(Settlement town, List<string> lines)
    {
        foreach (IndustryPlace place in GameComponent_PhobosIndustryPlaces.Current?.Of(town.ID) ?? new List<IndustryPlace>())
        {
            // One its people left is told below, with why, as the last place it lost.
            if (place.Abandoned) continue;
            lines.Add("PhobosIndustry_PagePlace".Translate(What(place).CapitalizeFirst().Named("PLACE"), Doing(place).Named("DOING")).Resolve());
            if (Gave(place) is { Length: > 0 } gave) lines.Add(gave);
            if (Ending(place) is { Length: > 0 } ending) lines.Add(ending);
            if (place.why.Length > 0 && !place.Abandoned) lines.Add("PhobosIndustry_PageWhy".Translate(place.why.Named("REASON")).Resolve());
        }
        if (GameComponent_PhobosIndustryPlaces.Current?.LastClosed(town.ID) is not { } gone) return;
        lines.Add("PhobosIndustry_PagePlaceGone".Translate(gone.what.Named("PLACE"),
            (Find.TickManager.TicksGame - gone.when).ToStringTicksToPeriod(allowSeconds: false).Named("AGO"), gone.why.Named("REASON")).Resolve());
        if (Seen.Wants("industry.place-closed-kept")) Seen.Note("industry.place-closed-kept", null, town.LabelCap + ": " + gone.what + ": " + gone.why);
    }

    /// <summary>
    /// A place closed for a better one (the owner, card wi4-cap-full): told once in the radio log where its town is one the colony has heard from. What is
    /// left of a place nobody works goes without a word.
    /// </summary>
    public static void MadeWay(IndustryPlace closed, IndustryPlace better, int cap)
    {
        Settlement? town = GameComponent_PhobosIndustryPlaces.TownOf(closed);
        bool told = false;
        string sentence = closed.Abandoned || town == null ? What(closed).CapitalizeFirst()
            : "PhobosIndustry_PlaceMadeWay".Translate(town.Label.Named("TOWN"), What(closed).Named("PLACE"), Name(better).Named("BETTER"), cap.Named("CAP")).Resolve();
        if (!closed.Abandoned && town != null && LivingEconomy.Counts(town) && LivingEconomy.Known(town))
        {
            RadioLog.Add(RadioLogKind.World, sentence);
            told = true;
        }
        if (Seen.Wants("industry.place-made-way", null, closed.Abandoned ? "abandoned" : "worked"))
            Seen.Note("industry.place-made-way", null, sentence, closed.Abandoned ? "abandoned" : "worked", new[]
            {
                new KeyValuePair<string, double>("told", told ? 1 : 0),
                new KeyValuePair<string, double>("cap", cap),
            });
    }
}

/// <summary>
/// The mark of a place on the world map (D'thorga Industry 0.4.0; piece 3 of docs/development/world-industry-slice-4.md): a mine, farm, mill or salvage
/// yard, with no map. It shows its place's name and lines and holds nothing itself: the place is kept by <see cref="GameComponent_PhobosIndustryPlaces"/>.
/// <b>Never saved</b>: its Def has <c>saved</c> false, the game leaves it out of the save, and the book makes it again after a load.
/// <para><b>A kind with no picture draws nothing</b>: a clear material and a clear icon, never another picture in its place. The mark can still be selected
/// on its tile.</para>
/// <para>Cost: nothing on the tick (it overrides none and has no comps). Drawn by the game with its other static world objects.</para>
/// </summary>
public class WorldObject_PhobosIndustryPlace : WorldObject
{
    // The place it marks, given by the book when it makes the mark. Not saved: the mark itself never is.
    IndustryPlace? place;
    // Its material, made on first use for its kind's picture. Not saved.
    Material? material;
    Texture2D? materialFor;

    public IndustryPlace? Place => place;

    internal void Bind(IndustryPlace marked) => place = marked;

    Texture2D? Picture => place?.Kind?.Picture;

    public override string Label => place != null ? PlaceWords.Name(place) : base.Label;

    public override Material Material
    {
        get
        {
            if (Picture is not { } picture) return BaseContent.ClearMat;
            if (material != null && materialFor == picture) return material;
            materialFor = picture;
            return material = MaterialPool.MatFrom(picture, ShaderDatabase.WorldOverlayTransparentLit, Color.white, WorldMaterials.WorldObjectRenderQueue);
        }
    }

    public override Texture2D ExpandingIcon => place?.Kind?.ExpandingPicture ?? BaseContent.ClearTex;

    public override Color ExpandingIconColor => Color.white;

    /// <summary>What a caravan standing here may do (0.10.0).</summary>
    public override IEnumerable<Gizmo> GetCaravanGizmos(Caravan caravan)
    {
        foreach (Gizmo each in base.GetCaravanGizmos(caravan)) yield return each;
        if (place == null || !caravan.IsPlayerControlled) yield break;
        foreach (Gizmo each in PlaceTrade.Buttons(place, caravan)) yield return each;
    }

    public override string GetInspectString()
    {
        var said = new List<string>();
        if (base.GetInspectString() is { Length: > 0 } text) said.Add(text);
        if (place != null)
        {
            said.AddRange(PlaceWords.Lines(place));
            if (Prefs.DevMode)
                said.Add("DEV: ground " + place.ground.ToString("0.00") + (place.deposit > 0 ? ", " + place.worked + " of " + place.deposit + " quadrums worked" : ", never runs out")
                    + (Picture == null ? "; its kind has no picture yet, so nothing is drawn" : ""));
        }
        return string.Join("\n", said);
    }
}
