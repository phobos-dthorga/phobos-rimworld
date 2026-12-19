using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// A client's calls for help (Radio 0.411.0; docs/development/client-states-wars-diplomacy.md, CS11; the owner's cards of 12 Dec 2026). A client town
/// calls for what already happens to it: medicine after a strike in the region's air war (in place of the plea a town of another faction makes), and
/// food in the economy's hard times. The colony hears at once where its radio reaches the client, else when the client's rider arrives. Answered by
/// anything that reaches the town given (a caravan's gift or "Bring help", drop pods, a vehicle's or aircraft's gift): full credit. Or, by radio, the
/// client's own carrier fetches it from the colony: half credit ([A]). Ignored when its time runs out. Each moves the protection part of loyalty.
/// </summary>
public static class ClientCalls
{
    static GameComponent_PhobosClients? Store => ClientStates.Enabled ? GameComponent_PhobosClients.Current : null;
    static ClientFigures F => ClientStates.F;
    static int Now => Find.TickManager.TicksGame;

    static Settlement? TownOf(int id) => Find.WorldObjects.Settlements.FirstOrDefault(s => s.ID == id);

    /// <summary>A client town's open calls.</summary>
    public static IEnumerable<ClientCall> OpenAt(Settlement town) => ClientStates.Of(town.Faction) is { } client
        ? client.calls.Where(c => !c.done && c.town == town.ID) : Enumerable.Empty<ClientCall>();

    /// <summary>What a call is for, in words, with how much has come.</summary>
    public static string What(ClientCall call) => call.kind == ClientCall.Medicine
        ? "PhobosRadioClients_CallMedicine".Translate(call.needed.ToString("0").Named("COUNT"), call.came.ToString("0").Named("CAME")).Resolve()
        : "PhobosRadioClients_CallFood".Translate(call.needed.ToString("0").Named("NUTRITION"), call.came.ToString("0").Named("CAME")).Resolve();

    /// <summary>How much of what a call needs a thing holds: pieces of medicine, or nutrition of food.</summary>
    public static float Worth(ClientCall call, ThingDef thing, int count) => call.kind == ClientCall.Medicine
        ? thing.IsMedicine ? count : 0f
        : ClientStates.IsFoodDef(thing) ? thing.GetStatValueAbstract(StatDefOf.Nutrition) * count : 0f;

    // ---- Calls made ----

    /// <summary>A client town was struck in the region's air war: it calls for medicine (CS11), in place of the plea another faction's town makes.</summary>
    internal static void Struck(Settlement town)
    {
        if (ClientStates.Of(town.Faction) is { } client) Make(client, town, ClientCall.Medicine, ClientStateRule.CallMedicine(ClientStates.PeopleOf(town), F));
    }

    static void Make(ClientState client, Settlement town, int kind, float needed)
    {
        if (Store is not { } store || needed <= 0f || client.calls.Any(c => !c.done && c.town == town.ID && c.kind == kind)) return;
        int now = Now;
        var call = new ClientCall { id = store.NextCall(), town = town.ID, kind = kind, needed = needed, made = now, until = now + (int)(F.callDays * GenDate.TicksPerDay) };
        Map? home = ClientStates.HomeMap(PlanetTile.Invalid);
        call.heard = ClientOrders.Reached(client) || home == null ? now : now + ClientOrders.RiderTicks(town, home);
        client.calls.Add(call);
        store.Changed();
        if (call.heard <= now) Tell(client, call);
    }

    static void Tell(ClientState client, ClientCall call)
    {
        call.told = true;
        if (TownOf(call.town) is not { } town) return;
        bool byRadio = call.heard <= call.made;
        var letter = (ChoiceLetter_PhobosClientCall)LetterMaker.MakeLetter(ClientCallsDefOf.PhobosRadio_ClientCall);
        letter.Set(client, call, town, "PhobosRadioClients_CallLabel".Translate(town.LabelCap.Named("TOWN")),
            (call.kind == ClientCall.Medicine ? "PhobosRadioClients_CallStruckText" : "PhobosRadioClients_CallHardText").Translate(town.LabelCap.Named("TOWN"), client.Name.Named("CLIENT"),
                What(call).Named("WHAT"), ((call.until - Now) / (float)GenDate.TicksPerDay).ToString("0.#").Named("DAYS"),
                (byRadio ? "PhobosRadioClients_CallByRadio" : "PhobosRadioClients_CallByRider").Translate().Named("HOW")).Resolve());
        Find.LetterStack.ReceiveLetter(letter);
        string kind = call.kind == ClientCall.Medicine ? "medicine" : "food";
        if (Seen.Wants("radio.client-call", null, kind))
            Seen.Note("radio.client-call", null, town.LabelCap + ": " + What(call), kind, new[] { new KeyValuePair<string, double>("needed", call.needed) });
    }

