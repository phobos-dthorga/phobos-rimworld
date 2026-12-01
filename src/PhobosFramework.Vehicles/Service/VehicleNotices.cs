using RimWorld;
using Verse;

namespace Phobos.VehicleSystems;

/// <summary>
/// The messages our vehicles send, kept quiet while the self-test works on its throwaway vehicle, so its work reaches neither the screen nor
/// the save's history. Since Framework 0.399.0 every vehicle comp's own shorthand (the hitch's and sling's Say; the generator set's, rig
/// work's, tanker's and tipper's Tell; the submersible, articulated tow and caravan cooking) sends through here, so the silence reaches them all.
/// </summary>
internal static class VehicleNotices
{
    internal static bool Quiet;

    internal static void Send(string text, LookTargets where, MessageTypeDef type, bool historical = true)
    {
        if (!Quiet) Messages.Message(text, where, type, historical);
    }

    internal static void Send(string text, MessageTypeDef type, bool historical = true)
    {
        if (!Quiet) Messages.Message(text, type, historical);
    }

    /// <summary>A vehicle's passing word about itself: pointed at it, and kept out of the message history.</summary>
    internal static void Tell(Thing about, string text, MessageTypeDef type) => Send(text, about, type, historical: false);
}
