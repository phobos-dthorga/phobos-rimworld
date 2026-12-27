using System;
using System.Collections.Generic;

namespace Phobos.Framework.Vehicles.Rules;

/// <summary>One step of a turbine's rating ladder: a share of maximum-continuous output, a speed, a temperature limit, a time limit.</summary>
public sealed class TurbineRating
{
    public string Name = "";
    /// <summary>What the player reads for the rating; presentation only.</summary>
    public string Label = "";
    public double Share = 1;
    public double SpeedPercent = 100;
    public double TemperatureLimit = 775;
    /// <summary>How long the rating may be held, in minutes; 0 for no limit (maximum continuous).</summary>
    public double Minutes;
    /// <summary>For thrust engines: lift or thrust at this rating at sea level and 15 °C, in kN (0 when unknown).</summary>
    public double ThrustKn;
    /// <summary>Whether the rating needs water injection.</summary>
    public bool Wet;
    /// <summary>Whether the engine's control allows the rating only with another engine out (Framework 0.250.0; per-engine realism round two,
    /// the owner's card of 23 Nov 2026): the one-engine-out contingency ratings of twin-engined helicopters. A GE T700's control arms it when
    /// the other engine's torque falls to 51 % or below (TM 1-1520-238-10).</summary>
    public bool EngineOutOnly;
    /// <summary>Only flying forward, and only while the pilot or the flight opens it (Framework 0.918.0; docs/development/vehicle-f35b.md, JT4): an
    /// afterburner. A hover never counts it.</summary>
    public bool ForwardOnly;
    /// <summary>Only for a hover (JT4): a lift system's thrust, such as a lift fan and a turned nozzle together. Where an engine has one, its hover
    /// is judged by these ratings alone, and forward flight never reads them.</summary>
    public bool LiftOnly;
    /// <summary>How many times the fuel its share of the work would burn (JT10): 1 for an ordinary rating, about 2 for an afterburner, which
    /// makes half as much thrust again for about three times the fuel.</summary>
    public double FuelFactor = 1;
}

/// <summary>What the engine is asked to do now (Framework 0.918.0): push the aircraft forward, or hold it up.</summary>
public enum TurbineWork
{
    Forward,
    Lift,
}

/// <summary>A gas turbine's figures. Game-free; every default is authored unless the design names a source.</summary>
public sealed class TurbineSpec
{
    public double IdleSpeedPercent = 60;
    public double IdleTemperatureAboveAmbient = 363;
    public double DeratePerDegree = 0.007;
    public double StartSpeedPercent = 15;
    public List<TurbineRating> Ratings = new() { new TurbineRating { Name = "maxContinuous" } };
    /// <summary>
    /// What the rotor drive (the main transmission and rotor masts) accepts, as a share of all engines' combined maximum-continuous
    /// output, already scaled by the drive's condition; infinite when no drive limits it. Helicopters' transmissions are often rated
    /// below their engines' total, so the gearbox, not the engines, sets the limit.
    /// </summary>
    public double DriveLimitShare = double.PositiveInfinity;
    /// <summary>The engine's output against what its ratings' shares assume, 1 as designed: a re-engining gives more for the same demand, so
    /// it runs cooler and has more in reserve (aircraft service-life upgrades). The ratings' thrust is scaled by the same factor.</summary>
    public double OutputFactor = 1;

    /// <summary>Whether another engine is out now, so ratings kept for that are allowed (Framework 0.250.0); set by the caller before each
    /// evaluation, as <see cref="DriveLimitShare"/> is.</summary>
    public bool EngineOut;

    /// <summary>What the engine is asked to do now (Framework 0.918.0), so a lift system's rating is used only in a hover; set by the caller
    /// before each evaluation. An engine with no such rating reads the same either way.</summary>
    public TurbineWork Work;

    /// <summary>Whether the afterburner is open now (Framework 0.918.0); set by the caller before each evaluation.</summary>
    public bool AfterburnerOpen;

