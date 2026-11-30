using System;
using Steamworks;
using Unity.Netcode;
using UnityEngine;

namespace Rooftop
{
    public sealed class SteamServerManager : MonoBehaviour
    {
        internal const uint AppId = 480;
        internal const string ProjectTag = "rooftop_catgame_pr7";
        internal const string BuildTag = "build_pr7_v1";
        internal const string PlayerCountPrefix = "rooftop_players_";
        const string Tags = ProjectTag + "," + BuildTag;
        bool initialized;
        int publishedPlayers = -1;

        internal bool Initialize(ushort gamePort, ushort queryPort)
        {
            if (initialized) return true;
            try
            {
                SteamServer.Init(AppId, new SteamServerInit("Spacewar", "Rooftop")
                {
                    GamePort = gamePort,
                    QueryPort = queryPort,
                    DedicatedServer = true,
                    Secure = false
                }, asyncCallbacks: false);
                initialized = true;

                SteamServer.OnSteamServersConnected += OnConnected;
                SteamServer.OnSteamServerConnectFailure += OnConnectionFailed;
                SteamServer.OnSteamServersDisconnected += OnDisconnected;
                SteamServer.ServerName = "Rooftop";
                SteamServer.MapName = "VentRoof";
                SteamServer.MaxPlayers = RoofMatch.MaxPlayers;
                SteamServer.SetKey("game_mode", "fish_delivery");
                PublishPlayers(0);
                SteamServer.AdvertiseServer = false;
                Debug.Log($"PR7 STEAM_INITIALIZED appId={AppId} gamePort={gamePort} queryPort={queryPort} tags={Tags}");
                return true;
            }
            catch (Exception error)
            {
                Debug.LogError($"PR7 STEAM_INIT_FAILED {error.Message}");
                if (initialized) StopSteam();
                return false;
            }
        }

        internal void Register()
        {
            SteamServer.LogOnAnonymous();
            Debug.Log($"PR7 STEAM_LOGON_REQUESTED appId={AppId} tags={Tags}");
        }

        void Update()
        {
            if (!initialized) return;
            SteamServer.RunCallbacks();
            var manager = NetworkManager.Singleton;
            if (manager && manager.IsListening) PublishPlayers(manager.ConnectedClientsIds.Count);
        }

        void PublishPlayers(int count)
        {
            if (count == publishedPlayers) return;
            SteamServer.GameTags = $"{Tags},{PlayerCountPrefix}{count}";
            publishedPlayers = count;
        }

        static void OnConnected()
        {
            SteamServer.AdvertiseServer = true;
            SteamServer.ForceHeartbeat();
            Debug.Log($"PR7 STEAM_CONNECTED steamId={SteamServer.SteamId} publicIp={SteamServer.PublicIp}");
        }
        static void OnConnectionFailed(Result result, bool retrying) =>
            Debug.LogWarning($"PR7 STEAM_CONNECT_FAILED result={result} retrying={retrying}");
        static void OnDisconnected(Result result) => Debug.LogWarning($"PR7 STEAM_DISCONNECTED result={result}");

        void OnApplicationQuit() => StopSteam();
        void OnDestroy() => StopSteam();

        void StopSteam()
        {
            if (!initialized) return;
            initialized = false;
            SteamServer.OnSteamServersConnected -= OnConnected;
            SteamServer.OnSteamServerConnectFailure -= OnConnectionFailed;
            SteamServer.OnSteamServersDisconnected -= OnDisconnected;
            try
            {
                GetComponent<SteamSocketsTransport>()?.Shutdown();
                SteamServer.AdvertiseServer = false;
                SteamServer.LogOff();
            }
            finally
            {
                SteamServer.Shutdown();
                Debug.Log("PR7 STEAM_STOPPED");
            }
        }
    }
}
