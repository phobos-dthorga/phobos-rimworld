using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>How much of a part's life the hours on a sold aircraft have used.</summary>
public class SoldWear
{
    [NoTranslate] public string role = "";
    /// <summary>Hours from new to worn right out.</summary>
    public float lifeHours = 1000f;
}

/// <summary>
/// An aircraft that is sold whole and flown in by its seller (D'thorga Framework; docs/development/vehicle-f35b.md, JK19 and JK23): who sells it, for how
/// much of its value, how used it comes and how long it takes. Data alone: any aircraft on our flight may have one, another author's too.
/// </summary>
public class PhobosAircraftSaleDef : Def
{
    public VehicleDef aircraft = null!;
    /// <summary>Researches that must be finished before anybody sells it to you: whoever cannot keep it is not sold it.</summary>
    public List<ResearchProjectDef> research = new();

    /// <summary>Offered only while dev mode is on: a sale to be tried out before it is anybody's to use.</summary>
    public bool devOnly;

    // A close ally.
    public bool soldByAllies = true;
    public TechLevel allyTechLevel = TechLevel.Spacer;
    /// <summary>The goodwill that counts as close without an alliance (75: the figure our wars and treaties use).</summary>
    public int allyGoodwill = 75;
    public float allyPriceFactor = 1f;
    public FloatRange allyHours = new(5f, 40f);

    // An arms dealer: a trader whose stock takes this trade tag, while it trades with the colony.
    [NoTranslate] public string dealerTag = "DThorga_Munitions";
    public float dealerPriceFactor = 1.5f;
    public FloatRange dealerHours = new(150f, 600f);

    /// <summary>What is paid when it is ordered, of the price; the rest as it arrives.</summary>
    public float depositShare = 0.5f;
    /// <summary>Days until it comes, and how many more its seller waits for a clear landing place and the rest of the silver.</summary>
    public FloatRange deliveryDays = new(3f, 6f);
    public float waitDays = 15f;
    /// <summary>The fuel it lands with, of a full tank: light enough to come straight down.</summary>
    public float fuelShare = 0.4f;
    /// <summary>What the hours on it have worn.</summary>
    public List<SoldWear> wear = new();

    /// <summary>What it comes with, fitted (Framework 0.942.0; JK15), beside what every new one leaves the factory with; one built here has to be given them.</summary>
    public List<PhobosVehicleFittingDef> fittings = new();

    /// <summary>Whether the colony may buy one: its researches done.</summary>
    public bool Known => (!devOnly || Prefs.DevMode) && aircraft != null && research.All(static r => r == null || r.IsFinished);

    public CompProperties_PhobosFlight? Flight => aircraft?.comps?.OfType<CompProperties_PhobosFlight>().FirstOrDefault();

    public override IEnumerable<string> ConfigErrors()
    {
        foreach (string error in base.ConfigErrors()) yield return error;
        if (aircraft == null) yield return "names no aircraft";
        else if (Flight == null) yield return "its aircraft does not fly on our flight, so nobody could fly it in";
        if (depositShare is < 0f or > 1f) yield return "depositShare must be 0 to 1";
        if (allyPriceFactor <= 0f || dealerPriceFactor <= 0f) yield return "a price factor must be above 0";
        if (fuelShare is <= 0f or > 1f) yield return "fuelShare must be above 0, up to 1";
        if (!soldByAllies && dealerTag.NullOrEmpty()) yield return "nobody sells it: neither an ally nor a dealer";
        foreach (SoldWear each in wear) if (each.role.NullOrEmpty() || each.lifeHours <= 0f) yield return "each wear needs a role and lifeHours above 0";
    }
}
