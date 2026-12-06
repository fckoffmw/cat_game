using UnityEngine;

namespace Rooftop
{
    [RequireComponent(typeof(PracticeCat), typeof(CharacterController))]
    public sealed class CatVisual : MonoBehaviour
    {
        [SerializeField] Transform visual;
        [SerializeField] Animator animator;
        [SerializeField, Min(0)] float jumpOffset = .2f;
        [SerializeField, Min(.01f)] float offsetSpeed = 2;

        static readonly int Speed = Animator.StringToHash("Speed");
        const float SpeedSmoothing = .08f;
        PracticeCat cat;
        CharacterController controller;
        Vector3 restPosition, previousPosition;
        float offset, planarSpeed;

        void Awake()
        {
            cat = GetComponent<PracticeCat>();
            controller = GetComponent<CharacterController>();
            if (visual) restPosition = visual.localPosition;
        }

        void OnEnable()
        {
            previousPosition = transform.position;
            planarSpeed = 0;
        }

        void LateUpdate()
        {
            Vector3 displacement = transform.position - previousPosition;
            previousPosition = transform.position;
            if (!visual || !cat.IsSpawned) return;

            // Sample the motion shown on screen for both fixed-step players and remote proxies.
            float dt = Time.deltaTime;
            if (animator && dt > 0)
            {
                displacement.y = 0;
                float distance = displacement.magnitude;
                // Ignore spawn/reset warps which would otherwise look like a burst of running.
                float observedSpeed = distance <= Mathf.Max(.75f, 10f * dt) ? distance / dt : 0;
                planarSpeed = Mathf.Lerp(planarSpeed, observedSpeed, 1 - Mathf.Exp(-dt / SpeedSmoothing));
                animator.SetFloat(Speed, planarSpeed);
            }

            bool simulatedLocally = cat.IsServer || cat.IsOwner;
            // Remote proxies have a disabled controller and no replicated grounded field.
            bool onGround = simulatedLocally ? cat.IsGrounded() : Physics.Raycast(
                transform.TransformPoint(controller.center), Vector3.down,
                controller.height * .5f + controller.skinWidth + .05f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            offset = Mathf.MoveTowards(offset, onGround ? 0 : jumpOffset, offsetSpeed * Time.deltaTime);
            visual.localPosition = restPosition + Vector3.up * offset;
        }

        void OnDisable()
        {
            offset = 0;
            if (visual) visual.localPosition = restPosition;
        }
    }
}
