using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace Phobos.Framework.Rules.Tests;

public class PlantSceneTests
{
    const string Kiln = "PhobosPlant_LimeKiln";

    static PlantRun AtWork(double hours, bool lit = true)
    {
        PlantRun kiln = ShippedPlants.Make(Kiln);
        double air = PlantSpec.Kelvin(15);
        for (double done = 0; done < hours; done += 0.1)
        {
            kiln.VesselOf("stone").Moles[kiln.SubstanceOf("PhobosMatter_Limestone")] = 900;
            kiln.VesselOf("wood").Moles[kiln.SubstanceOf("PhobosMatter_Wood")] = 380;
            if (done == 0 && lit) kiln.Light();
            kiln.Advance(0.1, air, true);
            kiln.VesselOf("gas").Moles[kiln.SubstanceOf("PhobosMatter_CarbonDioxide")] = 0;
        }
        return kiln;
    }

    static PlantScene Scene(PlantRun run, string plant) => new(run, ShippedPlants.Views[plant], i => ShippedPlants.Colours[run.Spec.substances[i]]);

    public static TheoryData<string> Painted => new(ShippedPlants.Views.Keys.ToArray());

    [Theory]
    [MemberData(nameof(Painted))]
    public void Every_shipped_view_names_only_what_its_plant_has(string plant) => Assert.Empty(ShippedPlants.Views[plant].Problems(ShippedPlants.Plants[plant]));

    [Fact]
    public void A_cold_kiln_is_dark_and_still_and_a_lit_one_burns_and_glows()
    {
        PlantScene cold = Scene(AtWork(2, lit: false), Kiln);
        cold.Draw(0.1);
        Assert.DoesNotContain(cold.Behind, piece => piece.Picture is ScenePicture.Flame1 or ScenePicture.Flame2 or ScenePicture.GlowUp or ScenePicture.Puff);
        Assert.DoesNotContain(cold.Over, piece => piece.Picture == ScenePicture.Mark);
        List<ScenePiece> was = cold.Behind.ToList();
        cold.Draw(5);
        Assert.Equal(was, cold.Behind);

        PlantScene hot = Scene(AtWork(30), Kiln);
        hot.Draw(0.1);
        foreach (ScenePicture picture in new[] { ScenePicture.Flame1, ScenePicture.GlowUp, ScenePicture.Puff, ScenePicture.Log }) Assert.Contains(hot.Behind, piece => piece.Picture == picture);
        Assert.Contains(hot.Over, piece => piece.Picture == ScenePicture.Mark);
        // Lime lies at the foot of the shaft and limestone at its head: the lumps are whiter lower down.
        List<ScenePiece> lumps = hot.Behind.Where(piece => piece.Picture is >= ScenePicture.Lump1 and <= ScenePicture.Lump4 && piece.Y < 820).ToList();
        Assert.InRange(lumps.Count, 60, 200);
        // A picture is drawn each frame: it must stay a few hundred pieces.
        Assert.InRange(hot.Behind.Count + hot.Over.Count, 50, 450);
    }

    [Fact]
    public void No_time_passing_moves_nothing()
    {
        PlantScene scene = Scene(AtWork(30), Kiln);
        scene.Draw(1);
        List<ScenePiece> was = scene.Behind.Concat(scene.Over).ToList();
        scene.Draw(0);
        Assert.Equal(was, scene.Behind.Concat(scene.Over).ToList());
    }

    [Fact]
    public void Things_glow_redder_then_whiter_as_they_heat()
    {
        Assert.Equal(0, PlantScene.Glow(600));
        SceneColour red = PlantScene.HotColour(850), yellow = PlantScene.HotColour(1300);
        Assert.True(red.R > 0.5 && red.G < 0.35);
        Assert.True(yellow.G > red.G && yellow.R >= red.R);
    }

    [Fact]
    public void A_porthole_shows_what_is_there_in_its_shares_and_flashes_only_when_something_reacts()
    {
        PlantRun kiln = AtWork(30);
        var shaft = new PortholeScene(kiln, kiln.Spec.Vessel("shaft"));
        shaft.Draw(1, 1.4);
        shaft.Draw(1, 1.4);
        Assert.Equal(0, shaft.Shown[kiln.SubstanceOf("PhobosMatter_Nitrogen")]);
        Assert.True(shaft.Shown[kiln.SubstanceOf("PhobosMatter_Quicklime")] > 5);
        Assert.Equal(46, shaft.Shown.Sum());
        // Burning lime takes heat in, so its flashes are blue.
        List<ScenePiece> rings = shaft.Pieces.Where(piece => piece.Picture == ScenePicture.Ring).ToList();
        Assert.NotEmpty(rings);
        Assert.All(rings, ring => Assert.True(ring.Colour.B > ring.Colour.R));
        Assert.All(shaft.Pieces, piece => Assert.True(piece.X is > -0.05 and < 1.05 && piece.Y is > -0.05 and < 1.05));
        var cold = new PortholeScene(AtWork(1, lit: false), kiln.Spec.Vessel("fire"));
        cold.Draw(2, 1.4);
        Assert.DoesNotContain(cold.Pieces, piece => piece.Picture == ScenePicture.Ring);
    }

    /// <summary>Writes the pieces of a working plant for scripts/art/draw_plant_view.py to draw, when it asks: what it shows is what the game draws.</summary>
    [Fact]
    public void The_pieces_can_be_written_out_to_be_drawn()
    {
        string? folder = Environment.GetEnvironmentVariable("PHOBOS_PLANT_VIEWS");
        if (string.IsNullOrEmpty(folder)) return;
        foreach ((string name, double hours, double lining) in new[] { ("cold", 2.0, 1.0), ("warming", 7.0, 1.0), ("working", 40.0, 1.0), ("worn", 40.0, 0.2) })
        {
            PlantRun kiln = AtWork(hours, name != "cold");
            kiln.SetHealth(kiln.Spec.Part("lining"), lining);
            PlantScene scene = Scene(kiln, Kiln);
            var porthole = new PortholeScene(kiln, kiln.Spec.Vessel("shaft"));
            for (int i = 0; i < 40; i++)
            {
                scene.Draw(0.05);
                porthole.Draw(0.05, 1.5);
            }
            var text = new StringBuilder();
            foreach ((string layer, List<ScenePiece> pieces) in new[] { ("behind", scene.Behind), ("over", scene.Over), ("porthole", porthole.Pieces) })
            {
                foreach (ScenePiece p in pieces)
                {
                    text.AppendLine(string.Join(' ', new object[] { layer, p.Picture, p.X, p.Y, p.W, p.H, p.Turn, p.Colour.R, p.Colour.G, p.Colour.B, p.Colour.A }
                        .Select(value => Convert.ToString(value, CultureInfo.InvariantCulture))));
                }
            }
            foreach (ViewTag tag in ShippedPlants.Views[Kiln].tags)
            {
                double value = tag.reading != "" ? PlantReading.Read(kiln, kiln.Spec.readings[kiln.Spec.Reading(tag.reading)]) : 100 * kiln.HealthOf(kiln.Spec.Part(tag.part));
                text.AppendLine(string.Create(CultureInfo.InvariantCulture, $"tag {(tag.reading != "" ? tag.reading : tag.part)} {tag.at.x} {tag.at.y} {value:F1}"));
            }
            File.WriteAllText(Path.Combine(folder, Kiln + "-" + name + ".txt"), text.ToString());
        }
    }
}
