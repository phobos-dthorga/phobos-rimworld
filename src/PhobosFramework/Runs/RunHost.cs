using System.Collections;
using UnityEngine;

namespace Phobos.Framework.Runs;

/// <summary>
/// Keeps a run going while the game loads a save (GR3, 6 Dec 2026): the game's own root is made new with each scene, and the work it
/// was running goes with it, so a run that loads a save runs on an object of its own that the scene change leaves alone.
/// </summary>
public sealed class RunHost : MonoBehaviour
{
    /// <summary>Starts <paramref name="work"/> on a host that outlives every scene change.</summary>
    public static void Begin(IEnumerator work)
    {
        var holder = new GameObject("D'thorga run");
        DontDestroyOnLoad(holder);
        holder.AddComponent<RunHost>().StartCoroutine(work);
    }
}
