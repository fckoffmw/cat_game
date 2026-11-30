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
        internal const uint AppId = 480;
        bool ownsSteamClient;

        public async Task<IReadOnlyList<ServerListing>> SearchAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            EnsureSteamClient();

            using var query = new Internet { AppId = AppId };
            query.AddFilter("gametype", SteamServerBrowser.ProjectTag);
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
                servers.Add(new ServerListing(server.Name, server.Map, server.Address.ToString(),
                    (ushort)server.ConnectionPort, server.Players, server.MaxPlayers,
                    server.Tags ?? Array.Empty<string>(), ping));
            }
            return servers;
        }

        void EnsureSteamClient()
        {
            if (!SteamClient.IsValid)
            {
                try
                {
                    SteamClient.Init(AppId);
                    ownsSteamClient = SteamClient.IsValid;
                }
                catch (Exception error)
                {
                    throw new SteamDiscoveryException("Не удалось подключиться к Steam. Откройте Steam и войдите в аккаунт.", error);
                }
            }

            if (!SteamClient.IsValid || !SteamClient.IsLoggedOn)
                throw new SteamDiscoveryException("Steam недоступен. Откройте Steam и войдите в аккаунт.");
            if (SteamClient.AppId.Value != AppId)
                throw new SteamDiscoveryException("Steam запущен с другим App ID. Перезапустите игру.");
        }

        public void Dispose()
        {
            if (ownsSteamClient && SteamClient.IsValid) SteamClient.Shutdown();
            ownsSteamClient = false;
        }
    }
}
