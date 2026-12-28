using System.Collections.Generic;
using System.Linq;
using Phobos.Framework;
using Phobos.Framework.Rules;
using Phobos.Framework.WorldMap;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Radio.Services;

/// <summary>
/// What a boat of the colony's caught in another side's water does to their trust and to the news (Radio 0.589.0; WM23 to WM25 in
/// docs/development/strategic-submarine-world.md). Seen out, or still there: they trust the colony less. Held: a good deal less, and every other faction the colony has met
/// hears of it and books its share. An apology halves what they book (<see cref="ForeignWaterRule.TrustShare"/>). The radio log and the colony's paper tell of a boat held
/// and of one given back; one that was only seen out is between her and them.
/// <para>Cost: nothing between such boats.</para>
/// </summary>
[StaticConstructorOnStartup]
public static class ForeignBoats
{
    static ForeignBoats() => ForeignWaters.Settled += Settled;

    static void Settled(WaterWord word)
    {
        if (word.Boat.Faction is not { IsPlayer: true }) return;
        bool held = word.End == WaterEnd.Held;
        if (word.End != WaterEnd.Returned)
        {
            Trust.Book(word.Owner, TrustSide.Theirs, held ? TrustDeed.HeldInWater : TrustDeed.CaughtInWater, word.Place, word.TrustShare);
            List<Faction> heard = held ? Trust.Others(word.Owner).ToList() : new List<Faction>();
            foreach (Faction other in heard) Trust.Book(other, TrustSide.Theirs, TrustDeed.HeardHeld, word.Owner.Name, word.TrustShare);
            string how = (held ? "held" : "caught") + (word.TrustShare < 1f ? ", sorry" : "");
            if (Seen.Wants("radio.trust-water", word.Boat, how))
                Seen.Note("radio.trust-water", word.Boat, word.Owner.Name + ", off " + word.Place, how,
                    new[] { new KeyValuePair<string, double>("heard", heard.Count), new KeyValuePair<string, double>("trust", Trust.Of(word.Owner, TrustSide.Theirs)) });
        }
        if (word.End is not (WaterEnd.Held or WaterEnd.Returned)) return;
        NamedArgument boat = word.Boat.LabelShort.Named("BOAT"), side = word.Owner.Name.Named("FACTION"), place = word.Place.Named("PLACE"), port = word.Port.Named("PORT");
        NamedArgument days = Mathf.Max(1, Mathf.RoundToInt(word.Days)).Named("DAYS");
        RadioLog.Add(RadioLogKind.World, (held ? "PhobosRadioWater_LogHeld" : "PhobosRadioWater_LogReturned").Translate(boat, side, place, port, days).Resolve());
        Gazette.Boat(word.Boat.LabelShort, (held ? "PhobosRadioWater_PaperHeld" : "PhobosRadioWater_PaperReturned").Translate(boat, side, place, port, days).Resolve());
    }
}
