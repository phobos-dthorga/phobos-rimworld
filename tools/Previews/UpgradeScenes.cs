using System.IO;
using System.Runtime.CompilerServices;
using Phobos.Framework.Upgrades;
using Phobos.ModKit.Preview;
using Phobos.ModKit.Preview.RimWorld;
using Verse;

namespace Phobos.Previews;

/// <summary>The Upgrades window of a building whose upgrades sit inside it: the radio base station, where an upgrade with a picture of its own stands among those with none.</summary>
public sealed class UpgradeScenes : IScenes
{
    public void Add(SceneList scenes)
    {
        string radio = Path.Combine(scenes.Root, "mods/PhobosRadioFramework/Common/Defs");
        DefFiles.Read(Path.Combine(radio, "ThingDefs/Stations.xml"), Path.Combine(radio, "Radio/RelayStations.xml"), Path.Combine(radio, "Radio/Upgrades.xml"));
        UpgradeQueueDefOf.PhobosUpgradeQueue_Open = (KeyBindingDef)RuntimeHelpers.GetUninitializedObject(typeof(KeyBindingDef));  // Not bound here: the button's tip says so.
        scenes.Window("upgrades-station", "A base station's upgrades", () => new Dialog_PhobosBuildingUpgrades(Station()));
        scenes.Window("upgrades-station-foot", "The same, scrolled on", () => new Dialog_PhobosBuildingUpgrades(Station())).Scroll("Cost", 420f);
    }

    static CompPhobosBuildingUpgrades Station() => RimWorldScenes.Stand("PhobosRadio_BaseStation").GetComp<CompPhobosBuildingUpgrades>();
}
