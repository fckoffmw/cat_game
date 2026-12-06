using System;
using TMPro;
using Unity.Netcode;
using UnityEngine;

namespace Rooftop.UI
{
    [RequireComponent(typeof(CanvasGroup), typeof(AudioSource))]
    public sealed class RoundCountdownUI : MonoBehaviour
    {
        const int CountdownSeconds = 5;
        static readonly string[] Digits = { "", "1", "2", "3", "4", "5" };
        static readonly Color Warm = new(1f, .79f, .43f);
        static readonly Color Urgent = new(1f, .50f, .40f);

        [SerializeField] TMP_Text digit;
        CanvasGroup card;
        AudioSource cueSource;
        AudioClip cue;
        RoofMatch cuedMatch;
        double cuedDeadline;
        int displayedSeconds;

        void Awake()
        {
            card = GetComponent<CanvasGroup>();
            card.alpha = 0;
            cueSource = GetComponent<AudioSource>();
            cueSource.playOnAwake = false;
            cueSource.spatialBlend = 0;
#if UNITY_SERVER
            enabled = false;
#endif
        }

        void Update()
        {
            var manager = NetworkManager.Singleton;
            var match = RoofMatch.Instance;
            if (!manager || !manager.IsConnectedClient || !match || !match.IsSpawned ||
                match.Round.Phase != RoofMatch.Phase.Playing)
            {
                Hide();
                cuedMatch = null;
                if (cueSource.isPlaying) cueSource.Stop();
                return;
            }

            double remaining = match.TimeRemaining;
            if (remaining <= 0 || remaining > CountdownSeconds)
            {
                Hide();
                return;
            }

            int seconds = (int)Math.Ceiling(remaining);
            if (displayedSeconds != seconds)
            {
                displayedSeconds = seconds;
                digit.text = Digits[seconds];
                digit.color = seconds <= 2 ? Urgent : Warm;
            }
            card.alpha = 1;
            float elapsed = (float)(seconds - remaining);
            float pulse = 1f + .18f * (1f - Mathf.SmoothStep(0f, 1f, elapsed / .2f));
            digit.rectTransform.localScale = Vector3.one * pulse;

            if (cuedMatch != match || cuedDeadline != match.Round.EndsAt)
            {
                cuedMatch = match;
                cuedDeadline = match.Round.EndsAt;
                if (!cue) cue = CreateCue();
                cueSource.PlayOneShot(cue);
            }
        }

        void Hide()
        {
            if (displayedSeconds == 0) return;
            displayedSeconds = 0;
            card.alpha = 0;
            digit.rectTransform.localScale = Vector3.one;
        }

        void OnDisable()
        {
            Hide();
            if (cueSource) cueSource.Stop();
        }

        void OnDestroy()
        {
            if (cue) Destroy(cue);
        }

        static AudioClip CreateCue()
        {
            const int sampleRate = 24000;
            const float length = .2f;
            var samples = new float[(int)(sampleRate * length)];
            for (int i = 0; i < samples.Length; ++i)
            {
                float time = (float)i / sampleRate;
                float envelope = Mathf.Min(1f, time / .012f) * Mathf.Pow(1f - time / length, 2f);
                samples[i] = envelope * (Mathf.Sin(time * 2f * Mathf.PI * 660f) * .17f +
                    Mathf.Sin(time * 2f * Mathf.PI * 990f) * .035f);
            }
            var clip = AudioClip.Create("Round countdown cue", samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
