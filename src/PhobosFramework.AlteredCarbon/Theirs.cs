using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Verse;

namespace Phobos.Framework.AlteredCarbon;

/// <summary>
/// Altered Carbon's own types, looked up once by name (their version for RimWorld 1.7, read 1 Jan 2027). In their words: a <b>neural stack</b> is a thing, or a
/// condition in somebody's neck; each holds <b>neural data</b>, the mind, with the pawn it is in now (<c>hostPawn</c>) or the number of the last one it was in
/// (<c>pawnID</c>); a <b>remote stack</b> is the receiver in a far body, which keeps that body's own mind while somebody is cast into it.
/// </summary>
static class Theirs
{
    const string Names = "AlteredCarbon.";

    static Type mind = null!, stack = null!, holder = null!, inNeck = null!, receiver = null!, manager = null!, utils = null!;
    static FieldInfo hostPawn = null!, pawnId = null!, isCopied = null!, host = null!, race = null!;
    static FieldInfo neckMind = null!, castFromNeck = null!, castFromStack = null!, setAside = null!, wasSleeve = null!;
    static FieldInfo instance = null!, sleeves = null!;
    static PropertyInfo? held, containsData, casting, withStacks, index;

    internal static MethodInfo SaveMind = null!, ReadFromBody = null!, CopyMind = null!, WriteOver = null!, SaveHolder = null!;
    internal static MethodInfo DestroyStack = null!, EraseMind = null!, TakeOut = null!, StartCast = null!, EndCast = null!, MakeSleeve = null!, IsStandIn = null!;

    static string? missing;

    /// <summary>Finds every name this part needs. Says which one is gone, or null where all are there.</summary>
    internal static string? Find()
    {
        mind = TypeOf("NeuralData");
        stack = TypeOf("NeuralStack");
        holder = TypeOf("ThingWithNeuralData");
        inNeck = TypeOf("Hediff_NeuralStack");
        receiver = TypeOf("Hediff_RemoteStack");
        manager = TypeOf("AlteredCarbonManager");
        utils = TypeOf("AC_Utils");
        if (missing != null) return missing;

        hostPawn = Field(mind, "hostPawn", typeof(Pawn));
        pawnId = Field(mind, "pawnID", typeof(int));
        isCopied = Field(mind, "isCopied", typeof(bool));
        host = Field(mind, "host", typeof(Thing));
        race = Field(mind, "originalRace", typeof(ThingDef));
        neckMind = Field(inNeck, "neuralData", mind);
        castFromNeck = Field(receiver, "sourceHediff", typeof(Hediff));
        castFromStack = Field(receiver, "sourceStack", typeof(Thing));
        setAside = Field(receiver, "originalPawnData", mind);
        wasSleeve = Field(receiver, "wasEmptySleeve", typeof(bool));
        instance = Field(manager, "Instance", manager);
        sleeves = Field(manager, "emptySleeves", typeof(IEnumerable<Pawn>));
        held = Property(holder, "NeuralData", mind);
        containsData = Property(mind, "ContainsData", typeof(bool));
        casting = Property(receiver, "Needlecasted", typeof(bool));
        withStacks = Property(manager, "PawnsWithStacks", typeof(IEnumerable<Pawn>));
        index = Property(manager, "StacksIndex", typeof(IDictionary));

        SaveMind = Method(mind, "ExposeData");
        ReadFromBody = Method(mind, "CopyFromPawn", typeof(Pawn), typeof(ThingDef), typeof(bool), typeof(bool));
        CopyMind = Method(mind, "CopyDataFrom", mind, typeof(bool));
        WriteOver = Method(mind, "OverwritePawn", typeof(Pawn), typeof(bool));
        SaveHolder = Method(holder, "ExposeData");
        DestroyStack = Method(stack, "Destroy", typeof(DestroyMode));
        EraseMind = Method(stack, "KillInnerPawn", typeof(bool), typeof(Pawn));
        TakeOut = Method(inNeck, "SpawnStack", typeof(bool), typeof(ThingPlaceMode), typeof(RimWorld.Planet.Caravan), typeof(bool), typeof(Map), typeof(bool));
        StartCast = Method(receiver, "Needlecast", TypeOf("INeedlecastable"));
        EndCast = Method(receiver, "EndNeedlecasting", TypeOf("ConnectStatus"));
        MakeSleeve = Method(utils, "MakeEmptySleeve", typeof(Pawn));
        IsStandIn = Method(utils, "IsDummyPawn", typeof(Pawn));
        return missing;
    }

