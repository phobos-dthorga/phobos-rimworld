using System.Collections.Generic;
using System.Linq;
using Phobos.Framework.Incidents;
using Phobos.Framework.Rules;
using Phobos.Framework.Skies;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Framework.Dispatches;

/// <summary>What became of a dispatch. Whole from the start, with what is only designed (docs/development/faction-dispatches.md, FD20), so no save needs converting for it.</summary>
public enum DispatchFate
{
    OnItsWay,
    Arrived,
    TurnedBack,
    LostOnWay,
    /// <summary>Somebody who came is at work there (Framework 0.454.0).</summary>
    Working,
    /// <summary>They have done their work and are on their way home (Framework 0.458.0).</summary>
    GoingHome,
}

/// <summary>
/// A dispatch on its way (Framework 0.448.0): who sends what to whom, and when it is due. Neither end need be the player's: between two other factions it is only this, with two times.
/// </summary>
public sealed class DispatchOrder : IExposable
{
    public int id;
    public PhobosDispatchDef def = null!;
    public Faction sender = null!;
    public Faction receiver = null!;
    public DispatchTarget target = null!;
    /// <summary>Which of the kind's choices, by its key.</summary>
    public string key = "";
    public List<ThingDefCountClass> goods = new();
    /// <summary>The goodwill paid, returned if they cannot find the place.</summary>
    public int goodwill;
    /// <summary>What a favour they owed paid of the price, in goodwill (Framework 0.453.0), remembered by them again if they cannot find the place.</summary>
    public int favour;
    public int asked;
    public int due;
    /// <summary>When they first found the place not to be reached, or -1.</summary>
    public int waitingSince = -1;
    public DispatchFate fate;
    /// <summary>Who comes to do the work, where somebody does (Framework 0.454.0); else only the goods come.</summary>
    public DispatchVisit? visit;

    /// <summary>How they fly there and home, where they can be shot down on the way (Framework 0.458.0); null for one that gets through whatever is there.</summary>
    public DispatchWay? way;

    /// <summary>What was asked for, in words.</summary>
    public string Says => def.Worker.What(key, goods);

    public void ExposeData()
    {
        Scribe_Values.Look(ref id, "id");
        Scribe_Defs.Look(ref def, "def");
        Scribe_References.Look(ref sender, "sender");
        Scribe_References.Look(ref receiver, "receiver");
        Scribe_Deep.Look(ref target, "target");
        Scribe_Values.Look(ref key, "key", "");
        Scribe_Collections.Look(ref goods, "goods", LookMode.Deep);
        Scribe_Values.Look(ref goodwill, "goodwill");
        Scribe_Values.Look(ref favour, "favour");
        Scribe_Values.Look(ref asked, "asked");
        Scribe_Values.Look(ref due, "due");
        Scribe_Values.Look(ref waitingSince, "waitingSince", -1);
        Scribe_Values.Look(ref fate, "fate");
        Scribe_Deep.Look(ref visit, "visit");
        visit?.Of(this);
        Scribe_Deep.Look(ref way, "way");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        goods ??= new List<ThingDefCountClass>();
        goods.RemoveAll(g => g?.thingDef == null);
        key ??= "";
    }
}

/// <summary>When one faction was last asked for one kind of dispatch.</summary>
public sealed class DispatchAsked : IExposable
{
    public PhobosDispatchDef? def;
    public Faction? faction;
    public int tick;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref def, "def");
        Scribe_References.Look(ref faction, "faction");
        Scribe_Values.Look(ref tick, "tick");
    }
}

/// <summary>
/// The dispatches on their way, and who was asked when (Framework 0.448.0; docs/development/faction-dispatches.md). Every way of asking comes through <see cref="Ask"/>.
/// <para>Cost: nothing with none on its way; a walk through a handful every 250 ticks with any.</para>
/// </summary>
public sealed class GameComponent_PhobosDispatches : GameComponent
{
    internal const int LookTicks = 250;

    List<DispatchOrder> orders = new();
    List<DispatchAsked> asked = new();
    int nextId = 1;

    public GameComponent_PhobosDispatches(Game game) { }

