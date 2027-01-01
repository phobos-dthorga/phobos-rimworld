using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Environment;
using Phobos.Framework.PowerLines;
using Phobos.Framework.WorldLines;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Places;
using Phobos.Industry.Rules;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace Phobos.Industry.Pits;

/// <summary>What set bare coal alight: dry weather, a power line that came down burning, or a great burst close by. Saved by its name.</summary>
public enum PitFireCause
{
    None,
    Weather,
    PowerLine,
    Burst,
}

/// <summary>
/// Bare coal and the pit fire (D'thorga Industry 0.14.0; docs/development/world/open-cut.md, HM387 to HM391). Digging leaves faces bare; people cover them, or do not; weeks of heat at the tile add up until they catch,
/// and it is said at half. <b>Nothing is rolled</b>, and no storyteller is asked: it follows from the weather and from what the player left bare. Burning, the pit digs nothing, and the smoke lies over the towns downwind.
/// <para><b>Fire brought by others</b> comes only by what can already reach such a tile: a power line of the colony's that falls burning at the pit, and a great burst on its tile or the next.</para>
/// <para><b>Cost</b>: part of the pit's one sum a day. Burning, one look at the towns a day more.</para>
/// </summary>
public partial class WorldObject_PhobosPit
{
    // In kilograms: what was dug from faces nobody has covered over.
    double open;
    double knownOpen;
    // The sum of dry days.
    double dry;
    bool toldDry;
    PitCover cover;
    // Hands counted since the last day's sum, in days of one person: at covering, and at a fire.
    double coverToday, fightToday;

    PitFireCause fire;
    // Days it has burnt, and what that came to of the days it takes.
    int fireDays;
    double fireDone, fireTakes;

    public PitFireFigures? FireFigures => Kind.fire;

    /// <summary>Whether what lies bare here can burn at all: a good that burns, and the setting on.</summary>
    public bool CanBurn => FireFigures != null && IndustryMod.Settings.bareCoalBurns;

    public bool Burning => fire != PitFireCause.None;
    public int FireDays => fireDays;
    public PitCover Cover => cover;

    /// <summary>The share of the faces that lies bare, 0 to 1.</summary>
    public double Bare => FireFigures is { } f ? PitFireRule.Bare(open, f) : 0.0;
    /// <summary>The same, as far as the colony knows.</summary>
    public double KnownBare => FireFigures is { } f ? PitFireRule.Bare(Speaks ? open : knownOpen, f) : 0.0;
    /// <summary>Whether bare faces may catch if this weather lasts.</summary>
    public bool VeryDry => CanBurn && PitFireRule.Warns(dry, Bare, FireFigures!);

    /// <summary>How many days it has yet to burn at the pace of the last day's work; no more than it would with nobody there.</summary>
    public double FireLeft => FireFigures is { } f && Burning ? Math.Max(0.0, fireTakes - fireDone) / PitFireRule.Fought(Hands(People.Camped(), BuildingNow, work: false, fighting: true).All, Water, f) : 0.0;

    /// <summary>Whether there is water to fight it with: a river through the tile, or standing water line from here to a pump of the colony's that sends.</summary>
    public bool Water => river || WorldComponent_PhobosWorldLines.Current is { } lines && lines.Nets.Any(net => net.Kind.HasModExtension<PhobosPitWater>()
        && Find.Maps.SelectMany(static map => MapRegistry<CompPhobosLinePump>.On(map)).Any(pump => pump.Props.line == net.Kind && pump.Sends && net.Joined(Tile, pump.Tile)));

    /// <summary>The part of those here who cover now instead of digging.</summary>
    double CoverPart(double hands) => CanBurn && !Burning ? PitFireRule.Covering(cover, open, dry, hands, idle: !Digs || Room <= 0.0, FireFigures!) : 0.0;

    internal void Order(PitCover now) => cover = now;

