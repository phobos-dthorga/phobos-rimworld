using HarmonyLib;
using Verse;

namespace Phobos.Framework.Items;

/// <summary>
/// Gives a book a title and words of its own (Radio 0.161.0; in the Framework from 0.466.0, when tapes needed it too): the game keeps both to itself, and writes them only with its own
/// namer.
/// </summary>
public static class BookWords
{
    static readonly AccessTools.FieldRef<Book, string> TitleRef = AccessTools.FieldRefAccess<Book, string>("title");
    static readonly AccessTools.FieldRef<Book, string> FlavorRef = AccessTools.FieldRefAccess<Book, string>("descriptionFlavor");
    static readonly AccessTools.FieldRef<Book, bool> StaleRef = AccessTools.FieldRefAccess<Book, bool>("descCanBeInvalidated");

    public static void Set(Book book, string title, string words)
    {
        TitleRef(book) = title;
        FlavorRef(book) = words;
        Stale(book);
    }

    /// <summary>What the book says it gives has changed: its description is put together again when it is next asked for.</summary>
    public static void Stale(Book book) => StaleRef(book) = true;
}