    public static GameComponent_PhobosDispatches? Current => Verse.Current.Game?.GetComponent<GameComponent_PhobosDispatches>();

    public IReadOnlyList<DispatchOrder> Orders => orders;

    // ---- Asking ----

    /// <summary>Why this faction will not be asked for this now, or null: who they are to the receiver, what they can do, and how lately they were asked.</summary>
    /// <param name="goodwill">What it would cost, so that asking never makes an enemy of them.</param>
    public string? Refusal(PhobosDispatchDef def, Faction sender, Faction receiver, int goodwill = 0)
    {
        if (def.alliesOnly && sender.RelationKindWith(receiver) != FactionRelationKind.Ally) return "MustBeAlly".Translate().Resolve();
        if (sender.def.techLevel < def.minTechLevel) return "PhobosDispatch_RefuseTech".Translate(sender.Name.Named("FACTION")).Resolve();
        // Before the wait: while one is on its way, that is the reason that helps.
        if (orders.Any(o => o.def == def && o.sender == sender && o.receiver == receiver))
            return "PhobosDispatch_RefuseOnItsWay".Translate(sender.Name.Named("FACTION")).Resolve();
        if (asked.Find(a => a.def == def && a.faction == sender) is { } last)
        {
            int wait = last.tick + def.cooldownTicks - Find.TickManager.TicksGame;
            if (wait > 0) return "WaitTime".Translate(wait.ToStringTicksToPeriod()).Resolve();
        }
        return goodwill > 0 && receiver.IsPlayer && DispatchRule.WouldMakeAnEnemy(sender.PlayerGoodwill, goodwill)
            ? "PhobosDispatch_RefuseGoodwill".Translate(sender.Name.Named("FACTION"), goodwill.Named("GOODWILL")).Resolve()
            : null;
    }

    /// <summary>
    /// Takes up an offer: the goodwill is spent now, and it comes in its time. <paramref name="goodwill"/> is the price where the way of asking changes it (a clear radio line),
    /// and <paramref name="favour"/> what a favour they owe has paid besides; whoever keeps the favours takes it off.
    /// False, with the player told why, when it cannot be asked for any more.
    /// </summary>
    public bool Ask(DispatchOffer offer, int? goodwill = null, int favour = 0)
    {
        DispatchAsk ask = offer.Ask;
        int price = goodwill ?? offer.Goodwill;
        if (Refusal(offer.Def, ask.Sender, ask.Receiver, price) is { } refused)
        {
            Messages.Message(refused, MessageTypeDefOf.RejectInput, historical: false);
            return false;
        }
        if (ask.Receiver.IsPlayer && price > 0) ask.Receiver.TryAffectGoodwillWith(ask.Sender, -price, canSendMessage: false, canSendHostilityLetter: true);
        int now = Find.TickManager.TicksGame;
        NoteAsked(offer.Def, ask.Sender, now);
        Add(new DispatchOrder
        {
            visit = offer.Visit is { } plan ? new DispatchVisit(plan.Tasks, DispatchRule.Share(plan.Goodwill, offer.Goodwill), plan.LandAnyway) : null,
            def = offer.Def, sender = ask.Sender, receiver = ask.Receiver, target = offer.Target, key = offer.Key, goods = offer.Goods, goodwill = price, favour = favour,
            asked = now, due = now + offer.DelayTicks, way = offer.Way ?? DispatchWays.Plain(offer),
        });
        if (Seen.Wants("dispatch.asked", null, offer.Key)) Seen.Note("dispatch.asked", null, offer.Def.defName + " of " + ask.Sender.Name, offer.Key);
        return true;
    }

    /// <summary>Takes an order on as it is, with nothing asked or paid: one between two other factions, or one saved by an earlier version.</summary>
    public void Add(DispatchOrder order)
    {
        order.id = nextId++;
        order.visit?.Of(order);
        orders.Add(order);
    }