    /// <summary>So much of a day's work by whoever is here: at the fire while it burns, else at covering and digging.</summary>
    void DoWork(List<Caravan> here, bool building, double days, bool work)
    {
        bool digs = Digs && Room > 0.0;
        if (!digs && !Burning && !(CanBurn && open > 0.0 && cover != PitCover.Never)) return;
        (double hands, double dredged) = Hands(here, building, work, fighting: Burning);
        if (Burning)
        {
            fightToday += hands * days;
            return;
        }
        double part = CoverPart(hands);
        coverToday += hands * part * days;
        if (!digs) return;
        today += hands * (1.0 - part) * days;
        dredgedToday += dredged * (1.0 - part) * days;
    }

    /// <summary>The day's sum of bare faces, dry weather and fire, after the digging.</summary>
    void FireDay(double brought)
    {
        if (FireFigures is not { } f) return;
        double covering = coverToday, fighting = fightToday, before = open;
        (coverToday, fightToday) = (0.0, 0.0);
        open = PitFireRule.Open(open, brought, covering, f);
        if (covering > 0.0 && Seen.WantsResult("industry.pit-covered", open <= before + brought, null, cover.ToString()))
            Seen.Result("industry.pit-covered", open <= before + brought, null, Label, cover.ToString(), new[] { new KeyValuePair<string, double>("before", before), new KeyValuePair<string, double>("after", open), new KeyValuePair<string, double>("dug", brought) });
        if (!CanBurn)
        {
            // Switched off: nothing builds up, and a fire is out.
            (dry, toldDry) = (0.0, false);
            if (Burning) (fire, fireDays, fireDone, fireTakes) = (PitFireCause.None, 0, 0.0, 0.0);
            return;
        }
        dry = PitFireRule.Dry(dry, PowerLineDangers.Hottest(Tile), Find.WorldGrid[Tile]?.rainfall ?? 0f, f);
        if (Burning) BurnDay(fighting, f);
        else if (PitFireRule.Catches(dry, Bare, f)) Catch(PitFireCause.Weather);
        else if (!VeryDry) toldDry &= dry > f.takes / 4.0;
        else if (!toldDry)
        {
            toldDry = true;
            PitWords.Letter("PhobosPit_DryLabel", "PhobosPit_Dry".Translate(Label.Named("PIT"), PitWords.Percent(Bare).Named("BARE"), ("PhobosPit_DryOrder" + cover).Translate().Named("ORDER")), LetterDefOf.NeutralEvent, this);
            if (Seen.Wants("industry.pit-fire", null, "warned")) Seen.Note("industry.pit-fire", null, Label, "warned", new[] { new KeyValuePair<string, double>("bare", Bare), new KeyValuePair<string, double>("dry", dry) });
        }
    }

    /// <summary>It catches, from the weather or from fire brought to it. Nothing where too little lies bare.</summary>
    internal bool Catch(PitFireCause why)
    {
        if (!CanBurn || Burning || Bare < FireFigures!.leastBare) return false;
        bool warned = toldDry;
        (fire, fireDays, fireDone, fireTakes) = (why, 0, 0.0, PitFireRule.Lasts(Bare, FireFigures));
        string text = "PhobosPit_Fire".Translate(Label.Named("PIT"), ("PhobosPit_FireBy" + why).Translate().Named("WHY"), PitWords.Percent(Bare).Named("BARE"), PitWords.Days(FireLeft).Named("TIME")).Resolve();
        List<Settlement> towns = Smoked();
        if (towns.Count > 0) text += "\n\n" + "PhobosPit_FireTowns".Translate(towns.Select(static town => town.LabelCap).ToCommaList(useAnd: true).Named("TOWNS")).Resolve();
        PitWords.Letter("PhobosPit_FireLabel", text, LetterDefOf.NegativeEvent, this);
        PitTowns.News(this, "PhobosPit_FirePaper".Translate(WorldPlaces.Describe(Tile).Named("PLACE")).Resolve());
        // Weather lights nothing that was not warned of.
        bool fair = why != PitFireCause.Weather || warned;
        if (Seen.WantsResult("industry.pit-caught", fair, null, why.ToString())) Seen.Result("industry.pit-caught", fair, null, Label, why.ToString(), new[] { new KeyValuePair<string, double>("bare", Bare), new KeyValuePair<string, double>("takes", fireTakes) });
        return true;
    }

