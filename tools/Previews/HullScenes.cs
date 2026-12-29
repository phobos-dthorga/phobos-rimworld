using System.Collections.Generic;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using Phobos.VehicleSystems;
using UnityEngine;
using Verse;

namespace Phobos.Previews;

/// <summary>Sections of a hull's window, by themselves: the window needs Vehicle Framework, which is not here. The factions and their days are made up; the words are the mods' own.</summary>
public sealed class HullScenes : IScenes
{
    const float Edge = 14f, Width = 276f;

    public void Add(SceneList scenes)
    {
        Section(scenes, "hull-known", "Whom the colony can tell knows of her", 190f, Known(
            ("Rattlesnake Hollow", "found by its sonar", "3 hours", new Color(.80f, .35f, .30f)),
            ("The Union of the Long Salt Flats", "seen by a visitor of theirs", "2.4 quadrums", new Color(.45f, .72f, .95f)),
            ("Harrow", "pictured by its satellite", "4.1 days", new Color(.55f, .80f, .50f))));
        Section(scenes, "hull-tubes", "Her tubes, one of them sealed", 190f, Tubes("Nuclear missile", "Cruise missile, 3 of them", "empty", "sealed shut", "being sealed by builders"));
        Section(scenes, "hull-known-nobody", "Nobody, as far as the colony can tell", 80f, Known());
    }

    static void Section(SceneList scenes, string id, string title, float height, HullWindowSection section) =>
        scenes.Part(id, title, new Vector2(Width + 2f * Edge, height), rect =>
        {
            float y = rect.y + Edge;
            section.Draw(ref y, rect.x + Edge, Width);
        });

    static HullWindowSection Tubes(params string[] holds)
    {
        var section = new HullWindowSection { Title = "PhobosSubmarines_TubesTitle".Translate().Resolve(), Lines = new List<HullWindowLine>() };
        for (int i = 0; i < holds.Length; i++) section.Lines.Add(new HullWindowLine("PhobosSubmarines_TubeLine".Translate((i + 1).Named("NUMBER"), holds[i].Named("HOLDS")).Resolve(), null, Do: static () => { }));
        return section;
    }

    static HullWindowSection Known(params (string Faction, string How, string Ago, Color Colour)[] who)
    {
        var section = new HullWindowSection
        {
            Title = "PhobosSubmarines_KnownTitle".Translate().Resolve(),
            Empty = "PhobosSubmarines_KnownNobody".Translate().Resolve(),
            Lines = new List<HullWindowLine>(),
        };
        foreach ((string faction, string how, string ago, Color colour) in who)
            section.Lines.Add(new HullWindowLine("PhobosSubmarines_KnownLine".Translate(faction.Named("FACTION"), how.Named("HOW"), ago.Named("AGO")).Resolve(), null, BaseContent.WhiteTex, colour));
        return section;
    }
}
