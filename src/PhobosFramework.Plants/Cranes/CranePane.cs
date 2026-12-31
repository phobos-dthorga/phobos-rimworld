using System.Collections.Generic;
using System.Linq;
using System.Text;
using Phobos.Framework.Buildings;
using Phobos.Framework.Environment;
using Phobos.Framework.Kit;
using Phobos.Framework.Rules;
using RimWorld;
using UnityEngine;
using Verse;

namespace Phobos.Framework.Plants;

/// <summary>What the player reads and presses at a gantry crane's post: how it stands, what hangs, what it does next, the wind against its limit, and two buttons.</summary>
public partial class CompPhobosGantryCrane
{
    const float MetresASecond = 0.514444f; // one knot

    public override string CompInspectStringExtra()
    {
        if (!parent.Spawned) return "";
        int now = Now;
        var text = new StringBuilder(("PhobosCrane_State" + StateKey(now)).Translate(CraneTrack.Gauge.Named("GAUGE"), (CraneTrack.Gauge - 1).Named("CLEAR"), CraneTrackRule.Shortest.Named("SHORTEST")).Resolve());
        if (!HasTrack) return text.ToString();
        if (Load is { } held) text.Append('\n').Append("PhobosCrane_Load".Translate(held.LabelShort.Named("PART"), HeavyParts.Kilograms(held.def).ToString("N0").Named("KILOGRAMS")).Resolve());
        if (Orders() is { } orders) text.Append('\n').Append(orders);
        float metres = PhobosWind.Knots(parent.Map) * MetresASecond;
        text.Append('\n').Append("PhobosCrane_Wind".Translate(metres.ToString("0.#").Named("WIND"), (Props.worksKnots * MetresASecond).ToString("0.#").Named("LIMIT")).Resolve());
        return text.ToString();
    }

    string StateKey(int now) => State switch
    {
        CraneState.NoTrack => fault.ToString(),
        CraneState.Pinned or CraneState.Storm => State + (AtPins(now) ? "There" : ""),
        CraneState.Working => !Moving(now) && step == Step.Idle ? "Ready" : Manned(now) ? "Manned" : "Alone",
        _ => State.ToString(),
    };

    string? Orders()
    {
        if (Load is { } held) return "PhobosCrane_OrdersCarries".Translate(held.LabelShort.Named("PART"), GoalWords(setAside ? null : into).Named("GOAL")).Resolve();
        if (part != null) return "PhobosCrane_OrdersFetches".Translate(part.LabelShort.Named("PART")).Resolve();
        return standsBy != null ? "PhobosCrane_OrdersRing".Translate(standsBy.LabelShort.Named("BUILD")).Resolve() : null;
    }

    static string GoalWords(Thing? goal) => goal?.LabelShort ?? "PhobosHeavy_ThePlace".Translate().Resolve();

    public override IEnumerable<Gizmo> CompGetGizmosExtra()
    {
        foreach (Gizmo gizmo in base.CompGetGizmosExtra()) yield return gizmo;
        if (parent.Faction != Faction.OfPlayer) yield break;
        yield return new Command_Toggle
        {
            defaultLabel = "PhobosCrane_Pin".Translate(), defaultDesc = "PhobosCrane_PinDesc".Translate(), icon = Icon(Props.carriage),
            isActive = () => pin, toggleAction = () =>
            {
                pin = !pin;
                lookAt = 0;
            },
        };
        if (HeavyLifters.Carriers == null) yield break;
        if (unloading != null)
        {
            yield return new Command_Action
            {
                defaultLabel = "PhobosCrane_StopUnloading".Translate(), defaultDesc = "PhobosCrane_StopUnloadingDesc".Translate(unloading.LabelShort.Named("CARRIER")),
                icon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel"), action = () => unloading = null,
            };
            yield break;
        }
        var unload = new Command_Target
        {
            defaultLabel = "PhobosCrane_Unload".Translate(), defaultDesc = "PhobosCrane_UnloadDesc".Translate(), icon = Icon(Props.hook),
            targetingParams = new TargetingParameters { canTargetPawns = true, canTargetBuildings = false, canTargetItems = false, mapObjectTargetsMustBeAutoAttackable = false, validator = static target => target.Thing is { } thing && IsCarrier(thing) },
            action = Unload,
        };
        if (!HasTrack) unload.Disable("PhobosCrane_NoTrackYet".Translate());
        yield return unload;
    }

    static Texture2D Icon(GraphicData? picture) => KitIcons.Or(picture?.Graphic.MatSingle.mainTexture as Texture2D);

    /// <summary>The player names a vehicle to take heavy parts off.</summary>
    void Unload(LocalTargetInfo target)
    {
        if (target.Thing is not { } vehicle) return;
        NamedArgument name = vehicle.LabelShort.Named("CARRIER");
        string? refused = !HeavyLifters.Carriers!.Aboard(vehicle).Any() ? "PhobosCrane_NothingAboard".Translate(name).Resolve() : !Reach(vehicle) ? "PhobosCrane_OutOfReach".Translate(name).Resolve() : null;
        if (refused != null)
        {
            Messages.Message(refused, vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        unloading = vehicle;
        lookAt = 0;
        Messages.Message("PhobosCrane_WillUnload".Translate(name), vehicle, MessageTypeDefOf.TaskCompletion, historical: false);
    }
}