    // ---- Answered ----

    /// <summary>Things reached a client town: given, they count towards what it called for (the full answer); sold, they do not.</summary>
    internal static void Came(Settlement town, IEnumerable<(ThingDef Thing, int Count, float Worth)> things, bool gift)
    {
        if (!gift || ClientStates.Of(town.Faction) is not { } client) return;
        List<(ThingDef Thing, int Count, float Worth)> came = things.ToList();
        foreach (ClientCall call in OpenAt(town).ToList())
        {
            call.came += came.Sum(each => Worth(call, each.Thing, each.Count));
            if (call.came >= call.needed) Answered(client, call, 1f, "brought");
        }
    }

    /// <summary>A caravan of the colony's at a client town hands over what its calls need, as much as it carries.</summary>
    public static void Bring(Caravan caravan, Settlement town)
    {
        var given = new List<(ThingDef Thing, int Count, float Worth)>();
        foreach (ClientCall call in OpenAt(town).ToList())
        {
            float left = call.needed - call.came;
            foreach (Thing thing in CaravanInventoryUtility.AllInventoryItems(caravan).Where(t => Worth(call, t.def, 1) > 0f).ToList())
            {
                if (left <= 0f) break;
                int count = UnityEngine.Mathf.Min(thing.stackCount, UnityEngine.Mathf.CeilToInt(left / Worth(call, thing.def, 1)));
                Thing taken = thing.SplitOff(count);
                given.Add((taken.def, count, taken.MarketValue * count));
                left -= Worth(call, taken.def, count);
                taken.Destroy();
            }
        }
        if (given.Count == 0) return;
        Came(town, given, gift: true);
    }

    /// <summary>Why a caravan cannot bring help to a town now, or null.</summary>
    public static string? BringRefusal(Caravan caravan, Settlement town)
    {
        List<ClientCall> open = OpenAt(town).ToList();
        if (open.Count == 0) return "PhobosRadioClients_NoCall".Translate(town.LabelCap.Named("TOWN")).Resolve();
        if (!open.Any(call => CaravanInventoryUtility.AllInventoryItems(caravan).Any(t => Worth(call, t.def, 1) > 0f)))
            return "PhobosRadioClients_CarriesNone".Translate(string.Join(", ", open.Select(What)).Named("WHAT")).Resolve();
        return null;
    }

    static void Answered(ClientState client, ClientCall call, float weight, string how)
    {
        call.done = true;
        Remember(client, weight);
        string town = TownOf(call.town)?.LabelCap ?? "?";
        // DS7 (Radio 0.480.0): booked to the client that holds the town now (the owner's card bh-handon-calls).
        Trust.Book(client.faction, TrustSide.Theirs, TrustDeed.CallAnswered, town);
        Messages.Message("PhobosRadioClients_CallAnswered".Translate(town.Named("TOWN"), client.Name.Named("CLIENT")), MessageTypeDefOf.PositiveEvent);
        if (Seen.Wants("radio.client-call-answered", null, how))
            Seen.Note("radio.client-call-answered", null, town, how, new[] { new KeyValuePair<string, double>("weight", weight), new KeyValuePair<string, double>("loyalty", client.loyalty) });
    }

    static void Remember(ClientState client, float weight)
    {
        client.protectionTicks.Add(Now);
        client.protectionWeights.Add(weight);
        client.loyalty = ClientStateRule.Loyalty(client.parts = ClientStates.PartsOf(client), F);
        Store?.Changed();
    }

    /// <summary>The calls answered and ignored that its loyalty remembers (CS6).</summary>
    public static (double Answered, double Ignored) Protection(ClientState client) =>
        ClientStateRule.Protection(client.protectionTicks.Zip(client.protectionWeights, static (t, w) => (t, w)), Now, GenDate.TicksPerYear, F);

    // ---- Fetched by the client's own carrier (by radio) ----

    /// <summary>Why the client cannot send a carrier for this call now, or null. The carrier must reach the colony before the call's time is up.</summary>
    public static string? PickupRefusal(ClientState client, int id)
    {
        if (client.calls.Find(c => c.id == id) is not { done: false } call || TownOf(call.town) is not { } town) return "PhobosRadioClients_CallOver".Translate().Resolve();
        if (call.pickupArrives >= 0 || call.carrier is { Spawned: true }) return "PhobosRadioClients_PickupComing".Translate().Resolve();
        if (ClientStates.HomeMap(PlanetTile.Invalid) is not { } home) return "PhobosRadioClients_NoHome".Translate().Resolve();
        if (Now + CarrierTicks(town, home) > call.until) return "PhobosRadioClients_PickupTooLate".Translate(town.LabelCap.Named("TOWN")).Resolve();
        return null;
    }

