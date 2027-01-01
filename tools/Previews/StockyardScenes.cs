using System.Collections.Generic;
using Phobos.Framework.Kit;
using Phobos.Framework.Plants;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>The stockyard's Heap tab (Framework 0.1031.0). Every figure is made up; a preview has no goods' own pictures.</summary>
public sealed class StockyardScenes : IScenes
{
    static readonly Vector2 Size = new(HeapPane.Width, 480f);
    static readonly ThingDef Granite = Good("granite chunk"), Slate = Good("slate chunk"), Ore = Good("borate ore"), Coal = Good("brown coal"), Limestone = Good("limestone chunk"), Marble = Good("marble chunk");

    public void Add(SceneList scenes)
    {
        scenes.Part("stockyard-empty", "A stockyard with nothing on it, and no stone ticked", Size, rect => Draw(rect, 0, new BayFace?[4], refusal: "PhobosYard_BringNoneTicked".Translate()));
        scenes.Part("stockyard-four", "Four goods, and brown coal that has no bay", Size, rect => Draw(rect, 74.3,
            new[] { Taken(Granite, 38.4, 1536, 2), Taken(Slate, 12.1, 484, 4), Taken(Ore, 21.6, 1440, 1), Taken(Good("coal briquettes"), 2.2, 2200, 0) },
            noBay: "PhobosYard_NoBay".Translate("brown coal".Named("GOOD")).Resolve()));
        scenes.Part("stockyard-warm", "One coal warm inside, and another that smoulders", Size, rect => Draw(rect, 62.5, new[]
        {
            Taken(Coal, 40, 40000, 2) with { State = "PhobosYard_WarmLine".Translate("brown coal".Named("GOOD"), "14".Named("DAYS")).Resolve(), StateColour = KitColours.Caution },
            Taken(Good("another coal"), 22.5, 22500, 2) with { State = "PhobosYard_SmoulderLine".Translate("another coal".Named("GOOD")).Resolve(), StateColour = KitColours.Bad },
            Taken(Granite, 0, 0, 2), null,
        }));
        scenes.Part("stockyard-emptied", "Being emptied, with a good that no loaded mod knows", Size, rect => Draw(rect, 98.7, new[]
        {
            Taken(Granite, 98.7, 3948, 2) with { State = "PhobosYard_StatePutOut".Translate().Resolve(), NotNow = "PhobosYard_ReadyNotNow".Translate().Resolve() },
            new BayFace(null, "SomeMod_VeryLongNamedOre", 0, 1250, 2, "", KitColours.Quiet), null, null,
        }, emptying: true, refusal: "PhobosYard_BringNotNow".Translate()));
        scenes.Part("stockyard-shared", "Two stones in one bay beside a crusher, and coal a stacker turns", Size, rect => Draw(rect, 91.1, new[]
        {
            Shares(Limestone, 31.3, 1252, 2, Marble), Shares(Marble, 8.2, 328, 1, Limestone),
            Taken(Coal, 40, 40000, 2) with { State = "PhobosYard_WarmLineStacker".Translate("brown coal".Named("GOOD"), "14".Named("DAYS")).Resolve(), StateColour = KitColours.Caution },
            Taken(Ore, 11.6, 773, 1), null,
        }));
    }

    static ThingDef Good(string label) => new() { defName = label.Replace(' ', '_'), label = label };

    static BayFace Taken(ThingDef good, double tonnes, int pieces, int ready) => new(good, good.label, tonnes, pieces, ready, "PhobosYard_StateTaken".Translate().Resolve(), KitColours.Quiet);

    static BayFace Shares(ThingDef good, double tonnes, int pieces, int ready, ThingDef other) => Taken(good, tonnes, pieces, ready) with { State = "PhobosYard_StateShares".Translate(other.label.Named("GOOD")).Resolve() };

    static void Draw(Rect rect, double tonnes, IReadOnlyList<BayFace?> bays, bool emptying = false, string? noBay = null, string? refusal = null)
    {
        var face = new HeapFace(tonnes, 100, bays, emptying, noBay, refusal);
        rect = rect.ContractedBy(KitTab.Margin);
        rect.height = HeapPane.Height(face, rect.width);
        HeapPane.Draw(rect, face, (_, _) => { }, _ => { }, () => { }, _ => { });
    }
}
