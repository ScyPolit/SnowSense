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
        private float lateralSpeed;
        private float verticalVelocity;
        private float sensitivity = 0.5f;
        private bool movementEnabled;
        private ProceduralTrackBuilder track;
        private HapticPolicy haptics;
        public float SpeedMetresPerSecond => new Vector2(lateralSpeed, speed).magnitude;
        public Vector2 LocalPlanarVelocity => new Vector2(lateralSpeed, speed);

        private void Awake() { controller = GetComponent<CharacterController>(); controller.minMoveDistance=0; if (input == null) input = GetComponent<SkiInputReader>(); track = FindFirstObjectByType<ProceduralTrackBuilder>(); haptics = FindFirstObjectByType<HapticPolicy>(); }
        public void SetMovementEnabled(bool value) => movementEnabled = value;
        public void SetMode(SnowSense.Core.SkiMode mode) { maximumSpeed = mode == SnowSense.Core.SkiMode.Tutorial ? 6 : mode == SnowSense.Core.SkiMode.Sport ? 9 : 13; acceleration = mode == SnowSense.Core.SkiMode.Tutorial ? .8f : 1.3f; }
        public void SetSteerSensitivity(float normalized) => sensitivity = Mathf.Lerp(0.45f, 1.35f, Mathf.Clamp01(normalized));
        public void ResetMotion() { speed = lateralSpeed = verticalVelocity = 0f; }

        public static Vector2 AdvancePlanarVelocity(Vector2 velocity, Vector2 poleDrive, float slopeAcceleration, float leanDrag, float brake, float maximumSpeed, float dt)
        {
            // Signed longitudinal speed supports reversing; cross-ski friction still makes side-slipping resistive.
            float poleAcceleration = poleDrive.y * (poleDrive.y < 0 ? 4 : 2.8f);
            float forward = velocity.y + (slopeAcceleration + poleAcceleration) * dt;
            forward = Mathf.MoveTowards(forward, 0, (leanDrag + forward * forward * .003f + brake * 14) * dt);
            float lateral = velocity.x + poleDrive.x * 4 * dt;
            lateral = Mathf.MoveTowards(lateral, 0, (.3f + Mathf.Abs(forward) * .24f + Mathf.Abs(lateral) * .5f + brake * 14) * dt);
            return new Vector2(Mathf.Clamp(lateral, -3.5f, 3.5f), Mathf.Clamp(forward, -3, maximumSpeed));
        }

        private void Update()
        {
            if (!movementEnabled || input == null) return;
            float dt = Time.deltaTime;
            float leanDrag = Mathf.Lerp(.18f, .07f, Mathf.InverseLerp(-1, 1, input.ForwardLean));
            float slopeAcceleration = 0;
            if (Physics.Raycast(transform.position + Vector3.up * .3f, Vector3.down, out var slopeHit, groundProbe, ~0, QueryTriggerInteraction.Ignore))
            {
                var tangentForward = Vector3.ProjectOnPlane(transform.forward, slopeHit.normal).normalized;
                slopeAcceleration = Mathf.Clamp(Vector3.Dot(Vector3.down * 9.81f, tangentForward), -1.5f, 3.8f);
            }
            var velocity = AdvancePlanarVelocity(LocalPlanarVelocity, input.PoleDrive, slopeAcceleration, leanDrag, input.Brake * brakeStrength / 14, maximumSpeed, dt);
            speed = velocity.y; lateralSpeed = velocity.x;
            if (input.PolePushPressed && input.PoleDrive.sqrMagnitude <= .0001f) speed = Mathf.Min(maximumSpeed, speed + poleImpulse);
            float yaw = transform.eulerAngles.y + input.Steer * turnDegreesPerSecond * sensitivity * Mathf.Lerp(.25f, 1, Mathf.Abs(speed) / 7) * dt;
            var center = TrackSampler.Center(track ? track.Layout : null, transform.position.z, out float halfWidth);
            var ahead = TrackSampler.Center(track ? track.Layout : null, transform.position.z + 5, out _);
            var tangent = ahead - center; tangent.y = 0;
            float courseYaw = tangent.sqrMagnitude > .01f ? Quaternion.LookRotation(tangent).eulerAngles.y : 0;
            yaw = courseYaw + Mathf.Clamp(Mathf.DeltaAngle(courseYaw, yaw), -60, 60);
            transform.rotation = Quaternion.Euler(0, yaw, 0); // Headset horizon never inherits slope pitch or roll.
            Vector3 direction = transform.forward, sideways = transform.right;
            if (Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, groundProbe, ~0, QueryTriggerInteraction.Ignore))
            {
                direction = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized;
                sideways = Vector3.ProjectOnPlane(transform.right, hit.normal).normalized;
                verticalVelocity = -2f;
            }
            else verticalVelocity -= gravity * dt;
            Vector3 movement = (direction * speed + sideways * lateralSpeed + Vector3.up * verticalVelocity) * dt;
            var nextCenter = TrackSampler.Center(track ? track.Layout : null, transform.position.z + movement.z, out halfWidth);
            float desiredX = transform.position.x + movement.x;
            float limitedX = Mathf.Clamp(desiredX, nextCenter.x - halfWidth + .7f, nextCenter.x + halfWidth - .7f);
            if (Mathf.Abs(limitedX - desiredX) > .001f) { movement.x = limitedX - transform.position.x; speed = Mathf.Clamp(speed, -3, 3); lateralSpeed = 0; haptics?.Submit(HapticCue.Collision, limitedX > nextCenter.x ? HapticHand.Right : HapticHand.Left); }
            // Keep the skier on the generated snow apron when reversing at the starting area.
            movement.z = Mathf.Max(movement.z, -8 - transform.position.z);
            controller.Move(movement);
        }
    }
}
