// Not "Phobos.Framework.UI": a namespace named UI would hide the game's Verse.UI class from every Phobos.Framework.* namespace.
namespace Phobos.Framework.Interface;

/// <summary>
/// Per-thing state for an inspector tab: its first name. It lives in the UI kit as <see cref="Kit.KitTabState{T}"/> since Framework 0.475.0;
/// this name stays until the next version that raises the first number.
/// </summary>
[System.Obsolete("Use Phobos.Framework.Kit.KitTabState<T>, the D'thorga UI kit's name since Framework 0.475.0; this one goes at the next first-number version.")]
public sealed class TabState<T> : Kit.KitTabState<T> where T : class, new()
{
}
