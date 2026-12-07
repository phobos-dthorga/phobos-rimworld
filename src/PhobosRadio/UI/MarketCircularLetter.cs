using Phobos.Radio.Services;

namespace Phobos.Radio.UI;

/// <summary>The market circular (Radio 0.315.0, MA51): it can be asked for again from the letter itself, as the other answers can.</summary>
public class RadioMailCircular : RadioMailAsked
{
    protected override SatelliteMailDef Asks => CircularDefOf.PhobosRadio_AskCircular;
}