    /// <summary>What is left of the lift system, 0 to 1 (Framework 0.918.0): it takes from the lift ratings' thrust, and from nothing else.</summary>
    public double LiftCondition = 1;

    public TurbineRating Continuous => Ratings[0];

    /// <summary>Whether the engine has a lift system of its own: a rating used only in a hover.</summary>
    public bool HasLiftSystem => Has(r => r.LiftOnly);

    /// <summary>Whether the engine has an afterburner: a rating used only flying forward.</summary>
    public bool HasAfterburner => Has(r => r.ForwardOnly);

    bool Has(Predicate<TurbineRating> which)
    {
        for (int i = 0; i < Ratings.Count; i++) if (which(Ratings[i])) return true;
        return false;
    }

    /// <summary>Whether it lifts by thrust (JT1): any of its ratings gives thrust, rather than turning a rotor.</summary>
    public bool LiftsByThrust => Has(r => r.ThrustKn > 0);

    /// <summary>The highest share any rating reaches, whatever the engine is doing now: the end of the fuel line.</summary>
    public double TopShare
    {
        get
        {
            double most = Ratings[0].Share;
            for (int i = 1; i < Ratings.Count; i++) if (!Ratings[i].EngineOutOnly || EngineOut) most = Math.Max(most, Ratings[i].Share);
            return most;
        }
    }

    /// <summary>The most thrust it gives flying forward, kN: with the afterburner, or without.</summary>
    public double ForwardThrustKn(bool afterburner)
    {
        double most = 0;
        for (int i = 0; i < Ratings.Count; i++)
        {
            TurbineRating rating = Ratings[i];
            if (rating.LiftOnly || (rating.ForwardOnly && !afterburner) || (rating.EngineOutOnly && !EngineOut)) continue;
            most = Math.Max(most, rating.ThrustKn);
        }
        return most;
    }

    /// <summary>What the afterburner leaves of a runway roll (JT10): a roll is as long as the thrust is weak, so the thrust without it against
    /// the thrust with it. NaN with no afterburner, or no thrust figures.</summary>
    public double AfterburnerRollShare
    {
        get
        {
            double dry = ForwardThrustKn(false), wet = ForwardThrustKn(true);
            return !HasAfterburner || dry <= 0 || wet <= dry ? double.NaN : dry / wet;
        }
    }

    /// <summary>What a rating's fuel is multiplied by; 1 for a name it does not have.</summary>
    public double FuelFactorOf(string? name)
    {
        for (int i = 0; i < Ratings.Count; i++) if (Ratings[i].Name == name) return Math.Max(0, Ratings[i].FuelFactor);
        return 1;
    }

    /// <summary>The highest rating allowed now: the last one, unless it is kept for an engine out and none is.</summary>
    public TurbineRating Top
    {
        get
        {
            for (int i = Ratings.Count - 1; i > 0; i--)
            {
                if (Usable(Ratings[i])) return Ratings[i];
            }
            return Ratings[0];
        }
    }

    /// <summary>Whether a rating may be used now: one kept for an engine out only with one out, the afterburner only while it is open and flying
    /// forward, a lift system's only in a hover.</summary>
    public bool Usable(TurbineRating rating) =>
        (!rating.EngineOutOnly || EngineOut)
        && (!rating.ForwardOnly || (AfterburnerOpen && Work == TurbineWork.Forward))
        && (!rating.LiftOnly || Work == TurbineWork.Lift);

    /// <summary>Whether a rating counts toward a hover (JT4), whatever the engine is doing now: never the afterburner, and only the lift system's
    /// where there is one.</summary>
    public bool CountsForHover(TurbineRating rating) =>
        rating.ThrustKn > 0 && !rating.ForwardOnly && (!rating.EngineOutOnly || EngineOut) && (rating.LiftOnly || !HasLiftSystem);

    /// <summary>What a rating gives of its thrust now for the state of the lift system: all of it, but for a lift rating.</summary>
    public double LiftShare(TurbineRating rating) => rating.LiftOnly ? Math.Max(0, Math.Min(1, LiftCondition)) : 1;
}

