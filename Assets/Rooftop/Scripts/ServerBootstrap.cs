using System;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rooftop
{
    public sealed class ServerBootstrap : MonoBehaviour
    {
        const ushort DefaultGamePort = 7777;
        const ushort DefaultQueryPort = 27015;
        const double ResultsDisplaySeconds = 10;

        NetworkManager manager;
        double restartAt = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var args = Environment.GetCommandLineArgs();
            if (!IsServerLaunch(args)) return;

            var manager = NetworkManager.Singleton;
            if (!manager || !manager.TryGetComponent<RoofConnection>(out _))
            {
                Fail("VentRoof must be the startup scene and have a Session with RoofConnection.");
                return;
            }
            manager.gameObject.AddComponent<ServerBootstrap>();
        }

        static bool IsServerLaunch(string[] args)
        {
            if (Array.IndexOf(args, "-server") >= 0) return true;
            if (Application.isEditor) return false;
#if UNITY_SERVER
            return true;
#else
            // Existing development probes explicitly start their own host or client.
            return Application.isBatchMode && Array.IndexOf(args, "-client") < 0 &&
                Array.IndexOf(args, "-roofProbe") < 0 && Array.IndexOf(args, "-roofMatchProbe") < 0;
#endif
        }

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            bool useSteam = Array.IndexOf(args, "-noSteam") < 0;
            if (!TryReadPort(args, "-roofPort", DefaultGamePort, out ushort gamePort) ||
                !TryReadPort(args, "-steamQueryPort", DefaultQueryPort, out ushort queryPort) ||
                (useSteam && (gamePort == queryPort || queryPort == ushort.MaxValue)))
            {
                Fail("Invalid server ports. Use distinct -roofPort and -steamQueryPort values (Steam query port below 65535).");
                return;
            }

            manager = GetComponent<NetworkManager>();
            foreach (var canvas in GameObject.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                canvas.enabled = false;
            Application.runInBackground = true;
            Application.targetFrameRate = 60;

            // NGO StartServer does not create a host client. Keep PlayerPrefab for remote clients.
            if (!GetComponent<RoofConnection>().StartDedicatedServer(gamePort))
            {
                Fail($"Could not start the dedicated server on UDP {gamePort}.");
                return;
            }
            Debug.Log($"PR7 SERVER_READY scene={SceneManager.GetActiveScene().name} udp={gamePort} host={manager.IsHost} localPlayer={manager.LocalClient?.PlayerObject != null}");
            if (useSteam) gameObject.AddComponent<SteamServerManager>().Register(gamePort, queryPort);
        }

        void Update()
        {
            if (!manager || !manager.IsListening || manager.ShutdownInProgress) return;
            var match = RoofMatch.Instance;
            if (!match || !match.IsSpawned || match.Round.Phase == RoofMatch.Phase.Playing) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (match.Round.Phase == RoofMatch.Phase.Finished)
            {
                if (restartAt < 0) restartAt = now + ResultsDisplaySeconds;
                if (now < restartAt) return;
            }

            if (manager.ConnectedClientsIds.Count >= RoofMatch.MinPlayers && match.TryStartRound())
            {
                restartAt = -1;
                Debug.Log($"PR7 ROUND_STARTED players={match.PlayerCount}");
            }
        }

        static bool TryReadPort(string[] args, string name, ushort fallback, out ushort port)
        {
            int index = Array.IndexOf(args, name);
            port = fallback;
            return index < 0 || (index + 1 < args.Length && ushort.TryParse(args[index + 1], out port) && port != 0);
        }

        static void Fail(string message)
        {
            Debug.LogError("PR7 SERVER_FAILED " + message);
            Application.Quit(1);
        }
    }
}