    /// <summary>Notes that a faction was asked for this at a tick; the latest stands.</summary>
    public void NoteAsked(PhobosDispatchDef def, Faction faction, int tick)
    {
        DispatchAsked? last = asked.Find(a => a.def == def && a.faction == faction);
        if (last == null) asked.Add(new DispatchAsked { def = def, faction = faction, tick = tick });
        else if (tick > last.tick) last.tick = tick;
    }

    // ---- Arriving ----

    public override void GameComponentTick()
    {
        if (orders.Count == 0 || Find.TickManager.TicksGame is var now && now % LookTicks != 0) return;
        foreach (DispatchOrder order in orders.ToList())
        {
            if (order.fate == DispatchFate.GoingHome)
            {
                if (order.way!.Home(order, now, out var onTheWayHome)) order.fate = DispatchFate.Arrived;
                if (onTheWayHome is { } homeward) Lost(order, homeward.Threat, homeward.Way);
            }
            else if (order.fate == DispatchFate.OnItsWay && order.way?.Out(order, now) is { } outward) Lost(order, outward.Threat, outward.Way);
            else if (order.due > now) continue;
            else if (order.fate != DispatchFate.Working) Arrive(order, now);
            else if (order.visit?.Look() != false) Leave(order, now);
            if (order.fate is not (DispatchFate.OnItsWay or DispatchFate.Working or DispatchFate.GoingHome)) orders.Remove(order);
        }
    }

    /// <summary>A visit is over: they are on their way home, if anything is left of it.</summary>
    static void Leave(DispatchOrder order, int now)
    {
        order.fate = DispatchFate.Arrived;
        if (order.way == null || order.visit is not { WentHome: true } || order.target.Tile is not { Valid: true } tile || !WorldPlaces.OnSurface(tile)) return;
        order.fate = DispatchFate.GoingHome;
        order.way.SetOff(order, tile, now);
    }

    /// <summary>Shot down on the way there, or home (Framework 0.458.0, FD20). What was paid is gone with it; where the player knew of the danger and sent them straight, it is held against them.</summary>
    static void Lost(DispatchOrder order, SkyThreat threat, SkyWay way)
    {
        bool homeward = order.fate != DispatchFate.OnItsWay;
        order.fate = DispatchFate.LostOnWay;
        if (threat.Site is { } site) WorldComponent_PhobosSkies.Current?.Learn(site, "fired");
        if (!order.receiver.IsPlayer) return;
        StoryMercy.Note();
        PlanetTile tile = way.TileAt(threat.Share);
        string text = (homeward ? "PhobosDispatch_LostHomeward" : "PhobosDispatch_LostOnWay").Translate(order.sender.Name.Named("FACTION"), order.Says.Named("WHAT"),
            WorldPlaces.Describe(tile).Named("PLACE"), threat.Says.Named("SITE")).Resolve();
        bool ours = threat.By is { IsPlayer: true };
        if (threat.Mistake) text += " " + (ours ? "PhobosDispatch_LostByYou" : "PhobosDispatch_LostByMistake").Translate().Resolve();
        threat.Fires?.Invoke();
        int loss = ours || order.way is { Knew: true } ? order.def.lostRideGoodwill : 0;
        if (loss > 0 && !order.sender.HostileTo(order.receiver))
        {
            order.receiver.TryAffectGoodwillWith(order.sender, -loss, canSendMessage: false, canSendHostilityLetter: true);
            text += "\n\n" + (ours ? "PhobosDispatch_LostOurBlame" : "PhobosDispatch_LostBlame").Translate(loss.Named("GOODWILL")).Resolve();
        }
        // Those who come with parts are one or two; a mechanic has gone home with a pilot.
        WorldObject_PhobosCrashSite? crash = CrashSites.Make(new CrashNews(order.sender, tile, order.visit != null ? 2 : Rand.RangeInclusive(1, 2), homeward ? null : order.goods,
            homeward ? order.visit?.Visitor : null, threat.By, order.way?.StoryShare ?? 1f));
        text += "\n\n" + (crash == null ? "PhobosSky_CrashNowhere".Translate() : (homeward ? "PhobosSky_CrashInviteHome" : "PhobosSky_CrashInvite").Translate(order.sender.Name.Named("FACTION"),
            CrashSites.OwnPeopleTicks.ToStringTicksToPeriod().Named("TIME"))).Resolve();
        Find.LetterStack.ReceiveLetter("PhobosDispatch_LostLabel".Translate(), text, LetterDefOf.NegativeEvent, crash != null ? new LookTargets(crash) : new LookTargets(new GlobalTargetInfo(tile)), order.sender);
        Seen.Note("dispatch.lost-on-way", null, order.Says, homeward ? "home" : "out");
    }