/// <summary>What the turbine is doing now.</summary>
public struct TurbineState
{
    public double Demand;
    public double Available;
    public double SpeedPercent;
    public double Temperature;
    /// <summary>Degrees above the maximum-continuous limit (negative when inside it).</summary>
    public double OverContinuous;
    /// <summary>Degrees above the top rating's limit.</summary>
    public double OverTop;
    /// <summary>How far demand exceeds what the rotor drive accepts (demand ÷ limit − 1; negative inside it, −1 with no limit).</summary>
    public double OverTorque;
    public string Rating;
}

/// <summary>
/// Gas turbines worked out from demand, not simulated: available output after the ambient derate, hot-section condition and the
/// engines still working; spool speed from JSBSim's thrust-against-core-speed square law; turbine temperature on a line from idle to
/// each rating's limit; hover margins for jets (thrust against weight) and helicopters (momentum theory). Design:
/// docs/development/vehicle-turbine-design.md. Game-free.
/// </summary>
public static class TurbineModel
{
    public const double SeaLevelDensity = 1.225;

    /// <summary>The share of rated output left at an ambient temperature: 0.7% less per °C above 15 °C (authored, inside the 0.5 to 0.9%
    /// published for industrial machines). Since Framework 0.132.0 thin air takes its share too: <paramref name="pressureRatio"/> is the
    /// air's pressure against sea level (AirRule.PressureRatio), 1 at the sea, and output falls in step with it.</summary>
    public static double Derate(TurbineSpec spec, double ambient, double pressureRatio = 1) =>
        Math.Max(0.2, 1 - spec.DeratePerDegree * Math.Max(0, ambient - 15)) * Math.Min(1, Math.Max(0.05, pressureRatio));

    /// <summary>Air density at an ambient temperature, sea-level pressure (ideal gas).</summary>
    public static double Density(double ambient) => SeaLevelDensity * 288.15 / (273.15 + ambient);

    /// <summary>
    /// What a hot section's use leaves of the turbine's condition (moved here from the powertrain in Framework 0.382.0, unchanged): a tenth lost
    /// over its first life, then 15 % a life more, down to 60 %. <paramref name="life"/> is lives used, 1 a full overhaul interval. AUTHORED.
    /// </summary>
    public static double HotSectionCondition(double life) => life <= 1 ? 1 - 0.1 * life : Math.Max(0.6, 0.9 - 0.15 * (life - 1));

    /// <summary>
    /// One engine's turbine temperature as shown (Framework 0.382.0; docs/development/vehicle-schematic.md, F1). Engines sharing a load each
    /// give power in step with their output, so each works at the whole's demand against its own condition: a worn hot section runs hotter for
    /// the same share, and an engine out is at the outside air. The shown figure keeps the whole's (which cools slowly after a stop) and moves
    /// each engine's rise above the outside air by how its own model figure stands to the whole's. With the engines stopped every engine shows
    /// the whole's. <paramref name="shownAll"/> is the whole's shown figure, <paramref name="modelAll"/> and <paramref name="modelEngine"/> the
    /// model's figures for the whole and for the one engine. An approximation of torque-matched engines, labelled as such in the record.
    /// </summary>
    public static double EngineShownTemperature(double shownAll, double ambient, double modelAll, double modelEngine)
    {
        double rise = modelAll - ambient;
        if (rise < 1) return shownAll;
        return ambient + (shownAll - ambient) * Math.Max(0, modelEngine - ambient) / rise;
    }

    /// <summary>An engine below this share of its working order is out (Framework 0.106.0's rule, kept).</summary>
    public const double EngineOutBelow = 0.2;

    /// <summary>What a damaged engine still gives just above <see cref="EngineOutBelow"/>, as a share of a sound one's output (AUTHORED).</summary>
    public const double DamagedEngineFloor = 0.5;

