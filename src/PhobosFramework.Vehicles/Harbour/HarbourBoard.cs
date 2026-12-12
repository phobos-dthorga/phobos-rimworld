using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Environment;
using Phobos.Framework.Rules;
using Phobos.Framework.Upgrades;
using Phobos.Framework.Vehicles.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>The harbour board's figures (working boats, WB32 and WB47; every one authored [A]).</summary>
public class CompProperties_PhobosHarbourBoard : CompProperties
{
    /// <summary>How far ahead the board as built reads the sea, in hours. An upgrade's "forecastHours" figure reads further.</summary>
    public int forecastHours = 12;
    /// <summary>How often within that it looks, in hours.</summary>
    public int stepHours = 3;
    /// <summary>What the powered screen draws while it is fitted, in watts.</summary>
    public float screenWatts = 60f;

    public CompProperties_PhobosHarbourBoard() => compClass = typeof(CompPhobosHarbourBoard);
}

/// <summary>
/// The harbour board (D'thorga Vehicles 0.152.0, Framework 0.580.0; docs/development/working-boats.md, WB32 and WB47): the sea outside now, the roughest hour
/// ahead, and how that stands against each of the colony's boats on this map. Its upgrades read further ahead and warn the whole map of a gale. It reads the sea
/// from <see cref="TileSea"/> once an hour and saves nothing.
/// </summary>
[StaticConstructorOnStartup]
public sealed class CompPhobosHarbourBoard : ThingComp
{
    /// <summary>The ability the signal mast and the screen give: the gale alert.</summary>
    public const string Warns = "PhobosHarbourWarns";
    /// <summary>The ability the screen gives: it reads further, and only while it has power.</summary>
    public const string Screen = "PhobosHarbourScreen";
    public const string ForecastFigure = "forecastHours";

    CompPhobosBuildingUpgrades? upgrades;
    CompPowerTrader? power;

    // Read once an hour: derived, never saved.
    SeaHour? now, worst;
    int readHour = -1;

    public CompProperties_PhobosHarbourBoard Props => (CompProperties_PhobosHarbourBoard)props;

    public static IReadOnlyList<CompPhobosHarbourBoard> On(Map map) => MapRegistry<CompPhobosHarbourBoard>.On(map);

    bool HasScreen => upgrades?.Grants(Screen) == true;

    /// <summary>Whether the screen is fitted and lit; without power it reads as the chalkboard it was.</summary>
    public bool ScreenLit => HasScreen && power is { PowerOn: true };

    /// <summary>Whether this board warns the map of a gale.</summary>
    public bool WarnsOfGales => upgrades?.Grants(Warns) == true && (!HasScreen || ScreenLit);

    /// <summary>How far ahead it reads now, in hours: the chalkboard's, a fitted upgrade's, or the chalkboard's again for an unlit screen.</summary>
    public int ForecastHours
    {
        get
        {
            if (upgrades == null || (HasScreen && !ScreenLit)) return Props.forecastHours;
            return (int)upgrades.Figure(ForecastFigure, Props.forecastHours);
        }
    }

    public override void PostSpawnSetup(bool respawningAfterLoad)
    {
        base.PostSpawnSetup(respawningAfterLoad);
        upgrades = parent.GetComp<CompPhobosBuildingUpgrades>();
        power = parent.GetComp<CompPowerTrader>();
        MapRegistry<CompPhobosHarbourBoard>.Add(parent.Map, this);
        SetDraw();
    }

    public override void PostDeSpawn(Map map, DestroyMode mode = DestroyMode.Vanish)
    {
        MapRegistry<CompPhobosHarbourBoard>.Remove(map, this);
        base.PostDeSpawn(map, mode);
    }

    public override void CompTickRare()
    {
        base.CompTickRare();
        SetDraw();
    }

    public override void ReceiveCompSignal(string signal)
    {
        base.ReceiveCompSignal(signal);
        if (signal == CompPhobosBuildingUpgrades.ChangedSignal)
        {
            readHour = -1;
            SetDraw();
        }
    }

    /// <summary>The screen draws power while it is fitted; the chalkboard and the mast draw none.</summary>
    void SetDraw()
    {
        if (power == null) return;
        power.PowerOutput = HasScreen ? -Props.screenWatts : 0f;
    }

