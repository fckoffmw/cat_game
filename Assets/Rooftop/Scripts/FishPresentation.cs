using UnityEngine;

namespace Rooftop
{
    public sealed class FishPresentation : MonoBehaviour
    {
        [SerializeField] Transform model;

#if !UNITY_SERVER
        const float DegreesPerSecond = 72f;
        const float BobAmplitude = .065f;
        Vector3 restPosition;
        Quaternion restRotation;
        float phase;

        void Awake()
        {
            restPosition = model.localPosition;
            restRotation = model.localRotation;
            Vector3 spawn = transform.position;
            phase = Mathf.Repeat(spawn.x * 23.7f + spawn.z * 49.3f, 360f);
        }

        void LateUpdate()
        {
            float seconds = Time.time;
            float wave = Mathf.Sin(seconds * 3.2f + phase * Mathf.Deg2Rad);
            model.localPosition = restPosition + Vector3.up * (wave * BobAmplitude);
            model.localRotation = Quaternion.Euler(0, seconds * DegreesPerSecond + phase, wave * 5f) * restRotation;
        }
#endif
    }
}