    /// <summary>
    /// The share of its rated output one engine gives at a working order (Framework 0.247.0, per-engine realism; owner's card, 23 Nov 2026).
    /// Out below <see cref="EngineOutBelow"/>; above it, from <see cref="DamagedEngineFloor"/> rising in a line to all of it when sound. A shot-up
    /// turbine's torn blades and seals lose it compression, so it gives less before it stops (the shape and figures are AUTHORED).
    /// </summary>
    public static double EngineOutput(double workingOrder)
    {
        if (workingOrder <= EngineOutBelow) return 0;
        double t = Math.Min(1, (workingOrder - EngineOutBelow) / (1 - EngineOutBelow));
        return DamagedEngineFloor + (1 - DamagedEngineFloor) * t;
    }

    /// <summary>
    /// All the engines' output as a share of every engine sound: each by its working order when <paramref name="byHealth"/>, else each in or
    /// out as before Framework 0.247.0. 1 with no engines listed, so a vehicle without engine roles is unchanged.
    /// </summary>
    public static double OutputShare(IReadOnlyList<double> workingOrders, bool byHealth)
    {
        if (workingOrders.Count == 0) return 1;
        double sum = 0;
        foreach (double order in workingOrders) sum += byHealth ? EngineOutput(order) : order > EngineOutBelow ? 1 : 0;
        return sum / workingOrders.Count;
    }

    /// <summary>Works the turbine through at a demand (a share of maximum continuous).</summary>
    /// <param name="pressureRatio">The air's pressure against sea level (1 at the sea): thin air leaves less to give.</param>
    public static TurbineState Evaluate(TurbineSpec spec, double demand, double ambient, double condition, int working, int engines, bool running,
        double pressureRatio = 1) =>
        Evaluate(spec, demand, ambient, condition, (double)Math.Max(0, working) / Math.Max(1, engines), running, pressureRatio);

    /// <summary>Works the turbine through at a demand with the engines giving <paramref name="share"/> of their full output between them
    /// (Framework 0.247.0: a damaged engine gives part of its share).</summary>
    public static TurbineState Evaluate(TurbineSpec spec, double demand, double ambient, double condition, double share, bool running,
        double pressureRatio = 1)
    {
        var state = new TurbineState { Demand = demand, Rating = spec.Continuous.Name, OverTorque = running ? OverTorque(spec, demand) : -1 };
        if (!running || share <= 0)
        {
            state.Temperature = ambient;
            state.OverContinuous = ambient - spec.Continuous.TemperatureLimit;
            state.OverTop = ambient - spec.Top.TemperatureLimit;
            return state;
        }
        state.Available = Available(spec, ambient, condition, share, pressureRatio);
        double ratio = demand / Math.Max(0.01, state.Available);
        state.SpeedPercent = spec.IdleSpeedPercent + (100 - spec.IdleSpeedPercent) * Math.Sqrt(Math.Min(1.2, Math.Max(0, ratio)));
        double idleTemperature = ambient + spec.IdleTemperatureAboveAmbient;
        if (ratio <= 1)
        {
            state.Temperature = idleTemperature + (spec.Continuous.TemperatureLimit - idleTemperature) * Math.Max(0, ratio);
        }
        else
        {
            TurbineRating below = spec.Continuous;
            state.Temperature = spec.Top.TemperatureLimit + (ratio - spec.Top.Share) * 400;
            foreach (TurbineRating rating in spec.Ratings)
            {
                if (rating == spec.Continuous || !spec.Usable(rating)) continue;
                if (ratio <= rating.Share)
                {
                    double t = (ratio - below.Share) / Math.Max(0.001, rating.Share - below.Share);
                    state.Temperature = below.TemperatureLimit + (rating.TemperatureLimit - below.TemperatureLimit) * t;
                    state.Rating = rating.Name;
                    break;
                }
                below = rating;
                state.Rating = rating.Name;
            }
            state.SpeedPercent = Math.Min(spec.Top.SpeedPercent, state.SpeedPercent);
        }
        state.OverContinuous = state.Temperature - spec.Continuous.TemperatureLimit;
        state.OverTop = state.Temperature - spec.Top.TemperatureLimit;
        return state;
    }

