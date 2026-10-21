using System;
using System.Collections.Generic;
using System.IO;
using SnowSense.Haptics;
using UnityEngine;
using UnityEngine.XR;

namespace SnowSense.Input
{
    [DefaultExecutionOrder(-250)]
    public sealed class XRDeviceBridge : MonoBehaviour
    {
        [Serializable] public sealed class HandState
        {
            public string name = "not detected";
            public bool valid, tracked, primary, secondary, gripButton;
            public float trigger, grip, battery;
            public Vector2 stick;
            public Vector3 position;
            public Quaternion rotation = Quaternion.identity;
            public int primaryPresses, secondaryPresses, triggerPresses, gripPresses, movementSamples;
            public bool hapticSupported;
        }
        [Serializable] private sealed class Report
        {
            public string utc, platform, xrDevice, screen, microphone, headDevice, headFeatures, leftHapticRoute, rightHapticRoute;
            public bool xrActive, hmdTracked, leftHapticAccepted, rightHapticAccepted;
            public bool headValid, headTrackedFeature, headPositionAvailable, headRotationAvailable, inputSystemTracked;
            public int trackingFlags, inputTrackingFlags;
            public string coachState, activeMicrophone;
            public int coachWakeRequests;
            public float microphoneRms;
            public long coachResponseCode;
            public Vector3 headLocalPosition, skierPosition;
            public Quaternion headLocalRotation;
            public float fps;
            public int leftHapticRequests, rightHapticRequests;
            public HandState left, right;
        }
        public Transform leftHand, rightHand;
        public Camera headCamera;
        public UnityEngine.InputSystem.XR.TrackedPoseDriver poseDriver;
        public SnowSense.Presentation.PresentationRoot presentation;
        public HapticPolicy haptics;
        public bool UiActive = true;
        public readonly HandState Left = new(), Right = new();
        public bool PausePressed { get; private set; }
        public bool CoachPressed { get; private set; }
        public bool ConfirmPressed { get; private set; }
        public bool RecalibratePressed { get; private set; }
        public bool PoleStroke { get; private set; }
        public bool HeadTracked { get; private set; }
        public bool HmdEverSeen { get; private set; }
        private float nextReport, nextLeftStroke, nextRightStroke;
        private Vector3 previousLeft, previousRight;
        private readonly List<XRInputSubsystem> subsystems = new();
        private readonly List<InputDevice> headDevices = new();
        private readonly List<InputFeatureUsage> headFeatures = new();
        private readonly List<XRNodeState> nodes = new();
        private InputDevice headDevice;
        private bool headTrackedFeature, headPositionAvailable, headRotationAvailable, inputSystemTracked;
        private InputTrackingState trackingFlags;
        private int inputTrackingFlags;
        private SnowSense.Coach.CoachClient coach;

        public void Calibrate(SnowSense.Core.Posture posture)
        {
            if (!headCamera) return;
            var head = headCamera.transform;
            var offset = head.parent;
            if (!offset) return;
            float seatedLift = posture == SnowSense.Core.Posture.Seated ? Mathf.Clamp(1.65f - head.localPosition.y, 0, 1.2f) : 0;
            offset.localPosition = new Vector3(-head.localPosition.x, seatedLift, -head.localPosition.z);
            float yaw = Vector3.SignedAngle(Vector3.forward, Vector3.ProjectOnPlane(head.localRotation * Vector3.forward, Vector3.up), Vector3.up);
            transform.rotation = Quaternion.Euler(0, -yaw, 0);
        }

