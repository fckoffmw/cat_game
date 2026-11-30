using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Rooftop.UI
{
    internal sealed class ServerListing
    {
        public ServerListing(string name, string map, string host, ushort gamePort, int players,
            int capacity, IReadOnlyList<string> tags, int? ping = null)
        {
            Name = name;
            Map = map;
            Host = host;
            GamePort = gamePort;
            Players = players;
            Capacity = capacity;
            Tags = tags;
            Ping = ping;
        }

        public string Name { get; }
        public string Map { get; }
        public string Host { get; }
        public ushort GamePort { get; }
        public int Players { get; }
        public int Capacity { get; }
        public IReadOnlyList<string> Tags { get; }
        public int? Ping { get; }
        public bool IsFull => Players >= Capacity;
    }

    internal interface IServerDirectory
    {
        Task<IReadOnlyList<ServerListing>> SearchAsync(CancellationToken token);
    }

    internal enum SessionJoinResult
    {
        Connected,
        ServerUnavailable
    }

    internal interface IClientSession
    {
        Task<SessionJoinResult> JoinAsync(ServerListing server, CancellationToken token);
        Task LeaveAsync(CancellationToken token);
    }

    internal sealed class PreviewClientSession : IClientSession
    {
        internal const ushort UnavailablePort = 7780;

        public async Task<SessionJoinResult> JoinAsync(ServerListing server, CancellationToken token)
        {
            await Task.Delay(450, token);
            return server.GamePort == UnavailablePort
                ? SessionJoinResult.ServerUnavailable
                : SessionJoinResult.Connected;
        }

        public Task LeaveAsync(CancellationToken token) => Task.Delay(250, token);
    }

    internal sealed class PreviewServerDirectory : IServerDirectory
    {
        readonly ServerListing[] servers =
        {
            new("Rooftop", "VentRoof", "127.0.0.1", 7777, 1, 3,
                new[] { SteamServerManager.ProjectTag, SteamServerManager.BuildTag }),
            new("Rooftop (заполнен)", "VentRoof", "127.0.0.1", 7778, 3, 3,
                new[] { SteamServerManager.ProjectTag, SteamServerManager.BuildTag }),
            new("Rooftop (недоступен)", "VentRoof", "127.0.0.1", PreviewClientSession.UnavailablePort, 0, 3,
                new[] { SteamServerManager.ProjectTag, SteamServerManager.BuildTag }),
            new("Rooftop (старая версия)", "VentRoof", "127.0.0.1", 7779, 0, 3,
                new[] { SteamServerManager.ProjectTag, "build_pr6" })
        };

        public async Task<IReadOnlyList<ServerListing>> SearchAsync(CancellationToken token)
        {
            await Task.Delay(350, token);
            return servers;
        }
    }
}