    /// <summary>What the engines give now, as a share of their combined maximum continuous: the derate for heat and thin air, the hot
    /// section's condition, the share of the engines working and any re-engining's factor.</summary>
    public static double Available(TurbineSpec spec, double ambient, double condition, double share, double pressureRatio = 1) =>
        Derate(spec, ambient, pressureRatio) * Math.Max(0.05, condition) * share * Math.Max(0.01, spec.OutputFactor);

    /// <summary>
    /// How far inside the top rating the engine's control holds it, as a share of that rating (Framework 0.372.1; the schematic record's F6).
    /// AUTHORED: half a percent, a couple of degrees under the limit, so the reading never sits on the line where "over every limit" begins.
    /// </summary>
    public const double ControlHoldShare = 0.995;

    /// <summary>
    /// The demand the engine's control lets through (Framework 0.372.1; the schematic record's F6): what was asked, or, where that is past
    /// what the engines give at their top rating now, just inside it. A turbine's control holds its temperature at the limit and gives less
    /// power on a hot day or with a worn hot section, rather than running past it (general practice; no source is cited for a particular
    /// engine). A hover asked beyond it is the player's hover-limit setting's, not this.
    /// </summary>
    public static double HeldDemand(TurbineSpec spec, double demand, double ambient, double condition, double share, double pressureRatio = 1)
    {
        double most = Available(spec, ambient, condition, share, pressureRatio) * spec.Top.Share * ControlHoldShare;
        return demand > most ? most : demand;
    }

    /// <summary>Demand against the rotor drive's limit: demand ÷ limit − 1 (−1 with no limit, so it never reads as over).</summary>
    public static double OverTorque(TurbineSpec spec, double demand) =>
        double.IsInfinity(spec.DriveLimitShare) ? -1 : demand / Math.Max(0.01, spec.DriveLimitShare) - 1;

    /// <summary>What can hold a helicopter up: the engines' output after the derate, condition and engines out, capped by the rotor drive.</summary>
    public static double LiftPowerAvailable(TurbineSpec spec, double ambient, double condition, double engineShare, double pressureRatio = 1) =>
        Math.Min(Derate(spec, ambient, pressureRatio) * Math.Max(0, condition) * engineShare * spec.Top.Share * Math.Max(0.01, spec.OutputFactor),
            spec.DriveLimitShare);

    /// <summary>
    /// The thrust each rating must give for a thrust-lifted craft built to lift <paramref name="liftToWeight"/> times its maximum gross
    /// weight on every thruster (authored per craft), kN in total.
    /// </summary>
    public static double ThrustForLiftToWeight(double liftToWeight, double maxGrossKg) => liftToWeight * maxGrossKg * DrivetrainModel.Gravity / 1000;

    /// <summary>The share of maximum-continuous fuel burned at a demand: the idle share plus the rest in proportion (a Willans shape).
    /// Above maximum continuous it goes on rising, as far as <paramref name="maxDemand"/> (the top rating's share). The core's one part-load
    /// line (<see cref="Phobos.Framework.Rules.PartLoadRule.Share"/>), which the generator hall and the generator set burn by too.</summary>
    public static double FuelFraction(double idleShare, double demand, double maxDemand = 1) =>
        Phobos.Framework.Rules.PartLoadRule.Share(idleShare, demand, maxDemand);

    /// <summary>What a worn hot section adds to the fuel burned for the same work (Framework 0.132.0): nothing new, and
    /// <paramref name="penalty"/> of the lost condition after that (condition 0.9 with a penalty of 0.3 burns 3 % more).</summary>
    public static double WearFuelFactor(double condition, double penalty) => 1 + Math.Max(0, penalty) * Math.Min(1, Math.Max(0, 1 - condition));

    /// <summary>
    /// The fuel an aircraft burns at a demand, as a share of what it burns at its reference demand in good order (Framework 0.132.0): the
    /// author's rate holds at the reference (a cruise, or flying about on a map), and a hover, a climb, an idle, the loads and a worn
    /// engine move it from there. 1 when the reference burns nothing.
    /// </summary>
    public static double FuelShare(double idleShare, double demand, double referenceDemand, double maxDemand, double wearFactor)
    {
        double reference = FuelFraction(idleShare, referenceDemand, maxDemand);
        return reference <= 0 ? 1 : FuelFraction(idleShare, demand, maxDemand) * Math.Max(1, wearFactor) / reference;
    }

