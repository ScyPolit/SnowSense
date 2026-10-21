using System;
using SnowSense.Core;
using SnowSense.Haptics;
using UnityEngine;

namespace SnowSense.Input
{
    public enum BodyControlSource { Joystick, Headset, None }

    [Serializable]
    public sealed class PoleCalibration
    {
        public bool directionReady, heightReady;
        public float leftLength, rightLength, eyeHeight;
        public Vector3 neutralHead, forward = Vector3.forward;
        public Quaternion neutralHeadRotation = Quaternion.identity;
        public Vector3 leftAxis = Vector3.down, rightAxis = Vector3.down;
        public bool Ready => directionReady && heightReady;
    }

    [Serializable]
    public sealed class PoleContactState
    {
        public bool tracked, touching;
        public float clearance, snowClearance, angleDegrees, push, resistance;
        public Vector2 drive;
        public Vector3 tip, surface, normal = Vector3.up;
    }

    /// <summary>Measured pole lengths and tracked-space strokes. Virtual locomotion never generates a stroke.</summary>
    [DefaultExecutionOrder(-220)]
    public sealed class PoleSkiController : MonoBehaviour
    {
        public XRDeviceBridge devices;
        public Transform leftVisual, rightVisual;
        public HapticPolicy haptics;
        public PoleCalibration Calibration { get; } = new();
        public PoleContactState Left { get; } = new();
        public PoleContactState Right { get; } = new();
        public BodyControlSource BodySource = BodyControlSource.Joystick;
        [Range(0,1)] public float BodySensitivity = .5f;
        [Range(.5f,2)] public float Strength = 1;
        public float RollDegrees { get; private set; }
        public float PitchDegrees { get; private set; }
        public float Steering { get; private set; }
        public float Braking { get; private set; }
        public float Propulsion { get; private set; }
        // Local skier space: X right, Y forward. Physical pole reaction is opposite the tracked stroke.
        public Vector2 Drive { get; private set; }
        public bool StrokeStarted { get; private set; }
        public float FloorOffsetMetres { get; private set; }
        public string CalibrationMessage { get; private set; } = "请先记录方向，再让两根实体杖竖直触地并记录高度";
        private Vector3 previousLeft, previousRight;
        private bool hadLeft, hadRight;
        private float nextLeftContact, nextRightContact, previousPush;
        private readonly RaycastHit[] groundHits = new RaycastHit[12];

        public bool CaptureDirection()
        {
            Calibration.directionReady=Calibration.heightReady=false;
            if (!ReadyTracking()) return Fail("等待头显与左右手柄稳定追踪");
            var head = devices.headCamera.transform;
            var forward = Vector3.ProjectOnPlane(head.localRotation * Vector3.forward, Vector3.up);
            if (forward.sqrMagnitude < .2f) return Fail("请平视希望作为前方的方向");
            Calibration.forward = forward.normalized;
            Calibration.neutralHead = head.localPosition;
            Calibration.neutralHeadRotation = head.localRotation;
            Calibration.directionReady = true;
            Calibration.heightReady = false;
            CalibrationMessage = "方向已记录。请将双杖竖直，真实杆尖轻触地面，然后记录高度";
            return true;
        }