    /// <summary>The sea now and the roughest hour ahead, read at most once an hour; null where no water lies beside the map.</summary>
    public (SeaHour now, SeaHour worst)? Read()
    {
        int hour = (int)TileSea.HourNow;
        int ahead = ForecastHours;
        if (hour != readHour)
        {
            now = TileSea.Now(parent.Map.Tile);
            worst = TileSea.WorstAhead(parent.Map.Tile, ahead, Props.stepHours);
            readHour = hour;
            if (now is { } seen && Seen.Wants("vehicles.harbour-board.read", parent, ahead.ToString()))
                Seen.Note("vehicles.harbour-board.read", parent, seen.Waves.ToString("0.0") + " m", ahead.ToString(),
                    values: new[] { new KeyValuePair<string, double>("waves", seen.Waves), new KeyValuePair<string, double>("hours", ahead) });
        }
        return now is { } n && worst is { } w ? (n, w) : null;
    }

    /// <summary>Whether a gale is due within the hours this board reads, for the alert.</summary>
    public bool GaleAhead(out SeaHour gale)
    {
        gale = default;
        if (!WarnsOfGales || Read() is not { } sea) return false;
        gale = sea.worst;
        return sea.worst.Force >= SeaRule.GaleForce;
    }

    /// <summary>Register a boat here (Framework 0.590.0; WB58): makes this colony the port of one of its boats on this map. Greyed with its reason away from a
    /// colony or with no boat here; a boat already registered here is greyed in the list.</summary>
    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer || !parent.Spawned) yield break;
        Map map = parent.Map;
        var register = new Command_Action
        {
            defaultLabel = "PhobosHarbour_Register".Translate(),
            defaultDesc = "PhobosHarbour_RegisterDesc".Translate(),
            icon = RegisterIcon,
            action = () => Find.WindowStack.Add(new FloatMenu(BoatRegistry.Ours(map).Select(boat =>
            {
                AcceptanceReport can = BoatRegistry.CanRegister(boat, map);
                string label = BoatRegistry.Called(boat);
                return can ? new FloatMenuOption(label, () => BoatRegistry.Register(boat, map.Parent))
                    : new FloatMenuOption(label + " (" + can.Reason + ")", null);
            }).ToList())),
        };
        AcceptanceReport here = BoatRegistry.CanRegisterAt(map);
        if (!here) register.Disable(here.Reason);
        yield return register;
        // The harbourmaster's ledger (Framework 0.592.0; WB59): the colony's harbour days, opened here.
        yield return new Command_Action
        {
            defaultLabel = "PhobosLedger_HarbourGizmo".Translate(),
            defaultDesc = "PhobosLedger_HarbourGizmoDesc".Translate(),
            icon = parent.def.uiIcon,
            action = () => Find.WindowStack.Add(new Window_PhobosHarbourLedger()),
        };
    }

    static readonly UnityEngine.Texture2D RegisterIcon = ContentFinder<UnityEngine.Texture2D>.Get("UI/Buttons/Rename");

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return "";
        if (Read() is not { } sea) return "PhobosHarbour_NoWater".Translate().Resolve();
        var text = new StringBuilder();
        text.Append(HarbourWords.SeaLine("PhobosHarbour_SeaNow", sea.now));
        text.Append('\n').Append(HarbourWords.AheadLine(sea.worst, ForecastHours));
        if (HasScreen && !ScreenLit) text.Append('\n').Append("PhobosHarbour_ScreenDark".Translate().Resolve());
        foreach (VehiclePawn boat in HarbourBoats.On(parent.Map))
        {
            text.Append('\n').Append(HarbourWords.BoatLine(boat, sea.worst));
        }
        return text.ToString();
    }
}

/// <summary>The colony's boats on a map, and what sea each was made for (WB2's reading; the slowing comes with sailing in a later slice).</summary>
public static class HarbourBoats
{
    public static IEnumerable<VehiclePawn> On(Map map) => MapVehicles.Players(map).Where(static v => v.VehicleDef.type == VehicleType.Sea);

