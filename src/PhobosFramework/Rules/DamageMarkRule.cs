namespace Phobos.Framework.Rules;

/// <summary>
/// When a damage mark shows (Framework 0.749.0; the shared damage marks of buildings and vehicles, docs/development/damage-marks.md). Game-free.
/// A mark shows while the health it watches is below its share, and hides again once repaired to it: a whole thing shows none.
/// </summary>
public static class DamageMarkRule
{
    /// <summary>Whether a mark that shows below <paramref name="belowHealth"/> of its health shows at <paramref name="healthShare"/>.</summary>
    public static bool Shown(double healthShare, double belowHealth) => healthShare < belowHealth;
}

/// <summary>
/// Which of a thing's damage marks are shown now (Framework 0.749.0), so a drawer changes only what changed. Derived from health, never saved:
/// after a load it starts again from none, and the first look shows what the health calls for. Game-free.
/// </summary>
public sealed class DamageMarkSet
{
    bool[] shown = System.Array.Empty<bool>();

    /// <summary>Whether mark <paramref name="index"/> is shown now.</summary>
    public bool IsShown(int index) => index >= 0 && index < shown.Length && shown[index];

    /// <summary>Whether any mark is shown now.</summary>
    public bool Any
    {
        get
        {
            for (int i = 0; i < shown.Length; i++)
            {
                if (shown[i]) return true;
            }
            return false;
        }
    }

    /// <summary>Sets whether mark <paramref name="index"/> of <paramref name="count"/> shows; true when that changed it.</summary>
    public bool Set(int index, int count, bool show)
    {
        if (shown.Length != count) shown = new bool[count];
        if (index < 0 || index >= count || shown[index] == show) return false;
        shown[index] = show;
        return true;
    }

    /// <summary>Forgets every mark, as after the thing leaves the map.</summary>
    public void Clear() => shown = System.Array.Empty<bool>();
}