    static Type TypeOf(string name) => OptionalMods.TypeNamed(Names + name) is { } found ? found : Gone<Type>(name) ?? typeof(object);

    static FieldInfo Field(Type type, string name, Type holds) =>
        AccessTools.Field(type, name) is { } found && holds.IsAssignableFrom(found.FieldType) ? found : Gone<FieldInfo>(type.Name + "." + name)!;

    static PropertyInfo Property(Type type, string name, Type holds) =>
        AccessTools.Property(type, name) is { } found && holds.IsAssignableFrom(found.PropertyType) ? found : Gone<PropertyInfo>(type.Name + "." + name)!;

    static MethodInfo Method(Type type, string name, params Type[] takes) =>
        AccessTools.Method(type, name, takes) is { } found ? found : Gone<MethodInfo>(type.Name + "." + name)!;

    static T? Gone<T>(string name) where T : class
    {
        missing ??= "its " + name + " is not there, or has changed";
        return null;
    }

    // ---- A mind ----

    internal static Pawn? HostPawn(object data) => hostPawn.GetValue(data) as Pawn;
    internal static int LastBody(object data) => pawnId.GetValue(data) is int number ? number : 0;
    internal static bool Copied(object data) => isCopied.GetValue(data) is true;
    internal static Thing? StackOf(object data) => host.GetValue(data) as Thing;
    internal static ThingDef? Race(object data) => race.GetValue(data) as ThingDef;
    internal static bool Says(object data) => containsData!.GetValue(data) is true;

    /// <summary>The mind in this stack, or null for a thing that holds none.</summary>
    internal static object? MindIn(Thing thing) => stack.IsInstanceOfType(thing) ? held!.GetValue(thing) : null;

    /// <summary>The mind in this body's own stack, as it is: null where it has none, or where nobody has read it yet.</summary>
    internal static object? MindIn(Hediff neck) => inNeck.IsInstanceOfType(neck) ? neckMind.GetValue(neck) : null;

    /// <summary>Whether this is the made-up body they show a stored mind in, or let die for somebody.</summary>
    internal static bool StandIn(Pawn pawn) => IsStandIn.Invoke(null, new object[] { pawn }) is true;

    // ---- A cast ----

    /// <summary>The receiver in this body with a cast under way into it, or null.</summary>
    internal static Hediff? CastInto(Pawn far)
    {
        if (far.health?.hediffSet?.hediffs is not { } hediffs) return null;
        for (int i = 0; i < hediffs.Count; i++)
            if (receiver.IsInstanceOfType(hediffs[i])) return casting!.GetValue(hediffs[i]) is true ? hediffs[i] : null;
        return null;
    }

    internal static Hediff? CastFromNeck(Hediff far) => castFromNeck.GetValue(far) as Hediff;
    internal static Thing? CastFromStack(Hediff far) => castFromStack.GetValue(far) as Thing;
    internal static object? SetAside(Hediff far) => setAside.GetValue(far);
    internal static bool WasSleeve(Hediff far) => wasSleeve.GetValue(far) is true;

    // ---- Everybody they know of ----

    static object? Manager => instance.GetValue(null);

    internal static IEnumerable<Pawn> BodiesWithStacks => Manager is { } now && withStacks!.GetValue(now) is IEnumerable<Pawn> bodies ? bodies : Array.Empty<Pawn>();

    internal static IEnumerable<Pawn> EmptySleeves => Manager is { } now && sleeves.GetValue(now) is IEnumerable<Pawn> bodies ? bodies : Array.Empty<Pawn>();

    /// <summary>The number of the body this stack was taken out of, or 0: they list it, but for a copy.</summary>
    internal static int TakenFrom(Thing taken)
    {
        if (Manager is not { } now || index!.GetValue(now) is not IDictionary all) return 0;
        foreach (DictionaryEntry each in all)
            if (each.Value == taken && each.Key is int body) return body;
        return 0;
    }
}