    /// <summary>The highest waves she was made for, empty, in metres: from her length in cells, as her maker gives no category (<see cref="SeakeepingRule.ByLength"/>).</summary>
    public static double Limit(VehiclePawn boat)
    {
        IntVec2 size = boat.VehicleDef.size;
        return SeakeepingRule.Limit(SeakeepingRule.ByLength(System.Math.Max(size.x, size.z)));
    }
}

/// <summary>The board's words, shared by its inspect pane and the alert. Presentation only.</summary>
public static class HarbourWords
{
    public static string State(SeaState state) => ("PhobosHarbour_State_" + state).Translate().Resolve();

    public static string SeaLine(string key, SeaHour sea) => key.Translate(State(sea.State).Named("STATE"), sea.Waves.ToString("0.0").Named("WAVES"),
        sea.Force.Named("FORCE"), Compass(sea.Wind.From).Named("FROM")).Resolve();

    public static string AheadLine(SeaHour worst, int hours)
    {
        int inHours = System.Math.Max(0, (int)System.Math.Round(worst.Hour - TileSea.HourNow));
        return "PhobosHarbour_Ahead".Translate(hours.Named("HOURS"), State(worst.State).Named("STATE"), worst.Waves.ToString("0.0").Named("WAVES"),
            worst.Force.Named("FORCE"), inHours.Named("IN")).Resolve();
    }

    public static string BoatLine(VehiclePawn boat, SeaHour worst)
    {
        double limit = HarbourBoats.Limit(boat);
        SeaFit fit = SeakeepingRule.Fit(worst.Waves, limit);
        // Where she lies, moored or loose (D'thorga Vehicles 0.153.0, Framework 0.583.0; WB16).
        // Her name and port (Framework 0.590.0; WB58).
        return "PhobosHarbour_Boat".Translate(BoatRegistry.Called(boat).Named("BOAT"), limit.ToString("0.#").Named("LIMIT"),
            ("PhobosHarbour_Fit_" + fit).Translate().Named("FIT"), MooringWords.Where(boat).Named("WHERE")).Resolve();
    }

    /// <summary>Where the wind comes from, as one of the eight points of the compass.</summary>
    public static string Compass(double from) => ("PhobosHarbour_From_" + (int)System.Math.Round(((from % 360) + 360) % 360 / 45) % 8).Translate().Resolve();
}

/// <summary>
/// The gale alert (WB47): a board with a signal mast or a lit screen warns the whole map when a gale is due within the hours it reads. Presentation only: the sea
/// is the board's reading.
/// </summary>
public class Alert_PhobosGaleWarning : Phobos.Framework.Interface.Alert_PhobosNamed
{
    public Alert_PhobosGaleWarning() : base("PhobosHarbour_GaleAlert".Translate()) { }

    protected override TaggedString Intro => "PhobosHarbour_GaleIntro".Translate();

    protected override int RecheckTicks => GenTicks.TickRareInterval;

    protected override void Collect()
    {
        foreach (Map map in Find.Maps)
        {
            foreach (CompPhobosHarbourBoard board in CompPhobosHarbourBoard.On(map))
            {
                if (!board.GaleAhead(out SeaHour gale)) continue;
                if (Seen.Wants("vehicles.harbour-board.gale", board.parent)) Seen.Note("vehicles.harbour-board.gale", board.parent, gale.Force.ToString());
                string line = HarbourWords.AheadLine(gale, board.ForecastHours);
                // Framework 0.648.0: the coasters you know of out on these waters, by name, as a harbourmaster would call them.
                if (SeaCallers.KnownAtSeaNear(map) is { Count: > 0 } coasters)
                {
                    line += "\n" + "PhobosHarbour_GaleCoasters".Translate(coasters.Select(static ship => ship.ShipName).ToCommaList(useAnd: true).Named("SHIPS")).Resolve();
                    if (Seen.Wants("vehicles.harbour-board.gale", board.parent, "coasters"))
                        Seen.Note("vehicles.harbour-board.gale", board.parent, string.Join(", ", coasters.Select(static ship => ship.ShipName)), "coasters",
                            new[] { new KeyValuePair<string, double>("coasters", coasters.Count) });
                }
                Name(board.parent, line);
                break;
            }
        }
    }
}
