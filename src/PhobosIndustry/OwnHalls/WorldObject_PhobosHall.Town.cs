using System;
using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Initiatives;
using Phobos.Framework.Items;
using Phobos.Framework.WorldMap;
using Phobos.Industry.Halls;
using Phobos.Industry.People;
using Phobos.Industry.Rules;
using Phobos.Radio.Services;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Industry.OwnHalls;

/// <summary>
/// A hall inside a town (D'thorga Industry 0.29.0; world industry IN35, IN68, IN69 and IN71): the town's people build it from what caravans bring and work in it for pay, the town takes a share of what each
/// quadrum leaves, and one day it may buy the hall. It is the same ledger as a hall on empty land; what differs is here. <b>It is never drawn and never picked on the map</b>, as it stands on the town's own tile:
/// the town and the Ledger show it.
/// </summary>
public partial class WorldObject_PhobosHall
{
    /// <summary>How fast one of a town's people builds: the pace of somebody of skill 6, by the rule every site goes by (<see cref="SiteBuild"/>) [A].</summary>
    const float TownPace = 0.85f;

    int townId = -1;
    string townName = "";
    Settlement? town; // not saved: looked up by its number
    float townWorked;
    // The share offered, 0 for the least the town takes; what it is still owed, in silver; whether that is from before the last quadrum's turn; and thanks that do not make a whole goodwill yet.
    float offered;
    double owed, thanks;
    bool arrears;

    /// <summary>Whether it stands in a town.</summary>
    public bool InTown => Hall.inTown;
    bool IPeopledPlace.OneTown => InTown;

    /// <summary>The town it stands in, or null for a hall on land and once the town is gone.</summary>
    public Settlement? Town
    {
        get
        {
            if (!InTown) return null;
            if (town is { Destroyed: false } && town.ID == townId) return town;
            return town = Find.WorldObjects.Settlements.Find(each => each.ID == townId);
        }
    }

    public string TownName => Town?.Label ?? townName;

    /// <summary>What to look at for it: the town, or the hall itself.</summary>
    public WorldObject Look => (WorldObject?)Town ?? this;

    /// <summary>Whoever's word counts here: the town's own people, or those who hold the land.</summary>
    public Faction? Landlord => InTown ? Town?.Faction : HallLand.Holder(Tile);

    /// <summary>The client whose town it is, or null.</summary>
    ClientState? TownClient => Town is { } at ? ClientStates.Of(at.Faction) : null;

    public override bool SelectableNow => !InTown && base.SelectableNow;

    public override void Draw()
    {
        if (!InTown) base.Draw();
    }

    public static WorldObject_PhobosHall FoundIn(WorldObjectDef def, Settlement town, PhobosHallKindDef kind)
    {
        var hall = (WorldObject_PhobosHall)WorldObjectMaker.MakeWorldObject(def);
        hall.Tile = town.Tile;
        hall.SetFaction(Faction.OfPlayer);
        (hall.kind, hall.townId, hall.townName) = (kind.defName, town.ID, town.Label);
        Find.WorldObjects.Add(hall);
        hall.Learn();
        return hall;
    }

    // ---- Its people ----

    /// <summary>How many of the town's people work in it at most, by the town's size.</summary>
    public int TownHands => Town is { } at ? TownHalls.HandsOf(at, Hall) : 0;

    /// <summary>An industrial town has power of its own, and gives the hall some; any other needs a line, as empty land does.</summary>
    internal bool PoweredByTown => Town?.Faction is { } people && people.def.techLevel >= TechLevel.Industrial;

    /// <summary>The town's people build, once what the stage takes is there. True when that finishes it.</summary>
    bool TownBuilds(float days)
    {
        // Asked with nobody, it only takes what the stage costs from what was brought.
        Build.Work(Array.Empty<Pawn>(), 0f, Tile);
        if (shut || AtWar || Build.Stage is not { } stage || Build.Wanting(nextStageOnly: true).Any()) return false;
        townWorked += TownHands * TownPace * days / stage.personDays;
        return townWorked >= 1f;
    }

    /// <summary>After a stage: work on the next begins from nothing, and when there is first a floor to stand on, as many of the town's people are taken on as it has for it.</summary>
    void TownBuilt(int placesBefore)
    {
        townWorked = 0f;
        // Whoever has said how many should work there has said so for the larger hall too.
        if (People.Wanted == Math.Min(TownHands, placesBefore)) People.Hire(Math.Min(TownHands, Places));
    }

    /// <summary>How the building of it goes, for its page.</summary>
    internal string BuildingLine => !InTown || Build.Stage is not { } stage || Build.Wanting(nextStageOnly: true).Any() ? Build.StageText(People.Builders(), Tile)
        : "PhobosHall_TownBuilds".Translate(stage.label.Named("STAGE"), (Build.Done + 1).Named("NUMBER"), Hall.stages.Count.Named("ALL"), townWorked.ToStringPercent().Named("DONE")).Resolve();