        private void Start()
        {
            Application.runInBackground = true;
            coach = FindFirstObjectByType<SnowSense.Coach.CoachClient>();
            SubsystemManager.GetSubsystems(subsystems);
            foreach (var subsystem in subsystems) subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
            Debug.Log("[SnowSense XR] Device telemetry: " + Path.Combine(Application.persistentDataPath, "device-telemetry.json"));
        }
        private void Update()
        {
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand); var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            int leftPrimary = Left.primaryPresses, leftSecondary = Left.secondaryPresses, rightPrimary = Right.primaryPresses, rightSecondary = Right.secondaryPresses;
            Poll(left, Left); Poll(right, Right);
            PausePressed = Left.primaryPresses > leftPrimary; RecalibratePressed = Left.secondaryPresses > leftSecondary;
            CoachPressed = Right.secondaryPresses > rightSecondary; ConfirmPressed = Right.primaryPresses > rightPrimary;
            var head = InputDevices.GetDeviceAtXRNode(XRNode.CenterEye);
            if (!head.isValid)
            {
                InputDevices.GetDevicesWithCharacteristics(InputDeviceCharacteristics.HeadMounted, headDevices);
                if (headDevices.Count > 0) head = headDevices[0];
            }
            headDevice = head;
            head.TryGetFeatureValue(CommonUsages.isTracked, out headTrackedFeature);
            head.TryGetFeatureValue(CommonUsages.trackingState, out trackingFlags);
            headPositionAvailable = head.TryGetFeatureValue(CommonUsages.centerEyePosition, out _);
            headRotationAvailable = head.TryGetFeatureValue(CommonUsages.centerEyeRotation, out _);
            var isHead = UnityEngine.InputSystem.InputSystem.GetDevice<UnityEngine.InputSystem.XR.XRHMD>();
            inputSystemTracked = isHead != null && isHead.isTracked.isPressed;
            inputTrackingFlags = isHead != null ? isHead.trackingState.ReadValue() : 0;
            InputTracking.GetNodeStates(nodes);
            bool nodeTracked = false;
            foreach (var node in nodes) if ((node.nodeType == XRNode.Head || node.nodeType == XRNode.CenterEye) && node.tracked) nodeTracked = true;
            HeadTracked = headTrackedFeature || (trackingFlags & (InputTrackingState.Position | InputTrackingState.Rotation)) == (InputTrackingState.Position | InputTrackingState.Rotation) || inputSystemTracked || (inputTrackingFlags & 3) == 3 || nodeTracked;
            HmdEverSeen |= HeadTracked;
            if (poseDriver && poseDriver.enabled != head.isValid) poseDriver.enabled = head.isValid;
            if (!head.isValid && !HmdEverSeen && headCamera) { headCamera.transform.localPosition = new Vector3(0, 1.65f, 0); headCamera.transform.localRotation = Quaternion.identity; }
            ApplyPose(leftHand, Left); ApplyPose(rightHand, Right);
            PoleStroke = false;
            if (!UiActive)
            {
                PoleStroke |= Stroke(leftHand, Left, previousLeft, ref nextLeftStroke, HapticHand.Left);
                PoleStroke |= Stroke(rightHand, Right, previousRight, ref nextRightStroke, HapticHand.Right);
            }
            if (leftHand) previousLeft = leftHand.position; if (rightHand) previousRight = rightHand.position;
            if (Time.unscaledTime >= nextReport) { nextReport = Time.unscaledTime + 1; WriteReport(); }
        }
        private static void Poll(InputDevice device, HandState state)
        {
            bool previousPrimary = state.primary, previousSecondary = state.secondary, previousGrip = state.gripButton;
            float previousTrigger = state.trigger; Vector3 previousPosition = state.position;
            state.valid = device.isValid; state.name = device.isValid ? device.name : "not detected";
            device.TryGetFeatureValue(CommonUsages.isTracked, out state.tracked);
            device.TryGetFeatureValue(CommonUsages.primaryButton, out state.primary); device.TryGetFeatureValue(CommonUsages.secondaryButton, out state.secondary);
            device.TryGetFeatureValue(CommonUsages.trigger, out state.trigger); device.TryGetFeatureValue(CommonUsages.grip, out state.grip);
            device.TryGetFeatureValue(CommonUsages.gripButton, out state.gripButton); device.TryGetFeatureValue(CommonUsages.primary2DAxis, out state.stick);
            device.TryGetFeatureValue(CommonUsages.devicePosition, out state.position);
            if (!device.TryGetFeatureValue(CommonUsages.deviceRotation, out state.rotation)) state.rotation = Quaternion.identity;
            device.TryGetFeatureValue(CommonUsages.batteryLevel, out state.battery);
            state.hapticSupported = device.TryGetHapticCapabilities(out var capabilities) && capabilities.supportsImpulse;
            if (state.primary && !previousPrimary) state.primaryPresses++;
            if (state.secondary && !previousSecondary) state.secondaryPresses++;
            if (state.trigger > .65f && previousTrigger <= .65f) state.triggerPresses++;
            if (state.gripButton && !previousGrip) state.gripPresses++;
            if (state.tracked && Vector3.Distance(state.position, previousPosition) > .004f) state.movementSamples++;
        }
        private static void ApplyPose(Transform hand, HandState state)
        {
            if (!hand) return;
            hand.gameObject.SetActive(state.tracked);
            if (state.tracked) { hand.localPosition = state.position; hand.localRotation = state.rotation; }
        }
        private bool Stroke(Transform hand, HandState state, Vector3 previous, ref float next, HapticHand side)
        {
            if (!hand || !state.tracked || state.grip < .55f || Time.unscaledTime < next || Time.unscaledDeltaTime <= 0) return false;
            var velocity = (hand.position - previous) / Time.unscaledDeltaTime;
            if (Vector3.Dot(velocity, -transform.forward) < .32f) return false;
            var tip = hand.TransformPoint(new Vector3(0, -1.23f, 0));
            if (!Physics.Raycast(tip + Vector3.up * .3f, Vector3.down, .65f, ~0, QueryTriggerInteraction.Ignore)) return false;
            next = Time.unscaledTime + .38f; haptics?.Submit(HapticCue.PoleContact, side); return true;
        }
        private void WriteReport()
        {
            try
            {
                var report = new Report { utc = DateTime.UtcNow.ToString("O"), platform = Application.platform.ToString(), xrDevice = XRSettings.loadedDeviceName,
                    xrActive = XRSettings.isDeviceActive, hmdTracked = HeadTracked, screen = presentation ? presentation.CurrentScreen : "", left = Left, right = Right,
                    fps = 1 / Mathf.Max(.001f, Time.unscaledDeltaTime), microphone = string.Join(", ", Microphone.devices),
                    leftHapticRequests = haptics ? haptics.LeftRequests : 0, rightHapticRequests = haptics ? haptics.RightRequests : 0,
                    leftHapticAccepted = haptics && haptics.LeftAccepted, rightHapticAccepted = haptics && haptics.RightAccepted,
                    leftHapticRoute = haptics ? haptics.LeftDispatch : "", rightHapticRoute = haptics ? haptics.RightDispatch : "",
                    headDevice = headDevice.name, headValid = headDevice.isValid, headTrackedFeature = headTrackedFeature, trackingFlags = (int)trackingFlags,
                    headPositionAvailable = headPositionAvailable, headRotationAvailable = headRotationAvailable, inputSystemTracked = inputSystemTracked, inputTrackingFlags = inputTrackingFlags,
                    headLocalPosition = headCamera ? headCamera.transform.localPosition : Vector3.zero, headLocalRotation = headCamera ? headCamera.transform.localRotation : Quaternion.identity, skierPosition = transform.position,
                    coachState = coach ? coach.State.ToString() : "", activeMicrophone = coach ? coach.ActiveMicrophone : "", coachWakeRequests = coach ? coach.WakeRequests : 0, microphoneRms = coach ? coach.MicrophoneRms : 0, coachResponseCode = coach ? coach.LastResponseCode : 0 };
                headDevice.TryGetFeatureUsages(headFeatures); report.headFeatures = string.Join(",", headFeatures.ConvertAll(f => f.name));
                File.WriteAllText(Path.Combine(Application.persistentDataPath, "device-telemetry.json"), JsonUtility.ToJson(report, true));
            }
            catch (IOException) { }
        }
    }
}
