using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// People leaving hard times, and coming back (PL1 to PL3; docs/development/living-economy-next.md, Radio 0.384.0). At each quadrum's turn, after every
/// town is judged: each town whose hard times have lasted loses a share of its own people by the rule (<see cref="PeopleLeavingRule"/>), shared out to the
/// nearest towns of its faction in better times, by nearness, and, behind the setting, a few to the colony's door through the game's own "wanderer joins";
/// a town out of hard times gets back a share of those hosted elsewhere. Every town that grew or shrank has its kept outputs scaled to its new size.
/// <para>Cost: once a quadrum, for each town in hard times a look over the towns within <see cref="EconomyFigures.neighbourTiles"/> twice over; nothing else.</para>
/// </summary>
public static partial class LivingEconomy
{
    /// <summary>How many of the nearest better-off towns of its faction a town's leavers go to [A].</summary>
    const int DestinationsKept = 3;

    /// <summary>Who left, came and came back this quadrum: town ids and people, for the Ledger's lines and the news.</summary>
    internal static void PeopleMove(GameComponent_PhobosEconomy store, EconomyFigures f, Dictionary<int, Settlement> towns)
    {
        var places = new Dictionary<int, EconomyPlace>();
        var before = new Dictionary<int, int>();
        foreach (KeyValuePair<int, Settlement> each in towns)
            if (store.Get(KeyOf(each.Value)) is { } place)
            {
                places[each.Key] = place;
                before[each.Key] = PeopleLeavingRule.People(place, Born(each.Value, f));
            }
        var moves = new List<PeopleMove>();
        foreach (KeyValuePair<int, EconomyPlace> each in places)
        {
            Settlement town = towns[each.Key];
            if (each.Value.run.Verdict != EconomyVerdict.Recession) continue;
            moves.AddRange(PeopleLeavingRule.Leave(each.Key, each.Value, Born(town, f), Destinations(town, places, towns, f), places, f));
        }
        var back = new Dictionary<int, double>();
        foreach (KeyValuePair<int, EconomyPlace> each in places)
            if (PeopleLeavingRule.Return(each.Key, each.Value, places, f) is > 0 and var came) back[each.Key] = came;
        foreach (KeyValuePair<int, EconomyPlace> each in places)
            PeopleLeavingRule.Rebase(each.Value, before[each.Key], PeopleLeavingRule.People(each.Value, Born(towns[each.Key], f)));
        foreach (PeopleMove move in moves.Where(static m => m.To == PeopleLeavingRule.Colony))
            store.ToColony(move.From, move.People);
        Told(store, moves, back, towns);
    }

    /// <summary>The people a town was founded with, as the economy counts them.</summary>
    static int Born(Settlement town, EconomyFigures f) => TownKinds.Of(town)?.People ?? f.peopleUnknown;

    /// <summary>A town's people now: those it was founded with, less those away, with those it hosts.</summary>
    public static int PeopleOf(Settlement town)
    {
        EconomyFigures f = F;
        return Of(town) is { } place ? PeopleLeavingRule.People(place, Born(town, f)) : Born(town, f);
    }

    /// <summary>
    /// Where a town's leavers go: its faction's nearest towns in better times within twice the neighbours' reach, by nearness; and, with the setting on,
    /// the colony's nearest home, if the faction is not hostile and the home is no farther than those towns' reach.
    /// </summary>
    static List<LeavingDestination> Destinations(Settlement from, Dictionary<int, EconomyPlace> places, Dictionary<int, Settlement> towns, EconomyFigures f)
    {
        float reach = 2f * f.neighbourTiles;
        var found = new List<LeavingDestination>();
        foreach (KeyValuePair<int, EconomyPlace> each in places)
        {
            Settlement town = towns[each.Key];
            if (town == from || town.Faction != from.Faction || each.Value.run.Verdict == EconomyVerdict.Recession) continue;
            float tiles = WorldPlaces.TilesApart(from.Tile, town.Tile);
            if (tiles <= reach) found.Add(new LeavingDestination(each.Key, 1.0 / (1.0 + tiles)));
        }
        found = found.OrderByDescending(static d => d.Pull).Take(DestinationsKept).ToList();
        if (RadioMod.Settings.peopleToColony > 0 && !from.Faction.HostileTo(Faction.OfPlayer))
        {
            float nearest = Find.Maps.Where(static m => m.IsPlayerHome).Select(m => WorldPlaces.TilesApart(from.Tile, m.Tile)).DefaultIfEmpty(float.PositiveInfinity).Min();
            if (nearest <= reach) found.Add(new LeavingDestination(PeopleLeavingRule.Colony, f.colonyPull / (1.0 + nearest)));
        }
        return found;
    }

