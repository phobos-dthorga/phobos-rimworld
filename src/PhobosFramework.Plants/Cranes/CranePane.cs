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
        var text = new StringBuilder(StateWords(StateKey(now)));
        if (!HasTrack) return text.ToString();
        if (Load is { } held) text.Append('\n').Append("PhobosCrane_Load".Translate(held.LabelShort.Named("PART"), HeavyParts.Kilograms(held.def).ToString("N0").Named("KILOGRAMS")).Resolve());
        if (Orders() is { } orders) text.Append('\n').Append(orders);
        if (WindWords() is { } blows) text.Append('\n').Append(blows);
        return text.ToString();
    }

    private protected virtual string StateWords(string key) =>
        ("PhobosCrane_State" + key).Translate(CraneTrack.Yard.Named("GAUGE"), (CraneTrack.Yard - 1).Named("CLEAR"), CraneTrackRule.Shortest.Named("SHORTEST")).Resolve();

    private protected virtual string? WindWords() => "PhobosCrane_Wind".Translate((WindKnots * MetresASecond).ToString("0.#").Named("WIND"), (Props.worksKnots * MetresASecond).ToString("0.#").Named("LIMIT")).Resolve();

    string StateKey(int now) => State switch
    {
        CraneState.NoTrack => fault.ToString(),
        CraneState.Pinned or CraneState.Storm => State + (AtPins(now) ? "There" : ""),
        CraneState.Working => !Moving(now) && step == Step.Idle && !OnErrand ? "Ready" : Manned(now) ? "Manned" : "Alone",
        _ => State.ToString(),
    };

    private protected virtual string? Orders()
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
        (string label, string desc) = PinWords();
        yield return new Command_Toggle
        {
            defaultLabel = label, defaultDesc = desc, icon = Icon(Props.carriage),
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
                defaultLabel = "PhobosCrane_StopUnloading".Translate(), defaultDesc = UnloadWords().stop.Translate(unloading.LabelShort.Named("CARRIER")),
                icon = ContentFinder<Texture2D>.Get("UI/Designators/Cancel"), action = () => unloading = null,
            };
            yield break;
        }
        var unload = new Command_Target
        {
            defaultLabel = "PhobosCrane_Unload".Translate(), defaultDesc = UnloadWords().desc.Translate(), icon = Icon(Props.hook),
            targetingParams = new TargetingParameters { canTargetPawns = true, canTargetBuildings = false, canTargetItems = false, mapObjectTargetsMustBeAutoAttackable = false, validator = static target => target.Thing is { } thing && IsCarrier(thing) },
            action = Unload,
        };
        if (!HasTrack) unload.Disable(UnloadWords().noTrack.Translate());
        yield return unload;
    }

    private protected virtual (string label, string desc) PinWords() => ("PhobosCrane_Pin".Translate(), "PhobosCrane_PinDesc".Translate());

    /// <summary>The keys of what the player reads about taking heavy parts off a vehicle: what the button does, what stopping does, why it cannot be pressed yet, and that it will be done.</summary>
    private protected virtual (string desc, string stop, string noTrack, string will) UnloadWords() => ("PhobosCrane_UnloadDesc", "PhobosCrane_StopUnloadingDesc", "PhobosCrane_NoTrackYet", "PhobosCrane_WillUnload");

    private protected virtual string NoGround(NamedArgument part) => "PhobosCrane_NoGround".Translate(part).Resolve();

    static Texture2D Icon(GraphicData? picture) => KitIcons.Or(picture?.Graphic.MatSingle.mainTexture as Texture2D);

    private protected virtual string OutOfReach(NamedArgument carrier) => "PhobosCrane_OutOfReach".Translate(carrier).Resolve();

    /// <summary>The player names a vehicle to take heavy parts off.</summary>
    void Unload(LocalTargetInfo target)
    {
        if (target.Thing is not { } vehicle) return;
        NamedArgument name = vehicle.LabelShort.Named("CARRIER");
        string? refused = !HeavyLifters.Carriers!.Aboard(vehicle).Any() ? "PhobosCrane_NothingAboard".Translate(name).Resolve() : !Reach(vehicle) ? OutOfReach(name) : null;
        if (refused != null)
        {
            Messages.Message(refused, vehicle, MessageTypeDefOf.RejectInput, historical: false);
            return;
        }
        unloading = vehicle;
        lookAt = 0;
        Messages.Message(UnloadWords().will.Translate(name), vehicle, MessageTypeDefOf.TaskCompletion, historical: false);
    }
}
