using SnowSense.Input;
using SnowSense.Track;
using SnowSense.Haptics;
using UnityEngine;

namespace SnowSense.Gameplay
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class SkiMotor : MonoBehaviour
    {
        [SerializeField] private SkiInputReader input;
        [SerializeField] private float acceleration = 6f;
        [SerializeField] private float maximumSpeed = 20f;
        [SerializeField] private float turnDegreesPerSecond = 70f;
        [SerializeField] private float brakeStrength = 14f;
        [SerializeField] private float poleImpulse = 2.5f;
        [SerializeField] private float gravity = 12f;
        [SerializeField] private float groundProbe = 1.6f;
        private CharacterController controller;
        private float speed;
        private float verticalVelocity;
        private float sensitivity = 0.5f;
        private bool movementEnabled;
        private ProceduralTrackBuilder track;
        private HapticPolicy haptics;
        public float SpeedMetresPerSecond => speed;

        private void Awake() { controller = GetComponent<CharacterController>(); if (input == null) input = GetComponent<SkiInputReader>(); track = FindFirstObjectByType<ProceduralTrackBuilder>(); haptics = FindFirstObjectByType<HapticPolicy>(); }
        public void SetMovementEnabled(bool value) => movementEnabled = value;
        public void SetMode(SnowSense.Core.SkiMode mode) { maximumSpeed = mode == SnowSense.Core.SkiMode.Tutorial ? 6 : mode == SnowSense.Core.SkiMode.Sport ? 9 : 13; acceleration = mode == SnowSense.Core.SkiMode.Tutorial ? .8f : 1.3f; }
        public void SetSteerSensitivity(float normalized) => sensitivity = Mathf.Lerp(0.45f, 1.35f, Mathf.Clamp01(normalized));
        public void ResetMotion() { speed = 0f; verticalVelocity = 0f; }

        private void Update()
        {
            if (!movementEnabled || input == null) return;
            float dt = Time.deltaTime;
            speed = Mathf.MoveTowards(speed, maximumSpeed, acceleration * dt);
            speed = Mathf.MoveTowards(speed, 0f, input.Brake * brakeStrength * dt);
            if (input.PolePushPressed) speed = Mathf.Min(maximumSpeed, speed + poleImpulse);
            float yaw = transform.eulerAngles.y + input.Steer * turnDegreesPerSecond * sensitivity * dt;
            var center = TrackSampler.Center(track ? track.Layout : null, transform.position.z, out float halfWidth);
            var ahead = TrackSampler.Center(track ? track.Layout : null, transform.position.z + 5, out _);
            var tangent = ahead - center; tangent.y = 0;
            float courseYaw = tangent.sqrMagnitude > .01f ? Quaternion.LookRotation(tangent).eulerAngles.y : 0;
            yaw = courseYaw + Mathf.Clamp(Mathf.DeltaAngle(courseYaw, yaw), -60, 60);
            transform.rotation = Quaternion.Euler(0, yaw, 0); // Headset horizon never inherits slope pitch or roll.
            Vector3 direction = transform.forward;
            if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, groundProbe, ~0, QueryTriggerInteraction.Ignore))
            {
                direction = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized;
                verticalVelocity = -2f;
            }
            else verticalVelocity -= gravity * dt;
            Vector3 movement = (direction * speed + Vector3.up * verticalVelocity) * dt;
            var nextCenter = TrackSampler.Center(track ? track.Layout : null, transform.position.z + movement.z, out halfWidth);
            float desiredX = transform.position.x + movement.x;
            float limitedX = Mathf.Clamp(desiredX, nextCenter.x - halfWidth + .7f, nextCenter.x + halfWidth - .7f);
            if (Mathf.Abs(limitedX - desiredX) > .001f) { movement.x = limitedX - transform.position.x; speed = Mathf.Min(speed, 3); haptics?.Submit(HapticCue.Collision, limitedX > nextCenter.x ? HapticHand.Right : HapticHand.Left); }
            controller.Move(movement);
        }
    }
}