    /// <summary>
    /// What our code must still burn (positive) or hand back (negative) so that an aircraft has burned what its engines owe since the last
    /// look, given what its tank is seen to have lost to everything else meanwhile (the game's own burn, its flight framework's). While
    /// the tank leaks the loss seen is not all engine, so nothing is ever handed back then.
    /// </summary>
    public static double FuelCorrection(double owed, double seenBurned, bool leaking)
    {
        double extra = Math.Max(0, owed) - Math.Max(0, seenBurned);
        return leaking && extra < 0 ? 0 : extra;
    }

    /// <summary>Thrust a rating gives at an ambient temperature and air pressure (a share of sea level's), kN.</summary>
    public static double ThrustKn(TurbineSpec spec, TurbineRating rating, double ambient, double condition, double pressureRatio = 1) =>
        rating.ThrustKn * Derate(spec, ambient, pressureRatio) * Math.Max(0, condition);

    /// <summary>
    /// A jet's vertical-landing check: the best rating the aircraft may use (wet only with water aboard) against its weight. Returns
    /// thrust ÷ weight for the best dry and the best wet rating; at or above 1 it can hover.
    /// </summary>
    public static (double dry, double wet) HoverMargin(TurbineSpec spec, double massKg, double ambient, double condition, double pressureRatio = 1)
    {
        double weightKn = massKg * DrivetrainModel.Gravity / 1000;
        double dry = 0, wet = 0;
        foreach (TurbineRating rating in spec.Ratings)
        {
            // Framework 0.918.0 (JT4): the lift system's ratings where there are any, and never the afterburner's.
            if (!spec.CountsForHover(rating)) continue;
            double margin = ThrustKn(spec, rating, ambient, condition, pressureRatio) * spec.LiftShare(rating) / Math.Max(0.1, weightKn);
            if (rating.Wet) wet = Math.Max(wet, margin);
            else dry = Math.Max(dry, margin);
        }
        return (dry, Math.Max(dry, wet));
    }

    /// <summary>
    /// The demand a thrust-lifted hover asks, as a share of maximum continuous (Framework 0.918.0): the weight against the lift system's thrust at
    /// its own rating's share, or against the engine's continuous thrust where it has no lift system, as before. 0 with no thrust figures.
    /// </summary>
    public static double ThrustHoverDemand(TurbineSpec spec, double massKg)
    {
        double weightKn = massKg * DrivetrainModel.Gravity / 1000;
        TurbineRating? lift = null;
        foreach (TurbineRating rating in spec.Ratings)
        {
            if (rating.LiftOnly && spec.CountsForHover(rating) && (lift == null || rating.ThrustKn > lift.ThrustKn)) lift = rating;
        }
        if (lift != null) return weightKn / (lift.ThrustKn * Math.Max(0.05, spec.LiftShare(lift))) * lift.Share;
        return spec.Continuous.ThrustKn > 0 ? weightKn / spec.Continuous.ThrustKn : 0;
    }

    /// <summary>
    /// The heaviest a thrust-lifted aircraft can hover at, kilograms, in sea-level air at 15 °C with everything in order (Framework 0.918.0): its
    /// most lift over gravity. NaN for one with no thrust that counts.
    /// </summary>
    public static double HoverLimitKg(TurbineSpec spec)
    {
        double most = 0;
        foreach (TurbineRating rating in spec.Ratings) if (spec.CountsForHover(rating) && !rating.Wet) most = Math.Max(most, rating.ThrustKn);
        return most <= 0 ? double.NaN : most * 1000 / DrivetrainModel.Gravity;
    }