    // ---- The town's share (IN35a) ----

    /// <summary>The least share the town takes: a tenth from a client, and from others by how well they like the colony.</summary>
    public double LeastShare => Town is not { Faction: { } people } ? 0.0 : TownClient != null ? F.shareOld : OwnHallRule.LeastShare(people.PlayerGoodwill, F);

    /// <summary>The share it gets now: what is offered, and never less than the least.</summary>
    public double Share => Math.Max(offered, LeastShare);

    /// <summary>The silver the town is still owed.</summary>
    public double Owed => owed;
    /// <summary>Whether that is from before the last quadrum's turn: its people will not work until it is paid.</summary>
    public bool Arrears => arrears;

    public void Offer(float share) => offered = Math.Clamp(share, 0f, 1f);

    /// <summary>At a quadrum's turn the town's part of what the last one left is reckoned, and it is paid as soon as there is silver for it, before anything goes home.</summary>
    void TownsShare(bool turned)
    {
        if (!InTown || Town is not { Faction: { IsPlayer: false } people } at) return;
        if (turned)
        {
            arrears = owed >= 1.0;
            HallQuadrum last = quadrums[^1];
            (double share, double over) = OwnHallRule.TownShare(last.Left, offered, LeastShare);
            owed += share;
            last.share = (int)Math.Round(share);
            if (TownClient == null) thanks += OwnHallRule.Thanks(over, DiplomacyTuning.Goodwill_BaseGiftSilverForOneGoodwill, DiplomacyTuning.GiftGoodwillFactorRelationsCurve.Evaluate(people.PlayerGoodwill), F);
        }
        // A day's pay is left for its people, unless it is they who wait for the share.
        int before = People.Purse, paid = Math.Max(0, Math.Min((int)Math.Floor(owed), before - (arrears ? 0 : (int)Math.Ceiling(People.Hired * (double)F.payPerDay))));
        if (paid > 0)
        {
            People.Silver(-paid);
            TownPurses.Put(at, paid);
            owed -= paid;
            bool held = before - People.Purse == paid;
            if (Seen.WantsResult("industry.hall-share", held))
                Seen.Result("industry.hall-share", held, null, Label, null, new[] { new KeyValuePair<string, double>("silver", paid), new KeyValuePair<string, double>("owed", owed), new KeyValuePair<string, double>("share", Share) });
        }
        if (owed >= 1.0) return;
        arrears = false;
        int better = (int)Math.Floor(thanks);
        if (better > 0)
        {
            thanks -= better;
            int was = people.PlayerGoodwill;
            people.TryAffectGoodwillWith(Faction.OfPlayer, better, canSendMessage: false, canSendHostilityLetter: false);
            better = people.PlayerGoodwill - was;
        }
        if (paid > 0 && Speaks)
            Messages.Message((better > 0 ? "PhobosHall_SharePaidThanks" : "PhobosHall_SharePaid").Translate(Label.Named("HALL"), paid.Named("SILVER"), people.Name.Named("FACTION"), better.Named("GOODWILL")).Resolve(), Look, MessageTypeDefOf.NeutralEvent, historical: false);
    }

    /// <summary>Its share, as its page says it.</summary>
    internal string? ShareLine() => !InTown ? null : arrears ? "PhobosHall_ShareOwed".Translate(TownName.Named("TOWN"), ((int)Math.Ceiling(owed)).Named("SILVER")).Resolve()
        : "PhobosHall_ShareLine".Translate(TownName.Named("TOWN"), ((float)Share).ToStringPercent().Named("SHARE")).Resolve();

    string? OfferRefusal => TownClient == null ? null : "PhobosHall_OfferClient".Translate(((float)F.shareOld).ToStringPercent().Named("SHARE")).Resolve();

    internal void AskShare()
    {
        double least = LeastShare, left = quadrums.LastOrDefault(quadrum => quadrum.quadrum < Find.TickManager.TicksAbs / GenDate.TicksPerQuadrum)?.Left ?? 0.0;
        string Say(double share)
        {
            string text = (share <= least ? "PhobosHall_OfferLeast" : "PhobosHall_OfferShare").Translate(((float)share).ToStringPercent().Named("SHARE")).Resolve();
            if (left > 0.0) text += ": " + "PhobosHall_OfferWas".Translate(Math.Round(left * share).ToString("#,0").Named("SILVER")).Resolve();
            return Math.Abs(Share - share) < 0.001 ? text + " " + "PhobosPit_HireNow".Translate().Resolve() : text;
        }
        var menu = new List<FloatMenuOption> { new(Say(least), () => { Offer(0f); Said(); }) };
        foreach (float share in new[] { 0.15f, 0.2f, 0.25f, 0.33f, 0.4f, 0.5f, 0.75f, 1f })
            if (share > least + 0.005) menu.Add(new FloatMenuOption(Say(share), () => { Offer(share); Said(); }));
        Find.WindowStack.Add(new FloatMenu(menu));
    }

