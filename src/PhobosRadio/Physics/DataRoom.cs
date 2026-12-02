using System;

namespace Phobos.Radio.Physics;

/// <summary>What a station has left for data once its calls are served: how many channels side by side, and the share of the time it may use them.</summary>
public readonly record struct DataRoom(int Channels, double Share)
{
    public static readonly DataRoom None = new(0, 0);
    /// <summary>Room that costs nothing: data is not counted.</summary>
    public static readonly DataRoom Unlimited = new(int.MaxValue, 1);

    public bool Any => Channels > 0 && Share > 0;
    /// <summary>Whether data has no channel of its own and runs in the pauses between calls.</summary>
    public bool Pauses => Any && Share < 1;
}

/// <summary>
/// The room a station's channels leave for data (Radio 0.150.0; docs/development/radio-data-links.md, DL7 and "The hard-core mode"; the owner's
/// card of 3 Dec 2026, "Yes, one setting for both"). Game-free. Data is served last: it has the channels no call holds, side by side, and a modem
/// narrower than they are takes only what it needs. With every channel held it runs in the pauses of the quietest one, as packet radio listens
/// before it sends: a channel that two of five radios share is quiet three fifths of the time. So a call never waits for data.
/// </summary>
public static class DataRoomRule
{
    /// <summary>The room now. In steps, data takes one channel whatever its modem; at one speed, none is counted.</summary>
    public static DataRoom Of(DataSpeedChoice choice, int channels, int heldByCalls, int heldByData, bool pausesTaken, double quietest)
    {
        if (channels <= 0) return DataRoom.None;
        if (choice == DataSpeedChoice.Fixed) return DataRoom.Unlimited;
        int free = channels - heldByCalls - heldByData;
        if (free > 0) return new DataRoom(choice == DataSpeedChoice.Steps ? 1 : free, 1);
        return pausesTaken || quietest <= 0 ? DataRoom.None : new DataRoom(1, Math.Min(1, quietest));
    }

    /// <summary>The share of the time the quietest of a kind's channels stands idle between its radios' turns; nothing with none in use.</summary>
    public static double Quietest(int served, KindShape shape)
    {
        double most = 0;
        foreach (ChannelUse use in Channels.UsesOf(served, shape, 0)) most = Math.Max(most, 1.0 - (double)use.Sharing / use.Turns);
        return most;
    }

    /// <summary>The channels a transfer holds while it runs: what its modem's width needs of the room, one in steps, none in pauses or uncounted.</summary>
    public static int Takes(DataSpeedChoice choice, double widthHz, double channelWidthHz, DataRoom room) =>
        choice == DataSpeedChoice.Fixed || !room.Any || room.Pauses ? 0
            : choice == DataSpeedChoice.Steps ? 1 : Math.Min(room.Channels, Channels.PerUse(widthHz, channelWidthHz));
}
