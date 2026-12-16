using System.Collections.Generic;
using Verse;

namespace Phobos.Framework.Places;

/// <summary>
/// Kinds of pocket map that may rest by themselves after a day unvisited (fault-read B15; the owner's answer to card places-pocket-rest,
/// 16 Dec 2026: "Only those on a list we read and confirm"). A pocket map is told by the map generator that made it
/// (<c>Map.generatorDef</c>, the one its <c>PocketMapParent</c> keeps). A kind is listed only once its host has been read and found to
/// carry on with nothing outside that needs the map awake; what was read, and what was read and left off, is in
/// <c>config/place-rest.json</c> ("pocketMaps") and <c>docs/development/places-that-sleep.md</c>. Other modders add their own kinds with a
/// Def of this type; a code host may still say yes through <see cref="PlaceRest.LetPocketMapsRest"/>.
/// </summary>
public class PhobosPocketRestDef : Def
{
    /// <summary>The kinds this Def lets rest.</summary>
    public List<PocketRestKind> maps = new();
}

/// <summary>One kind of pocket map that may rest by itself: its map generator, by name, and the mod that defines it.</summary>
public class PocketRestKind
{
    /// <summary>The <c>MapGeneratorDef</c>'s defName.</summary>
    public string generator = "";

    /// <summary>
    /// The package ID of the mod that defines it: the entry stands down while that mod is not active, and a generator missing while the
    /// mod is active (renamed in an update) is said once in the log and its maps rest by none.
    /// </summary>
    public string mod = "";
}