    // ---- Its end ----

    /// <summary>The town was taken or is gone, and the hall with it (IN72): the colony's own who lived there set out, and everything else is lost. True when that is so.</summary>
    bool TownLost()
    {
        if (!InTown || Town is { } at && !TownHolders.Occupied(at)) return false;
        string label = Label;
        int living = People.Lodgers.Count;
        Caravan? party = People.SendAllOut();
        Find.LetterStack.ReceiveLetter("PhobosHall_LostLabel".Translate(), "PhobosHall_Lost".Translate(label.Named("HALL"), TownName.Named("TOWN")) + (party == null ? "" : "\n\n" + "PhobosHall_ShutPeople".Translate().Resolve()),
            LetterDefOf.NegativeEvent, party == null ? new LookTargets(new GlobalTargetInfo(Tile)) : party);
        bool held = living == 0 || party?.PawnsListForReading.Count == living;
        if (Seen.WantsResult("industry.hall-lost", held)) Seen.Result("industry.hall-lost", held, null, label, null, new[] { new KeyValuePair<string, double>("people", living) });
        Destroy();
        return true;
    }

    /// <summary>What the town pays for it: what it would pay for building a small one itself.</summary>
    public int SalePrice => HallKind is { } sold ? PhobosHallKindDef.Of(sold.defName)?.CostAt(Phobos.Framework.Rules.HallSize.Small) ?? 0 : 0;

    /// <summary>Why the town cannot buy it now, or null.</summary>
    internal string? SaleRefusal()
    {
        if (Town is not { } at || GameComponent_PhobosHalls.Current == null || !HallScores.On) return "PhobosHall_SaleOff".Translate().Resolve();
        if (!Build.Finished) return "PhobosHall_SaleUnfinished".Translate().Resolve();
        if (shut || AtWar) return HallWords.Why(this, HallStop.War);
        if (owed >= 1.0) return ShareLine();
        if (!SomebodyThere) return "PhobosHall_SaleNobody".Translate().Resolve();
        return TownPurses.ShortBy(at, SalePrice) is > 0 and int less ? "PhobosHall_SaleShort".Translate(TownName.Named("TOWN"), SalePrice.Named("PRICE"), less.Named("SHORT")).Resolve() : null;
    }

    /// <summary>The town buys it (IN71): its price, its goods, its silver and everybody in it go with whoever of the colony's is there, and from now on it is a hall of the town's own.</summary>
    internal void SellToTown()
    {
        if (SaleRefusal() is { } why)
        {
            Messages.Message(why, Look, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        Settlement at = Town!;
        int price = SalePrice;
        double purse = TownPurses.Has(at);
        if (!TownPurses.Pay(at, price)) return;
        string label = HallKind!.label, what = kind;
        People.Silver(price);
        Caravan? party = ClearOut(new List<ThingDefCountClass>());
        Destroy();
        GameComponent_PhobosHalls book = GameComponent_PhobosHalls.Current!;
        book.Open(at.ID, what, "PhobosHall_SaleWhy".Translate(Faction.OfPlayer.Name.Named("COLONY")).Resolve());
        if (book.Of(at.ID, what) is { } theirs) HallNews.Opened(at, theirs);
        Messages.Message("PhobosHall_Sold".Translate(at.LabelCap.Named("TOWN"), label.Named("HALL"), price.Named("SILVER")).Resolve(), party == null ? (LookTargets)at : party, MessageTypeDefOf.PositiveEvent, historical: false);
        bool held = party != null && book.Of(at.ID, what) != null && Math.Abs(purse - TownPurses.Has(at) - price) < 1.0;
        if (Seen.WantsResult("industry.hall-sold-on", held)) Seen.Result("industry.hall-sold-on", held, null, label + " to " + at.Label, null, new[] { new KeyValuePair<string, double>("price", price) });
    }

    void ExposeTown()
    {
        if (!InTown) return;
        Scribe_Values.Look(ref townId, "PhobosHall_TownId", -1);
        Scribe_Values.Look(ref townName, "PhobosHall_TownName", "");
        Scribe_Values.Look(ref townWorked, "PhobosHall_TownWorked");
        Scribe_Values.Look(ref offered, "PhobosHall_Offered");
        Scribe_Values.Look(ref owed, "PhobosHall_Owed");
        Scribe_Values.Look(ref thanks, "PhobosHall_Thanks");
        Scribe_Values.Look(ref arrears, "PhobosHall_Arrears");
        townName ??= "";
    }
}