    static void Arrive(DispatchOrder order, int now)
    {
        if (order.sender.defeated || order.sender.HostileTo(order.receiver))
        {
            TurnBack(order, "PhobosDispatch_CalledOff".Translate(order.sender.Name.Named("FACTION"), order.Says.Named("WHAT")).Resolve(), "called-off");
            return;
        }
        if (order.target.Find() is { } place && (order.visit != null ? Visit(order, order.visit, place) : Deliver(order, place))) return;
        // A ship in flight, a map not open, a deck with no open spot: they wait, and then give up.
        if (order.waitingSince < 0) order.waitingSince = now;
        if (!order.target.Gone && !DispatchRule.GivesUp(order.waitingSince, now)) return;
        bool gone = order.target.Gone;
        string back = GiveBack(order, gone ? order.def.refundIfGone : 1f);
        TurnBack(order, "PhobosDispatch_NotFound".Translate(order.sender.Name.Named("FACTION"), order.Says.Named("WHAT")).Resolve() + back, gone ? "gone" : "not-found");
    }

    /// <summary>Gives back this share of the price, goodwill and favour alike, and says so, beginning with a space.</summary>
    static string GiveBack(DispatchOrder order, float share)
    {
        if (!order.receiver.IsPlayer) return "";
        int back = DispatchRule.Back(order.goodwill, share), favour = DispatchRule.Back(order.favour, share);
        string text = "";
        if (back > 0)
        {
            order.receiver.TryAffectGoodwillWith(order.sender, back, canSendMessage: false, canSendHostilityLetter: false);
            text = " " + "PhobosDispatch_GoodwillBack".Translate(back.Named("GOODWILL")).Resolve();
        }
        if (favour > 0)
        {
            FactionThanks.GiveBack(order.sender, favour);
            text += " " + "PhobosDispatch_FavourBack".Translate(favour.Named("GOODWILL")).Resolve();
        }
        return text;
    }

    /// <summary>Somebody comes to do the work (Framework 0.454.0). Where they cannot land, or will not for the enemies there, the goods come alone and their part of the price returns. False
    /// when nothing could be done yet.</summary>
    static bool Visit(DispatchOrder order, DispatchVisit visit, DispatchPlace place)
    {
        string thing = order.target.Label ?? "", sender = order.sender.Name;
        if (!visit.tasks.Any(t => t.Wanted))
        {
            TurnBack(order, "PhobosDispatch_VisitNotNeeded".Translate(sender.Named("FACTION"), thing.Named("THING")).Resolve() + GiveBack(order, DispatchRule.NotNeededShare), "not-needed");
            return true;
        }
        bool danger = !visit.landAnyway && PlaceDanger.To(order.sender, place) != null;
        if (!danger && visit.Begin(place))
        {
            order.fate = DispatchFate.Working;
            if (order.receiver.IsPlayer)
                Find.LetterStack.ReceiveLetter(order.def.letterLabel, "PhobosDispatch_VisitComing".Translate(sender.Named("FACTION"), thing.Named("THING")).Resolve() + " " + visit.ArrivalText,
                    LetterDefOf.PositiveEvent, place.Look, order.sender);
            return true;
        }
        string why = (danger ? "PhobosDispatch_VisitDanger" : "PhobosDispatch_VisitNoLanding").Translate(sender.Named("FACTION"), thing.Named("THING")).Resolve();
        if (order.goods.Count == 0)
        {
            TurnBack(order, why + GiveBack(order, 1f), danger ? "danger" : "no-landing");
            return true;
        }
        if (!Deliver(order, place, why + " ")) return false;
        if (Seen.Wants("dispatch.goods-instead", null, danger ? "danger" : "no-landing")) Seen.Note("dispatch.goods-instead", null, order.Says, danger ? "danger" : "no-landing");
        return true;
    }

