using System;
using Steamworks;
using UnityEngine;

namespace Rooftop
{
    public sealed class SteamServerManager : MonoBehaviour
    {
        const uint TestAppId = 480;
        const string Tags = "rooftop_catgame_pr7,build_pr7_v1";
        bool initialized;

        internal void Register(ushort gamePort, ushort queryPort)
        {
            if (initialized) return;
            try
            {
                SteamServer.Init(TestAppId, new SteamServerInit("Spacewar", "Rooftop")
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
                SteamServer.GameTags = Tags;
                SteamServer.AdvertiseServer = true; // Facepunch calls SetAdvertiseServerActive(true).
                SteamServer.LogOnAnonymous();
                Debug.Log($"PR7 STEAM_LOGON_REQUESTED appId={TestAppId} gamePort={gamePort} queryPort={queryPort} tags={Tags}");
            }
            catch (Exception error)
            {
                Debug.LogWarning($"PR7 STEAM_INIT_FAILED: {error.Message}. Direct UDP connections remain available.");
                if (initialized) StopSteam();
            }
        }

        void Update()
        {
            if (initialized) SteamServer.RunCallbacks();
        }

        static void OnConnected() => Debug.Log($"PR7 STEAM_CONNECTED steamId={SteamServer.SteamId}");
        static void OnConnectionFailed(Result result, bool retrying) =>
            Debug.LogWarning($"PR7 STEAM_CONNECT_FAILED result={result} retrying={retrying}");
        static void OnDisconnected(Result result) => Debug.LogWarning($"PR7 STEAM_DISCONNECTED result={result}");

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
                SteamServer.AdvertiseServer = false;
                SteamServer.LogOff();
            }
            finally { SteamServer.Shutdown(); }
        }
    }
}