    /// <summary>
    /// A helicopter's hover power as a share of all engines' maximum-continuous power: ideal momentum theory, power rising with weight
    /// to the 1.5 power and with the inverse square root of air density. <paramref name="atMaxGross"/> is the hover power needed at
    /// maximum gross weight in sea-level air at 15 °C (authored per aircraft). <paramref name="pressureRatio"/> is the air's pressure
    /// against sea level (Framework 0.132.0): thin air at height asks more, as hot air does.
    /// </summary>
    public static double HoverPowerNeeded(double atMaxGross, double weightShare, double ambient, double pressureRatio = 1) =>
        atMaxGross * Math.Pow(Math.Max(0, weightShare), 1.5) * Math.Sqrt(Density(15) / (Density(ambient) * Math.Min(1, Math.Max(0.05, pressureRatio))));

    /// <summary>
    /// A flight phase's demand that follows the hover figure (Framework 0.141.0; docs/development/vehicle-flight-over-the-map.md, "Flight phases
    /// for the engine model"): its authored demand holds at the heaviest weight in sea-level air at 15 °C, and from there it moves as the
    /// power a hover needs moves, with weight, heat and height. A rotor flying slowly or hovering in turn on station, or flying forward, needs
    /// a share of the hover's power that stays roughly in step with it (our inference, from momentum theory: the induced power behind both
    /// follows weight to the 1.5 and density to the -0.5).
    /// </summary>
    public static double FollowHover(double authoredDemand, double hoverNow, double hoverNominal) =>
        hoverNominal <= 0 ? authoredDemand : authoredDemand * Math.Max(0, hoverNow) / hoverNominal;

    /// <summary>Hot-section life used per hour above the continuous limit: doubling every 25 °C over it (authored; creep is strongly
    /// temperature-dependent, but no figure is cited yet). Zero inside the limit.</summary>
    public static double LifePerHour(double overContinuous) => overContinuous <= 0 ? 0 : 0.01 * Math.Pow(2, overContinuous / 25);
}

/// <summary>
/// Bleed air: air a gas turbine's compressor gives up for other work, so the engine works harder for the same thrust or power
/// (docs/development/vehicle-turbine-design.md). The Harrier's reaction control (its puffer jets) bleeds in a hover, more in gusty air:
/// NASA measured 4.5 to 9.2 lb/s on a YAV-8B in hover, above 6 lb/s 60% of the time, and found the Pegasus held its thrust for bleed up
/// to the mean by running hotter, losing thrust only past its temperature limit (Borchers and colleagues, NASA TM-104021, 1994). So
/// bleed raises the engine's demand here rather than cutting thrust; the turbine model then heats, wears and reaches its limits as
/// before. Game-free.
/// </summary>
public static class BleedRule
{
    /// <summary>The wind speed at which gusts add nothing (calm air), in the game's wind units (authored).</summary>
    public const double CalmWind = 0.5;
    /// <summary>The wind speed above calm at which gusts add their full share (authored).</summary>
    public const double FullGustSpan = 1.0;

    /// <summary>How far into gusty air the wind is, 0 (calm) to 1.</summary>
    public static double GustShare(double windSpeed)
    {
        double share = (windSpeed - CalmWind) / FullGustSpan;
        return share < 0 ? 0 : share > 1 ? 1 : share;
    }

    /// <summary>
    /// The extra share of the engine's work bled off: the reaction controls' share while hovering, raised by up to
    /// <paramref name="gustFactor"/> in gusty air (NASA's peaks were about half again the usual bleed), plus the cabin's share while it
    /// is heated or conditioned with bleed air.
    /// </summary>
    public static double Share(bool hovering, double reactionControl, double gustFactor, double windSpeed, bool cabinOn, double cabin)
    {
        double share = 0;
        if (hovering && reactionControl > 0) share += reactionControl * (1 + gustFactor * GustShare(windSpeed));
        if (cabinOn && cabin > 0) share += cabin;
        return share;
    }

    /// <summary>The engine's demand with the bleed: the same thrust or power asks the engine for more.</summary>
    public static double Demand(double demand, double share) => demand * (1 + (share > 0 ? share : 0));
}