    static int CarrierTicks(Settlement town, Map home) =>
        UnityEngine.Mathf.CeilToInt(Find.WorldGrid.ApproxDistanceInTiles(town.Tile, home.Tile) * F.bringTicksPerTile * ClientWorks.TravelFactor(town));

    /// <summary>The order to fetch it arrived (by radio): the client's carrier sets out for the colony.</summary>
    internal static bool SendPickup(ClientState client, int id)
    {
        if (PickupRefusal(client, id) != null || client.calls.Find(c => c.id == id) is not { } call || TownOf(call.town) is not { } town
            || ClientStates.HomeMap(PlanetTile.Invalid) is not { } home) return false;
        call.pickupArrives = Now + CarrierTicks(town, home);
        Store?.Changed();
        Messages.Message("PhobosRadioClients_PickupSent".Translate(town.LabelCap.Named("TOWN"), ((call.pickupArrives - Now) / (float)GenDate.TicksPerDay).ToString("0.#").Named("DAYS")),
            MessageTypeDefOf.TaskCompletion, historical: false);
        return true;
    }

    /// <summary>The carrier reaches the colony: a visitor of theirs, who waits while the colony is asked to hand it over.</summary>
    static void CarrierArrives(ClientState client, ClientCall call)
    {
        if (ClientStates.HomeMap(PlanetTile.Invalid) is not { } home || TownOf(call.town) is not { } town) return;
        Pawn carrier = ClientStates.Person(client);
        Find.WorldPawns.PassToWorld(carrier);
        if (!ComesHere.ToVisit(carrier, home, F.bringVisitTicks))
        {
            ComesHere.LetGo(carrier);
            call.pickupArrives = Now + GenDate.TicksPerHour;
            return;
        }
        (call.pickupArrives, call.carrier) = (-1, carrier);
        Store?.Changed();
        var letter = (ChoiceLetter_PhobosClientPickup)LetterMaker.MakeLetter(ClientCallsDefOf.PhobosRadio_ClientPickup);
        letter.Set(client, call, carrier, "PhobosRadioClients_PickupLabel".Translate(town.LabelCap.Named("TOWN")),
            "PhobosRadioClients_PickupText".Translate(carrier.LabelShort.Named("PAWN"), town.LabelCap.Named("TOWN"), What(call).Named("WHAT")).Resolve());
        Find.LetterStack.ReceiveLetter(letter);
    }

    /// <summary>What the colony's home holds in storage towards a call.</summary>
    public static float AtHome(ClientCall call, Map home) => Stored(call, home).Sum(t => Worth(call, t.def, t.stackCount));

    static IEnumerable<Thing> Stored(ClientCall call, Map home) => home.listerThings.AllThings
        .Where(t => t.Spawned && t.IsInAnyStorage() && !t.IsForbidden(Faction.OfPlayer) && Worth(call, t.def, 1) > 0f);

    /// <summary>Why the colony cannot hand over what was called for now, or null.</summary>
    public static string? HandOverRefusal(ClientCall call, Map? home)
    {
        if (call.done || home == null) return "PhobosRadioClients_CallOver".Translate().Resolve();
        float have = AtHome(call, home), need = call.needed - call.came;
        return have < need ? "PhobosRadioClients_HandOverShort".Translate(have.ToString("0").Named("HAVE"), need.ToString("0").Named("NEED")).Resolve() : null;
    }

    /// <summary>The colony hands over what was called for from its storage, into the carrier's packs; it goes home with them. Half credit.</summary>
    public static void HandOver(ClientState client, ClientCall call)
    {
        if (call.carrier?.MapHeld is not { } home || HandOverRefusal(call, home) != null) return;
        float left = call.needed - call.came;
        foreach (Thing thing in Stored(call, home).ToList())
        {
            if (left <= 0f) break;
            int count = UnityEngine.Mathf.Min(thing.stackCount, UnityEngine.Mathf.CeilToInt(left / Worth(call, thing.def, 1)));
            Thing taken = thing.SplitOff(count);
            left -= Worth(call, taken.def, count);
            if (!call.carrier.inventory.innerContainer.TryAdd(taken)) taken.Destroy();
        }
        call.came = call.needed;
        Answered(client, call, F.pickupCredit, "fetched");
    }

    // ---- The rounds ----

