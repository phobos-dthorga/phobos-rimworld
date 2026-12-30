using System.Collections.Generic;
using Phobos.Framework.Plants;
using Phobos.Framework.Rules;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>A works' batch in its window (Framework 0.1022.0): the row of steps above the controls. The steps are the leaching tank's; where each stands is made up.</summary>
public sealed class PlantScenes : IScenes
{
    // As wide as the window's left side, and as wide as a narrow window leaves it.
    static readonly Vector2 Wide = new(860f, 60f), Narrow = new(560f, 60f);

    public void Add(SceneList scenes)
    {
        scenes.Part("plant-steps-running", "A batch at its second step", Wide, rect => Draw(rect, 2.62, null));
        scenes.Part("plant-steps-waiting", "A batch that waits in the middle", Wide, rect => Draw(rect, 2.31, "It waits for carbon dioxide."));
        scenes.Part("plant-steps-none", "No batch, and what the next one waits for", Wide, rect => Draw(rect, 0, "It waits for borate ore."));
        scenes.Part("plant-steps-idle", "No batch asked for", Narrow, rect => Draw(rect, 0, null));
        scenes.Part("plant-steps-last", "A batch at its last step, in a narrow window", Narrow, rect => Draw(rect, 5.4, null));
    }

    static void Draw(Rect rect, double at, string? waits) => PlantSteps.Draw(rect.ContractedBy(10f), Steps(), at, waits, 120f);

    static List<PlantStepSpec> Steps() => new() { Step("charge"), Step("leach"), Step("filter"), Step("let down"), Step("empty") };

    static PlantStepSpec Step(string label) => new() { key = label, label = label };
}