    /// <summary>
    /// The quadrum's moves told: a town that lost a person or more is news where the colony hears it (a line on the radio log), and a town that got people
    /// back too. The colony's door is <see cref="Door"/>.
    /// </summary>
    static void Told(GameComponent_PhobosEconomy store, List<PeopleMove> moves, Dictionary<int, double> back, Dictionary<int, Settlement> towns)
    {
        foreach (IGrouping<int, PeopleMove> left in moves.GroupBy(static m => m.From))
        {
            double count = left.Sum(static m => m.People);
            Settlement town = towns[left.Key];
            if (count < 1 || !Known(town)) continue;
            var hosts = left.Where(static m => m.To != PeopleLeavingRule.Colony && m.People >= 0.5).Select(m => towns[m.To].LabelCap.ToString()).ToList();
            RadioLog.Add(RadioLogKind.World, (hosts.Count > 0 ? "PhobosEconomy_PeopleLeftTo" : "PhobosEconomy_PeopleLeft").Translate(town.LabelCap.Named("TOWN"),
                ((int)System.Math.Round(count)).Named("COUNT"), hosts.ToCommaList(useAnd: true).Named("TOWNS")).Resolve());
            if (Seen.Wants("radio.economy-people-left", null)) Seen.Note("radio.economy-people-left", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("people", count) });
        }
        foreach (KeyValuePair<int, double> each in back)
        {
            Settlement town = towns[each.Key];
            if (each.Value < 1 || !Known(town)) continue;
            RadioLog.Add(RadioLogKind.World, "PhobosEconomy_PeopleBack".Translate(town.LabelCap.Named("TOWN"), ((int)System.Math.Round(each.Value)).Named("COUNT")).Resolve());
            if (Seen.Wants("radio.economy-people-back", null)) Seen.Note("radio.economy-people-back", null, town.LabelCap, null, new[] { new KeyValuePair<string, double>("people", each.Value) });
        }
        Door(store, towns);
    }

    /// <summary>
    /// The colony's door (PL2, the owner's "yes, a few, behind a setting"): each whole person a town's share for the colony adds up to comes through the
    /// game's own "wanderer joins", with our lines naming the town they left, up to the setting's count a year. Never a threat, and never one of the
    /// storyteller's choices: it is this town's people, measured. Those over the year's count stay counted, and may come the next year.
    /// </summary>
    static void Door(GameComponent_PhobosEconomy store, Dictionary<int, Settlement> towns)
    {
        int most = (int)System.Math.Round(RadioMod.Settings.peopleToColony);
        if (most <= 0) return;
        int year = GameComponent_PhobosEconomy.YearOf(store.Quadrum);
        foreach (int id in store.Waiting().ToList())
        {
            if (store.JoinedIn(year) >= most) return;
            if (!towns.TryGetValue(id, out Settlement? town) || Find.Maps.Where(static m => m.IsPlayerHome).OrderBy(m => WorldPlaces.TilesApart(town.Tile, m.Tile)).FirstOrDefault() is not { } home)
                continue;
            IncidentDef joins = IncidentDefOf.WandererJoin;
            var parms = new IncidentParms
            {
                target = home,
                // The game's own letter, inside ours: its words are passed through by name, for the game to fill in.
                customLetterText = "PhobosEconomy_PeopleCameText".Translate(town.LabelCap.Named("TOWN"), HardQuadrums(town).Named("QUADRUMS"), "{BASETEXT}".Named("BASETEXT")).Resolve(),
                customLetterLabel = "PhobosEconomy_PeopleCameLabel".Translate(town.LabelCap.Named("TOWN"), "{BASELABEL}".Named("BASELABEL")).Resolve(),
            };
            if (!joins.Worker.CanFireNow(parms) || !joins.Worker.TryExecute(parms)) continue;
            store.Joined(id, year);
            if (Seen.Wants("radio.economy-people-came", null)) Seen.Note("radio.economy-people-came", null, town.LabelCap);
        }
    }

    /// <summary>The Ledger's line on a town's people (PL1 to PL3), where some have left or come: how many live there, how many of its own are away and how
    /// many of others it hosts. Null where nobody has moved.</summary>
    public static string? PeopleLine(Settlement town)
    {
        if (Of(town) is not { } place || place.away < 0.5 && place.guests.Values.Sum() < 0.5) return null;
        return "PhobosLedger_EconomyPeople".Translate(PeopleOf(town).Named("PEOPLE"), ((int)System.Math.Round(place.away)).Named("AWAY"),
            ((int)System.Math.Round(place.guests.Values.Sum())).Named("GUESTS")).Resolve();
    }

    /// <summary>How many quadrums in a row a town has been in hard times.</summary>
    static int HardQuadrums(Settlement town) => Of(town) is { } place ? PeopleLeavingRule.HardRun(place) : 0;
}