    /// <summary>Once an hour: calls heard by rider are told, carriers arrive, and calls whose time ran out are ignored.</summary>
    internal static void Hourly(GameComponent_PhobosClients store)
    {
        int now = Now;
        foreach (ClientState client in store.Clients)
            foreach (ClientCall call in client.calls.ToList())
            {
                if (call.done) continue;
                if (!call.told && call.heard <= now) Tell(client, call);
                if (call.pickupArrives >= 0 && call.pickupArrives <= now) CarrierArrives(client, call);
                if (call.until <= now)
                {
                    call.done = true;
                    Remember(client, -1f);
                    string town = TownOf(call.town)?.LabelCap ?? "?";
                    Trust.Book(client.faction, TrustSide.Theirs, TrustDeed.CallIgnored, town);
                    Messages.Message("PhobosRadioClients_CallIgnored".Translate(town.Named("TOWN"), client.Name.Named("CLIENT")), MessageTypeDefOf.NegativeEvent);
                    if (Seen.Wants("radio.client-call-answered", null, "ignored")) Seen.Note("radio.client-call-answered", null, town, "ignored");
                }
            }
    }

    /// <summary>Once a day: a client town in hard times calls for food, at most once in so many days; calls ended long ago are let go.</summary>
    internal static void Daily(GameComponent_PhobosClients store)
    {
        int now = Now, every = (int)(F.callHardEveryDays * GenDate.TicksPerDay);
        foreach (ClientState client in store.Clients)
        {
            client.calls.RemoveAll(c => c.done && now - c.until > every);
            foreach (Settlement town in client.Towns.ToList())
                if (ClientStates.VerdictOf(town) < 0 && !client.calls.Any(c => c.town == town.ID && c.kind == ClientCall.Food && now - c.made < every))
                    Make(client, town, ClientCall.Food, ClientStateRule.CallFood(ClientStates.PeopleOf(town), F));
        }
    }
}

/// <summary>A client town's call for help (CS11): it says what it needs and until when, and offers to send the client's own carrier to fetch it, by radio.</summary>
public class ChoiceLetter_PhobosClientCall : ChoiceLetter_PhobosOffer
{
    Faction? client;
    int call = -1;

    public void Set(ClientState of, ClientCall asked, Settlement town, string label, string text)
    {
        (client, call, relatedFaction) = (of.faction, asked.id, of.faction);
        lookTargets = new LookTargets(new GlobalTargetInfo(town));
        Label = label;
        Text = text;
    }

    ClientState? Client => ClientStates.Of(client);

    protected override bool StillOpen => Client is { } of && of.calls.Exists(c => c.id == call && !c.done);

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            if (Client is not { } of) yield break;
            string? why = ClientCalls.PickupRefusal(of, call) ?? ClientOrders.ByRadio(of).Refused;
            yield return Answer("PhobosRadioClients_CallFetch".Translate(), () =>
            {
                if (ClientOrders.Send(of, new ClientOrder { kind = ClientOrder.Pickup, call = call }) is { } no) Messages.Message(no, MessageTypeDefOf.RejectInput, historical: false);
            }, why);
            yield return Answer("PhobosRadioClients_CallWeBring".Translate());
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref client, "PhobosClientCallClient");
        Scribe_Values.Look(ref call, "PhobosClientCallId", -1);
    }
}

/// <summary>The client's carrier is at the colony for what its town called for (CS11): hand it over from storage, or not this time.</summary>
public class ChoiceLetter_PhobosClientPickup : ChoiceLetter_PhobosOffer
{
    Faction? client;
    int call = -1;
    Pawn? carrier;

    public void Set(ClientState of, ClientCall asked, Pawn by, string label, string text)
    {
        (client, call, carrier, relatedFaction) = (of.faction, asked.id, by, of.faction);
        lookTargets = new LookTargets(by);
        Label = label;
        Text = text;
    }

    ClientCall? Call => ClientStates.Of(client)?.calls.Find(c => c.id == call);

    protected override bool StillOpen => Call is { done: false } && carrier is { Spawned: true };

    protected override IEnumerable<DiaOption> Answers
    {
        get
        {
            if (ClientStates.Of(client) is not { } of || Call is not { } asked) yield break;
            yield return Answer("PhobosRadioClients_HandOver".Translate(), () => ClientCalls.HandOver(of, asked), ClientCalls.HandOverRefusal(asked, carrier?.MapHeld));
            yield return Answer("PhobosRadioClients_NotThisTime".Translate());
        }
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_References.Look(ref client, "PhobosClientPickupClient");
        Scribe_Values.Look(ref call, "PhobosClientPickupCall", -1);
        Scribe_References.Look(ref carrier, "PhobosClientPickupCarrier");
    }
}

[DefOf]
public static class ClientCallsDefOf
{
    public static LetterDef PhobosRadio_ClientCall = null!;
    public static LetterDef PhobosRadio_ClientPickup = null!;

    static ClientCallsDefOf() => DefOfHelper.EnsureInitializedInCtor(typeof(ClientCallsDefOf));
}
