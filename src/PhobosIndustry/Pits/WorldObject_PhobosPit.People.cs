using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using Phobos.Industry.People;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>
/// Who digs at a pit (D'thorga Industry 0.12.0; HM372). A person's digging is the game's own mining speed, so a skill, an implant, a gene or a tool of any mod counts by itself; so does a colony
/// mechanoid that can mine, a machine any mod has told the Framework of (<see cref="CaravanMachines"/>: the Fossor's arm, a drill rig, a truck), and the people of an outpost on the tile next door.
/// <para>Who lives here, the hired hands, the food and the silver are <see cref="SettledPeople"/>'s, which the colony's halls share (0.26.0).</para>
/// </summary>
public partial class WorldObject_PhobosPit : IPeopledPlace
{
    SettledPeople? people; // not saved as such: it saves itself, under the pit's own keys

    public SettledPeople People => people ??= new SettledPeople(this);
    WorldObject IPeopledPlace.Spot => this;
    public PeopleTerms Terms => Kind.Terms;
    string? IPeopledPlace.NoUse(Pawn pawn) => Mines(pawn) ? null : "PhobosPit_StayNoMining".Translate().Resolve();
    string IPeopledPlace.WouldDo(Pawn pawn) => "PhobosPit_StayOne".Translate(pawn.LabelShortCap.Named("PERSON"), (Pace(pawn) * F.eachPerDay).ToString("0").Named("KILOGRAMS")).Resolve();
    PeopleWords IPeopledPlace.Words => new(
        "PhobosPit_HireDesc".Translate(Kind.payPerDay.ToString("0").Named("PAY"), Kind.hireTiles.ToString("0").Named("TILES"), Kind.handsEachTown.Named("EACH")).Resolve(),
        "PhobosPit_StayDesc".Translate(Label.Named("PIT")).Resolve(), "PhobosPit_OutDesc".Translate().Resolve(), "PhobosPit_StarvedLabel".Translate().Resolve(), "PhobosPit_LastLabel".Translate().Resolve());

    // ---- Digging ----

    static bool Mines(Pawn pawn) => pawn is { Dead: false, Downed: false } && (pawn.RaceProps.Humanlike ? !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Mining)
        : pawn.IsColonyMech && pawn.RaceProps.mechEnabledWorkTypes.Contains(WorkTypeDefOf.Mining));

    /// <summary>What somebody digs beside a person of middling skill: 1 at the game's own middling mining speed.</summary>
    public static float Pace(Pawn pawn) => Mines(pawn) ? Mathf.Max(0f, pawn.GetStatValue(StatDefOf.MiningSpeed)) : 0f;

    static IEnumerable<Pawn> Diggers(Caravan caravan) => CaravanHands.All(caravan).Concat(caravan.PawnsListForReading.Where(static pawn => !pawn.RaceProps.Humanlike)).Where(Mines);

    LineCrew Machines(Caravan caravan) => LineCrew.Of(caravan, Kind.crew, atSea: false);

    /// <summary>How many people's digging those here come to now.</summary>
    /// <param name="building">The colony's own are building the next stage, so only the hired dig.</param>
    /// <param name="work">Whether an hour of it is done now, so that the machines use their fuel.</param>
    /// <param name="fighting">At a fire, where the dredger is no help.</param>
    PitHands Hands(List<Caravan> here, bool building, bool work, bool fighting = false)
    {
        PitDredge dredge = fighting ? default : Dredge;
        double paid = People.Hired * F.hiredPace;
        if (building && People.Builders().Any()) return PitRule.Hands(Enumerable.Empty<PitCrew>(), paid, F, dredge);
        var crews = new List<PitCrew>();
        foreach (Caravan caravan in here)
        {
            float own = Diggers(caravan).Sum(Pace);
            LineCrew machines = Machines(caravan);
            bool run = machines.Any && own > 0f;
            crews.Add(new PitCrew(own, run ? machines.SpeedUp : 1.0));
            if (!work || !run) continue;
            machines.Work(1f);
            if (Seen.Wants("industry.pit-machines")) Seen.Note("industry.pit-machines", null, Label + ": " + machines.Text(), null, new[] { new KeyValuePair<string, double>("times", machines.SpeedUp) });
        }
        double neighbours = People.Neighbours().Sum(Pace) * F.neighbourShare;
        if (work && neighbours > 0.0 && Seen.Wants("industry.pit-neighbours")) Seen.Note("industry.pit-neighbours", null, Label, null, new[] { new KeyValuePair<string, double>("hands", neighbours) });
        return PitRule.Hands(crews, People.Lodgers.Sum(Pace) + paid + neighbours, F, dredge);
    }

    /// <summary>What a day would bring at this moment's hands, in kilograms.</summary>
    public double PerDayNow
    {
        get
        {
            if (!Digs || Burning) return 0.0;
            double hands = Hands(People.Camped(), BuildingNow, work: false).All;
            return PitRule.Dig(hands * (1.0 - CoverPart(hands)), Standing!.digs, Room, Left, F);
        }
    }

    /// <summary>Whether everybody here has left the digging to cover bare faces.</summary>
    public bool OnlyCovering => Digs && Room > 0.0 && !Burning && Hands(People.Camped(), BuildingNow, work: false).All is > 0.0 and double hands && CoverPart(hands) >= 1.0;

    // ---- Seen in play ----

    void IPeopledPlace.SeenCame(Pawn who, bool held)
    {
        if (Seen.WantsResult("industry.pit-lodgers", held, who, "came")) Seen.Result("industry.pit-lodgers", held, who, Label, "came", new[] { new KeyValuePair<string, double>("living", People.Lodgers.Count) });
    }

    void IPeopledPlace.SeenLeft(Pawn who, bool held, int count)
    {
        if (Seen.WantsResult("industry.pit-lodgers", held, who, "left")) Seen.Result("industry.pit-lodgers", held, who, Label, "left", new[] { new KeyValuePair<string, double>("left", count) });
    }

    void IPeopledPlace.SeenFed(float ate)
    {
        if (Seen.Wants("industry.pit-fed")) Seen.Note("industry.pit-fed", null, Label, null, new[] { new KeyValuePair<string, double>("ate", ate), new KeyValuePair<string, double>("people", People.Lodgers.Count) });
    }

    void IPeopledPlace.SeenStarved()
    {
        if (Seen.Wants("industry.pit-starved")) Seen.Note("industry.pit-starved", null, Label);
    }

    void IPeopledPlace.SeenLast(bool held)
    {
        if (Seen.WantsResult("industry.pit-last", held)) Seen.Result("industry.pit-last", held, null, Label);
    }

    void IPeopledPlace.SeenPaid(int paid, int silver, int left)
    {
        if (Seen.Wants("industry.pit-hired", null, left > 0 ? "unpaid" : "paid"))
            Seen.Note("industry.pit-hired", null, Label, left > 0 ? "unpaid" : "paid", new[] { new KeyValuePair<string, double>("paid", paid), new KeyValuePair<string, double>("silver", silver), new KeyValuePair<string, double>("left", left) });
    }
}
