using System.Collections.Generic;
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
        if (place.Abandoned) return "PhobosIndustry_PlaceLeft".Translate().Resolve();
        if (place.stage.Length > 0) return "PhobosIndustry_PlaceStage".Translate((StageLabel(place) ?? place.stage).Named("STAGE")).Resolve();
        if (!Territory.On) return "PhobosIndustry_PlaceShut".Translate().Resolve();
        string family = DefDatabase<PhobosGoodsFamilyDef>.GetNamedSilentFail(place.family)?.label ?? place.family;
        return "PhobosIndustry_PlaceAtWork".Translate(family.Named("GOODS")).Resolve();
    }

    /// <summary>The lines its mark shows: how it does, and why it was opened.</summary>
    public static IEnumerable<string> Lines(IndustryPlace place)
    {
        yield return Doing(place);
        if (place.why.Length > 0 && !place.Abandoned) yield return "PhobosIndustry_PlaceWhy".Translate(place.why.Named("REASON")).Resolve();
    }

    /// <summary>The Ledger's Industry page: a town's places, each with how it does and why it was opened.</summary>
    public static void PageLines(Settlement town, List<string> lines)
    {
        foreach (IndustryPlace place in GameComponent_PhobosIndustryPlaces.Current?.Of(town.ID) ?? new List<IndustryPlace>())
        {
            lines.Add("PhobosIndustry_PagePlace".Translate(What(place).CapitalizeFirst().Named("PLACE"), Doing(place).Named("DOING")).Resolve());
            if (place.why.Length > 0 && !place.Abandoned) lines.Add("PhobosIndustry_PageWhy".Translate(place.why.Named("REASON")).Resolve());
        }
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
