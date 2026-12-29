using System.Collections.Generic;
using Phobos.Framework.Knowledge;
using Phobos.Framework.Rules;
using Phobos.VehicleSystems;
using RimWorld;
using Vehicles;
using Verse;

namespace Phobos.Submarines;

/// <summary>
/// "What we know they know" in her window (Submarines 0.37.0; WM5 in docs/development/strategic-submarine-world.md): each faction the colony can tell knows of her, and how
/// it can tell. It is read from <see cref="KnownArms.Told"/> alone, so a listener that heard her or a satellite the colony does not know of never shows here. Presentation
/// only.
/// </summary>
public static class KnownToOthers
{
    public static void Register() => HullWindowSections.Add(Section);

    static HullWindowSection? Section(VehiclePawn boat)
    {
        if (KnownArms.Launchers(boat) == 0) return null;
        List<ToldOfArms> told = KnownArms.Told(boat);
        var section = new HullWindowSection
        {
            Title = "PhobosSubmarines_KnownTitle".Translate().Resolve(),
            Tip = "PhobosSubmarines_KnownTip".Translate().Resolve(),
            Empty = "PhobosSubmarines_KnownNobody".Translate().Resolve(),
        };
        int now = Find.TickManager.TicksGame;
        foreach (ToldOfArms one in told)
            section.Lines.Add(new HullWindowLine(
                "PhobosSubmarines_KnownLine".Translate(one.Faction.Name.Named("FACTION"), one.Way.label.Named("HOW"), (now - one.Tick).ToStringTicksToPeriod().Named("AGO")).Resolve(),
                Tip(one, boat), one.Faction.def.FactionIcon, one.Faction.Color));
        string how = told.Count > 0 ? "some" : "nobody";
        if (Seen.Wants("submarines.known-list", boat, how))
            Seen.Note("submarines.known-list", boat, told.Count > 0 ? told[0].Faction.Name + ": " + told[0].Way.label : null, how, new[] { new KeyValuePair<string, double>("factions", told.Count) });
        return section;
    }

    /// <summary>What a line adds: how that way works, how many tubes they know of, whether they know her sound, and that they do not forget.</summary>
    static string Tip(ToldOfArms one, VehiclePawn boat)
    {
        string tip = one.Way.description;
        if (one.Word.ToldLaunchers != ArmsWord.NotKnown) tip += "\n\n" + "PhobosSubmarines_KnownTubes".Translate(one.Word.ToldLaunchers.Named("COUNT")).Resolve();
        if (HullRooms.Of(boat)?.KnowsHerSound == one.Faction) tip += "\n\n" + "PhobosSubmarines_KnownSound".Translate().Resolve();
        return tip + "\n\n" + "PhobosSubmarines_KnownForGood".Translate(one.Faction.Name.Named("FACTION")).Resolve();
    }
}
