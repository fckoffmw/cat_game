using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Steamworks;
using Steamworks.ServerList;

namespace Rooftop.UI
{
    internal sealed class SteamDiscoveryException : Exception
    {
        public SteamDiscoveryException(string message, Exception cause = null) : base(message, cause) { }
    }

    internal sealed class SteamServerDirectory : IServerDirectory, IDisposable
    {
        bool ownsSteamClient;

        public async Task<IReadOnlyList<ServerListing>> SearchAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            EnsureAvailable();

            using var query = new Internet { AppId = SteamServerManager.AppId };
            query.AddFilter("gametype", SteamServerManager.ProjectTag);
            var pending = query.RunQueryAsync(10);
            // Unity cancels from the UI thread. Dispose cancels and releases the native query.
            using var cancellation = token.Register(query.Dispose);
            bool completed = await pending;
            token.ThrowIfCancellationRequested();
            if (!completed || !SteamClient.IsValid || !SteamClient.IsLoggedOn)
                throw new SteamDiscoveryException("Steam прервал поиск. Проверьте подключение и попробуйте снова.");

            var servers = new List<ServerListing>();
            foreach (var server in query.Responsive)
            {
                if (server.Address == null || server.ConnectionPort < 1 || server.ConnectionPort > ushort.MaxValue)
                    continue;
                int? ping = server.Ping >= 0 && server.Ping < int.MaxValue ? server.Ping : null;
                var tags = server.Tags ?? Array.Empty<string>();
                int players = server.Players;
                foreach (var tag in tags)
                {
                    const string prefix = SteamServerManager.PlayerCountPrefix;
                    if (tag.StartsWith(prefix, StringComparison.Ordinal) &&
                        int.TryParse(tag.Substring(prefix.Length), out int count) && count >= 0)
                        players = count;
                }
                servers.Add(new ServerListing(server.Name, server.Map, server.Address.ToString(),
                    (ushort)server.ConnectionPort, players, server.MaxPlayers, tags, ping));
            }
            return servers;
        }

        internal void EnsureAvailable()
        {
            if (!SteamClient.IsValid)
            {
                try
                {
                    SteamClient.Init(SteamServerManager.AppId);
                    ownsSteamClient = SteamClient.IsValid;
                }
                catch (Exception error)
                {
                    throw new SteamDiscoveryException("Не удалось подключиться к Steam. Откройте Steam и войдите в аккаунт.", error);
                }
            }

            if (!SteamClient.IsValid || !SteamClient.IsLoggedOn)
                throw new SteamDiscoveryException("Steam недоступен. Откройте Steam и войдите в аккаунт.");
            if (SteamClient.AppId.Value != SteamServerManager.AppId)
                throw new SteamDiscoveryException("Steam запущен с другим App ID. Перезапустите игру.");
        }

        public void Dispose()
        {
            if (ownsSteamClient && SteamClient.IsValid) SteamClient.Shutdown();
            ownsSteamClient = false;
        }
    }
}