    void BurnDay(double fighting, PitFireFigures f)
    {
        fireDays++;
        bool water = Water;
        fireDone += PitFireRule.Fought(fighting, water, f);
        if (Seen.Wants("industry.pit-fire", null, water ? "fought with water" : "fought")) Seen.Note("industry.pit-fire", null, Label, water ? "fought with water" : "fought", new[] { new KeyValuePair<string, double>("hands", fighting), new KeyValuePair<string, double>("days", PitFireRule.Fought(fighting, water, f)) });
        GameComponent_PhobosSmoke.Current?.FallNow(this, Bare * f.smokePerDay);
        if (PitFireRule.Minds(fireDays, f) is > 0 and int less) PitTowns.Mind(this, Smoked(), less);
        if (fireDone < fireTakes) return;
        // What lay bare is burnt, and the ash lies over it.
        double burnt = Math.Min(open, Left);
        dug += burnt;
        int lasted = fireDays;
        (fire, fireDays, fireDone, fireTakes, open, dry, toldDry) = (PitFireCause.None, 0, 0.0, 0.0, 0.0, 0.0, false);
        PitWords.Letter("PhobosPit_FireOutLabel", "PhobosPit_FireOut".Translate(Label.Named("PIT"), PitWords.Days(lasted).Named("TIME"), PitWords.Tonnes(burnt).Named("TONNES")), LetterDefOf.PositiveEvent, this);
        if (Seen.Wants("industry.pit-fire", null, "out")) Seen.Note("industry.pit-fire", null, Label, "out", new[] { new KeyValuePair<string, double>("days", lasted), new KeyValuePair<string, double>("burnt", burnt) });
    }

    /// <summary>The towns that lie in its smoke, the nearest first: downwind of it, or right beside it.</summary>
    public List<Settlement> Smoked()
    {
        if (FireFigures is not { } f) return new List<Settlement>();
        float down = (float)GroundSheets.WindFrom(Tile) + 180f;
        return WorldLineHarm.TownsNear(new[] { Tile }, f.smokeTiles).Where(town => PitFireRule.InSmoke(WorldPlaces.TilesApart(Tile, town.Tile), Mathf.DeltaAngle(Find.WorldGrid.GetHeadingFromTo(Tile, town.Tile), down), f))
            .OrderBy(town => WorldPlaces.TilesApart(Tile, town.Tile)).ToList();
    }

    // For trying it.
    internal void DevBare(double share)
    {
        if (FireFigures is { } f) open = f.bareAll * share;
        Learn();
    }

    internal void DevDry(double sum) => dry = sum;

    void ExposeFire()
    {
        Scribe_Values.Look(ref open, "PhobosPit_Open");
        Scribe_Values.Look(ref knownOpen, "PhobosPit_KnownOpen");
        Scribe_Values.Look(ref dry, "PhobosPit_Dry");
        Scribe_Values.Look(ref toldDry, "PhobosPit_ToldDry");
        Scribe_Values.Look(ref cover, "PhobosPit_Cover");
        Scribe_Values.Look(ref coverToday, "PhobosPit_CoverToday");
        Scribe_Values.Look(ref fightToday, "PhobosPit_FightToday");
        Scribe_Values.Look(ref fire, "PhobosPit_Fire");
        Scribe_Values.Look(ref fireDays, "PhobosPit_FireDays");
        Scribe_Values.Look(ref fireDone, "PhobosPit_FireDone");
        Scribe_Values.Look(ref fireTakes, "PhobosPit_FireTakes");
    }
}

/// <summary>Marks a kind of world line whose stretch at a pit brings water to fight its fire with (0.14.0). Any mod's water line may carry it.</summary>
public class PhobosPitWater : DefModExtension
{
}
