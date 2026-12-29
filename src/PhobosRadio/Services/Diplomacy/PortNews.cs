using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What the air and the colony's paper make of a missile boat at another side's port (Radio 0.592.0; WM27, WM28 and WM31 in docs/development/strategic-submarine-world.md):
/// a town that sends tells of her call, or of her being refused and why, and one that warmed to her keeps the day in its past. It is news and no more: another side learns
/// nothing it could act on by it, and nothing follows from a refusal by itself.
/// <para>Cost: nothing between calls.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class PortNews
{
    static PortNews()
    {
        PortCalls.Called += Called;
        PortCalls.Refused += Refused;
    }

    /// <summary>Whether a town has anything on the air now to tell it by.</summary>
    static bool Sends(Settlement town) => TownRadios.PartsOf(town).Any(static part => !part.receiveOnly);

    static void Called(PortCall call)
    {
        if (call.Warmed) TownHappenings.Happen(call.Town, PortNewsDefOf.PhobosRadio_PastPlayPortCall);
        bool sends = Sends(call.Town);
        if (sends)
        {
            NamedArgument boat = call.Boat.LabelShort.Named("BOAT"), town = call.Town.Label.Named("TOWN"), side = call.Town.Faction.Name.Named("FACTION");
            RadioLog.Add(RadioLogKind.World, "PhobosRadioPort_LogCalled".Translate(boat, town, side).Resolve());
            // The paper prints her first call there in a year, not each time she comes for stores.
            if (call.Warmed) Gazette.Port(call.Boat.LabelShort, "PhobosRadioPort_PaperCalled".Translate(boat, town, side).Resolve());
        }
        if (Seen.Wants("radio.port-news", call.Boat, sends ? "called" : "no radio")) Seen.Note("radio.port-news", call.Boat, call.Town.Label, sends ? "called" : "no radio");
    }

    static void Refused(PortRefusal refusal)
    {
        bool sends = Sends(refusal.Town);
        if (sends)
        {
            NamedArgument boat = refusal.Boat.LabelShort.Named("BOAT"), town = refusal.Town.Label.Named("TOWN"), why = refusal.Why.Named("WHY");
            bool nuclear = refusal.Door == PortDoor.Nuclear;
            RadioLog.Add(RadioLogKind.World, (nuclear ? "PhobosRadioPort_LogNuclear" : "PhobosRadioPort_LogSilent").Translate(boat, town, why).Resolve());
            Gazette.Port(refusal.Boat.LabelShort, (nuclear ? "PhobosRadioPort_PaperNuclear" : "PhobosRadioPort_PaperSilent").Translate(boat, town, why).Resolve());
        }
        if (Seen.Wants("radio.port-news", refusal.Boat, sends ? "refused" : "no radio")) Seen.Note("radio.port-news", refusal.Boat, refusal.Town.Label, sends ? "refused" : "no radio");
    }
}

[DefOf]
public static class PortNewsDefOf
{
    public static PhobosTownEventDef PhobosRadio_PastPlayPortCall = null!;

    static PortNewsDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(PortNewsDefOf));
}
