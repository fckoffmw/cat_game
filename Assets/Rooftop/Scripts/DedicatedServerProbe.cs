#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using Unity.Netcode;
using UnityEngine;

namespace Rooftop
{
    // Runs as a separate player and drives the same input RPCs as keyboard gameplay.
    public sealed class DedicatedServerProbe : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            if (Environment.GetCommandLineArgs().Contains("-roofPR7Probe"))
                new GameObject("Dedicated server verification").AddComponent<DedicatedServerProbe>();
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            Application.targetFrameRate = 60;
            var args = Environment.GetCommandLineArgs();
            string role = Read(args, "-roofPR7Probe", "");
            string endpoint = Read(args, "-roofProbeAddress", "127.0.0.1");
            ushort port = ushort.Parse(Read(args, "-roofPort", "7777"));
            string screenshot = Read(args, "-roofCapture", "");
            var manager = NetworkManager.Singleton;
            if ((role != "A" && role != "B") || !manager.GetComponent<RoofConnection>().StartSession(false, endpoint, port))
                throw new InvalidOperationException("PR7 probe could not start a client.");

            yield return Until(() => manager.IsConnectedClient && manager.LocalClient.PlayerObject, "NGO connection");
            ulong id = manager.LocalClientId;
            var cat = manager.LocalClient.PlayerObject.GetComponent<PracticeCat>();
            var inventory = cat.GetComponent<CatInventory>();
            cat.ProbeInput = true;
            Debug.Log($"PR7 PROBE_JOINED role={role} id={id}");

            yield return Until(() => RoofMatch.Instance && RoofMatch.Instance.IsRoundActive &&
                                    FindObjectsByType<PracticeCat>(FindObjectsSortMode.None).Length == 2, "two players in a round");
            var match = RoofMatch.Instance;
            yield return new WaitForSecondsRealtime(0.5f);
            var other = FindObjectsByType<PracticeCat>(FindObjectsSortMode.None).Single(player => !player.IsOwner);
            var observed = other.transform.position;
            var start = cat.transform.position;
            if (!match.TryGetStanding(id, out var standing)) throw new InvalidOperationException("PR7 probe has no standing.");
            int slot = standing.Slot;
            var box = FindObjectsByType<DeliveryBox>(FindObjectsSortMode.None).Single(item => item.Slot == slot);
            float side = slot == 0 ? -1 : 1;

            yield return Drive(cat, new Vector3(side * 7, 0, 5), () => inventory.HasFish, "pickup");
            if (HorizontalDistance(cat.transform.position, start) < 1)
                throw new InvalidOperationException("PR7 probe did not move its player.");
            yield return Drive(cat, box.transform.position, () => Score(match, id) == 1, "delivery");
            yield return Until(() => HorizontalDistance(other.transform.position, observed) > 1, "replicated peer movement");
            Debug.Log($"PR7 PROBE_MOVEMENT role={role} local_moved=true peer_moved=true");
            ulong otherId = other.OwnerClientId;
            yield return Until(() => Score(match, otherId) >= 1, "replicated peer score");
            Debug.Log($"PR7 PROBE_BOTH_SCORED role={role} own={Score(match, id)} peer={Score(match, otherId)}");
            if (screenshot.Length > 0)
            {
                ScreenCapture.CaptureScreenshot(screenshot);
                yield return new WaitForSecondsRealtime(0.75f);
            }

            if (role == "A")
            {
                // Give client B time to observe the shared scoreboard.
                yield return new WaitForSecondsRealtime(2);
                manager.Shutdown();
                yield return Until(() => !manager.IsListening, "clean client disconnect");
                Debug.Log("PR7 PROBE_LEFT role=A");
            }
            else
            {
                yield return Until(() => match.PlayerCount == 1 && manager.IsConnectedClient, "peer leaves");
                yield return Drive(cat, new Vector3(side * 7, 0, 0), () => inventory.HasFish, "remaining player pickup");
                yield return Drive(cat, box.transform.position, () => Score(match, id) == 2, "remaining player delivery");
                Debug.Log($"PR7 PROBE_SURVIVOR role=B score={Score(match, id)} round={match.Round.Phase}");
                manager.Shutdown();
                yield return Until(() => !manager.IsListening, "clean client disconnect");
            }
            Application.Quit();
        }

        static int Score(RoofMatch match, ulong id) => match.TryGetStanding(id, out var entry) ? entry.Score : -1;

        static float HorizontalDistance(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        static IEnumerator Until(Func<bool> done, string step)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 18;
            while (!done())
            {
                if (Time.realtimeSinceStartupAsDouble > deadline)
                    throw new TimeoutException($"PR7 probe timed out at {step}.");
                yield return null;
            }
        }

        static IEnumerator Drive(PracticeCat cat, Vector3 target, Func<bool> done, string step)
        {
            yield return Until(() =>
            {
                Vector3 delta = target - cat.transform.position;
                cat.ProbeDirection = Vector2.ClampMagnitude(new Vector2(delta.x, delta.z) * 4, 1);
                return done();
            }, step);
            cat.ProbeDirection = Vector2.zero;
        }

        static string Read(string[] args, string name, string fallback)
        {
            int index = Array.IndexOf(args, name);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
        }
    }
}
#endif