        public bool CaptureHeight()
        {
            Calibration.heightReady=false;
            if (!Calibration.directionReady) return Fail("请先记录方向");
            if (!ReadyTracking()) return Fail("等待头显与左右手柄稳定追踪");
            if (!devices.FloorOriginAvailable) return Fail("未取得地面基准，请先在 SteamVR / PICO 中设置地面高度");
            float left = devices.Left.position.y, right = devices.Right.position.y;
            float eye = devices.headCamera.transform.localPosition.y;
            if (!ValidLength(left) || !ValidLength(right) || eye < .55f || eye > 2.4f)
                return Fail("测量高度不合理，请确认地面基准及双杖杆尖触地后重试");
            if (Mathf.Abs(left - right) > .55f) return Fail("左右高度相差较大，请让两根杖都竖直触地后重试");
            Calibration.leftLength = left; Calibration.rightLength = right; Calibration.eyeHeight = eye;
            // At this moment both physical shafts point down. This also calibrates each controller mount angle.
            Calibration.leftAxis = Quaternion.Inverse(devices.Left.rotation) * Vector3.down;
            Calibration.rightAxis = Quaternion.Inverse(devices.Right.rotation) * Vector3.down;
            Calibration.heightReady = true;
            hadLeft = hadRight = false;
            CalibrationMessage = $"已校准：左杆 {left:0.00} m / 右杆 {right:0.00} m，眼高 {eye:0.00} m";
            return true;
        }
        public static bool ValidLength(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value >= .25f && value <= 2.05f;
        private bool ReadyTracking() => devices && devices.HeadTracked && devices.Left.tracked && devices.Right.tracked && devices.headCamera;
        private bool Fail(string message) { CalibrationMessage = message; return false; }

        public void ApplyRigCalibration()
        {
            if (!Calibration.Ready || !devices || !devices.headCamera) return;
            var offset = devices.headCamera.transform.parent;
            var rotation = Quaternion.Inverse(Quaternion.LookRotation(Calibration.forward, Vector3.up));
            var horizontal = Calibration.neutralHead; horizontal.y = 0;
            offset.localRotation = rotation;
            offset.localPosition = -(rotation * horizontal);
            hadLeft = hadRight = false;
        }

        private void Update()
        {
            if (!devices) devices = GetComponent<XRDeviceBridge>();
            if (!devices) return;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, .001f, .1f);
            Vector2 body = Vector2.zero;
            if (Calibration.Ready && devices.HeadTracked)
            {
                if (BodySource == BodyControlSource.Joystick) body = CombineSticks(devices.Left.stick, devices.Right.stick);
                else if (BodySource == BodyControlSource.Headset)
                {
                    var delta = Quaternion.Inverse(Calibration.neutralHeadRotation) * devices.headCamera.transform.localRotation;
                    var angles = delta.eulerAngles;
                    var right = Vector3.Cross(Vector3.up, Calibration.forward);
                    float lean = Vector3.Dot(devices.headCamera.transform.localPosition - Calibration.neutralHead, right) / Mathf.Max(.12f, Calibration.eyeHeight * .13f);
                    body = new Vector2(-Mathf.DeltaAngle(0, angles.z) / 18 + lean * .55f, Mathf.DeltaAngle(0, angles.x) / 22);
                }
            }
            body = Vector2.ClampMagnitude(body * Mathf.Lerp(.6f,1.4f,BodySensitivity), 1);
            RollDegrees = Mathf.Lerp(RollDegrees, body.x * 18, 1 - Mathf.Exp(-dt * 8));
            PitchDegrees = Mathf.Lerp(PitchDegrees, body.y * 22, 1 - Mathf.Exp(-dt * 8));
            StrokeStarted = false; Propulsion = Braking = Steering = 0; Drive = Vector2.zero;
            if (Calibration.Ready)
            {
                Evaluate(devices.Left, devices.leftHand, Calibration.leftLength, Calibration.leftAxis, Left, ref previousLeft, ref hadLeft, ref nextLeftContact, HapticHand.Left, dt);
                Evaluate(devices.Right, devices.rightHand, Calibration.rightLength, Calibration.rightAxis, Right, ref previousRight, ref hadRight, ref nextRightContact, HapticHand.Right, dt);
                if (!devices.UiActive && devices.HeadTracked)
                {
                    Drive = ComposeDrive(Left.drive, Right.drive, Strength);
                    Propulsion = Mathf.Max(0, Drive.y);
                    Braking = Mathf.Clamp01((Left.resistance + Right.resistance) * .5f + Mathf.Max(0, -PitchDegrees / 22) * .18f);
                    Steering = ContactSteering(RollDegrees/18,Left.push,Right.push,Left.resistance,Right.resistance);
                    StrokeStarted = Drive.magnitude > .3f && previousPush <= .3f;
                }
                UpdateVisual(leftVisual, devices.leftHand, Left, Calibration.leftLength);
                UpdateVisual(rightVisual, devices.rightHand, Right, Calibration.rightLength);
            }
            previousPush = Drive.magnitude;
        }

        public static Vector2 CombineSticks(Vector2 left, Vector2 right)
        {
            bool l = left.sqrMagnitude > .0064f, r = right.sqrMagnitude > .0064f;
            return l && r ? (left + right) * .5f : l ? left : r ? right : Vector2.zero;
        }
        public static Vector2 ComposeDrive(Vector2 left, Vector2 right, float strength)
            => Vector2.ClampMagnitude((left + right) * (float.IsFinite(strength) ? Mathf.Clamp(strength, .5f, 2) : 1), 3);
        private void LateUpdate()
        {
            if(!Calibration.Ready || !devices || devices.UiActive || !devices.headCamera) return;
            if(!TryGround(transform.position+Vector3.up*.5f,2,out var ground)) return;
            // CharacterController skin clearance is not the physical tracking floor.
            FloorOffsetMetres=ground.point.y-transform.position.y;
            var offset=devices.headCamera.transform.parent; var position=offset.localPosition; position.y=FloorOffsetMetres; offset.localPosition=position;
        }
        private bool TryGround(Vector3 origin,float distance,out RaycastHit hit)
        {
            int count=Physics.RaycastNonAlloc(origin,Vector3.down,groundHits,distance,~0,QueryTriggerInteraction.Ignore);
            hit=default;float nearest=float.MaxValue;
            for(int i=0;i<count;i++) {var candidate=groundHits[i];if(candidate.collider.transform.IsChildOf(transform)||candidate.normal.y<.4f||candidate.distance>=nearest)continue;nearest=candidate.distance;hit=candidate;}
            return nearest<float.MaxValue;
        }
        public static float PhysicalTipClearance(Vector3 position,Quaternion rotation,Vector3 axis,float length) => (position+rotation*axis*length).y;
        public static float ContactSteering(float roll,float leftPush,float rightPush,float leftDrag,float rightDrag) => Mathf.Clamp(roll*.85f+(leftPush-rightPush)*.45f+(rightDrag-leftDrag)*.75f,-1,1);
        public static float ContactResistance(float angle,float forward,float pressure,float push,float clearance)
        {
            float load=Mathf.Lerp(.7f,1,Mathf.InverseLerp(.04f,-.04f,clearance));
            return Mathf.Clamp01((Mathf.Lerp(.34f,.44f,angle/72)+Mathf.InverseLerp(.1f,.65f,forward)*.65f)*pressure*load*Mathf.Clamp01(1-push*3));
        }

