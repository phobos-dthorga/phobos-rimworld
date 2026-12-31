using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.WorldMap;
using Phobos.Radio.Recon;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>Recon satellites as a way of surveying an area (Radio 0.633.0; PR11).</summary>
[StaticConstructorOnStartup]
sealed class SatelliteSurveyors : ISurveyParties
{
    static SatelliteSurveyors() => AreaSurveys.Register(new SatelliteSurveyors());

    public string Title => "PhobosRadioRecon_RegionWay".Translate();
    public string Tip => "PhobosRadioRecon_RegionWayTip".Translate();
    public int Order => 20;

    static WorldObjectComp_ReconCamera? By(int id) => ReconPictures.Cameras().FirstOrDefault(camera => camera.Satellite.ID == id);

    public IEnumerable<SurveyParty> For(SurveyArea? area)
    {
        foreach (WorldObjectComp_ReconCamera camera in ReconPictures.Cameras())
        {
            WorldObject_PhobosSatellite satellite = camera.Satellite;
            yield return new SurveyParty(satellite.ID, satellite.LabelCap, satellite.MapIcon, Color.white, camera.RegionSays(area), camera.Region != null ? null : camera.RegionRefusal(area),
                camera.Region != null, new GlobalTargetInfo(satellite));
        }
    }

    public void Send(int id, SurveyArea area) => By(id)?.AskRegion(area);

    public void CallOff(int id) => By(id)?.ForgetRegion();
}