    /// <param name="instead">Why the goods come alone, where somebody was to come with them: their part of the price returns, and the letter says so.</param>
    static bool Deliver(DispatchOrder order, DispatchPlace place, string instead = "")
    {
        foreach (PhobosCourierDef courier in DispatchCouriers.For(order.sender, place))
        {
            List<Thing> goods = Make(order.goods);
            if (!courier.Worker.Deliver(order.sender, place, goods))
            {
                foreach (Thing thing in goods)
                    if (!thing.Destroyed) thing.Destroy();
                continue;
            }
            order.fate = DispatchFate.Arrived;
            if (Seen.Wants("dispatch.arrived", null, courier.defName)) Seen.Note("dispatch.arrived", null, order.Says, courier.defName);
            if (order.waitingSince >= 0 && Seen.Wants("dispatch.waited")) Seen.Note("dispatch.waited", null, order.Says);
            if (!order.receiver.IsPlayer) return true;
            string text = instead + order.def.letterText.Formatted(order.sender.Name.Named("FACTION"), order.Says.Named("WHAT"), (order.target.Label ?? "").Named("THING")).Resolve() + " " + courier.arrivalText;
            if (order.visit != null) text += GiveBack(order, order.visit.share);
            Find.LetterStack.ReceiveLetter(order.def.letterLabel, text, LetterDefOf.PositiveEvent, place.Look, order.sender);
            return true;
        }
        return false;
    }

    /// <summary>The goods as things, in stacks of their own size.</summary>
    internal static List<Thing> Make(List<ThingDefCountClass> goods)
    {
        var made = new List<Thing>();
        foreach (ThingDefCountClass good in goods)
        {
            for (int left = good.count; left > 0; left -= good.thingDef.stackLimit)
            {
                Thing thing = ThingMaker.MakeThing(good.thingDef, good.stuff ?? GenStuff.DefaultStuffFor(good.thingDef));
                thing.stackCount = System.Math.Min(left, good.thingDef.stackLimit);
                made.Add(thing);
            }
        }
        return made;
    }

    /// <summary>It will not come, and the player is told why.</summary>
    static void TurnBack(DispatchOrder order, string text, string variant)
    {
        order.fate = DispatchFate.TurnedBack;
        if (!order.receiver.IsPlayer) return;
        Find.LetterStack.ReceiveLetter("PhobosDispatch_NotComingLabel".Translate(), text, LetterDefOf.NeutralEvent, LookTargets.Invalid, order.sender);
        Seen.Note("dispatch.turned-back", null, order.def.defName, variant);
    }

    /// <summary>For trying it: every flight on its way is shot down by the site nearest its way, whatever the settings and the chances. Returns how many.</summary>
    internal int DevShootDown()
    {
        int lost = 0;
        foreach (DispatchOrder order in orders.ToList())
        {
            if (order.fate is not (DispatchFate.OnItsWay or DispatchFate.GoingHome) || DispatchWays.DevLoss(order) is not { } loss) continue;
            Lost(order, loss.Threat, loss.Way);
            orders.Remove(order);
            lost++;
        }
        return lost;
    }

    public override void ExposeData()
    {
        Scribe_Collections.Look(ref orders, "PhobosDispatch_Orders", LookMode.Deep);
        Scribe_Collections.Look(ref asked, "PhobosDispatch_Asked", LookMode.Deep);
        Scribe_Values.Look(ref nextId, "PhobosDispatch_NextId", 1);
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        orders ??= new List<DispatchOrder>();
        // A kind or a target whose mod is gone, or a faction that is: nothing can come of it.
        orders.RemoveAll(o => o?.def == null || o.sender == null || o.receiver == null || o.target == null || o.fate == DispatchFate.GoingHome && o.way == null);
        asked ??= new List<DispatchAsked>();
        asked.RemoveAll(a => a?.def == null || a.faction == null);
    }
}