        private void Evaluate(XRDeviceBridge.HandState hand, Transform pose, float length, Vector3 axis,
            PoleContactState contact, ref Vector3 previous, ref bool hadPrevious, ref float nextContact, HapticHand side, float dt)
        {
            bool wasTouching = contact.touching;
            contact.tracked = hand.tracked; contact.touching = false; contact.push = contact.resistance = 0; contact.drive = Vector2.zero;
            if (!hand.tracked || !pose) { hadPrevious = false; return; }
            var localVelocity = hadPrevious ? (hand.position - previous) / dt : Vector3.zero;
            previous = hand.position; hadPrevious = true;
            // Reject tracking jumps and resets instead of applying a propulsion spike.
            if (localVelocity.sqrMagnitude > 16) localVelocity = Vector3.zero;
            var worldAxis = pose.parent.TransformDirection(hand.rotation * axis).normalized;
            contact.tip = pose.position + worldAxis * length;
            contact.angleDegrees = Vector3.Angle(worldAxis, Vector3.down);
            contact.clearance = 100;
            if(!TryGround(contact.tip+Vector3.up*.65f,1.25f,out var hit)) return;
            contact.surface = hit.point; contact.normal = hit.normal;
            contact.snowClearance=Vector3.Dot(contact.tip-hit.point,hit.normal);
            // Real floor contact drives the input. Snow slope is projected separately for the visual tip.
            contact.clearance = PhysicalTipClearance(hand.position,hand.rotation,axis,length);
            contact.touching = contact.clearance >= -.12f && contact.clearance <= (wasTouching ? .085f : .045f) && Mathf.Abs(contact.snowClearance)<.5f && contact.angleDegrees < 72;
            if (!contact.touching || devices.UiActive) return;
            var forward = Calibration.forward;
            // A tracked mounted pole is already held. The grip button adds pressure, never gates contact.
            float grip = Mathf.Lerp(.65f,1,Mathf.Clamp01(Mathf.Max(hand.grip,hand.gripButton?1:0)));
            contact.drive = StrokeDrive(localVelocity, forward, grip, contact.clearance, contact.angleDegrees);
            contact.push = Mathf.Max(0, contact.drive.y);
            var tipFromHand = transform.InverseTransformDirection(worldAxis);
            contact.resistance = ContactResistance(contact.angleDegrees,tipFromHand.z,grip,contact.drive.magnitude,contact.clearance);
            if (!wasTouching && Time.unscaledTime >= nextContact)
            {
                nextContact = Time.unscaledTime + .18f;
                haptics?.Submit(HapticCue.PoleContact, side);
            }
        }

        public static float StrokePower(Vector3 trackedVelocity, Vector3 forward, float grip, float clearance, float angle)
            => Mathf.Max(0, StrokeDrive(trackedVelocity, forward, grip, clearance, angle).y);

        public static Vector2 StrokeDrive(Vector3 trackedVelocity, Vector3 forward, float grip, float clearance, float angle)
        {
            if (!float.IsFinite(trackedVelocity.sqrMagnitude) || trackedVelocity.sqrMagnitude > 16 || clearance > .085f || clearance < -.32f || angle >= 72) return Vector2.zero;
            forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .5f) return Vector2.zero;
            var right = Vector3.Cross(Vector3.up, forward);
            var reaction = new Vector2(-Vector3.Dot(trackedVelocity, right), -Vector3.Dot(trackedVelocity, forward));
            float magnitude = reaction.magnitude;
            if (magnitude <= .09f) return Vector2.zero;
            float purchase = Mathf.InverseLerp(.045f, -.06f, clearance) * Mathf.Clamp01((75 - angle) / 45);
            return reaction / magnitude * Mathf.Min(magnitude - .09f, 2) * Mathf.Clamp01(grip) * Mathf.Max(.55f, purchase);
        }

        private void UpdateVisual(Transform visual, Transform hand, PoleContactState contact, float length)
        {
            if (!visual || !hand || !contact.tracked) return;
            Vector3 tip = contact.touching ? contact.surface + contact.normal * .005f : contact.tip;
            Vector3 direction = tip - hand.position;
            if (direction.sqrMagnitude < .01f) return;
            visual.SetPositionAndRotation(hand.position, Quaternion.FromToRotation(Vector3.down, direction.normalized));
            visual.localScale = new Vector3(1, Mathf.Clamp(direction.magnitude, .2f, 2.2f) / 1.23f, 1);
        }
    }
}
