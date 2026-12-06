using System.Threading;
using System.Threading.Tasks;
using Unity.Netcode;
using UnityEngine;

namespace Rooftop.UI
{
    internal sealed class SteamClientSession : IClientSession
    {
        readonly SteamServerDirectory directory;

        internal SteamClientSession(SteamServerDirectory directory) => this.directory = directory;

        public async Task<SessionJoinResult> JoinAsync(ServerListing server, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            directory.EnsureAvailable();
            var manager = NetworkManager.Singleton;
            if (!manager || !manager.TryGetComponent<RoofConnection>(out var connection))
                throw new SteamDiscoveryException("Не найден игровой сетевой компонент.");
            if (manager.IsListening || manager.ShutdownInProgress)
                throw new SteamDiscoveryException("Предыдущее соединение ещё активно. Повторите попытку.");

            string disconnectReason = null;
            bool disconnected = false;
            bool started = false;
            bool joined = false;
            void OnDisconnect(ulong _)
            {
                disconnected = true;
                disconnectReason = manager.DisconnectReason;
            }
            manager.OnClientDisconnectCallback += OnDisconnect;
            try
            {
                started = connection.StartSteamClient(server.Host, server.GamePort);
                if (!started) return SessionJoinResult.ServerUnavailable;
                double deadline = Time.realtimeSinceStartupAsDouble + 15;
                while (!manager.IsConnectedClient && !disconnected && manager.IsListening &&
                       !manager.ShutdownInProgress && Time.realtimeSinceStartupAsDouble < deadline)
                {
                    token.ThrowIfCancellationRequested();
                    await Task.Yield();
                }
                token.ThrowIfCancellationRequested();
                joined = manager.IsConnectedClient && !manager.ShutdownInProgress;
                if (!joined)
                {
                    string message = disconnected
                        ? "Сервер отклонил подключение или связь прервана. Обновите список."
                        : "Сервер не подтвердил вход за 15 секунд. Обновите список.";
                    if (!string.IsNullOrWhiteSpace(disconnectReason)) message += "\n" + disconnectReason;
                    throw new SteamDiscoveryException(message);
                }
                Debug.Log($"PR7 STEAM_JOINED ngoClient={manager.LocalClientId} endpoint={server.Host}:{server.GamePort}");
                return SessionJoinResult.Connected;
            }
            finally
            {
                manager.OnClientDisconnectCallback -= OnDisconnect;
                if (started && !joined && manager && manager.IsListening) manager.Shutdown();
            }
        }

        public async Task LeaveAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var manager = NetworkManager.Singleton;
            if (!manager || !(manager.NetworkConfig.NetworkTransport is SteamSocketsTransport)) return;
            manager.Shutdown();
            while (manager && manager.IsListening)
            {
                token.ThrowIfCancellationRequested();
                await Task.Yield();
            }
        }
    }
}
