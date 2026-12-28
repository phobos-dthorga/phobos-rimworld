using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>What a dev action hung on an aircraft: one kind of thing, so many on each side.</summary>
public sealed class TestStoreLoad : IExposable
{
    public ThingDef? store;
    public int left, right;

    public void ExposeData()
    {
        Scribe_Defs.Look(ref store, "store");
        Scribe_Values.Look(ref left, "left");
        Scribe_Values.Look(ref right, "right");
    }
}

/// <summary>
/// Test loads for attack runs (Framework 0.919.0, slice ar-s2): bombs, rockets and missiles a dev action hangs on any aircraft on our flight, so that
/// every kind of run can be flown before an aircraft carries its own. The first user of <see cref="IPhobosRunStores"/>: two stations, one either
/// side of her middle, or both at her ramp for a heavy bomb. They weigh nothing and cost nothing.
/// </summary>
public partial class CompPhobosFlight : IPhobosRunStores
{
    /// <summary>How far the light fitted with a laser-guided test load reaches, cells.</summary>
    const float TestLightCells = 80f;

    const int LeftStation = 0, RightStation = 1;

    List<TestStoreLoad> testStores = new();
    bool testLight;
    // Not saved: the kinds hung aboard, worked out again when they change.
    List<ThingDef>? testAboard;

    void ExposeTestStores()
    {
        Scribe_Collections.Look(ref testStores, "PhobosFlight_TestStores", LookMode.Deep);
        Scribe_Values.Look(ref testLight, "PhobosFlight_TestLight");
        if (Scribe.mode != LoadSaveMode.PostLoadInit) return;
        testStores ??= new List<TestStoreLoad>();
        testStores.RemoveAll(t => t?.store == null);
        testAboard = null;
    }

    /// <summary>Hangs so many of a thing on her, shared between the two sides (none takes them off); a laser-guided one brings a light with it.</summary>
    public void FitTestStores(ThingDef store, int count)
    {
        testStores.RemoveAll(t => t.store == store);
        if (count > 0) testStores.Add(new TestStoreLoad { store = store, left = (count + 1) / 2, right = count / 2 });
        testAboard = null;
        testLight = testStores.Exists(t => PhobosStoreExtension.Of(t.store) is { guidance: StoreGuidance.Laser });
        if (count <= 0 && run != null && run.weaponKey == RunStore.KeyPrefix + store.defName) EndRun(RunEnd.Empty);
    }

    public void TakeOffTestStores()
    {
        for (int i = testStores.Count - 1; i >= 0; i--) FitTestStores(testStores[i].store!, 0);
    }

    IReadOnlyList<ThingDef> IPhobosRunStores.StoresAboard
    {
        get
        {
            if (testAboard != null) return testAboard;
            testAboard = new List<ThingDef>();
            for (int i = 0; i < testStores.Count; i++) testAboard.Add(testStores[i].store!);
            return testAboard;
        }
    }

    void IPhobosRunStores.Stations(ThingDef store, List<RunStation> into)
    {
        double aside = Mathf.Max(1.5f, Vehicle.VehicleDef.Size.x * 0.3f);
        for (int i = 0; i < testStores.Count; i++)
        {
            if (testStores[i].store != store) continue;
            // A heavy bomb, and a load that is pushed out unaimed, go out over the ramp, on her middle line.
            bool ramp = PhobosStoreExtension.Of(store) is { kind: { } kind } && (kind.shape == RunShape.Heavy || kind.wideCells > 0f);
            double along = ramp ? -RampBehind : 0, side = ramp ? 0 : aside;
            into.Add(new RunStation(LeftStation, -side, along, testStores[i].left));
            into.Add(new RunStation(RightStation, side, along, testStores[i].right));
        }
    }

    string? IPhobosRunStores.Refusal(ThingDef store) => null;

    bool IPhobosRunStores.Release(ThingDef store, int station)
    {
        for (int i = 0; i < testStores.Count; i++)
        {
            TestStoreLoad load = testStores[i];
            if (load.store != store) continue;
            ref int side = ref load.left;
            if (station == RightStation) side = ref load.right;
            if (side <= 0) return false;
            side--;
            return true;
        }
        return false;
    }
}
