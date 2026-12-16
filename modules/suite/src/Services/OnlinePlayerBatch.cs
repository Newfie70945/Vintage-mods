using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace BlockLogger.Services;

// Local to one callback. Avoid building an index for the usual single lookup.
internal struct OnlinePlayerBatch
{
    private IPlayer[]? players;
    private Dictionary<string, IServerPlayer>? index;

    internal IServerPlayer? Find(ICoreServerAPI api, string uid)
    {
        if (players == null)
        {
            players = api.World.AllOnlinePlayers;
            foreach (var player in players)
                if (player is IServerPlayer server && string.Equals(server.PlayerUID, uid, StringComparison.OrdinalIgnoreCase))
                    return server;
            return null;
        }
        if (index == null)
        {
            index = new(players.Length, StringComparer.OrdinalIgnoreCase);
            foreach (var player in players)
                if (player is IServerPlayer server && server.PlayerUID is string key)
                    index.TryAdd(key, server);
        }
        return index.GetValueOrDefault(uid);
    }
}
